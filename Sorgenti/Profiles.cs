using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Ramdac {
public static partial class PM {
 public const string Java="Oracle.JavaRuntimeEnvironment",Reader32="Adobe.Acrobat.Reader.32-bit",Reader64="Adobe.Acrobat.Reader.64-bit",VM="VMware.Tools",RAR="RARLab.WinRAR",SCP="WinSCP.WinSCP",Sumatra="SumatraPDF.SumatraPDF",Git="Git.Git",VC="Microsoft.VCRedist.2015+.",Merge="WinMerge.WinMerge",PS7="Microsoft.PowerShell",Everything="voidtools.Everything",PDF="pdfforge.PDFCreator";
 public static bool Reader(string id){return id==Reader32||id==Reader64;}
 public static bool LocalVendor(string id){return id==VM||id==PDF;}
 public static bool Advanced(string id){return id==Java||LocalVendor(id)||id.StartsWith(VC)||id==PS7||id==RAR||id==Git||Reader(id);}
 public static bool Fits(string id,string arch){
  return (arch=="x86"||arch=="x64")&&(!id.StartsWith(VC)||id==VC+arch)&&
   (id!=Reader32||arch=="x86")&&(id!=Reader64&&id!=VM||arch=="x64");
 }
 public static string Wanted(App a){return Reader(a.Id)||a.Id==Java||a.Id.StartsWith(VC)||a.Id=="Google.Chrome"||LocalVendor(a.Id)?Kind(a.Id):a.Kind;}
 public static string ReadArch(Stream stream){
  using(var b=new BinaryReader(stream,Encoding.ASCII,true)){
   if(stream.Length<128||b.ReadUInt16()!=0x5a4d)return "";
   stream.Position=60;int offset=b.ReadInt32();if(offset<64||offset>stream.Length-6)return "";
   stream.Position=offset;if(b.ReadUInt32()!=0x4550)return "";int machine=b.ReadUInt16();
   return machine==0x8664?"x64":machine==0x14c?"x86":"altro";
  }
 }
 static string BinaryFor(string name){
  if(name=="Google Chrome")return @"Google\Chrome\Application\chrome.exe";
  if(name.StartsWith("Mozilla Firefox",StringComparison.OrdinalIgnoreCase))return @"Mozilla Firefox\firefox.exe";
  if(name.StartsWith("Notepad++"))return @"Notepad++\notepad++.exe";
  if(name.StartsWith("7-Zip "))return @"7-Zip\7zFM.exe";
  if(name.StartsWith("Adobe Acrobat Reader"))return @"Adobe\Acrobat Reader DC\Reader\AcroRd32.exe";
  if(name=="VLC media player")return @"VideoLAN\VLC\vlc.exe";
  if(name=="VMware Tools")return @"VMware\VMware Tools\vmtoolsd.exe";
  return "";
 }
 public static string Hint(string name){
  bool x64=Regex.IsMatch(name,@"(?i)(\bx64\b|\b64[ -]?bit\b)");
  bool x86=Regex.IsMatch(name,@"(?i)(\bx86\b|\b32[ -]?bit\b)");
  return x64&&x86?"?":x64?"x64":x86?"x86":"";
 }
 public static void Architecture(App a){
  string hint=Hint(a.Name),rel=BinaryFor(a.Name),found="";
  if(rel!=""){
   foreach(var root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)}.Distinct()){
    if(root=="")continue;
    string path=Path.Combine(root,rel);if(!File.Exists(path))continue;
    try{
     Plain(path);
     using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
      string value=ReadArch(f);if(found!=""||value==""||value=="altro"){found="?";break;}found=value;
     }
    }catch{found="?";break;}
   }
  }
  if(found=="?"||hint=="?"||(found!=""&&hint!=""&&hint!=found)){a.Arch="?";a.Evidence="Conflitto binario/nome";return;}
  if(found!=""){a.Arch=found;a.Evidence="Binario PE";return;}
  if(hint!=""){a.Arch=hint;a.Evidence="Nome prodotto";return;}
  a.Evidence="Vista registro • stima";
 }
 public static void Extra(App a){
  string n=a.Name,v=a.Vendor;
  if(n=="Acronis Cyber Protect"&&v.StartsWith("Acronis")){a.Status="Protetto • Console Acronis";return;}
  if(Regex.IsMatch(n,@"(?i)^(SAP |Ubiquiti |Wazuh |Thinstuff |File Audit Monitor|Microsoft 365 Apps|Microsoft Office )")){a.Status="Protetto • canale dedicato";return;}
  if(Regex.IsMatch(n,@"(?i)^Microsoft (Edge( WebView2 Runtime)?|OneDrive)$")){a.Status="Canale Microsoft • guida avanzata";return;}
  if(!Num(a.Version))return;
  if(n=="VMware Tools"&&Regex.IsMatch(v,@"(?i)^(VMware|Broadcom)"))a.Id=VM;
  if(n=="PDFCreator"&&v.StartsWith("pdfforge",StringComparison.OrdinalIgnoreCase))a.Id=PDF;
  if(Regex.IsMatch(n,@"^Java 8 Update \d+( \(64-bit\))?$")&&v=="Oracle Corporation"&&a.Version.StartsWith("8."))a.Id=Java;
  if(Regex.IsMatch(n,@"^Adobe Acrobat Reader( DC)?( \(64-bit\))?( - (Italiano|English.*))?$",RegexOptions.IgnoreCase)&&
    (v=="Adobe Systems Incorporated"||v=="Adobe Inc."||v=="Adobe"))a.Id=a.Arch=="x86"?Reader32:Reader64;
  if(Regex.IsMatch(n,@"^Microsoft Visual C\+\+ (2015-2022|v14) Redistributable \((x86|x64)\)")&&v=="Microsoft Corporation"&&a.Version.StartsWith("14."))a.Id=VC+a.Arch;
  if(Regex.IsMatch(n,@"^PowerShell 7(-x64|-x86| \((x64|x86)\))?$")&&v=="Microsoft Corporation"&&a.Version.StartsWith("7."))a.Id=PS7;
  if(Regex.IsMatch(n,@"^WinSCP [\d.]+$")&&v=="Martin Prikryl")a.Id=SCP;
  if(Regex.IsMatch(n,@"^WinRAR [\d.]+ \((32|64)-bit\)$")&&(v=="win.rar GmbH"||v=="Alexander Roshal"))a.Id=RAR;
  if(n=="SumatraPDF"&&(v=="Krzysztof Kowalczyk"||v=="SumatraPDF"))a.Id=Sumatra;
  if(Regex.IsMatch(n,@"^Git( version [\d.]+( \(64-bit\))?)?$")&&v=="The Git Development Community")a.Id=Git;
  if(Regex.IsMatch(n,@"^WinMerge( [\d.]+)?( (x64|\(x64\)))?$")&&v=="Thingamahoochie Software")a.Id=Merge;
  if(Regex.IsMatch(n,@"^Everything( [\d.]+)?( \((x64|x86)\))?$")&&v=="voidtools")a.Id=Everything;
  if(a.Id!=""&&!Fits(a.Id,a.Arch)){a.Id="";a.Status="Architettura non supportata";return;}
  if(a.Id!="")a.Status=LocalVendor(a.Id)?"Avanzato • installer locale firmato":Advanced(a.Id)?"Avanzato • consenso separato":"Profilo riconosciuto";
 }
 public static bool IsSourceForge(string host){
  return host=="sourceforge.net"||host=="downloads.sourceforge.net"||host.EndsWith(".dl.sourceforge.net",StringComparison.Ordinal);
 }
 // Il codice storico di Reader non contiene la lingua. Non cambiare chiavi di piani e sospensioni.
 public static string AppLanguage(App a){
  if(Reader(a.Id)){
   if(a.Name.EndsWith(" - Italiano",StringComparison.OrdinalIgnoreCase))return "it";
   if(a.Name.IndexOf(" - English",StringComparison.OrdinalIgnoreCase)>=0)return "en-US";
  }
  return a.Lang;
 }
 static bool InstallerLanguage(string id,string path,string locale,string desired){
  if(locale=="it-IT")locale="it";
  if(locale=="en")locale="en-US";
  if(Reader(id)){
   string file=path.EndsWith("_it_IT.exe",StringComparison.OrdinalIgnoreCase)?"it":
    path.EndsWith("_en_US.exe",StringComparison.OrdinalIgnoreCase)?"en-US":"";
   if(file!="")return desired==file&&(locale==""||locale==file);
   return path.EndsWith("_MUI.exe",StringComparison.OrdinalIgnoreCase)&&(locale==""||locale==desired);
  }
  return locale==""||locale==desired;
 }
 public static bool ReaderFile(string id,string path){
  if(!Reader(id))return false;
  string directory=id==Reader64?"(?:acrobat|reader)":"reader";
  string product=id==Reader64?"AcroRdrDCx64":"AcroRdrDC";
  return Regex.IsMatch(path,@"(?i)\A/pub/adobe/"+directory+@"/win/AcrobatDC/([0-9]+)/"+product+@"\1(?:_MUI|_it_IT|_en_US)\.exe\z");
 }
 public static bool ExtraSource(string id,string host,string path,bool redirect){
  if(id==Java)return (host=="javadl.oracle.com"&&path.StartsWith("/webapps/download/"))||(redirect&&(host=="download.oracle.com"||host=="javadl.sun.com"||host=="sdlc-esd.oracle.com"));
  if(Reader(id))return Regex.IsMatch(host,@"^ardownload[0-9]?\.adobe\.com$")&&ReaderFile(id,path);
  if(id==SCP)return (IsSourceForge(host)&&path.Contains("/winscp/"))||(host=="winscp.net"&&path.Contains("/download/"))||(host=="github.com"&&path.StartsWith("/winscp/winscp/releases/download/"))||redirect&&host=="release-assets.githubusercontent.com";
  if(id==RAR)return (host=="www.rarlab.com"||host=="www.win-rar.com")&&path.Contains("/winrar");
  if(id==Everything)return (host=="www.voidtools.com"||host=="voidtools.com")&&path.StartsWith("/everything");
  if(id==Sumatra)return (host=="www.sumatrapdfreader.org"||host=="files.sumatrapdfreader.org")&&path.Contains("sumatrapdf");
  if(id==Merge&&IsSourceForge(host))return path.Contains("/winmerge/");
  if(id.StartsWith(VC))return host=="download.visualstudio.microsoft.com"&&path.EndsWith("/vc_redist."+id.Substring(VC.Length)+".exe");
  string project=id==Merge?"winmerge/winmerge":id==Git?"git-for-windows/git":id==PS7?"powershell/powershell":"";
  return project!=""&&(host=="github.com"&&path.StartsWith("/"+project+"/releases/download/")||redirect&&host=="release-assets.githubusercontent.com");
 }
 public static bool LinkOK(string id,string type,Uri uri){
  string path=uri.AbsolutePath;
  if(id==Java)return type=="exe"&&Regex.IsMatch(uri.Query,@"^\?BundleId=[a-zA-Z0-9_]+$",RegexOptions.IgnoreCase);
  if(id==SCP||id==Merge)path=Regex.Replace(path,@"/download$","");
  return uri.Query==""&&path.EndsWith("."+type,StringComparison.OrdinalIgnoreCase);
 }
 public static string Switches(Package p){
  string id=p.Id;
  if(id==SCP||id==Merge||id==Git)return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS";
  if(id==RAR)return "-s1";
  if(id==Sumatra)return "-install -silent";
  if(Reader(id))return "/sAll /rs /rps /l /re";
  if(id==Java)return "/s REBOOT=0";
  if(id==VM)return "/S /v\"/qn REBOOT=ReallySuppress\"";
  if(id.StartsWith(VC))return "/install /quiet /norestart";
  return Mozilla(id)?"-ms":"/S";
 }
 public static string[] SpecialProcesses(string id){
  if(Reader(id))return new[]{"Acrobat","AcroRd32","AcroCEF","RdrCEF"};
  if(id==Java)return new[]{"java","javaw","javaws","jp2launcher"};
  if(id==VM)return new[]{"vmware-tools-upgrader"};
  if(id==PDF)return new[]{"PDFCreator","PDFArchitect"};
  if(id==Git)return new[]{"git","git-bash","git-gui","git-remote-https"};
  if(id==PS7)return new[]{"pwsh"};
  if(id==Merge)return new[]{"WinMergeU"};
  if(id==SCP)return new[]{"WinSCP"};
  if(id==RAR)return new[]{"WinRAR","rar","unrar"};
  if(id==Everything)return new[]{"Everything","Everything64"};
  if(id==Sumatra)return new[]{"SumatraPDF"};
  if(id.StartsWith(VC))return new[]{"vc_redist.x86","vc_redist.x64"};
  if(id=="7zip.7zip")return new[]{"7z","7zG","7zFM"};
  return new[]{ProcessName(id)};
 }
 public static void MoreValidation(Package p){
  Check(Fits(p.Id,p.Arch),"Profilo non compatibile con l'architettura selezionata.");
  if(p.Id==Java)Check(p.Version.StartsWith("8."),"Consentito solo JRE Oracle 8");
  if(p.Id==PS7)Check(p.Version.StartsWith("7."),"Solo PowerShell 7");
  if(p.Id.StartsWith(VC))Check(p.Version.StartsWith("14."),"Solo runtime v14");
  if(Reader(p.Id))Check(Regex.IsMatch(p.Url,@"(?i)/AcroRdrDC(x64)?[\d]+(_MUI|_it_IT|_en_US)\.exe$")&&p.Url.ToLowerInvariant().Contains("dcx64")== (p.Arch=="x64"),"Richiesto Reader del canale e architettura corretti.");
 }
 public static void ExtraNames(Dictionary<string,string[]> n){
  n.Add(SCP,new[]{"Martin Prikryl"});n.Add(Java,new[]{"Oracle America, Inc.","Oracle USA, Inc."});
  n.Add(Reader32,new[]{"Adobe Inc.","Adobe Systems Incorporated"});n.Add(Reader64,n[Reader32]);
  n.Add(VM,new[]{"VMware, Inc.","Broadcom Inc."});n.Add(PDF,new[]{"pdfforge GmbH","pdfforge GmbH & Co. KG"});
  n.Add(VC+"x86",new[]{"Microsoft Corporation"});n.Add(VC+"x64",n[VC+"x86"]);n.Add(PS7,n[VC+"x86"]);
  n.Add(Sumatra,new[]{"Krzysztof Kowalczyk","SumatraPDF"});n.Add(RAR,new[]{"win.rar GmbH"});
  n.Add(Everything,new[]{"voidtools","David Carpenter"});n.Add(Git,new[]{"Open Source Developer, Johannes Schindelin","Johannes Schindelin","Git for Windows"});
  n.Add(Merge,new[]{"Thingamahoochie Software","Takashi Sawanaka","WinMerge"});
 }
}
}