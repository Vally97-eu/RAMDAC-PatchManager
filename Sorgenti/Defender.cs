using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Threading;

namespace Ramdac {
 public sealed class DefenderSample {
  public string Host,Phase,Observed,Source,Version="",Updated="",Error="";
  public string Describe(){
   return Phase+" • "+Host+" • "+Observed+" • "+Source+
    (Version==""?"":" • firme "+Version)+(Updated==""?"":" • ultimo aggiornamento "+Updated)+
    (Error==""?"":" • "+Error);
  }
 }
 internal interface IDefenderSource {
  DefenderSample ReadSignatures(int milliseconds);
  void WaitSignatures(int milliseconds);
 }
 sealed partial class WindowsAgent {
  // Anche la connessione WMI può tardare oltre EnumerationOptions.Timeout.
  // Al massimo una richiesta locale ancora in corso, mai un processo esterno.
  static int reading;
  public DefenderSample ReadSignatures(int milliseconds){
   if(Interlocked.CompareExchange(ref reading,1,0)!=0)throw new TimeoutException("Provider Defender ancora occupato");
   var value=new DefenderSample();
   Exception failure=null;
   var thread=new Thread(()=>{
    try{
     using(var search=new ManagementObjectSearcher(@"root\Microsoft\Windows\Defender",
      "SELECT AntivirusSignatureVersion, AntivirusSignatureLastUpdated FROM MSFT_MpComputerStatus")){
      search.Options.Timeout=TimeSpan.FromMilliseconds(milliseconds);
      using(var results=search.Get()){
       bool found=false;
       foreach(ManagementObject row in results)using(row){
        PM.Check(!found,"Risposte multiple dal provider Defender");
        found=true;
        value.Version=Convert.ToString(row["AntivirusSignatureVersion"]);
        string date=Convert.ToString(row["AntivirusSignatureLastUpdated"]);
        if(date!="")value.Updated=ManagementDateTimeConverter.ToDateTime(date).ToUniversalTime().ToString("o");
       }
       PM.Check(found,"Provider Defender senza dati");
      }
     }
    }catch(Exception e){failure=e;}
    finally{Interlocked.Exchange(ref reading,0);}
   }){IsBackground=true};
   try{thread.Start();}catch{Interlocked.Exchange(ref reading,0);throw;}
   if(!thread.Join(milliseconds))throw new TimeoutException("Timeout del provider Defender dopo "+milliseconds+" ms");
   if(failure!=null)value.Error=PM.Err(failure);
   return value;
  }
  public void WaitSignatures(int milliseconds){Thread.Sleep(milliseconds);}
 }
 public static partial class PM {
  const int SignatureTimeout=3000;
  static DefenderSample ReadDefender(Plan j,Log log,WindowsItem row,IWindowsAgent agent,string phase,bool recovery){
   DefenderSample sample;
   try{
    if(!recovery&&File.Exists(StateFile(j,"annullato")))throw new OperationCanceledException("Verifica annullata");
    long limit=j.Reboot>0&&j.State!="Riavvio richiesto"?j.Reboot:j.End;
    if(!recovery&&limit-agent.Utc<SignatureTimeout*TimeSpan.TicksPerMillisecond)
     throw new TimeoutException("Margine insufficiente per interrogare Defender");
    sample=agent.ReadSignatures(SignatureTimeout);
    if(sample.Error==""){
     if(WindowsOutcome.Numeric(sample.Version)==null)sample.Error="Versione delle firme assente o non valida";
     else if(String.IsNullOrEmpty(sample.Updated))sample.Error="Data di aggiornamento delle firme assente";
    }
   }catch(Exception e){sample=new DefenderSample{Error=Err(e)};}
   sample.Host=j.Host;sample.Phase=phase;
   sample.Source="WMI locale MSFT_MpComputerStatus";
   sample.Observed=new DateTime(agent.Utc,DateTimeKind.Utc).ToString("o");
   log.Info("Defender",row.Key+" • "+sample.Describe());
   return sample;
  }
  static void BeforeDefender(Plan j,Log log,IWindowsAgent agent,List<WindowsItem> batch){
   foreach(var row in batch){
    var patch=j.Updates[row.Position];
    if(!WindowsOutcome.IsSignature(patch))continue;
    row.BeforeSignatures=ReadDefender(j,log,row,agent,"Prima dell’installazione",false);
    if(WindowsOutcome.Covered(WindowsOutcome.Target(patch),row.BeforeSignatures))
     MarkWindows(j,log,row,WindowsState.Excluded,"Firme già presenti o superate • "+row.BeforeSignatures.Version);
   }
  }
 }
}