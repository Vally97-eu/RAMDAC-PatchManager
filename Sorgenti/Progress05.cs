using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace Ramdac {
 public class Pulse05 {
  public string Phase="",Detail="",Restart="",Note="";
  public long Start,At,End;
  public int Total,Ok,Failed,Percent=-1;
  public bool Checked,Waiting,App;
  public int Excluded,NotRun,Uncertain,PresentAtRecovery,Covered;
  internal static string Coverage(int n){return n==0?"":" • "+n+" con firme coperte senza attribuzione";}
  internal static string Presence(int n){return n+(n==1?" presente al recupero":" presenti al recupero");}
  int Accounted {get{return Ok+Failed+Excluded+NotRun+Uncertain+PresentAtRecovery+Covered;}}
  public int Remaining {get{return Math.Max(0,Total-Accounted);}}
  public int Overall {get{return Total==0?0:Math.Min(Checked&&Failed+Uncertain+NotRun+PresentAtRecovery+Covered==0?100:99,(int)(100L*(Accounted+(Checked?1:0))/(Total+1)));}}
  public string Counts(){
   return Ok+" riusciti   •   "+Failed+" falliti"+
    Coverage(Covered)+(PresentAtRecovery>0?"   •   "+Presence(PresentAtRecovery):"")+(Excluded>0?"   •   "+Excluded+" esclusi":"")+(NotRun>0?"   •   "+NotRun+" non eseguiti":"")+
    (Uncertain>0?"   •   "+Uncertain+" da verificare":"")+(Remaining>0?"   •   "+Remaining+" senza esito":"")+
    "   •   verifiche "+(Checked?"concluse":"da completare");
  }
 }
 [ComVisible(true),Guid("6D136967-914E-4E10-A4B2-BD45A5870836"),InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
 public interface INotify05 {[DispId(0)]void Invoke(object job,object args);}
 [ComVisible(true),ClassInterface(ClassInterfaceType.None),ComDefaultInterface(typeof(INotify05))]
 public sealed class Notify05:INotify05 {public void Invoke(object job,object args){}}
 public static partial class PM {
  public static void Step05(Plan j,string phase,string detail="",int percent=-1){
   SetStep05(j,phase,detail,percent);WritePulse05(j);
  }
  static void SetStep05(Plan j,string phase,string detail,int percent){
   var p=j.Live;
   p.Phase=phase;p.Detail=detail;p.At=Now;p.Percent=percent>=0&&percent<=100?percent:-1;
   p.Total=j.Updates.Count+j.Apps.Count;
  }
  static void WritePulse05(Plan j){
   try{Put(StateFile(j,"Avanzamento.json"),Json(j.Live));}
   catch(IOException){}catch(UnauthorizedAccessException){}
  }
  public static string Status05(Plan j){
   var p=j.Live;
   string summary=WindowsSummary(j);
   return p.Start==0?summary:p.Counts()+"\r\n"+p.Restart+(p.Note==""?"":"\r\n"+p.Note)+(summary==""?"":"\r\n"+summary);
  }
  public static long Slot05(Plan j,long now){
   if(j.Latest05==0)return j.Reboot;
   Check(j.Latest05==j.Reboot&&j.Deferred&&j.Latest05<j.End,"Finestra di riavvio incoerente.");
   long slot=((now+Minute-1)/Minute+1)*Minute;
   Check(slot<=j.Latest05,"Tempo insufficiente per il preavviso prima del limite di riavvio.");
   return slot;
  }
  public static void Start05(Plan j){
   j.Live=new Pulse05{Start=Now,Restart=j.Reboot==0?"Riavvio automatico escluso dal piano.":(j.Latest05>0?"Riavvio dopo gli aggiornamenti se necessario, entro ":"Riavvio solo se necessario alle ")+Local(j.Reboot).ToString("g")};
   Step05(j,"Controlli iniziali",j.Host);
  }
  public static void Stop05(Plan j,Log l,string state){
   var p=j.Live;if(p.Start==0)return;
   p.End=Now;p.Waiting=false;
   if(p.App){p.App=false;}
   if(state=="Da verificare"){p.Checked=false;p.Restart="Chiusura manuale. Controllare lo stato effettivo del server.";}
   SetStep05(j,state,p.Checked?"Controlli finali eseguiti":"Verifiche incomplete. Leggi il registro.",-1);
  }
  public static void Reason05(Plan j,Log l,string reason,bool warn){
   j.Live.Restart=reason;
   if(warn)l.Warn("Riavvio",reason);else l.Info("Riavvio",reason);
  }
  // WUA uses asynchronous jobs. The callback has no side effects; poll from the MTA worker.
  public static object WindowsJob05(Plan j,object agent,bool install,System.Collections.Generic.IList<Patch> batch=null){
   if(batch==null)batch=j.Updates;
   string phase=install?"Installazione Windows":"Download Windows";
   Step05(j,phase,"Avvio di Windows Update");
   dynamic worker=agent;var notify=new Notify05();
   dynamic job=install?worker.BeginInstall(notify,notify,null):worker.BeginDownload(notify,notify,null);
   try{
    int last=-2;string previous=null;
    while(!(bool)job.IsCompleted){
     int percent=-1;string detail="Windows Update";
     try{
      dynamic status=job.GetProgress();
      object value=status.PercentComplete;percent=value==null?-1:Convert.ToInt32(value);
      int i=Convert.ToInt32(status.CurrentUpdateIndex);
      if(i>=0&&i<batch.Count)detail=(i+1)+" di "+batch.Count+" • "+batch[i].KB+" "+batch[i].Name;
     }catch(Exception){/* Some WUA providers do not publish progress. */}
     if(percent!=last||detail!=previous){Step05(j,phase,detail,percent);last=percent;previous=detail;}
     Thread.Sleep(1000);
    }
    object result=install?worker.EndInstall(job):worker.EndDownload(job);
    Step05(j,phase,"Lettura degli esiti di Windows Update");return result;
   }finally{
    try{job.CleanUp();}catch(Exception){}
    GC.KeepAlive(notify);
   }
  }
  public static string Cbs05 {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Logs","CBS","CBS.log");}}
  static long CbsTick05(){
   try{var file=new FileInfo(Cbs05);return file.Exists?file.LastWriteTimeUtc.Ticks:0;}catch(Exception){return 0;}
  }
  public static bool Quiet05(Plan j,Log l){
   bool win=j.Updates.Count>0;
   if(!win&&!Busy())return true;
   Step05(j,"Verifiche finali","Attendo che Windows Update e Windows Installer siano liberi.");
   var watch=Stopwatch.StartNew();int free=0;long stamp=CbsTick05();bool busy;
   do{
    Thread.Sleep(2000);busy=Busy();long next=CbsTick05();
    free=busy||win&&next!=stamp?0:free+1;stamp=next;
    if(free>=3){l.Info("Controlli","Windows Update e Windows Installer liberi. Il registro CBS può continuare a ricevere eventi di sistema.");return true;}
    Step05(j,"Verifiche finali",busy?"Installer ancora occupato":"Attività in CBS.log • controllo in corso");
   }while(watch.Elapsed.TotalSeconds<60);
   if(busy){
    j.Live.Note="Installer ancora occupato. Operazione da verificare.";
    l.Warn("Controlli",j.Live.Note);return false;
   }
   j.Live.Note="Installer liberi. Il registro CBS è ancora attivo. Può includere attività esterne al piano.";
   l.Warn("Controlli",j.Live.Note);return true;
  }
 }
}
