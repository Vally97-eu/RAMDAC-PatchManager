using System;
using System.IO;
using System.Management;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace Ramdac {
public static partial class PM {
 public const long GiB=1073741824L;
 public static bool InstallSpace(long gb,int limit){return limit>=10&&gb>=limit;}
 public static string CacheFile {get{return Path.Combine(Root,"Volume02.txt");}}
 static string resolved;
 static string VolumeName(string v){
  Check(v==""||Regex.IsMatch(v,@"\A[A-Z]\z"),"Disco non valido");
  return v==""?Path.Combine(Root,"Repository"):v+@":\RAMDAC-Repository-02";
 }
 public static string CachePath(){return resolved??Path.Combine(Root,"Repository");}
 static void SecureCache(string v){
  var dir=VolumeName(v);
  var disk=new DriveInfo(Path.GetPathRoot(dir));
  Check(disk.IsReady&&disk.DriveType==DriveType.Fixed&&disk.DriveFormat=="NTFS","Il repository richiede un volume NTFS locale fisso e accessibile.");
  if(v==""){
   Directory.CreateDirectory(dir);Plain(dir);
  }else{
   if(!Directory.Exists(dir)){
    var sec=new DirectorySecurity();sec.SetSecurityDescriptorSddlForm("O:BAG:BAD:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)");
    Directory.CreateDirectory(dir,sec);
   }
   Plain(dir);var acl=Directory.GetAccessControl(dir);
   Check(acl.AreAccessRulesProtected&&OwnerOK(acl.GetOwner(typeof(SecurityIdentifier)).Value),"Archivio non riservato. Controllare le ACL.");
   foreach(FileSystemAccessRule rule in acl.GetAccessRules(true,true,typeof(SecurityIdentifier)))Check(OwnerOK(rule.IdentityReference.Value),"Autorizzazioni inattese sul repository");
  }
  resolved=dir;
 }
 public static void SetVolume(string v){
  using(Lock()){Free();var old=resolved;try{SecureCache(v);Put(CacheFile,v);}catch{resolved=old;throw;}}
 }
 public static long Budget(long free,long size,bool system,int reserve){
  Check(size>=0&&size<5*GiB,"Archivio pieno. Limite 5 GB, occupati "+(size/1048576)+" MB. Cambiare disco o verificare le copie.");
  int floor=system?Math.Max(10,reserve):1;
  long budget=Math.Min(5*GiB-size,free-floor*GiB);
  Check(budget>=1048576,"Disco archivio: "+(free/(double)GiB).ToString("F2")+" GB liberi, riserva "+floor+" GB. Scegli un altro disco in Archivio.");
  return Math.Min(1200L*1048576,budget);
 }
 public static long Budget(){
  string path=Repo;Plain(path);
  long size=Directory.GetFiles(path).Sum(x=>new FileInfo(x).Length);
  var d=new DriveInfo(Path.GetPathRoot(path));
  return Budget(d.AvailableFreeSpace,size,d.Name.Equals(Path.GetPathRoot(Environment.SystemDirectory),StringComparison.OrdinalIgnoreCase),Prefs().ReserveGB);
 }
 public static bool GuestsOff(){
  using(var query=new ManagementObjectSearcher(@"root\virtualization\v2","SELECT Name,EnabledState FROM Msvm_ComputerSystem")){
   using(var rows=query.Get()){
    bool foundHost=false;
    foreach(ManagementObject x in rows){
     string name=Convert.ToString(x["Name"]);Guid id;
     if(Guid.TryParse(name,out id)){if(Convert.ToInt32(x["EnabledState"])!=3)return false;}
     else if(String.Equals(name,Environment.MachineName,StringComparison.OrdinalIgnoreCase))foundHost=true;
     else return false;
    }
    return foundHost;
   }
  }
 }
 public static bool OpenShares(HostInfo h){
  if(!h.Running.Contains("LanmanServer",StringComparer.OrdinalIgnoreCase))return h.Shares.Count>0;
  using(var query=new ManagementObjectSearcher(@"root\Microsoft\Windows\SMB","SELECT FileId FROM MSFT_SmbOpenFile"))
   using(var rows=query.Get())return rows.Count!=0;
 }
 public static bool CanReboot(Plan j,HostInfo h){
  if(!h.Eligible||h.Role!=j.Role||h.Hyper||j.PermitHost)return false;
  if(h.Role<4)return !j.IgnoreDisconnected||h.Role==3;
  return j.PermitDC&&!j.IgnoreDisconnected&&new[]{"NTDS","Netlogon","DFSR"}.All(x=>h.Running.Contains(x,StringComparer.OrdinalIgnoreCase))&&new[]{"NETLOGON","SYSVOL"}.All(x=>h.Shares.Contains(x,StringComparer.OrdinalIgnoreCase));
 }
 static readonly string[] OutputNames={"Report.html","Sessione.txt","Eventi.json","Eventi.jsonl","Controlli.log","Sessione.log","Windows.log","Servizi.log","Software.log","Riavvio.log"};
 public static bool Testing=false;
 public static string ReportDir(Plan j){
  string basePath=Path.GetDirectoryName(Exe);
  Check(j.Host==Environment.MachineName&&j.Id==Path.GetFileName(Folder(j.Id)),"Identità non corrispondente.");
  return Path.Combine(basePath,"Report",j.Host,j.Id);
 }
 static void SafeDisplayDirectory(string dir){
  if(!Directory.Exists(dir)){
   var sec=new DirectorySecurity();
   sec.SetSecurityDescriptorSddlForm("D:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;FA;;;"+Sid+")");
   Directory.CreateDirectory(dir,sec);
  }
  Plain(dir);
  var acl=Directory.GetAccessControl(dir);
  string owner=acl.GetOwner(typeof(SecurityIdentifier)).Value;
  Check(OwnerOK(owner)||owner==Sid,"Proprietario cartella Report inatteso");
  foreach(FileSystemAccessRule rule in acl.GetAccessRules(true,true,typeof(SecurityIdentifier))){
   var id=rule.IdentityReference.Value;
   Check(id==Sid||OwnerOK(id),"La cartella Report è accessibile ad altri. Scegli una copia privata del programma.");
  }
 }
 public static FileSecurity DisplayAccess(string reader){
  var acl=new FileSecurity();
  string sid=new SecurityIdentifier(reader).Value;
  acl.SetSecurityDescriptorSddlForm("D:P(A;;FA;;;SY)(A;;FA;;;BA)(A;;FR;;;"+sid+")");
  return acl;
 }
 public static string CopyForReader(Plan j){
  string dir=ReportDir(j),src=Folder(j.Id);
  Check(Admin&&Sid!="S-1-5-18"&&Environment.UserInteractive,"Esporta dal programma interattivo.");
  Check(!Path.GetDirectoryName(Exe).Equals(Root,StringComparison.OrdinalIgnoreCase),"Apri l’eseguibile portatile per copiare il report.");
  var disk=new DriveInfo(Path.GetPathRoot(dir));Check(disk.DriveType==DriveType.Fixed&&disk.DriveFormat=="NTFS","Usare una cartella NTFS locale.");
  Plain(src);SafeDisplayDirectory(Path.GetDirectoryName(Path.GetDirectoryName(dir)));SafeDisplayDirectory(Path.GetDirectoryName(dir));SafeDisplayDirectory(dir);
  foreach(var name in OutputNames){
   string original=Path.Combine(src,name);
   if(!File.Exists(original))continue;Plain(original);
   string copy=Path.Combine(dir,name);
   if(File.Exists(copy))Plain(copy);
   string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
   try{
    using(var input=new FileStream(original,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
    using(var output=new FileStream(tmp,FileMode.CreateNew,FileSystemRights.Write,FileShare.None,65536,FileOptions.SequentialScan,DisplayAccess(Sid))){
     input.CopyTo(output);output.Flush(true);
    }
    if(File.Exists(copy))File.Delete(copy);
    File.Move(tmp,copy);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  return dir;
 }
 public static void Publish(Log l,Plan j){
  if(Testing||Sid=="S-1-5-18"||!Environment.UserInteractive)return;
  try{CopyForReader(j);}catch(Exception e){
   string note="Copia report non disponibile. Originale nella cronologia protetta. "+Err(e);
   if(l.Echo!=null)l.Echo(note);
   try{Put(Path.Combine(l.Dir,"Esportazione.txt"),note);}catch(IOException){}
  }
 }
}
public partial class Dashboard {
 void Volume(){
  if(!ready){PM.Init(false);}
  using(var f=new Form{Text="Archivio locale • Sposta destinazione",Width=660,Height=335,StartPosition=FormStartPosition.CenterParent,Font=Font}){
   var list=new ListBox{Dock=DockStyle.Fill};
   var keys=new List<string>{""};
   list.Items.Add("Predefinito • ProgramData");
   foreach(var d in DriveInfo.GetDrives().Where(x=>x.DriveType==DriveType.Fixed&&x.IsReady&&x.DriveFormat=="NTFS")){
    keys.Add(d.Name.Substring(0,1));list.Items.Add(d.Name+"RAMDAC-Repository-02     •     "+(d.AvailableFreeSpace/(double)PM.GiB).ToString("F2")+" GB liberi");
   }
   var bar=Bar();bar.Dock=DockStyle.Bottom;
   ButtonFor(bar,"Usa selezione",()=>{
    if(list.SelectedIndex<0)return;
    PM.SetVolume(keys[list.SelectedIndex]);f.Close();BeginInvoke(new Action(RefreshHost));
   });
   f.Controls.Add(list);f.Controls.Add(new Label{Dock=DockStyle.Top,Height=73,Text="Percorso attuale: "+PM.Repo+"\r\nLe copie restano nel disco originale. Per trasferirle usa Esporta e Importa. Il cambio disco non riduce il minimo di 10 GB per installare."});f.Controls.Add(bar);f.ShowDialog(this);
  }
 }
}
}