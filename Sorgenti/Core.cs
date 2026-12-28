// Ramdac Patch Manager | Edizione pilota, .NET Framework 4.5+ x64
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Web.Script.Serialization;
using System.Net;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyCompany("Ramdac")]
[assembly: System.Reflection.AssemblyTitle("Ramdac Patch Manager")]
[assembly: System.Reflection.AssemblyProduct("Ramdac Patch Manager")]
[assembly: System.Reflection.AssemblyVersion(Ramdac.Release.Numeric)]
[assembly: System.Reflection.AssemblyFileVersion(Ramdac.Release.Numeric)]
[assembly: System.Reflection.AssemblyInformationalVersion(Ramdac.Release.Name)]
namespace Ramdac {
public static class Release {
 public const string Numeric="0.6.0.3";
 public const string Name="0.6.0-alpha.3";
}
public class App {
 public string Evidence="",Name="", Version="", Vendor="", Arch="", Id="", Lang="", Status="", Key="", Kind="";
 public string Code {get{return Id+"_"+Arch+"_"+Lang;}}
}
public class Package {
 public string Id="", Arch="", Lang="", Version="", Url="", Hash="", Type="";
 public string Code {get{return Id+"_"+Arch+"_"+Lang;}}
 public string FileName {get{return Code+"_"+Version+"_"+Hash.Substring(0,12)+"."+Type;}}
}
public class Choice {public App Before; public Package Target; public bool AllowMissing;}
public class Patch {
 public string Name,Key,KB,Group,Reason;
 public bool Allowed,Exclusive,Defender;
 public string OfferEvidence="",Details="";
 public string License="",Terms="",DependencyIssue="";
 public List<string> Bundle=new List<string>(),Supersedes=new List<string>();
}
public class Policy {public string Good="",Bad="";public bool Hold;}
public class Plan {
 public Pulse05 Live=new Pulse05();
 public WindowsRun Windows06;
 public long BackupCheckedUtc,BackupExpiresUtc;
 public bool BackupBlocked;
 public bool PermitHVRestart,SingleDC,Coordinate05,InstallerRestart05;
 public string GuestText05="";
 public string Domain05="",Pdc05="",Partner05="";
 public List<string> Guests05=new List<string>();
 public string Id="",Host="",User="",Boot="",Source="",Zone="",State="Bozza",Hash="",OS="";
 public long Start,Reboot,End,Latest05;
 public bool Need,Deferred,Review,AllowSql;
 public List<Patch> Updates=new List<Patch>();
 public List<Choice> Apps=new List<Choice>();
 public List<string> Running=new List<string>(), Shares=new List<string>();
 public List<App> Changed=new List<App>();
 public int Reserve=10,Grace=5,Role;
 public bool IgnoreDisconnected,PermitDC,PermitHost,Advanced;
 public string Cache="",BackupNote="";

}
public class Settings {
 public int Hour=22,Minute=0,WindowMinutes=180,RestartOffset=90,ReserveGB=10,StartToleranceMinutes=5;
 public string[] Exclude=new string[0];
 public void Validate(){
  PM.Check(Hour>=0&&Hour<24&&Minute>=0&&Minute<60&&WindowMinutes>=30&&WindowMinutes<=720&&RestartOffset>=20&&RestartOffset<=WindowMinutes-10&&StartToleranceMinutes>=1&&StartToleranceMinutes<=15&&ReserveGB>=10&&ReserveGB<=9999&&Exclude!=null&&Exclude.All(x=>PM.IDs.Contains(x)),"Profilo errato. Controllare le ore, la riserva o i nomi delle esclusioni.");
 }
}
public class Entry {public string Time,Area,Level,Message;}
public class Log {
 public string Dir;public Action<string> Echo;
 public Log(string dir){Dir=dir;}
 public void Add(string area,string level,string msg){
  msg=Regex.Replace(msg,@"[\p{Cc}]+"," ").Trim();
  msg=Regex.Replace(msg,@"(?i)(https?://[^\s?]+)\?\S+","$1");
  var e=new Entry{Area=area,Level=level,Message=msg,Time=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")};
  string line=PM.FormatEntry(e);
  if(Dir!=null){
   File.AppendAllText(Path.Combine(Dir,"Eventi.jsonl"),PM.Json(e)+"\r\n",PM.Utf);
   File.AppendAllText(Path.Combine(Dir,"Sessione.txt"),line+"\r\n",Encoding.UTF8);
   File.AppendAllText(Path.Combine(Dir,area+".log"),line+"\r\n",Encoding.UTF8);
  }
  if(Echo!=null)Echo(line);
 }
 public void Info(string a,string msg){Add(a,"INFO",msg);}
 public void Warn(string a,string msg){Add(a,"AVVISO",msg);}
 public void Error(string a,Exception ex){Add(a,"ERRORE",PM.Err(ex));}
 public void Report(Plan j){
  var result=PM.ReadOutcome(j,Dir,j.State,false);
  PM.Put(Path.Combine(Dir,"Report.html"),ReportHtml(j,result));
  PM.Put(Path.Combine(Dir,"Eventi.json"),PM.Json(result.Events));
  PM.Publish(this,j);
 }
 public static string ReportHtml(Plan j,Outcome result){
  var events=result.Events;
  string color=result.Severity==Severity.Error?"#a72437":result.Severity==Severity.Warning?"#8b4e00":"#006758";
  var b=new StringBuilder("<!doctype html><html lang=it><meta charset=utf-8><title>Ramdac Patch Manager | Manutenzione</title><style>body{background:#edf3f6;color:#173044;font:15px Segoe UI,Arial;margin:4% auto;width:92%;max-width:1080px}header{background:#102c40;color:white;padding:28px;border-top:6px solid #21b7a5}h1{font-size:27px}details,section{background:white;padding:17px;margin-top:12px}summary{font-weight:bold;cursor:pointer}p{padding:10px;border-bottom:1px solid #dde7ea;line-height:1.55;overflow-wrap:anywhere}small{color:#496478}.ERRORE{color:#a72437}.AVVISO{color:#8b4e00}@media print{details>*{display:block}}</style>");
  Func<string,string> h=WebUtility.HtmlEncode;
  b.Append("<header>Ramdac Patch Manager (RPM) &nbsp; · &nbsp; "+h(j.Id)+"<h1>"+h(j.Host)+" &nbsp; · &nbsp; "+h(result.State)+"</h1>"+h(j.OS)+"</header><section style='border-left:6px solid "+color+"'><b>"+h(result.Counts)+" &nbsp; · &nbsp; "+j.Changed.Count+" applicazioni aggiornate</b><br>Riavvio richiesto secondo l’ultimo controllo: "+(j.Need?"sì":"non rilevato")+"<br>"+h(PM.Status05(j)).Replace("\r\n","<br>")+"<br>Periodo registrato: "+(events.Count==0?"non disponibile":h(events.First().Time)+" — "+h(events.Last().Time))+"<br>La verifica dei servizi non certifica la funzionalità delle applicazioni o la risoluzione di ogni CVE.</section>");
  if(result.State!=j.State)b.Append("<p>Stato salvato nel piano: "+h(j.State)+"</p>");
  foreach(string note in result.Diagnostics)b.Append("<p>"+h(note)+"</p>");
  foreach(string a in new[]{"Anomalie","Sessione","Windows","Software","Servizi","Controlli","Riavvio"}){
   var rows=(a=="Anomalie"?result.Anomalies:events.Where(x=>x.Area==a)).ToList();
   if(rows.Count==0)continue;
   b.Append("<details open><summary>"+a+" ("+rows.Count+")</summary>");
   foreach(var x in rows)b.Append("<p class='"+h(x.Level)+"'><small>"+h(x.Time)+" &nbsp; "+h(x.Area)+"</small> &nbsp; <b>"+h(x.Level)+"</b><br>"+h(x.Message)+"</p>");
   b.Append("</details>");
  }
  return b.ToString()+"</html>";
 }
}
public static partial class PM {
 public static readonly Encoding Utf=new UTF8Encoding(false);
 public static string Exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
 public static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"RAMDAC-PM-03");
 public static string Repo {get{return CachePath();}}
 public static string Hist {get{return Path.Combine(Root,"History");}}
 public static Settings Prefs(){
  string path=Path.Combine(Root,"Profilo.json");
  var p=File.Exists(path)?Read<Settings>(path):new Settings();p.Validate();return p;
 }
 public static string Policies {get{return Path.Combine(Root,"Regole.json");}}
 public static string Active {get{return Path.Combine(Root,"InCorso.txt");}}
 public static string Sid {get{return WindowsIdentity.GetCurrent().User.Value;}}
 public static bool Admin {get{return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);}}
 public static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
 public static string Err(Exception e){return DetailError(e);}
 public static string Json(object o){return new JavaScriptSerializer{MaxJsonLength=8000000}.Serialize(o);}
 public static T Parse<T>(string text){return new JavaScriptSerializer{MaxJsonLength=8000000,RecursionLimit=32}.Deserialize<T>(text);}
 public static T Read<T>(string file){Check(new FileInfo(file).Length<=8000000,"Documento troppo grande");return Parse<T>(File.ReadAllText(file));}
 public static string Hash(string file){using(var h=SHA256.Create())using(var f=File.OpenRead(file))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");}
 public static void Put(string f,string s){
  string tmp=f+"."+Guid.NewGuid().ToString("N")+".tmp";
  using(var a=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){byte[] b=Utf.GetBytes(s);a.Write(b,0,b.Length);a.Flush(true);}
  if(File.Exists(f))File.Replace(tmp,f,null);else File.Move(tmp,f);
 }
 public static bool OwnerOK(string sid){return sid=="S-1-5-18"||sid=="S-1-5-32-544";}
 public static void Plain(string path){Check((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,"Collegamento non ammesso: "+path);}
 public static bool SafeRule(FileSystemAccessRule rule){
  return OwnerOK(rule.IdentityReference.Value)||rule.AccessControlType==AccessControlType.Deny||
   (rule.FileSystemRights&~(FileSystemRights.ReadAndExecute|FileSystemRights.Synchronize))==0;
 }
 public static string OlderPlan(){
  if(Testing)return "";
  foreach(string name in new[]{"RAMDAC-PM-Pilot1","RAMDAC-PM-Pilot2"}){
   string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),name,"InCorso.txt");
   try{File.GetAttributes(path);return path;}
   catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
  }
  return "";
 }
 public static void NoPreviousJob(){
  string path=OlderPlan();Check(path=="","Rilevata una sessione precedente in "+path+". Concludila o annullala con la versione che l’ha creata prima di intervenire.");
 }
 public static void Init(bool withCache=true){
  Check(Admin && Environment.Is64BitProcess,"Apri come amministratore su Windows x64.");
  Check(new DriveInfo(Path.GetPathRoot(Root)).DriveType==DriveType.Fixed,"ProgramData non è locale.");
  Plain(Path.GetDirectoryName(Root));
  if(!Directory.Exists(Root)){
   var sec=new DirectorySecurity();sec.SetSecurityDescriptorSddlForm("O:BAG:BAD:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)");
   Directory.CreateDirectory(Root,sec);
  }
  Plain(Root);
  var acl=Directory.GetAccessControl(Root);
  Check(acl.AreAccessRulesProtected&&OwnerOK(acl.GetOwner(typeof(SecurityIdentifier)).Value),"La cartella operativa "+Root+" richiede proprietà di SYSTEM o Administrators e autorizzazioni protette. Chiedi al responsabile IT di controllarla.");
  foreach(FileSystemAccessRule rule in acl.GetAccessRules(true,true,typeof(SecurityIdentifier)))
   if(!SafeRule(rule)){
    string who=rule.IdentityReference.Value;
    try{who=rule.IdentityReference.Translate(typeof(NTAccount)).Value;}catch(IdentityNotMappedException){}
    throw new InvalidOperationException("Cartella operativa "+Root+". L’account "+who+" dispone di "+rule.FileSystemRights+". Fai verificare i permessi di scrittura dal responsabile IT. I report di lettura sono accanto al programma.");
   }
  Directory.CreateDirectory(Hist);Plain(Hist);
  if(!withCache)return;
  if(!File.Exists(CacheFile))SecureCache("");
  else SecureCache(File.ReadAllText(CacheFile));
 }
 public static IDisposable Lock(){return new FileStream(Path.Combine(Root,"manager.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
 public static void Free(){
  Check(!File.Exists(Active),"Manutenzione già attiva o interrotta. Controllare la cronologia.");
 }
 public static bool Num(string s){return s!=null&&Regex.IsMatch(s,@"\A\d{1,8}(\.\d{1,8}){1,3}\z");}
 public static Version Ver(string s){Check(Num(s),"Versione non confrontabile: "+s);var p=s.Split('.').Select(Int32.Parse).Concat(new[]{0,0}).ToArray();return new Version(p[0],p[1],p[2],p[3]);}
 public static string Folder(string id){Check(Regex.IsMatch(id,@"\A[0-9]{8}-[0-9]{6}-[a-f0-9]{8}\z"),"Sessione non valida");return Path.Combine(Hist,id);}
 public static string NewId(){return DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8);}
 public static string Record(string id){return Path.Combine(Folder(id),"Piano.json");}
 public static void Save(Plan j){Put(Record(j.Id),Json(j));}
 public static Dictionary<string,Policy> Rules(){return File.Exists(Policies)?Read<Dictionary<string,Policy>>(Policies):new Dictionary<string,Policy>();}
 public static Policy Rule(Dictionary<string,Policy> r,string code){if(!r.ContainsKey(code))r[code]=new Policy();return r[code];}
 public static bool Blocked(Policy p,string version){return p.Hold||p.Bad.Split('|').Contains(version);}
 public static void Mark(Policy p,string version,bool bad){
  Check(Num(version),"Versione non valida");
  if(bad){p.Hold=true;if(p.Good==version)p.Good="";if(!p.Bad.Split('|').Contains(version))p.Bad+="|"+version;}
  else{p.Good=version;p.Hold=false;p.Bad=String.Join("|",p.Bad.Split('|').Where(v=>v!=version));}
 }
 public static long Now {get{return DateTime.UtcNow.Ticks;}}
 public static long Minute=TimeSpan.TicksPerMinute;
 public static long Stamp(DateTime dt){
  dt=DateTime.SpecifyKind(dt,DateTimeKind.Unspecified);
  Check(!TimeZoneInfo.Local.IsInvalidTime(dt)&&!TimeZoneInfo.Local.IsAmbiguousTime(dt),"Ora ambigua o inesistente per cambio ora legale.");
  return dt.ToUniversalTime().Ticks;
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
