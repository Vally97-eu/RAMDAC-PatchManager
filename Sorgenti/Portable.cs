using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
namespace Ramdac {
public static partial class PM {
 const int MaxIndexBytes=4000000;
 public static string Home04 {get{return Testing?Root:Path.GetDirectoryName(Exe);}}
 static string PortableSetting {get{return Path.Combine(Root,"PercorsoArchivio06.txt");}}
 static string DefaultPortable {get{return Path.Combine(Home04,"Archivio");}}
 public static string Portable {get{
  string path=File.Exists(PortableSetting)?File.ReadAllText(PortableSetting):"";
  return path==""?DefaultPortable:path;
 }}
 public static string CatalogDir {get{return Path.Combine(Home04,"Catalogo");}}
 public static string ListPath {get{return Path.Combine(Portable,"Indice.json");}}
 static string Pin {get{
  string folder=Portable;
  return Path.Combine(Root,folder.Equals(DefaultPortable,StringComparison.OrdinalIgnoreCase)?"Indice04.sha256":
   "Indice06-"+Digest(folder.ToUpperInvariant()).Substring(0,32)+".sha256");
 }}
 static bool Overlap(string a,string b){
  a=Path.GetFullPath(a).TrimEnd('\\')+"\\";
  b=Path.GetFullPath(b).TrimEnd('\\')+"\\";
  return a.StartsWith(b,StringComparison.OrdinalIgnoreCase)||b.StartsWith(a,StringComparison.OrdinalIgnoreCase);
 }
 public static void SelectPortable(string path){
  using(Lock()){
   Free();
   if(path!=""){
    path=Path.GetFullPath(path).TrimEnd('\\');
    Check(path.Length>2&&!Overlap(path,Root)&&!Overlap(path,Repo)&&!Overlap(path,CatalogDir),
     "Scegli una cartella dedicata, separata da area operativa, cache e catalogo.");
    SafeFolder(path,true);
   }
   Put(PortableSetting,path);
  }
 }
 public static void SafeFolder(string path,bool create){
  var d=new DirectoryInfo(Path.GetFullPath(path));
  Check(d.Root.FullName.Length==3&&new DriveInfo(d.Root.Name).DriveType==DriveType.Fixed,"Usa una cartella su disco locale fisso.");
  for(var p=d;p!=null;p=p.Parent)if(p.Exists)Plain(p.FullName);
  if(create)Directory.CreateDirectory(d.FullName);
  Plain(path);
 }
 public static string IndexHash(){if(!File.Exists(ListPath))return "";SafeFolder(Portable,false);Plain(ListPath);return Hash(ListPath);}
 public static bool Pinned(string sha){return sha==""||File.Exists(Pin)&&File.ReadAllLines(Pin).Contains(sha);}
 public static List<Package> Manifest(string path,string expected,Action<string> excluded=null){
  SafeFolder(Path.GetDirectoryName(path),false);Plain(path);
  Check(new FileInfo(path).Length<=MaxIndexBytes&&Regex.IsMatch(expected??"",@"\A[A-F0-9]{64}\z"),"Verifica l’impronta SHA-256 dell’indice.");
  byte[] bytes=File.ReadAllBytes(path);
  using(var sha=System.Security.Cryptography.SHA256.Create())Check(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","")==expected,"Indice diverso dall’impronta ricevuta. Trasferisci di nuovo l’archivio.");
  var list=Parse<List<Package>>(Utf.GetString(bytes).TrimStart('\uFEFF'));
  Check(list!=null&&list.Count<=1000,"Indice troppo grande o incompleto.");
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var valid=new List<Package>();
  for(int i=0;i<list.Count;i++){
   var p=list[i];
   try{
    Check(p!=null,"Voce incompleta.");Validate(p);
    Check(!LocalVendor(p.Id)&&p.Url.Length<=2048,"Sorgente non trasferibile.");
   }catch(Exception e){
    if(excluded==null)throw;
    excluded("Voce "+(i+1)+" dell’indice • "+Err(e));continue;
   }
   Check(names.Add(p.FileName),"Voce ripetuta nell’indice.");
   valid.Add(p);
  }
  return valid;
 }
 // Solo consultazione. Non sostituire mai un indice non attendibile con una lista vuota in scrittura.
 internal static List<Package> ReadPortableOrWarn(Action<string> warn){
  try{return PortableList();}
  catch(Exception e){
   warn("Indice portatile escluso. Verifica Archivio → Importa archivio. "+Err(e));
   return new List<Package>();
  }
 }
 public static List<Package> PortableList(){
  string hash;
  return PortableList(out hash);
 }
 public static List<Package> PortableList(out string hash){
  hash=IndexHash();
  if(hash=="")return new List<Package>();
  Check(Pinned(hash),"Archivio trasferito o cambiato. In Archivio scegli Importa archivio e verifica Indice.json con l’impronta originale.");
  return Manifest(ListPath,hash);
 }
 public static string SourcePath(Package p){Validate(p);return Path.Combine(Portable,p.FileName);}
 public static void SavePortable(List<Package> list,Action<bool> checkpoint=null){
  SafeFolder(Portable,true);
  PublishArchive(Portable,list,true,checkpoint);
 }
 internal static string PublishArchive(string folder,List<Package> list,bool local,Action<bool> checkpoint=null,string external=null){
  var current=Path.Combine(folder,"Indice.json");
  Check(local||!File.Exists(current),"Esporta in una destinazione nuova.");
  var before=local?IndexHash():"";
  Check(external==null?Pinned(before):before==external,"Indice cambiato durante il lavoro. Verifica la cartella.");
  string json=Json(list),after=Digest(json);
  Check(list.Count<=1000&&Utf.GetByteCount(json)<=MaxIndexBytes,"Indice troppo grande. Usa Gestisci spazio.");
  var opened=new List<FileStream>();
  string temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
  try{
   using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    var bytes=Utf.GetBytes(json);output.Write(bytes,0,bytes.Length);output.Flush(true);
   }
   foreach(var p in Manifest(temp,after)){
    string file=Path.Combine(folder,p.FileName);Plain(file);
    opened.Add(File.OpenRead(file));
    VerifyFile(p,file,true);
   }
   // I nomi includono l’impronta. I file precedenti restano al loro posto.
   // L’unico punto di attivazione è lo scambio dell’indice sullo stesso volume.
   if(local){
    Check(before==IndexHash(),"Indice cambiato durante la preparazione. Ripeti la verifica.");
    Put(Pin,before==""?after:before+"\n"+after);
   }
   if(checkpoint!=null)checkpoint(false);
   if(before=="")File.Move(temp,current);else File.Replace(temp,current,null);
   if(checkpoint!=null)checkpoint(true);
   Check(Hash(current)==after,"Indice diverso dopo l’attivazione. Controlla la cartella.");
   if(local)Put(Pin,after);
   return after;
  }finally{
   foreach(var stream in opened)stream.Dispose();
   if(File.Exists(temp))File.Delete(temp);
  }
 }
 public static void AddCopy(Package p,List<Package> list,string source,Log log){
  Validate(p);SafeFolder(Portable,true);
  var candidate=list.ToList();
  StageArchiveCopy(p,candidate,source,log);
  if(candidate.Count==list.Count)return;
  CommitCopies(candidate,log);
  list.Clear();list.AddRange(candidate);
 }
 public static string StageLocal(Package p,Log log){
  return Prepare(p,log,VerifiedLocal(p));
 }
 public static Package MatchLocal(App a,IEnumerable<Package> all,string version){
  var candidates=all.Where(x=>Compatible(a,x)&&(version==""||Ver(x.Version)==Ver(version))).OrderByDescending(x=>Ver(x.Version)).ToList();
  if(candidates.Count==0)return null;
  var first=candidates[0];
  Check(!candidates.Any(x=>Ver(x.Version)==Ver(first.Version)&&x.Hash!=first.Hash),"Due pacchetti diversi per la stessa versione. Verifica le copie.");
  return first;
 }
 public static string Product(string id){
  if(Reader(id))return "Adobe Acrobat Reader";
  if(id.StartsWith(VC))return "Microsoft Visual C++ v14";
  if(id==Java)return "Oracle Java 8";
  if(id=="7zip.7zip")return "7-Zip";
  if(id=="Mozilla.Firefox.ESR")return "Mozilla Firefox ESR";
  if(id=="VideoLAN.VLC")return "VLC media player";
  if(id=="Google.Chrome")return "Google Chrome";
  if(id=="Mozilla.Firefox")return "Mozilla Firefox";
  if(id==PS7)return "PowerShell 7";
  if(id==VM)return "VMware Tools";
  return id.Split('.').Last();
 }
 public static List<App> Variants(string product){
  var list=new List<App>();
  foreach(string id in IDs.Where(x=>Product(x)==product&&!LocalVendor(x)))
   foreach(string arch in new[]{"x64","x86"}.Where(x=>Fits(id,x)))
    foreach(string lang in Mozilla(id)?new[]{"it","en-US"}:new[]{""})
     foreach(string kind in Mozilla(id)||id=="7zip.7zip"||id=="VideoLAN.VLC"?new[]{"exe","msi"}:new[]{Kind(id)})
      list.Add(new App{Id=id,Arch=arch,Lang=lang,Kind=kind,Name=product});
  return list;
 }
 public static IEnumerable<Package> Obsolete(IEnumerable<Package> all,Dictionary<string,Policy> rules,List<App> apps){
  foreach(var group in all.GroupBy(p=>p.Code+"."+p.Type)){
   var keep=group.Select(p=>Ver(p.Version)).Distinct().OrderByDescending(v=>v).Take(2).ToList();
   foreach(var p in group){
    Policy policy;
    if(keep.Contains(Ver(p.Version))||apps.Any(a=>a.Code==p.Code&&Num(a.Version)&&Ver(a.Version)==Ver(p.Version)))continue;
    if(rules.TryGetValue(p.Code,out policy)&&Num(policy.Good)&&Ver(policy.Good)==Ver(p.Version))continue;
    yield return p;
   }
  }
 }
}
}