using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Threading;

namespace Ramdac {
 public sealed class DefenderSample {
  public string Host,Phase,Observed,Source,Version="",Updated="",Error="",Warning="";
  public string Describe(){
   return Phase+" • "+Host+" • "+Observed+" • "+Source+
    (Version==""?"":" • firme "+Version)+(Updated==""?"":" • ultimo aggiornamento "+Updated)+
    (Warning==""?"":" • "+Warning)+(Error==""?"":" • "+Error);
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
        try{
         string date=Convert.ToString(row["AntivirusSignatureLastUpdated"]);
         if(date!="")value.Updated=ManagementDateTimeConverter.ToDateTime(date).ToUniversalTime().ToString("o");
        }catch(Exception e){value.Warning="Data di aggiornamento non leggibile • "+PM.Err(e);}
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
  static long SignatureDeadline(Plan j){return j.Reboot>0&&j.State!="Riavvio richiesto"?j.Reboot:j.End;}
  static DefenderSample ReadDefender(Plan j,Log log,WindowsItem row,IWindowsAgent agent,string phase,bool recovery){
   DefenderSample sample;
   try{
    if(!recovery&&File.Exists(StateFile(j,"annullato")))throw new OperationCanceledException("Verifica annullata");
    long limit=SignatureDeadline(j);
    if(!recovery&&limit-agent.Utc<SignatureTimeout*TimeSpan.TicksPerMillisecond)
     throw new TimeoutException("Margine insufficiente per interrogare Defender");
    sample=agent.ReadSignatures(SignatureTimeout);
    if(sample.Error==""){
     if(WindowsOutcome.Numeric(sample.Version)==null)sample.Error="Versione delle firme assente o non valida";
     else if(String.IsNullOrEmpty(sample.Updated)&&sample.Warning=="")sample.Warning="Data di aggiornamento delle firme assente";
    }
   }catch(Exception e){sample=new DefenderSample{Error=Err(e)};}
   sample.Host=j.Host;sample.Phase=phase;
   sample.Source="WMI locale MSFT_MpComputerStatus";
   sample.Observed=new DateTime(agent.Utc,DateTimeKind.Utc).ToString("o");
   log.Info("Defender",row.Key+" • "+sample.Describe());
   return sample;
  }
  static DefenderSample CheckSignatures(Plan j,Log log,WindowsItem row,IWindowsAgent agent,string phase,bool recovery,Version target){
   long start=agent.Utc;
   var sample=ReadDefender(j,log,row,agent,phase,recovery);
   WindowsOutcome.RememberConflict(row,row.AfterSignatures??row.BeforeSignatures,sample);
   // Durante la chiusura manuale il piano è già annullato. Una sola lettura senza attese.
   if(recovery||target==null)return sample;
   foreach(int offset in new[]{5000,15000}){
    if(sample.Error!=""||WindowsOutcome.Covered(target,sample))break;
    long due=start+offset*TimeSpan.TicksPerMillisecond;
    long limit=SignatureDeadline(j);
    if(agent.Utc>due||limit-due<SignatureTimeout*TimeSpan.TicksPerMillisecond){
     sample.Error="Margine insufficiente per rileggere le firme";
     break;
    }
    for(int elapsed=0;elapsed<offset;elapsed+=250){
     long remaining=due-agent.Utc;
     if(remaining<=0||File.Exists(StateFile(j,"annullato")))break;
     agent.WaitSignatures((int)Math.Min(250,1+(remaining-1)/TimeSpan.TicksPerMillisecond));
    }
    var previous=sample;
    sample=ReadDefender(j,log,row,agent,phase,recovery);
    WindowsOutcome.RememberConflict(row,previous,sample);
   }
   return sample;
  }
  static bool VerifyDefender(Plan j,Log log,IWindowsAgent agent,bool recovery){
   bool read=false;
   foreach(var row in j.Windows06.Items){
    if(!row.Attempted&&row.State!=WindowsState.Failed&&(row.BeforeSignatures==null||row.State==WindowsState.NotRun))continue;
    var patch=j.Updates[row.Position];
    if(!WindowsOutcome.IsSignature(patch))continue;
    var target=WindowsOutcome.Target(patch);
    var phase=recovery?"Al recupero":j.State=="Riavvio richiesto"?"Dopo il riavvio":"Al termine";
    if(!recovery&&row.AfterSignatures!=null&&row.AfterSignatures.Phase==phase)continue;
    read=true;
    Step05(j,"Verifica firme Defender",patch.Name);
    // Conservare anche i conflitti di sessioni precedenti prima di sostituire la lettura finale.
    WindowsOutcome.RememberConflict(row,row.BeforeSignatures,row.AfterSignatures);
    row.AfterSignatures=CheckSignatures(j,log,row,agent,phase,recovery,target);
    WindowsOutcome.RememberConflict(row,row.BeforeSignatures,row.AfterSignatures);
    var result=WindowsOutcome.Signature(row,target,recovery);
    if(row.State!=result.State||row.Reason!=result.Reason)
     MarkWindows(j,log,row,result.State,result.Reason);
   }
   return read;
  }
  static void BeforeDefender(Plan j,Log log,IWindowsAgent agent,List<WindowsItem> batch){
   foreach(var row in batch){
    var patch=j.Updates[row.Position];
    if(!WindowsOutcome.IsSignature(patch))continue;
    row.BeforeSignatures=ReadDefender(j,log,row,agent,"Prima dell’installazione",false);
    if(WindowsOutcome.Covered(WindowsOutcome.Target(patch),row.BeforeSignatures)){
     row.State=WindowsState.Excluded;
     row.Reason="Firme già presenti o superate";
     j.Windows06.Count(j.Live);
    }
   }
  }
 }
}