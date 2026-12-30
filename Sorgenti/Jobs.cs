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
 internal static string TaskUser(Plan j,string action){return action=="show"?j.User:"S-1-5-18";}
 static void Register(Plan j,string action,string binary){
  bool show=action=="show",boot=action=="boot";string user=TaskUser(j,action);
  dynamic service=Scheduler();dynamic def=service.NewTask(0);
  def.RegistrationInfo.Description="Ramdac Patch Manager | "+j.Id+" | "+action;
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
 static void TryDrop(Plan j,string action,Log l){
  try{Drop(j,action);}
  catch(Exception ex){
   string warning="Controllare attività "+action+": "+Err(ex);
   try{l.Warn("Sessione",warning);}
   catch(Exception failure){ClosureNotice(j,l,warning+" • "+Err(failure));}
  }
 }
 static string Binary(Plan j){Check(RegexSafe(j.Hash),"Hash programma non valido");return Path.Combine(Root,"RPM-"+j.Hash+".exe");}
 static bool RegexSafe(string hash){return hash!=null&&System.Text.RegularExpressions.Regex.IsMatch(hash,@"\A[0-9A-F]{64}\z");}
 public static string StateFile(Plan j,string name){return Path.Combine(Folder(j.Id),name);}
 public static void Queue(Plan j,Log l){
  using(Lock()){
   Free();CheckPin(j);Check(j.Deferred,"Pianificazione non autorizzata.");CheckHost(j,Inspect());PlanWindow(j,Now);CheckAuthorization(j,true,Now,l);
   Check(!File.Exists(Record(j.Id)),"Identificativo già utilizzato.");
   Check(Admin,"Richiesta elevazione");j.Hash=Hash(Exe);var binary=Binary(j);
   if(!File.Exists(binary))File.Copy(Exe,binary);
   Plain(binary);Check(Hash(binary)==j.Hash,"Copia del motore non valida.");
   PlanWindow(j,Now);j.State="Pianificata";Save(j);Put(Active,j.Id);
   try{
    if(j.Reboot>0)Register(j,"boot",binary);
    Register(j,"show",binary);Register(j,"run",binary);
    l.Info("Sessione","Attività creata. Tolleranza di avvio "+j.Grace+" min • Avvio "+Local(j.Start)+(j.Latest05>0?" • riavvio a fine lavori entro ":" • riavvio ")+(j.Reboot==0?"escluso":Local(j.Reboot).ToString())+" • fine "+Local(j.End));
   }catch(Exception e){
    try{Put(StateFile(j,"annullato"),"Pianificazione fallita");l.Error("Sessione",e);}
    catch(Exception failure){ClosureNotice(j,l,Err(e)+" • "+Err(failure));}
    foreach(var a in new[]{"run","show","boot"})TryDrop(j,a,l);
    FinishLocked(j,l,"Pianificazione fallita");throw;
   }
   TryReport(j,l);
  }
 }
 public static void Cancel(string expected,string state){
  // In attesa del riavvio il motore detiene manager.lock. Per il solo segnale
  // di annullamento si mantiene decision.lock senza attendere il motore.
  using(state=="Pianificata"?Lock():null)CancelUnderGuard(expected,state);
 }
 static void CancelUnderGuard(string expected,string state){
  Check(File.Exists(Active),"Nessuna pianificazione attiva");
  string id=File.ReadAllText(Active);var j=Read<Plan>(Record(id));
  Check(id==j.Id&&(j.State=="Pianificata"||j.State=="Attesa riavvio"),"Attività avviata o interrotta. Non terminare l’installer.");
  using(var guard=new FileStream(StateFile(j,"decision.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   j=Read<Plan>(Record(id));
   Check(id==j.Id&&id==expected&&j.State==state&&File.ReadAllText(Active)==id&&(j.State=="Pianificata"||j.State=="Attesa riavvio"),"Operazione cambiata. Aggiorna i dati e controlla di nuovo.");
   Put(StateFile(j,"annullato"),"Annullamento "+DateTime.Now);
   if(j.State=="Attesa riavvio")return;
   var l=new Log(Folder(id));
   foreach(var a in new[]{"run","show","boot"})TryDrop(j,a,l);
   FinishLocked(j,l,"Annullata");
  }
 }
 public static void Recover(string expected){
  using(Lock()){
   string id=File.ReadAllText(Active);Check(id==expected,"Intervento cambiato. Aggiorna i dati.");
   var j=Read<Plan>(Record(id));
   Check(j.Id==id&&j.Host==Environment.MachineName,"Il piano non appartiene a questo server.");
   if(ClosingState(j)){FinishLocked(j,new Log(Folder(id)),j.State);return;}
   using(var guard=new FileStream(StateFile(j,"decision.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   CheckInterrupted(expected);
   j=Read<Plan>(Record(id));
   Check(j.State!="Pianificata"||Now>=j.Start+Math.Max(1,j.Grace)*Minute,"Pianificazione ancora valida. Usare Annulla.");
   Check(!Busy(),"Installazione in corso.");
   Check(j.State!="Riavvio richiesto"||Now>RestartTime(j)+10*Minute,"Attendere la verifica dopo il riavvio");
   Put(StateFile(j,"annullato"),"Chiusura manuale");
   var l=new Log(Folder(id));l.Warn("Sessione","Esito incerto. Chiusura manuale senza riesecuzione.");
   foreach(var a in new[]{"run","show","boot"})TryDrop(j,a,l);
   string live=StateFile(j,"Avanzamento.json");
   if(File.Exists(live))try{j.Live=Read<Pulse05>(live);}catch(Exception e){l.Warn("Sessione",Err(e));}
   VerifyWindows(j,l,new WindowsAgent(),true);
   if(j.Coordinate05)l.Warn("Riavvio","Verificare il blocco sul PDC e lo stato del DC. "+Owner05(j));
   FinishLocked(j,l,"Da verificare");
   }
  }
 }
 internal static void Ready05(Plan j,HostInfo h,Log l,long utc){
  CheckBackupAt(j,utc);
  CheckPin(j);CheckSnapshot(j,h);
  Check(j.Host==Environment.MachineName&&h.Source==j.Source&&h.Name==j.OS,"Server o sorgente cambiati.");
  Check(CanReboot(j,h),"Ruolo, consensi, servizi AD o condivisioni del DC non confermati.");
  Check(h.Boot==j.Boot&&j.Zone==TimeZoneInfo.Local.Id,"Avvio del server o fuso orario cambiato.");
  Check(h.Reboot||j.InstallerRestart05,"Windows e gli installer non confermano più la necessità del riavvio.");
  Check(!Busy(),"Installazione ancora in corso.");
  Check(!HasUsers(j,l),"Sessione utente bloccante. Occorre uscire dall’account. Chiudere la finestra RDP può lasciare aperta la sessione.");
  Check(!OpenShares(h),"File SMB aperti.");
  if(h.Hyper)CheckGuests05(j,h.Guests,true);
  var missing=j.Running.Except(h.Running,StringComparer.OrdinalIgnoreCase).Where(n=>System.Text.RegularExpressions.Regex.IsMatch(n,@"(?i)^(NTDS|Netlogon|DNS|DHCPServer|MSSQL.*|SQLAgent.*|W3SVC|Acronis.*|LanmanServer|DFSR|vmms)$")).ToList();
  Check(missing.Count==0,"Servizi non più attivi • "+String.Join(", ",missing));
  var shares=j.Shares.Except(h.Shares,StringComparer.OrdinalIgnoreCase).ToList();
  Check(shares.Count==0,"Condivisioni assenti • "+String.Join(", ",shares));
  Check(OnTime(RestartTime(j),Now)&&Now<j.End,"Minuto autorizzato scaduto.");
 }
 internal static bool RestartRequested(Plan j,bool pending){
  return (j.Need||j.InstallerRestart05||pending)&&(j.Changed.Count>0||j.InstallerRestart05||
   j.Windows06!=null&&j.Windows06.Items.Any(x=>x.State==WindowsState.Installed));
 }
 static bool Reboot(Plan j,Log l){
  if(!j.Need){Reason05(j,l,"Riavvio non necessario.",false);return false;}
  if(j.Reboot==0||!j.Deferred){Reason05(j,l,j.Deferred?"Riavvio manuale necessario. Nessun orario autorizzato.":"Riavvio manuale necessario. Hai scelto Installa ora senza riavvio.",true);return false;}
  j.EffectiveReboot=Slot05(j,Now);
  Check(Now<RestartTime(j),"Orario di riavvio già superato al termine delle installazioni.");
  j.State="Attesa riavvio";j.Live.Waiting=true;
  Reason05(j,l,"Riavvio previsto alle "+Local(RestartTime(j)).ToString("g")+" • esci dall’account per non bloccarlo.",false);
  Step05(j,j.State,"Aggiornamenti terminati. Rimangono i controlli prima e dopo il riavvio.");Save(j);TryReport(j,l);
  while(Now<RestartTime(j)){
   if(File.Exists(StateFile(j,"annullato"))){j.Live.Waiting=false;Reason05(j,l,"Riavvio annullato dall’operatore. Procedi manualmente.",true);return false;}
   Thread.Sleep(1000);
  }
  j.Live.Waiting=false;
  using(var guard=new FileStream(StateFile(j,"decision.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   Check(!File.Exists(StateFile(j,"annullato")),"Riavvio annullato.");
   Step05(j,"Verifica prima del riavvio","Controllo utenti, file aperti, servizi e ruolo.");
   var h=Inspect();Ready05(j,h,l,Now);
   bool held=false,submitted=false;
   try{
    if(j.Role>=4){
     DirectoryCheck05(j,h,false,l);
     if(j.Coordinate05){
      try{Acquire05(Share05(j),Owner05(j));held=true;}
      catch(Exception e){throw new InvalidOperationException("Blocco sul PDC occupato o non accessibile. "+Err(e));}
      l.Info("Riavvio","Blocco sul PDC acquisito da "+Owner05(j)+". Rilascio dopo la verifica al nuovo avvio.");
      DirectoryCheck05(j,h,false,l);
     }
    }
    j.State="Riavvio richiesto";j.Live.Waiting=true;Reason05(j,l,"Invio richiesta di riavvio non forzato. Nuovo avvio da confermare.",false);
    Step05(j,j.State,"Le verifiche riprenderanno al nuovo avvio.");Save(j);TryReport(j,l);
    Ready05(j,Inspect(),l,Now);
    CheckBackupAt(j,Now);
    using(var proc=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),"/r /t 0 /d p:2:17"){UseShellExecute=false,CreateNoWindow=true})){
     submitted=true;
     Check(proc.WaitForExit(15000),"Esito della richiesta di riavvio non confermato.");
     submitted=proc.ExitCode==0;Check(submitted,"Richiesta di riavvio rifiutata. Codice "+proc.ExitCode);
    }
    return true;
   }finally{
    if(held&&!submitted)Release05(j,l);
   }
  }
 }
 internal static void ApplyApproved(Plan j,Log log,IWindowsAgent machine,Action<Plan,Log> applications){
  CheckBackupAt(j,machine.Utc);
  applications(j,log);
  if(!j.Need)InstallWindows(j,log,machine);
  else StopWindows(j,log,"Installazioni Windows rinviate per riavvio.");
 }
 internal static void CompleteChecks(Plan j){
  j.Live.Checked=(j.Windows06==null||j.Windows06.DateIssues()=="")&&!j.Need&&!j.Live.Waiting&&j.Live.Covered==0&&j.Live.PresentAtRecovery==0&&j.Live.Uncertain==0&&j.Live.NotRun==0&&j.Live.Remaining==0;
 }
 public static void Run(Plan j,Log l){
  using(Lock()){
   if(j.Deferred){
    if(!File.Exists(Active)||File.ReadAllText(Active)!=j.Id)return;
    j=WorkerPlan(j.Id);
    if(ClosingState(j)){FinishLocked(j,l,j.State);return;}
    if(!CanDispatch(j.State,File.Exists(StateFile(j,"finita"))))return;
   }else{
    Free();
    Check(!File.Exists(Record(j.Id))&&!File.Exists(StateFile(j,"finita")),"Identificativo già utilizzato.");
    CheckPin(j);CheckStart(j,Now,false);
    j.State="In esecuzione";Save(j);Put(Active,j.Id);
   }
   try{
    if(j.Deferred){
     using(var guard=new FileStream(StateFile(j,"decision.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
      CheckStart(j,Now,File.Exists(StateFile(j,"annullato")));CheckPin(j);
      j.State="In esecuzione";Save(j);
     }
    }
    Start05(j);l.Info("Sessione","Avvio verifiche su "+j.Host);
    if(j.Latest05>0)l.Info("Riavvio","Anticipo autorizzato • limite "+Local(j.Latest05));
    if(j.PermitHost||j.PermitDC)l.Info("Controlli","Operatore "+j.User+" • "+Permissions05(j)+" "+j.GuestText05);
    if(j.BackupNote!="")l.Info("Controlli","Verifica Acronis in preparazione • "+j.BackupNote);
    if(j.IgnoreDisconnected||j.PermitHost||j.PermitDC)l.Warn("Controlli","Deroghe autorizzate: RDP disconnesso="+j.IgnoreDisconnected+" • DC="+j.PermitDC+" • Hyper-V="+j.PermitHost);
    var h=Inspect();CheckHost(j,h);j.Running=h.Running;j.Shares=h.Shares;Save(j);
    l.Info("Controlli",h.Summary()+" • "+h.Source);
    ApplyApproved(j,l,new WindowsAgent(),InstallApps);
    Step05(j,"Verifiche finali","Controllo degli installer e dei servizi del server");
    Check(Quiet05(j,l),"Windows Update o Windows Installer ancora occupato. Verifica prima di riavviare.");
    var after=Inspect();
    j.Need=RestartRequested(j,after.Reboot);
    if(Reboot(j,l))return;
    if(!j.Need&&after.Reboot)Reason05(j,l,"Riavvio rilevato senza installazioni del piano. Verificare manualmente.",true);
    Step05(j,"Verifiche finali","Confronto servizi, applicazioni e richieste di riavvio");
    bool need=j.Need;Verify(j,l,after);j.Need|=need;
    if(!j.Need&&j.Windows06!=null){
     Step05(j,"Verifiche finali","Controllo delle installazioni Windows effettive");
     VerifyWindows(j,l,new WindowsAgent(),false);
    }
    if(!j.Need&&Pending()){j.Need=true;Reason05(j,l,"Nuova richiesta durante la verifica. Riavvio manuale necessario.",true);}
    if(j.Live.Remaining>0)l.Warn("Sessione",j.Live.Remaining+" elementi senza esito. Ripeti la ricerca dopo il riavvio.");
    CompleteChecks(j);
    if(Now>j.End)l.Warn("Sessione","Finestra superata, nessun altro intervento.");
   }catch(Exception ex){
    j.Live.Checked=false;
    StopWindows(j,l,Err(ex));
    l.Error("Sessione",ex);Reason05(j,l,(j.State=="Riavvio richiesto"?"Riavvio non confermato. ":"Riavvio non eseguito. ")+Err(ex),true);l.Warn("Sessione","Nessuna ulteriore installazione o richiesta di riavvio. Verificare i risultati parziali.");
    try{if(j.Running.Count>0){bool requested=j.Need;Verify(j,l,Inspect());j.Need|=requested;}}catch(Exception x){l.Error("Controlli",x);}
   }
   if(j.Deferred&&j.Reboot!=0)TryDrop(j,"boot",l);
   FinishLocked(j,l,"Completata");
  }
 }
 static Plan WorkerPlan(string id){
  var j=Read<Plan>(Record(id));
  Check(id==j.Id&&j.Host==Environment.MachineName&&j.Deferred&&Exe.Equals(Binary(j),StringComparison.OrdinalIgnoreCase)&&Hash(Exe)==j.Hash,"Motore o piano diverso da quello approvato.");
  return j;
 }
 public static void Worker(string mode,string id){
  Init(mode=="/run");var l=new Log(Folder(id));Plan j;
  try{j=WorkerPlan(id);}
  catch(Exception e){if(mode=="/run"&&Directory.Exists(l.Dir))l.Error("Controlli",e);throw;}
  if(mode=="/show"){
   Check(j.User==Sid,"Operatore diverso");
   if(File.Exists(StateFile(j,"letto")))return;
   if(j.State=="Pianificata"&&Now<j.Start)return;
   if(j.State=="Annullata")return;
   for(int i=0;i<180&&!File.Exists(StateFile(j,"finita"));i++)Thread.Sleep(2000);
   j=Read<Plan>(Record(id));
   if(File.Exists(StateFile(j,"finita"))){
    if(Results(j)){Put(StateFile(j,"letto"),DateTime.Now.ToString());TryDrop(j,"show",l);}
   }else MessageBox.Show("Sessione "+id+" • "+j.State+". Apri la cronologia per verificare lo stato.","Ramdac Patch Manager");
   return;
  }
  Check(Sid=="S-1-5-18","Avvio riservato all’attività di sistema");
  if(!File.Exists(Active)||File.ReadAllText(Active)!=id)return;
  if(mode=="/run"){Run(j,l);return;}
  if(mode!="/boot")return;
  if(j.State=="Riavvio richiesto")Thread.Sleep(120000);
  else if(!ClosingState(j))return;
  using(Lock()){
   if(!File.Exists(Active)||File.ReadAllText(Active)!=id)return;
   j=WorkerPlan(id);
   if(ClosingState(j)){FinishLocked(j,l,j.State);return;}
   if(j.State!="Riavvio richiesto"||File.Exists(StateFile(j,"finita")))return;
   try{
    j.Live.Waiting=false;
    Step05(j,"Dopo il riavvio","Controllo dell’avvio, degli installer e dei servizi");
    Check(Quiet05(j,l),"Installer ancora impegnato dopo il riavvio.");
    var h=Inspect();Check(j.Boot!=h.Boot,"Nuovo avvio non confermato.");
    Reason05(j,l,"Nuovo avvio confermato. Verifica senza installazioni.",false);Verify(j,l,h);
    if(j.Role>=4)DirectoryCheck05(j,h,false,l);
    if(j.PermitHost&&h.Guests==null)l.Warn("Controlli","Dopo il riavvio • inventario VM non verificato. "+h.RoleIssue);
    else if(j.PermitHost)foreach(var g in h.Guests)l.Info("Controlli","Dopo il riavvio • "+g.Label);
    Step05(j,"Dopo il riavvio","Verifica delle installazioni Windows effettive");
    VerifyWindows(j,l,new WindowsAgent(),false);
    j.Need|=Pending();
    Reason05(j,l,j.Need?"Riavvio eseguito. Windows ne richiede un altro, da gestire manualmente.":"Riavvio eseguito e verificato.",j.Need);
    if(j.Coordinate05){
     Check(!j.Need,"Il DC richiede un altro riavvio.");
     DirectoryCheck05(j,Inspect(),false,l);Release05(j,l);
    }
    CompleteChecks(j);
   }catch(Exception ex){
    j.Live.Checked=false;l.Error("Controlli",ex);
    Reason05(j,l,"Verifica dopo il riavvio incompleta. "+Err(ex),true);
    if(j.Coordinate05)l.Warn("Riavvio","Controlla il blocco sul PDC prima di altri riavvii. "+Owner05(j));
   }
   FinishLocked(j,l,"Completata");
  }
 }
}}
