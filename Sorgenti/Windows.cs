using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Diagnostics;
using System.Collections.Generic;
using System.ServiceProcess;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Ramdac {
public class HostInfo {
 public string Name,Boot,Source;public int Build,Role; public bool Server,Cluster,Hyper,Core,Reboot;public long GB;
 public List<string> Running=new List<string>(),Shares=new List<string>();
 public bool Eligible {get{return Server&&(Build==14393||Build==17763||Build==20348||Build==26100)&&!Cluster;}}
 public bool Write {get{return Eligible&&!Hyper;}}
 public string Summary(){return Name+"  |  "+(Role>=4?"Controller di dominio":Server?"Server":"Client")+(Core?" Core":"")+(Cluster?" • Cluster":"")+(Hyper?" • Hyper-V":"")+"  |  "+GB+" GB liberi  |  "+(Reboot?"Riavvio pendente":"Nessun riavvio rilevato")+"  |  "+(Write?"Pilota":Eligible?"Verifica VM nel piano":"Solo analisi");}
}
public static partial class PM {
 public static dynamic Com(string prog){return Activator.CreateInstance(Type.GetTypeFromProgID(prog,true));}
 public static string PolicyCheck(){
  string root=@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate";
  var flags=new List<string>();
  foreach(string key in new[]{@"AU\AlwaysAutoRebootAtScheduledTime",@"AU\AUOptions","SetComplianceDeadline","SetAutoRestartDeadline","ConfigureDeadlineForQualityUpdates","ConfigureDeadlineForFeatureUpdates"}){
   int i=key.LastIndexOf('\\');
   object val=Registry.GetValue(i<0?root:root+@"\"+key.Substring(0,i),key.Substring(i+1),null);
   if(val!=null)flags.Add(key+"="+val);
  }
  return String.Join(" • ",flags);
 }
 static bool Exists(string path){using(var k=Registry.LocalMachine.OpenSubKey(path))return k!=null;}
 public static bool Pending(){
  dynamic inf=Com("Microsoft.Update.SystemInfo");
  return (bool)inf.RebootRequired || Exists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending") || Exists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
 }
 public static string Source(){
  string path=@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate";
  string result=Convert.ToString(Registry.GetValue(path+@"\AU","UseWUServer",0))=="1"?"WSUS "+Convert.ToString(Registry.GetValue(path,"WUServer","")):"Predefinita";
  dynamic sm=Com("Microsoft.Update.ServiceManager");
  foreach(dynamic s in sm.Services)if((bool)s.IsDefaultAUService) result+=" · "+(string)s.Name+" "+(string)s.ServiceID;
  return result;
 }
 public static HostInfo Inspect(){
  var h=new HostInfo();
  using(var q=new ManagementObjectSearcher("SELECT Caption,BuildNumber,LastBootUpTime,ProductType FROM Win32_OperatingSystem"))
   using(var rows=q.Get()){Check(rows.Count==1,"WMI non disponibile");foreach(ManagementObject x in rows){
    h.Name=(string)x["Caption"]+" • build "+x["BuildNumber"];h.Build=Convert.ToInt32(x["BuildNumber"]);h.Server=Convert.ToInt32(x["ProductType"])!=1;h.Boot=(string)x["LastBootUpTime"];
   }}
  using(var q=new ManagementObjectSearcher("SELECT DomainRole FROM Win32_ComputerSystem"))
   using(var rows=q.Get()){Check(rows.Count==1,"Ruolo non rilevato");foreach(ManagementObject x in rows){Check(x["DomainRole"]!=null,"Ruolo non rilevato");h.Role=Convert.ToInt32(x["DomainRole"]);}}
  Check(!h.Server||h.Role>=2&&h.Role<=5,"Ruolo Server incoerente.");
  h.Core=Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","InstallationType","")).Contains("Core");
  h.GB=new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)).AvailableFreeSpace/1073741824;
  foreach(var s in ServiceController.GetServices())using(s){
   if(s.ServiceName.Equals("ClusSvc",StringComparison.OrdinalIgnoreCase))h.Cluster=true;
   if(s.ServiceName.Equals("vmms",StringComparison.OrdinalIgnoreCase))h.Hyper=true;
   if(s.Status==ServiceControllerStatus.Running)h.Running.Add(s.ServiceName);
  }
  h.Cluster|=Exists("Cluster")||Exists(@"SYSTEM\CurrentControlSet\Services\ClusSvc");h.Hyper|=Exists(@"SYSTEM\CurrentControlSet\Services\vmms");
  Check(h.Running.Count>0,"Stato servizi non disponibile");
  using(var q=new ManagementObjectSearcher("SELECT Name FROM Win32_Share WHERE Type=0"))
   using(var rows=q.Get())foreach(ManagementObject x in rows)h.Shares.Add((string)x["Name"]);
  h.Reboot=Pending();h.Source=Source();return h;
 }
 public static bool Busy(){
  using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\InProgress"))
   if(key!=null)return true;
  dynamic session=Com("Microsoft.Update.Session");dynamic i=session.CreateUpdateInstaller();
  return (bool)i.IsBusy;
 }
 public static void CheckHost(Plan j,HostInfo h){
  NoPreviousJob();
  string gp=PolicyCheck();Check(!gp.Contains("AlwaysAutoRebootAtScheduledTime=1")&&!gp.Contains("SetComplianceDeadline=1")&&!gp.Contains("SetAutoRestartDeadline=1"),"Criteri di riavvio forzato rilevati. Verificare le GPO: "+gp);
  Check(h.Eligible,"Solo analisi su client, sistemi legacy, cluster e build non convalidate.");
  Check(h.Role==j.Role,"Ruolo variato. Ripetere l’analisi.");
  Check(h.Hyper==j.PermitHost,"Controllare ruolo Hyper-V e autorizzazione.");
  if(h.Hyper)CheckGuests05(j,GuestsNow05(),false);
  Check(j.Cache==Repo,"Disco dell’archivio cambiato, ricreare il piano.");
  Check(InstallSpace(h.GB,j.Reserve),"Disco sistema: "+h.GB+" GB interi liberi. Minimo richiesto "+j.Reserve+" GB. Cambiare disco della cache non elimina il requisito.");
  Check(!h.Reboot&&!Busy(),"Riavvio in sospeso o installazione in corso.");
  Check(j.Host==Environment.MachineName&&j.OS==h.Name&&j.Source==h.Source&&j.Boot==h.Boot,"Server, sorgente o avvio cambiati. Ripetere analisi.");
  Check(j.Reboot==0||h.Role<4||j.PermitDC,"Autorizzazione DC mancante.");
  Check(j.Zone==TimeZoneInfo.Local.Id,"Fuso orario cambiato.");
 }
 public static void Verify(Plan j,Log log,HostInfo h){
  var diff=j.Running.Except(h.Running,StringComparer.OrdinalIgnoreCase).ToList();
  log.Info("Servizi","Servizi in esecuzione prima: "+j.Running.Count+" • adesso: "+h.Running.Count);
  foreach(var s in diff)log.Warn("Servizi",s+" non risulta più avviato. Verificare anche i servizi a esecuzione temporanea.");
  foreach(var s in j.Shares.Except(h.Shares))log.Warn("Servizi","Condivisione non più presente: "+s);
  foreach(string n in h.Running.Where(x=>Regex.IsMatch(x,@"(?i)^(NTDS|Netlogon|DNS|DHCPServer|MSSQL.*|SQLAgent.*|W3SVC|Acronis.*|LanmanServer|DFSR)$")))
   log.Info("Servizi",n+" risulta avviato.");
  if(h.Role>=4)foreach(var n in new[]{"NTDS","Netlogon","DFSR"})if(!h.Running.Contains(n,StringComparer.OrdinalIgnoreCase))log.Warn("Servizi","Controllare "+n+" sul DC.");
  var current=Inventory();
  foreach(App a in j.Changed)if(!current.Any(x=>x.Code==a.Code&&x.Version==a.Version))log.Warn("Software",a.Name+" non corrisponde alla versione rilevata dopo l’installazione.");
  j.Need=h.Reboot;log.Info("Controlli",h.Summary());
  if(j.Need){log.Warn("Riavvio","Windows segnala ancora un riavvio necessario.");ExplainReboot(log);}
 }
 static string Value(RegistryKey k,string n){return Convert.ToString(k.GetValue(n,"",RegistryValueOptions.DoNotExpandEnvironmentNames)).Trim();}
 public static List<App> Inventory(){
  var result=new List<App>();
  foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32})
   using(var root=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
   using(var list=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")){
    if(list==null)continue;
    foreach(var key in list.GetSubKeyNames())using(var k=list.OpenSubKey(key)){
     if(k==null||Value(k,"SystemComponent")=="1")continue;
     var a=new App{Name=Value(k,"DisplayName"),Vendor=Value(k,"Publisher"),Version=Value(k,"DisplayVersion"),Key=key,Arch=view==RegistryView.Registry64?"x64":"x86",Kind=Value(k,"WindowsInstaller")=="1"?"msi":"exe"};
     if(a.Name.Length==0)continue;Architecture(a);Identify(a);
     if(a.Id=="Google.Chrome"&&a.Evidence!="Binario PE"){a.Id="";a.Status="Chrome • architettura da verificare";}
     result.Add(a);
    }
   }
  foreach(var g in result.Where(a=>a.Id!="").GroupBy(a=>a.Code).Where(g=>g.Count()>1).ToList())
   foreach(var a in g){a.Id="";a.Status="Più installazioni • verifica manuale";}
  if(Sid!="S-1-5-18")foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32})
   using(var root=RegistryKey.OpenBaseKey(RegistryHive.CurrentUser,view))
   using(var user=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")){
    if(user==null)continue;
    foreach(var key in user.GetSubKeyNames())using(var sub=user.OpenSubKey(key)){
     if(sub==null||Value(sub,"SystemComponent")=="1")continue;
     string name=Value(sub,"DisplayName"),ver=Value(sub,"DisplayVersion");
     if(name==""||result.Any(x=>x.Key=="HKCU|"+key&&x.Name==name&&x.Version==ver))continue;
     result.Add(new App{Name=name,Key="HKCU|"+key,Vendor=Value(sub,"Publisher"),Version=ver,Arch="?",Kind=Value(sub,"WindowsInstaller")=="1"?"msi":"exe",Evidence="Utente corrente",Status="Solo utente • manuale"});
    }
   }
  return result.OrderBy(x=>x.Name).ToList();
 }
 public static void Identify(App a){
  a.Id="";a.Status="Solo inventario";
  if(a.Arch=="?"){a.Status="Architettura ambigua • manuale";return;}
  Extra(a);if(a.Id!=""||a.Status!="Solo inventario")return;
  if(Regex.IsMatch(a.Name,@"(?i)(Java|OpenJDK|JRE|JDK)")){a.Status="Java • manuale";return;}
  if(Regex.IsMatch(a.Name,@"(?i)(SQL|Database|Exchange|VMware|Acronis|Veeam|Defender|Oracle|Visual C\+\+|\.NET|Bitdefender)")){a.Status="Protetto • solo canali dedicati";return;}
  if(!Num(a.Version))return;
  if(Regex.IsMatch(a.Name,@"^7-Zip [0-9.]+( \(?(x64|x86|64-bit|32-bit)( edition)?\)?)?$",RegexOptions.IgnoreCase)&&a.Vendor=="Igor Pavlov")a.Id="7zip.7zip";
  if(a.Name=="Google Chrome"&&(a.Vendor=="Google LLC"||a.Vendor=="Google Inc."))a.Id="Google.Chrome";
  if(a.Name=="VLC media player"&&a.Vendor=="VideoLAN")a.Id="VideoLAN.VLC";
  if(Regex.IsMatch(a.Name,@"^Notepad\+\+(\s+\((32-bit x86|64-bit x64|32-bit|64-bit|x64|x86)\))?$")&&(a.Vendor=="Notepad++ Team"||a.Vendor=="Notepad++"))a.Id="Notepad++.Notepad++";
  if(Regex.IsMatch(a.Name,@"^PuTTY release [0-9.]+ \((32|64)-bit\)$")&&a.Vendor=="Simon Tatham")a.Id="PuTTY.PuTTY";
  var m=Regex.Match(a.Name,@"^Mozilla Firefox( ESR)?(?: [0-9]+(?:\.[0-9]+){1,3})? \(("+a.Arch+@") (it|en-US)\)$");
  if(m.Success&&a.Vendor=="Mozilla"&&!Regex.IsMatch(a.Name,@"(?i)nightly|beta")){a.Lang=m.Groups[3].Value;a.Id="Mozilla.Firefox"+(m.Groups[1].Success?".ESR":"");}
  if(a.Id!="")a.Status="Profilo riconosciuto";
 }
 public static string Classification(string name,bool classified,bool assigned,bool manual,bool accepted,bool ui){
  if(!classified||!assigned||manual||ui)return "Non assegnato, non di sicurezza o interattivo";
  if(!accepted)return "Licenza da accettare manualmente";
  if(Regex.IsMatch(name,@"(?i)(preview|anteprima|firmware|drivers?|feature update|aggiornamento delle funzionalit|service pack|insider|beta|exchange|sharepoint|office|azure stack|visual studio)"))return "Escluso";
  if(Regex.IsMatch(name,@"(?i)\bSQL Server\b"))return "SQL";
  if(Regex.IsMatch(name,@"(?i)(Azure|Dynamics|Power BI|BizTalk|System Center|SharePoint|Skype|Lync|Reporting Services|Remote Desktop client|Visual C\+\+|ODBC|OLE DB|Access Database)"))return "Escluso";
  if(Regex.IsMatch(name,@"(?i)(Windows Server|Microsoft Defender Antivirus|Windows Defender Antivirus)"))return "Windows";
  return "Prodotto da verificare";
 }
 public static string Digest(string v){using(var h=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(h.ComputeHash(Utf.GetBytes(v))).Replace("-","");}
 public static List<Patch> Scan(Log log,Dictionary<string,object> objects){
  dynamic session=Com("Microsoft.Update.Session");session.ClientApplicationID="RAMDAC Patch Manager";
  dynamic s=session.CreateUpdateSearcher();s.Online=true;
  dynamic r=s.Search("IsInstalled=0 and IsHidden=0 and Type='Software'");
  Check((int)r.ResultCode==2,"Ricerca Windows incompleta. Controllare WUA/WSUS.");
  var list=new List<Patch>();
  foreach(dynamic u in r.Updates){
   string name=u.Title;bool classified=false;
   foreach(dynamic c in u.Categories){
    string id=((string)c.CategoryID).ToLowerInvariant();
    if(id=="0fa1201d-4330-4fa8-8ae9-b877473b6441"||id=="e6cf1350-c01b-414d-a61f-263d14d133b4"||id=="e0789628-ce08-4437-be74-2495b842f43b")classified=true;
   }
   var kb=new List<string>();foreach(string n in u.KBArticleIDs)kb.Add("KB"+n);
   string key=Convert.ToString(u.Identity.UpdateID)+"/"+Convert.ToString(u.Identity.RevisionNumber);
   bool accepted=(bool)u.EulaAccepted;
   string group=Classification(name,classified,(bool)u.AutoSelectOnWebSites|| (bool)u.IsMandatory,(bool)u.BrowseOnly,true,(bool)u.InstallationBehavior.CanRequestUserInput);
   string license="";
   if(!accepted&&(group=="SQL"||group=="Windows")){
    string terms=(string)u.EulaText;
    if(String.IsNullOrWhiteSpace(terms))group="EULA manuale";
    else license=Digest(terms);
   }
   var p=new Patch{Name=name,Key=key,KB=String.Join(", ",kb),Group=group,License=license,Reason=group+(license==""?"":" • EULA"),Allowed=group=="SQL"||group=="Windows"};
   list.Add(p);objects.Add(key,(object)u);
   log.Info("Windows",group+" • "+p.KB+" "+name);
  }
  log.Info("Windows","Offerte software visibili: "+list.Count+" • ammesse: "+list.Count(x=>x.Allowed));
  return list;
 }
 public static void InstallWindows(Plan j,Log log){
  if(j.Updates.Count==0)return;
  Step05(j,"Controllo offerte Windows","Verifica delle patch selezionate");var map=new Dictionary<string,object>();var list=Scan(log,map);
  dynamic session=Com("Microsoft.Update.Session");session.ClientApplicationID="RAMDAC Patch Manager";
  dynamic coll=Com("Microsoft.Update.UpdateColl");
  foreach(var p in j.Updates){
   Check(list.Any(x=>x.Key==p.Key&&x.Name==p.Name&&x.License==p.License&&x.Allowed&&(x.Group!="SQL"||j.AllowSql)),"Offerta cambiata: "+p.Name+". Ripetere la scansione.");
   dynamic u=map[p.Key];if(p.License!=""){Check(Digest((string)u.EulaText)==p.License,"Testo licenza cambiato");u.AcceptEula();log.Info("Windows","EULA autorizzata per "+p.KB);}
   Check(j.Updates.Count==1||(int)u.InstallationBehavior.Impact!=2,"Aggiornamento esclusivo: programmare da solo "+p.Name);
   coll.Add(u);
  }
  Margin(j);dynamic d=session.CreateUpdateDownloader();d.Updates=coll;
  log.Info("Windows","Download degli aggiornamenti approvati.");
  dynamic downloads=WindowsJob05(j,(object)d,false);
  for(int n=0;n<j.Updates.Count;n++){
   dynamic z=downloads.GetUpdateResult(n);
   Check((int)z.ResultCode==2&&(bool)coll[n].IsDownloaded,"Download fallito: "+j.Updates[n].Name+" 0x"+((int)z.HResult).ToString("X8"));
  }
  Check((int)downloads.ResultCode==2,"Download incompleto");
  Margin(j);CheckHost(j,Inspect());
  dynamic inst=session.CreateUpdateInstaller();inst.Updates=coll;inst.ForceQuiet=true;inst.AllowSourcePrompts=false;
  Check(!(bool)inst.RebootRequiredBeforeInstallation&&!((bool)inst.IsBusy),"Windows richiede un riavvio preventivo o è occupato.");
  log.Info("Windows","Inizio installazione di "+j.Updates.Count+" pacchetti.");
  dynamic results=WindowsJob05(j,(object)inst,true);bool ok=(int)results.ResultCode==2;
  for(int n=0;n<j.Updates.Count;n++){
   dynamic z=results.GetUpdateResult(n);bool pass=(int)z.ResultCode==2;
   log.Add("Windows",pass?"OK":"ERRORE",j.Updates[n].Name+" • codice "+(int)z.ResultCode+" • HRESULT 0x"+((int)z.HResult).ToString("X8")+(pass?"":" • "+Meaning((int)z.HResult)));ok&=pass;
   if(pass)j.Live.Ok++;else j.Live.Failed++;Step05(j,"Verifica risultati Windows",j.Updates[n].Name);
   if((bool)z.RebootRequired)log.Info("Riavvio","Il risultato WUA richiede un riavvio per "+j.Updates[n].Name);
  }
  j.InstallerRestart05|=(bool)results.RebootRequired;j.Need|=j.InstallerRestart05;Save(j);Check(ok,"Installazione Windows incompleta. Verificare i codici nel log.");
 }
}}
