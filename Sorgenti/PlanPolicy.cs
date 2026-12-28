using System;
using System.IO;
namespace Ramdac {
public static partial class PM {
 // Impronta del contenuto presentato. Log, esiti, stato e minuto effettivo restano separati.
 internal static string ConsentKey(Plan j){
  return Digest(Json(new object[]{Release.Name,j.Id,j.Host,j.OS,j.Build,j.HostEvidence,j.Boot,j.User,j.Role,j.Source,j.Zone,
   j.Cache,j.LocalOnly,j.Reserve,j.Start,j.End,j.Grace,j.Deferred,j.Reboot,j.Latest05,
   j.BackupConfirmed,j.BackupCheckedUtc,j.BackupExpiresUtc,j.BackupBlocked,j.BackupNote,j.MarkGood,
   j.PermitHost,j.PermitHVRestart,j.Guests05,j.GuestText05,j.IgnoreDisconnected,j.PermitDC,
   j.Domain05,j.Pdc05,j.Partner05,j.SingleDC,j.Coordinate05,j.Advanced,j.AllowSql,j.Apps,j.Updates}));
 }
 const string ChangedPlan="Piano modificato o consenso assente. Ripetere anteprima e autorizzazione.";
 internal static void Approve(Plan j,string reviewed){
  Check(j.BackupConfirmed&&j.Build>0&&!String.IsNullOrEmpty(j.HostEvidence)&&reviewed==ConsentKey(j),ChangedPlan);
  j.Approval=reviewed;
 }
 internal static void CheckApproval(Plan j){
  Check(!String.IsNullOrEmpty(j.Approval)&&j.Approval==ConsentKey(j),ChangedPlan);
 }
 // Copia separata nella sessione protetta. Impedisce di riusare un piano salvato con una nuova impronta.
 internal static void PinApproval(Plan j){
  CheckApproval(j);
  string pin=StateFile(j,"Consenso.sha256");
  Check(!File.Exists(pin),ChangedPlan);
  Put(pin,j.Approval);
 }
 internal static void CheckPin(Plan j){
  CheckApproval(j);
  string pin=StateFile(j,"Consenso.sha256");
  Check(File.Exists(pin)&&File.ReadAllText(pin)==j.Approval,ChangedPlan);
  Check(!File.Exists(StateFile(j,"annullato")),"Intervento annullato.");
 }
 internal static void GuardEffect(Plan j){
  CheckPin(j);
  CheckHost(j,Inspect());
  Margin(j);CheckBackupAt(j,Now);
 }
 internal static void PlanWindow(Plan j,long utc){
  Check(j.Apps.Count+j.Updates.Count>0,"Piano vuoto.");
  Check(j.Latest05==0||j.Latest05==j.Reboot,"Limite di riavvio incoerente.");
  if(j.Deferred)Window(j,utc);
  else Check(j.Reboot==0&&j.Start<=utc&&j.End==j.Start+180*Minute&&Enough(j,utc),"Finestra immediata scaduta o incoerente. Ripetere l’anteprima.");
  foreach(var c in j.Apps)RequirePlatform(j.Build,c.Target);
  CheckPlannedBackup(j,j.Deferred,utc);
 }
 internal static bool CanDispatch(string state,bool finished){return state=="Pianificata"&&!finished;}
 internal static void CheckStart(Plan j,long utc,bool cancelled){
  CheckApproval(j);
  Check(!cancelled,"Intervento annullato.");
  if(j.Deferred)Check(MayStart(j,utc),"Orario di avvio mancato. Nessuna installazione.");
  else PlanWindow(j,utc);
  CheckBackupAt(j,utc);
 }
 internal static long RestartTime(Plan j){return j.EffectiveReboot==0?j.Reboot:j.EffectiveReboot;}
 public static long Stamp(DateTime dt){return Stamp(dt,TimeZoneInfo.Local);}
 internal static long Stamp(DateTime dt,TimeZoneInfo zone){
  dt=DateTime.SpecifyKind(dt,DateTimeKind.Unspecified);
  Check(!zone.IsInvalidTime(dt)&&!zone.IsAmbiguousTime(dt),"Ora ambigua o inesistente per cambio ora legale.");
  return TimeZoneInfo.ConvertTimeToUtc(dt,zone).Ticks;
 }
 public static DateTime Local(long v){return new DateTime(v,DateTimeKind.Utc).ToLocalTime();}
 public static void Window(Plan p,long now){
  Check(p.Grace>=1&&p.Grace<=15,"Tolleranza fuori intervallo");
  Check(p.Start>=now+Minute&&p.Start<=now+14*1440*Minute,"Imposta l’avvio tra un minuto e quattordici giorni.");
  Check(p.End-p.Start>=30*Minute&&p.End-p.Start<=12*60*Minute,"Durata ammessa: da 30 minuti a 12 ore.");
  Check(p.Reboot==0||(p.Reboot>=p.Start+20*Minute&&p.End>=p.Reboot+10*Minute),"Lascia 20 minuti prima del riavvio e 10 dopo.");
 }
 public static bool MayStart(Plan j,long now){return j.Grace>=1&&j.Grace<=15&&now>=j.Start&&now-j.Start<j.Grace*Minute&&Enough(j,now);}
 public static bool OnTime(long time,long now){return time>0&&now>=time&&now-time<Minute;}
 public static bool Enough(Plan j,long now){return (j.Reboot>0?j.Reboot:j.End)-now>=((j.Updates.Count>0?15:10)*Minute);}
 public static void Margin(Plan j){Check(Enough(j,Now),"Tempo residuo insufficiente (15 minuti per Windows, 10 per sole app). Nessuna nuova installazione.");}
}}
