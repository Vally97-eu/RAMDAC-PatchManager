using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Net;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace Ramdac {
public static partial class PM {
 public static string[] IDs={"7zip.7zip","Google.Chrome","Mozilla.Firefox","Mozilla.Firefox.ESR","VideoLAN.VLC","Notepad++.Notepad++","PuTTY.PuTTY",SCP,RAR,Git,Sumatra,Merge,Everything,Reader32,Reader64,Java,VC+"x86",VC+"x64",PS7,PDF,VM};
 public static bool Mozilla(string id){return id=="Mozilla.Firefox"||id=="Mozilla.Firefox.ESR";}
 public static string Kind(string id){return id=="Google.Chrome"||id=="PuTTY.PuTTY"||id==PS7||id==PDF?"msi":"exe";}
 public static bool Trusted(string id,Uri u,bool redirect){
  if(!u.IsAbsoluteUri||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo!=""||u.Fragment!="")return false;
  string host=u.Host,path=u.AbsolutePath.ToLowerInvariant();
  switch(id){
   case "mozdata":return host=="product-details.mozilla.org"&&path=="/1.0/firefox_versions.json";
   case "index":
    if(host=="api.github.com"){
     if(Regex.IsMatch(path,@"\A/repos/microsoft/winget-pkgs/git/trees/[a-f0-9]{40}\z"))
      return u.Query==""||u.Query=="?recursive=1";
     return u.Query==""&&(path=="/repos/microsoft/winget-pkgs/contents/manifests"||path.StartsWith("/repos/microsoft/winget-pkgs/contents/manifests/",StringComparison.Ordinal));
    }
    return host=="raw.githubusercontent.com"&&path.StartsWith("/microsoft/winget-pkgs/master/manifests/",StringComparison.Ordinal)&&u.Query=="";
   case "7zip.7zip":return ((host=="www.7-zip.org"||host=="7-zip.org")&&path.StartsWith("/a/7z"))||(host=="github.com"&&path.StartsWith("/ip7z/7zip/releases/download/"))||(redirect&&host=="release-assets.githubusercontent.com");
   case "Google.Chrome":return host=="dl.google.com"&&path.Contains("/chrome/")&&path.Contains("googlechromestandaloneenterprise");
   case "Mozilla.Firefox":case "Mozilla.Firefox.ESR":return (host=="archive.mozilla.org"||host=="download-installer.cdn.mozilla.net")&&path.StartsWith("/pub/firefox/releases/");
   case "VideoLAN.VLC":return (host=="get.videolan.org"||host=="download.videolan.org"||host=="downloads.videolan.org")&&path.Contains("/vlc/");
   case "Notepad++.Notepad++":return host=="github.com"&&path.StartsWith("/notepad-plus-plus/notepad-plus-plus/releases/download/")||redirect&&host=="release-assets.githubusercontent.com";
   case "PuTTY.PuTTY":return host=="the.earth.li"&&path.StartsWith("/~sgtatham/putty/");
  }
  return ExtraSource(id,host,path,redirect);
 }
 static void Fetch(string id,string url,Stream output,long limit){
  Uri u=new Uri(url);
  for(int n=0;n<5;n++){
   Check(Trusted(id,u,n>0),"Origine o reindirizzamento rifiutato per "+id+" • "+u.Host+(id=="index"?" "+u.AbsolutePath:"")+". Controlla la sorgente senza disattivare le verifiche.");
   var req=(HttpWebRequest)WebRequest.Create(u);
   req.AllowAutoRedirect=false;req.UserAgent="RAMDAC-PatchManager/"+Release.Name;req.Timeout=30000;req.ReadWriteTimeout=45000;
   req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
   using(var res=Response04(req)){
    if((int)res.StatusCode>=300&&(int)res.StatusCode<400){u=new Uri(u,res.Headers["Location"]);continue;}
    Check(res.StatusCode==HttpStatusCode.OK,"Risposta HTTP non valida.");Check(res.ContentLength<=limit,"Download da "+res.ContentLength/1048576+" MB oltre il budget di "+limit/1048576+" MB. Verificare quota e spazio libero.");
    using(var input=res.GetResponseStream()){
     byte[] b=new byte[65536];int k;long total=0;
     while((k=input.Read(b,0,b.Length))>0){total+=k;Check(total<=limit,"Download oltre il massimo consentito di "+(limit/1048576)+" MB, controllare spazio e quota.");output.Write(b,0,k);}
     Check(total>0,"Risposta vuota");
     Check(res.ContentLength<0||total==res.ContentLength,"Risposta parziale, dati scartati.");return;
    }
   }
  }throw new Exception("Troppi reindirizzamenti");
 }
 static string Text(string id,string url){using(var ms=new MemoryStream()){Fetch(id,url,ms,4000000);return Utf.GetString(ms.ToArray()).TrimStart('\uFEFF');}}
 static string Relative(string id){
  Check(CatalogId(id),"Identificativo catalogo non valido");
  return id.Substring(0,1).ToLowerInvariant()+"/"+id.Replace(".","/").Replace("+","%2B");
 }
 static string RemoteLatest(string id){
  Check(!LocalVendor(id),"Serve un installer approvato dal produttore");
  if(Mozilla(id)){
   string info=TextMozilla();
   string key=id.EndsWith(".ESR")?"FIREFOX_ESR":"LATEST_FIREFOX_VERSION";
   string v=Parse<Dictionary<string,object>>(info)[key].ToString().Replace("esr","");
   Check(Num(v),"Versione Mozilla non interpretabile");return v;
  }
  string json=Once("index","https://api.github.com/repos/microsoft/winget-pkgs/contents/manifests/"+Relative(id));
  var dirs=Parse<Dictionary<string,object>[]>(json);
  Check(dirs.Length<1000,"Elenco versioni troncato");
  var versions=dirs.Where(d=>(string)d["type"]=="dir").Select(d=>(string)d["name"]).Where(Num).OrderByDescending(Ver).ToList();
  Check(versions.Count>0,"Nessuna versione stabile riconosciuta");return versions.First();
 }
 static string TextMozilla(){return Once("mozdata","https://product-details.mozilla.org/1.0/firefox_versions.json");}
 static string Field(string text,string field){
  var m=Regex.Matches(text,@"(?m)^[ \t]*(?:-[ \t]+)?"+field+@":[ \t]*([^\r\n]+)");
  Check(m.Count<=1,"Manifest ambiguo: campo ripetuto "+field+".");
  return m.Count==1?m[0].Groups[1].Value.Trim().Trim('"','\''):"";
 }
 static string InstallerField(string entry,string common,string field){
  string value=Field(entry,field);
  return value==""?Field(common,field):value;
 }
 public static Package FromYaml(string text,string id,string arch,string ver,string type){
  return FromYaml(text,id,arch,ver,type,"");
 }
 static Package FromYaml(string text,string id,string arch,string ver,string type,string language){
  Check(Field(text,"PackageIdentifier")==id&&Field(text,"PackageVersion")==ver,"Identità manifest diversa dalla richiesta");
  string[] parts=Regex.Split(text,@"(?m)^Installers:[ \t]*\r?$");Check(parts.Length==2,"Formato manifest non gestito");
  var start=Regex.Match(parts[1],@"(?m)^( *)-[ \t]+[A-Za-z]");
  Check(start.Success,"Manifest senza installer leggibili.");
  var blocks=Regex.Split(parts[1],@"(?m)(?=^"+start.Groups[1].Value+@"-[ \t]+[A-Za-z])");
  Package selected=null;
  var reasons=new HashSet<string>();
  foreach(string b in blocks){
   if(Field(b,"Architecture")!=arch)continue;
   if(InstallerField(b,parts[0],"NestedInstallerType")!=""){reasons.Add("pacchetto annidato");continue;}
   string scope=InstallerField(b,parts[0],"Scope");
   if(scope!=""&&scope!="machine"){reasons.Add("installazione non di macchina");continue;}
   string format=InstallerField(b,parts[0],"InstallerType");
   if(format!=""&&!(type=="msi"?new[]{"msi","wix"}:new[]{"exe","burn","inno","nullsoft"}).Contains(format)){reasons.Add("formato non compatibile");continue;}
   string u=Field(b,"InstallerUrl"),hash=Field(b,"InstallerSha256").ToUpperInvariant();
   Uri uri;
   if(!Uri.TryCreate(u,UriKind.Absolute,out uri)||!Trusted(id,uri,false)||!LinkOK(id,type,uri)){reasons.Add("origine o formato non ammessi");continue;}
   string locale=InstallerField(b,parts[0],"InstallerLocale");
   if(!InstallerLanguage(id,uri.AbsolutePath,locale,language)){reasons.Add("lingua diversa o non determinabile");continue;}
   var pkg=new Package{Id=id,Version=ver,Arch=arch,Type=type,Url=u,Hash=hash};
   Validate(pkg);
   Check(selected==null||selected.Hash==pkg.Hash&&selected.Url==pkg.Url,
    "Manifest ambiguo: più installer per la stessa variante. Verifica manuale necessaria.");
   selected=pkg;
  }
  if(selected!=null)return selected;
  if(reasons.Count==0)reasons.Add("architettura non disponibile");
  throw new InvalidOperationException("Nessun installer "+arch+" "+type+" autorizzabile • "+String.Join(", ",reasons)+". Verifica manuale necessaria.");
 }
 public static Package Lookup(string id,string arch,string lang,string version,string type){
  Check(Fits(id,arch)&&!LocalVendor(id)&&IDs.Contains(id)&&Num(version)&&(arch=="x64"||arch=="x86")&&(type=="exe"||type=="msi"),"Profilo non valido");
  if(Mozilla(id)){
   Check(lang=="it"||lang=="en-US","Lingua Firefox non gestita");
   string v=version+(id.EndsWith(".ESR")?"esr":"");
   string root="https://archive.mozilla.org/pub/firefox/releases/"+v+"/";
   string suffix=(arch=="x64"?"win64":"win32")+"/"+lang+"/Firefox Setup "+v+"."+type;
   string sum=Once(id,root+"SHA256SUMS");
   var m=Regex.Match(sum,@"(?m)^([a-fA-F0-9]{64})[ \t]+\*?"+Regex.Escape(suffix)+@"\r?$");
   Check(m.Success&&!m.NextMatch().Success,"Checksum ufficiale Firefox assente o ambiguo.");
   var p=new Package{Id=id,Version=version,Lang=lang,Arch=arch,Type=type,Url=root+suffix.Replace(" ","%20"),Hash=m.Groups[1].Value.ToUpperInvariant()};
   Validate(p);return p;
  }
  string path=Relative(id)+"/"+version+"/"+id.Replace("+","%2B")+".installer.yaml";
  return FromYaml(Once("index","https://raw.githubusercontent.com/microsoft/winget-pkgs/master/manifests/"+path),id,arch,version,type,lang);
 }
 public static void Validate(Package p){
  Check(IDs.Contains(p.Id)&&Num(p.Version)&&(p.Arch=="x86"||p.Arch=="x64")&&(Mozilla(p.Id)?p.Lang=="it"||p.Lang=="en-US":p.Lang=="")&&
   (p.Type==Kind(p.Id)||p.Type=="msi"&&(p.Id=="7zip.7zip"||p.Id=="VideoLAN.VLC"||Mozilla(p.Id)))&&Regex.IsMatch(p.Hash,@"\A[0-9A-F]{64}\z"),"Metadati non validi.");
  MoreValidation(p);if(LocalVendor(p.Id)){Check(p.Url=="https://local.invalid/approved."+p.Type,"Richiesto pacchetto locale");return;}
  Uri u=new Uri(p.Url);
  Check(Trusted(p.Id,u,false)&&LinkOK(p.Id,p.Type,u),"Sorgente non approvata.");
  string url=u.AbsolutePath.ToLowerInvariant();
  if(p.Id=="7zip.7zip")Check(url.EndsWith("/7z"+p.Version.Replace(".","")+(p.Arch=="x64"?"-x64":"")+"."+p.Type),"Versione 7-Zip incoerente.");
  if(p.Id=="Google.Chrome")Check(url.EndsWith("/googlechromestandaloneenterprise"+(p.Arch=="x64"?"64":"")+".msi"),"Canale Chrome non gestito");
  if(Mozilla(p.Id))Check(url.Contains("/"+p.Version+(p.Id.EndsWith(".ESR")?"esr":"")+"/"+(p.Arch=="x64"?"win64":"win32")+"/"+p.Lang.ToLowerInvariant()+"/"),"Firefox: lingua o canale incoerente");
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct FileSpec{public uint Size;[MarshalAs(UnmanagedType.LPWStr)]public string Path;public IntPtr Handle,Known;}
 [StructLayout(LayoutKind.Sequential)]struct Data{public uint Size;public IntPtr Call,Client;public uint UI,Revocation,Choice;public IntPtr File;public uint Action;public IntPtr State,Url;public uint Flags,Context;}
 [DllImport("wintrust.dll",ExactSpelling=true)]static extern int WinVerifyTrust(IntPtr hwnd,ref Guid action,ref Data data);
 [DllImport("msi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int MsiGetFileSignatureInformationW(string path,uint flags,out IntPtr cert,IntPtr data,IntPtr len);
 [DllImport("crypt32.dll")]static extern bool CertFreeCertificateContext(IntPtr p);
 static X509Certificate2 Signer(string path){
  if(!path.EndsWith(".msi",StringComparison.OrdinalIgnoreCase))return new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
  IntPtr cert;int rc=MsiGetFileSignatureInformationW(path,1,out cert,IntPtr.Zero,IntPtr.Zero);
  Check(rc==0&&cert!=IntPtr.Zero,"Impossibile leggere il firmatario MSI.");
  try{return new X509Certificate2(cert);}finally{CertFreeCertificateContext(cert);}
 }
 static string Auth(string path,string id,bool offline){
  var f=new FileSpec{Size=(uint)Marshal.SizeOf(typeof(FileSpec)),Path=path};
  var ptr=Marshal.AllocHGlobal((int)f.Size);
  // WTD_CACHE_ONLY_URL_RETRIEVAL mantiene il controllo revoche senza interrogare la rete.
  var d=new Data{Size=(uint)Marshal.SizeOf(typeof(Data)),UI=2,Revocation=1,Choice=1,File=ptr,Action=1,Flags=offline?0x1080u:0x80u};
  Guid g=new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
  Marshal.StructureToPtr(f,ptr,false);
  try{
   int result=WinVerifyTrust(new IntPtr(-1),ref g,ref d);
   if(id=="7zip.7zip"&&result==unchecked((int)0x800B0100))return "Firma assente • eccezione 7-Zip con controllo hash"; // eccezione documentata per pacchetto senza firma
   Check(result==0,"Firma non verificata 0x"+result.ToString("X8"));
   var cert=Signer(path);
   string name=cert.GetNameInfo(X509NameType.SimpleName,false);
   var names=new Dictionary<string,string[]>{
    {"Google.Chrome",new[]{"Google LLC"}},{"7zip.7zip",new[]{"Igor Pavlov"}},
    {"Mozilla.Firefox",new[]{"Mozilla Corporation"}},{"Mozilla.Firefox.ESR",new[]{"Mozilla Corporation"}},
    {"Notepad++.Notepad++",new[]{"Notepad++","Don HO","Notepad++ (Don HO)"}},
    {"PuTTY.PuTTY",new[]{"Simon Tatham"}},{"VideoLAN.VLC",new[]{"VideoLAN","VideoLAN Association"}}
   };
   ExtraNames(names);Check(names[id].Contains(name,StringComparer.OrdinalIgnoreCase),"Firmatario inatteso: "+name);return "Firma valida • "+name;
  }finally{d.Action=2;WinVerifyTrust(new IntPtr(-1),ref g,ref d);Marshal.DestroyStructure(ptr,typeof(FileSpec));Marshal.FreeHGlobal(ptr);}
 }
 public static string VerifyFile(Package p,string path,bool offline=false){
  Validate(p);Plain(path);
  using(File.OpenRead(path)){
   Check(Hash(path)==p.Hash,"SHA-256 errato: "+p.FileName+". Non eseguire il file.");
   return Auth(path,p.Id,offline||OfflineApps||Testing);
  }
 }
 public static string Cached(Package p){Validate(p);return Path.Combine(Repo,p.FileName);}
 public static List<Package> LocalPackages(){
  var l=new List<Package>();foreach(var path in Directory.GetFiles(Repo,"*.json")){
   Plain(path);var p=Read<Package>(path);Validate(p);Check(path==Cached(p)+".json","Archivio incoerente");
   if(File.Exists(Cached(p)))l.Add(p);
  }return l;
 }
 public static Package FindLocal(App a,string v){
  return LocalPackages().Where(x=>x.Code==a.Code&&(v==""||Ver(x.Version)==Ver(v))&&Compatible(a,x)).OrderByDescending(x=>Ver(x.Version)).FirstOrDefault();
 }
 public static bool Compatible(App a,Package p){return IDs.Contains(a.Id)&&a.Id==p.Id&&a.Arch==p.Arch&&a.Lang==p.Lang&&Fits(a.Id,p.Arch)&&p.Type==Wanted(a)&&
   (!Reader(p.Id)||InstallerLanguage(p.Id,p.Url,"",AppLanguage(a)));}
 public static string Prepare(Package p,Log l,string from){
  string dest=Cached(p);
  string sign;
  if(File.Exists(dest))sign=VerifyFile(p,dest);
  else{
   long max=Budget();Check(!LocalVendor(p.Id)||from!=null,"Installer locale non trovato.");
   string temp=Path.Combine(Repo,Guid.NewGuid().ToString("N")+"."+p.Type);
   try{
    l.Info("Software",p.Id+" "+p.Version+" • "+(from==null?new Uri(p.Url).Host:"importazione"));
    if(from==null)using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))Fetch(p.Id,p.Url,output,max);
    else{Plain(from);Check(new FileInfo(from).Length<=max,"Pacchetto troppo grande");File.Copy(from,temp);}
    sign=VerifyFile(p,temp);File.Move(temp,dest);
   }finally{if(File.Exists(temp))File.Delete(temp);}
  }
  Put(dest+".json",Json(p));l.Info("Software","Verificato "+p.FileName+" • "+sign+" • SHA256 "+p.Hash);return dest;
 }
 public static void Rotate(Choice c,Log l){
  var rule=Rule(Rules(),c.Before.Code);
  var old=LocalPackages().Where(x=>x.Code==c.Target.Code&&x.Type==c.Target.Type&&Ver(x.Version)<Ver(c.Before.Version)&&x.Version!=rule.Good).ToList();
  foreach(var x in old){var file=Cached(x);Plain(file);File.Delete(file);File.Delete(file+".json");l.Info("Software","Rotazione cache: "+x.FileName);}
 }
 public static string ProcessName(string id){
  return Mozilla(id)?"firefox":id=="7zip.7zip"?"7zFM":id=="Google.Chrome"?"chrome":id=="VideoLAN.VLC"?"vlc":id=="PuTTY.PuTTY"?"putty":"notepad++";
 }
 public static void InstallApps(Plan j,Log log){
  foreach(var c in j.Apps){
   Step05(j,"Verifica applicazione",c.Before.Name);
   var p=c.Target;var a=c.Before;Check(!Prefs().Exclude.Contains(p.Id),"Profilo escluso");Margin(j);CheckHost(j,Inspect());
   RequireApplication(c,j.Advanced,j.Deferred,j.Apps.Count+j.Updates.Count);
   Check(!Blocked(Rule(Rules(),a.Code),p.Version),"Aggiornamento sospeso o versione esclusa.");
   Check(Inventory().Any(x=>x.Key==a.Key&&x.Version==a.Version&&x.Kind==a.Kind&&Compatible(x,p)),"Inventario o variante cambiati: "+a.Name);
   Check(!SpecialProcesses(p.Id).Any(x=>Process.GetProcessesByName(x).Length>0),"Chiudere l’applicazione "+a.Name);
   var old=FindLocal(a,a.Version);if(old!=null)VerifyFile(old,Cached(old));else Check(c.AllowMissing,"Pacchetto precedente assente.");
   string path=Cached(p);log.Info("Software",p.Id+" • "+VerifyFile(p,path));
   string args=Switches(p),exe=path;
   if(p.Type=="msi"){exe=Path.Combine(Environment.SystemDirectory,"msiexec.exe");args="/i \""+path+"\" /qn /norestart REBOOT=ReallySuppress MSIRESTARTMANAGERCONTROL=Disable";}
   Margin(j);CheckBackupAt(j,Now);j.Live.App=true;Step05(j,"Installazione applicazione",a.Name+" → "+p.Version);log.Info("Software","Installazione "+a.Name+" "+a.Version+" → "+p.Version);
   using(var proc=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Repo})){
    Check(proc.WaitForExit(1800000),"Tempo installer superato. Processo non terminato forzatamente. Controllarlo manualmente.");
    if(proc.ExitCode!=0&&proc.ExitCode!=3010){j.Live.App=false;j.Live.Failed++;}
    Check(proc.ExitCode==0||proc.ExitCode==3010,"Installer "+a.Name+" codice "+proc.ExitCode+" • "+InstallerHint(p.Type,proc.ExitCode));
    j.InstallerRestart05|=proc.ExitCode==3010;j.Need|=proc.ExitCode==3010;if(proc.ExitCode==3010)log.Warn("Riavvio",p.Id+" "+p.Version+" ha richiesto il riavvio (3010).");
   }
   App after=Inventory().SingleOrDefault(x=>x.Code==a.Code&&Ver(x.Version)==Ver(p.Version));
   Check(after!=null,"Nuova versione non confermata nel registro: "+p.Id);
   j.Live.App=false;j.Live.Ok++;Step05(j,"Versione verificata",after.Name);j.Changed.Add(after);j.Review=true;Save(j);log.Add("Software","OK",after.Name+" • versione rilevata "+after.Version);
   if(old!=null)Rotate(c,log);
   if(j.Need||Pending()){j.Need=true;log.Warn("Software","Riavvio richiesto. Verificare le operazioni rimanenti.");return;}
  }
 }
}}
