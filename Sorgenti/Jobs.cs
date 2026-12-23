using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Ramdac {
public static partial class PM {
 [StructLayout(LayoutKind.Sequential)]struct Session {public int Number;public IntPtr Name;public int State;}
 [DllImport("wtsapi32.dll",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool WTSEnumerateSessions(IntPtr server,int reserved,int version,out IntPtr ptr,out int count);
 [DllImport("wtsapi32.dll")]static extern void WTSFreeMemory(IntPtr ptr);
 [DllImport("wtsapi32.dll",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool WTSQuerySessionInformation(IntPtr server,int id,int key,out IntPtr value,out int len);
 public static bool BlocksSession(int state,int protocol,bool allow){return !(allow&&state==4&&protocol==2);}
 static bool HasUsers(Plan j,Log log){
  IntPtr ptr;int count;
  Check(WTSEnumerateSessions(IntPtr.Zero,0,1,out ptr,out count),"Sessioni non verificabili");
  try{
   for(int i=0;i<count;i++){
    var s=(Session)Marshal.PtrToStructure(IntPtr.Add(ptr,i*Marshal.SizeOf(typeof(Session))),typeof(Session));
    if(s.Number<=0||s.State==6||s.State==8)continue;
    IntPtr result;int len;
    Check(WTSQuerySessionInformation(IntPtr.Zero,s.Number,5,out result,out len),"Utenti non verificabili");
    try{if(!String.IsNullOrWhiteSpace(Marshal.PtrToStringUni(result))){
     int protocol=-1;
     if(j.IgnoreDisconnected&&s.State==4){
      IntPtr data;int bytes;
      if(WTSQuerySessionInformation(IntPtr.Zero,s.Number,16,out data,out bytes)){
       try{if(bytes>=2)protocol=Marshal.ReadInt16(data);}finally{WTSFreeMemory(data);}
      }
     }
     if(BlocksSession(s.State,protocol,j.IgnoreDisconnected)){log.Warn("Riavvio","Sessione utente bloccante "+s.Number+" • stato WTS "+s.State);return true;}
     log.Warn("Riavvio","Deroga autorizzata per sessione RDP disconnessa "+s.Number);
    }} finally{WTSFreeMemory(result);}
   }
   return false;
  }finally{WTSFreeMemory(ptr);}
 }
 static string TaskName(Plan j,string action){return "RAMDAC-PM-"+j.Id+"-"+action;}
 static dynamic Scheduler(){dynamic s=Com("Schedule.Service");s.Connect();return s;}
 static void Register(Plan j,string action,string binary){
  bool show=action=="show",boot=action=="boot";string user=show?j.User:"S-1-5-18";
  dynamic service=Scheduler();dynamic def=service.NewTask(0);
  def.RegistrationInfo.Description="RAMDAC | "+j.Id+" | "+action;
  def.Principal.UserId=user;def.Principal.LogonType=show?3:5;def.Principal.RunLevel=1;
  def.Settings.Enabled=true;def.Settings.StartWhenAvailable=!show&&!boot&&j.Grace>1;def.Settings.MultipleInstances=2;
  def.Settings.ExecutionTimeLimit=show?"PT2H":"PT0S";def.Settings.DisallowStartIfOnBatteries=true;
  def.Settings.StopIfGoingOnBatteries=false;def.Settings.AllowDemandStart=false;
  dynamic t=def.Triggers.Create(show?9:boot?8:1);
  if(show)t.UserId=user;
  if(!show&&!boot)t.StartBoundary=Local(j.Start).ToString("yyyy-MM-dd'T'HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);
  t.EndBoundary=(show||boot?Local(j.End).AddDays(7):Local(j.Start+j.Grace*Minute)).ToString("yyyy-MM-dd'T'HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);t.Enabled=true;
  def.Settings.DeleteExpiredTaskAfter="PT24H";
  dynamic a=def.Actions.Create(0);a.Path=binary;a.Arguments="/"+action+" "+j.Id;a.WorkingDirectory=Root;
  dynamic folder=service.GetFolder(@"\");
  folder.RegisterTaskDefinition(TaskName(j,action),def,2,user,null,show?3:5,null);
 }
 static void Drop(Plan j,string action){
  try{dynamic s=Scheduler();dynamic f=s.GetFolder(@"\");f.DeleteTask(TaskName(j,action),0);}
  catch(COMException ex){if(ex.ErrorCode!=unchecked((int)0x80070002))throw;}
 }
 static void TryDrop(Plan j,string action,Log l){try{Drop(j,action);}catch(Exception ex){l.Warn("Sessione","Controllare attività "+action+": "+Err(ex));}}
 static string Binary(Plan j){Check(RegexSafe(j.Hash),"Hash programma non valido");return Path.Combine(Root,"RPM-"+j.Hash+".exe");}
 static bool RegexSafe(string hash){return hash!=null&&System.Text.RegularExpressions.Regex.IsMatch(hash,@"\A[0-9A-F]{64}\z");}
 public static string StateFile(Plan j,string name){return Path.Combine(Folder(j.Id),name);}
 public static void Queue(Plan j,Log l){
  using(Lock()){
   Free();Window(j,Now);CheckHost(j,Inspect());
   Check(j.Apps.Count+j.Updates.Count>0,"Piano vuoto.");
   Check(!File.Exists(Record(j.Id)),"Identificativo già utilizzato.");
   Check(Admin,"Richiesta elevazione");j.Hash=Hash(Exe);var binary=Binary(j);
   if(!File.Exists(binary))File.Copy(Exe,binary);
   Plain(binary);Check(Hash(binary)==j.Hash,"Copia del motore non valida.");
   j.State="Pianificata";j.Deferred=true;Save(j);Put(Active,j.Id);
   try{
    if(j.Reboot>0)Register(j,"boot",binary);
    Register(j,"show",binary);Register(j,"run",binary);
    l.Info("Sessione","Attività creata. Tolleranza di avvio "+j.Grace+" min • Avvio "+Local(j.Start)+" • riavvio "+(j.Reboot==0?"escluso":Local(j.Reboot).ToString())+" • fine "+Local(j.End));
    l.Report(j);
   }catch(Exception e){
    j.State="Pianificazione fallita";Save(j);File.Delete(Active);l.Error("Sessione",e);
    foreach(var a in new[]{"run","show","boot"})TryDrop(j,a,l);l.Report(j);throw;
   }
  }
 }
 public static void Cancel(string expected,string state){
  Check(File.Exists(Active),"Nessuna pianificazione attiva");
  string id=File.ReadAllText(Active);var j=Read<Plan>(Record(id));
  Check(j.State=="Pianificata"||j.State=="Attesa riavvio","Attività avviata o interrotta. Non terminare l’installer.");
  using(var guard=new FileStream(StateFile(j,"decision.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   j=Read<Plan>(Record(id));
   Check(id==expected&&j.State==state&&File.ReadAllText(Active)==id&&(j.State=="Pianificata"||j.State=="Attesa riavvio"),"Operazione cambiata. Aggiorna i dati e controlla di nuovo.");
   Put(StateFile(j,"annullato"),"Annullamento "+DateTime.Now);
   if(j.State=="Attesa riavvio")return;
   var l=new Log(Folder(id));j.State="Annullata";l.Warn("Sessione",j.State);Save(j);
   foreach(var a in new[]{"run","show","boot"})TryDrop(j,a,l);
   l.Report(j);if(File.Exists(Active)&&File.ReadAllText(Active)==id)File.Delete(Active);
  }
 }
 public static void Recover(string expected){
  using(Lock()){
   string id=File.ReadAllText(Active);Check(id==expected,"Intervento cambiato. Aggiorna i dati.");
   var j=Read<Plan>(Record(id));
   using(var guard=new FileStream(StateFile(j,"decision.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   CheckInterrupted(expected);
   j=Read<Plan>(Record(id));
   Check(j.State!="Pianificata"||Now>=j.Start+Math.Max(1,j.Grace)*Minute,"Pianificazione ancora valida. Usare Annulla.");
   Check(!Busy(),"Installazione in corso.");
   Check(j.State!="Riavvio richiesto"||Now>j.Reboot+10*Minute,"Attendere la verifica dopo il riavvio");
   Put(StateFile(j,"annullato"),"Chiusura manuale");
   var l=new Log(Folder(id));l.Warn("Sessione","Esito incerto. Chiusura manuale senza riesecuzione.");
   foreach(var a in new[]{"run","show","boot"})TryDrop(j,a,l);
   Finish(j,l,"Da verificare");
   }
  }
 }
 static bool Reboot(Plan j,Log l){
  if(!j.Need){l.Info("Riavvio","Nessun riavvio richiesto.");return false;}
  if(j.Reboot==0||!j.Deferred){l.Warn("Riavvio","Nessun orario autorizzato. Riavvio manuale necessario.");return false;}
  j.State="Attesa riavvio";Save(j);l.Info("Riavvio","Attesa fino alle "+Local(j.Reboot));l.Report(j);
  Check(Now<j.Reboot,"Orario superato durante gli aggiornamenti. Riavvio saltato.");
  while(Now<j.Reboot){
   if(File.Exists(StateFile(j,"annullato"))){l.Warn("Riavvio","Riavvio annullato.");return false;}
   Thread.Sleep(1000);
  }
  using(var guard=new FileStream(StateFile(j,"decision.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   Check(!File.Exists(StateFile(j,"annullato")),"Riavvio annullato.");
   var h=Inspect();
   Check(CanReboot(j,h)&&h.Boot==j.Boot&&j.Zone==TimeZoneInfo.Local.Id&&!Busy()&&!HasUsers(j,l),"Riavvio sospeso per ruolo, processo o sessione utente anche disconnessa.");
   Check(!OpenShares(h),"File SMB aperti. Riavvio saltato.");
   Check(h.Reboot,"Windows non conferma più la necessità del riavvio. Verificare manualmente.");
   Check(!j.Running.Except(h.Running,StringComparer.OrdinalIgnoreCase).Any(n=>System.Text.RegularExpressions.Regex.IsMatch(n,@"(?i)^(NTDS|Netlogon|DNS|DHCPServer|MSSQL.*|SQLAgent.*|W3SVC|Acronis.*|LanmanServer|DFSR)$")),"Servizio critico non più attivo. Riavvio sospeso.");
   Check(!j.Shares.Except(h.Shares).Any(),"Condivisione assente. Riavvio sospeso.");
   Check(OnTime(j.Reboot,Now)&&Now<j.End,"Minuto autorizzato scaduto.");
   j.State="Riavvio richiesto";Save(j);l.Info("Riavvio","Richiesta di riavvio non forzato.");l.Report(j);
   Check(!Busy()&&!HasUsers(j,l)&&!OpenShares(h)&&OnTime(j.Reboot,Now),"Minuto scaduto o attività utente rilevata.");
   using(var p=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),"/r /t 0 /d p:2:17"){UseShellExecute=false,CreateNoWindow=true})){
    Check(p.WaitForExit(15000)&&p.ExitCode==0,"Richiesta di riavvio rifiutata.");
   }
   return true;
  }
 }
 public static void Finish(Plan j,Log l,string state){
  var rows=File.ReadAllText(StateFile(j,"Sessione.txt"));
  if(state=="Completata")state=rows.Contains("[ERRORE]")?"Con errori":rows.Contains("[AVVISO]")||j.Need?"Con avvisi":"Completata";
  j.State=state;Save(j);l.Info("Sessione",state);l.Report(j);
  Put(StateFile(j,"finita"),state);
  if(File.Exists(Active)&&File.ReadAllText(Active)==j.Id)File.Delete(Active);
 }
 public static void Run(Plan j,Log l){
  using(Lock()){
   try{
    if(j.Deferred){
     using(var guard=new FileStream(StateFile(j,"decision.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
      if(!File.Exists(Active)||File.ReadAllText(Active)!=j.Id||File.Exists(StateFile(j,"annullato"))||Read<Plan>(Record(j.Id)).State!="Pianificata")return;
      Check(MayStart(j,Now),"Orario di avvio mancato. Nessuna installazione.");
      j.State="In esecuzione";Save(j);
     }
    }else{
     Free();Check(j.Reboot==0,"Riavvio immediato vietato");j.State="In esecuzione";Save(j);Put(Active,j.Id);
    }
    l.Info("Sessione","Avvio verifiche su "+j.Host);
    if(j.BackupNote!="")l.Info("Controlli","Verifica informativa in preparazione: "+j.BackupNote);
    if(j.IgnoreDisconnected||j.PermitHost||j.PermitDC)l.Warn("Controlli","Deroghe autorizzate: RDP disconnesso="+j.IgnoreDisconnected+" • DC="+j.PermitDC+" • Hyper-V="+j.PermitHost);
    var h=Inspect();CheckHost(j,h);j.Running=h.Running;j.Shares=h.Shares;Save(j);
    l.Info("Controlli",h.Summary()+" • "+h.Source);
    InstallApps(j,l);
    if(!j.Need)InstallWindows(j,l);
    else if(j.Updates.Count>0)l.Warn("Windows","Installazioni Windows rinviate per riavvio.");
    var after=Inspect();j.Need|=after.Reboot;
    if(j.Need&&j.Reboot!=0&&Reboot(j,l))return;
    bool need=j.Need;Verify(j,l,after);j.Need|=need;
    if(!j.Need&&j.Updates.Count>0){
     var pending=Scan(l,new Dictionary<string,object>());
     foreach(var p in j.Updates)if(pending.Any(x=>x.Key==p.Key))l.Warn("Windows","Ancora proposto dopo installazione: "+p.Name);
    }
    if(j.Reboot==0&&j.Need)l.Warn("Riavvio","Necessario riavvio manuale.");
    if(Now>j.End)l.Warn("Sessione","Finestra superata, nessun altro intervento.");
   }catch(Exception ex){
    l.Error("Sessione",ex);l.Warn("Sessione","Nessuna ulteriore installazione o richiesta di riavvio. Verificare i risultati parziali.");
    try{if(j.Running.Count>0)Verify(j,l,Inspect());}catch(Exception x){l.Error("Controlli",x);}
   }
   if(j.Deferred&&j.Reboot!=0)TryDrop(j,"boot",l);
   Finish(j,l,"Completata");
  }
 }
 public static void Worker(string mode,string id){
  Init(mode=="/run");var j=Read<Plan>(Record(id));
  Check(id==j.Id&&j.Host==Environment.MachineName&&j.Deferred&&Exe.Equals(Binary(j),StringComparison.OrdinalIgnoreCase)&&Hash(Exe)==j.Hash,"Motore o piano diverso da quello approvato.");
  var l=new Log(Folder(id));
  if(mode=="/show"){
   Check(j.User==Sid,"Operatore diverso");
   if(File.Exists(StateFile(j,"letto")))return;
   if(j.State=="Pianificata"&&Now<j.Start)return;
   if(j.State=="Annullata")return;
   for(int i=0;i<180&&!File.Exists(StateFile(j,"finita"));i++)Thread.Sleep(2000);
   j=Read<Plan>(Record(id));
   if(File.Exists(StateFile(j,"finita"))){
    if(Results(j)){Put(StateFile(j,"letto"),DateTime.Now.ToString());TryDrop(j,"show",l);}
   }else MessageBox.Show("Sessione "+id+" • "+j.State+". Apri la cronologia RAMDAC per verificare lo stato.","RAMDAC");
   return;
  }
  Check(Sid=="S-1-5-18","Avvio riservato all’attività di sistema");
  if(!File.Exists(Active)||File.ReadAllText(Active)!=id)return;
  if(mode=="/run"){Run(j,l);return;}
  if(mode!="/boot"||j.State!="Riavvio richiesto")return;
  Thread.Sleep(120000);
  using(Lock()){
   if(!File.Exists(Active)||File.ReadAllText(Active)!=id)return;
   try{
    var h=Inspect();Check(j.Boot!=h.Boot,"Nuovo avvio non confermato.");
    l.Info("Riavvio","Riavvio confermato. Verifica senza installazione.");Verify(j,l,h);
    var todo=Scan(l,new Dictionary<string,object>());
    foreach(var p in j.Updates){
     if(todo.Any(x=>x.Key==p.Key))l.Warn("Windows","Ancora proposto: "+p.Name);
     else l.Info("Windows","Non più proposto: "+p.Name);
    }
    if(todo.Any(x=>x.Allowed))l.Warn("Windows","Scansione successiva: restano offerte ammesse.");
   }catch(Exception ex){l.Error("Controlli",ex);}
   Finish(j,l,"Completata");
  }
 }
}}
