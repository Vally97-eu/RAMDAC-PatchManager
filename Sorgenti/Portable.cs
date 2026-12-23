using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
namespace Ramdac {
public static partial class PM {
 public static string Home04 {get{return Testing?Root:Path.GetDirectoryName(Exe);}}
 public static string Portable {get{return Path.Combine(Home04,"Archivio");}}
 public static string CatalogDir {get{return Path.Combine(Home04,"Catalogo");}}
 public static string ListPath {get{return Path.Combine(Portable,"Indice.json");}}
 static string Pin {get{return Path.Combine(Root,"Indice04.sha256");}}
 public static void SafeFolder(string path,bool create){
  var d=new DirectoryInfo(Path.GetFullPath(path));
  Check(d.Root.FullName.Length==3&&new DriveInfo(d.Root.Name).DriveType==DriveType.Fixed,"Usa una cartella su disco locale fisso.");
  for(var p=d;p!=null;p=p.Parent)if(p.Exists)Plain(p.FullName);
  if(create)Directory.CreateDirectory(d.FullName);
  Plain(path);
 }
 public static string IndexHash(){if(!File.Exists(ListPath))return "";SafeFolder(Portable,false);Plain(ListPath);return Hash(ListPath);}
 public static bool Pinned(string sha){return sha==""||File.Exists(Pin)&&File.ReadAllText(Pin)==sha;}
 public static List<Package> Manifest(string path,string expected){
  SafeFolder(Path.GetDirectoryName(path),false);Plain(path);
  Check(new FileInfo(path).Length<=4000000&&Regex.IsMatch(expected??"",@"\A[A-F0-9]{64}\z"),"Verifica l’impronta SHA-256 dell’indice.");
  byte[] bytes=File.ReadAllBytes(path);
  using(var sha=System.Security.Cryptography.SHA256.Create())Check(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","")==expected,"Indice diverso dall’impronta ricevuta. Trasferisci di nuovo l’archivio.");
  var list=Parse<List<Package>>(Utf.GetString(bytes).TrimStart('\uFEFF'));
  Check(list!=null&&list.Count<=1000,"Indice troppo grande o incompleto.");
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var p in list){
   Validate(p);Check(p.Url.Length<=2048&&names.Add(p.FileName),"Voce ripetuta o URL eccessivo.");
  }
  return list;
 }
 public static List<Package> PortableList(){
  if(!File.Exists(ListPath))return new List<Package>();
  var hash=IndexHash();Check(Pinned(hash),"Archivio trasferito o cambiato. In Archivio scegli Importa archivio e verifica Indice.json con l’impronta originale.");
  return Manifest(ListPath,hash);
 }
 public static string SourcePath(Package p){Validate(p);return Path.Combine(Portable,p.FileName);}
 public static void SavePortable(List<Package> list){
  SafeFolder(Portable,true);
  Check(list.Count<=1000,"Troppe copie. Usa Gestisci spazio.");
  var json=Json(list);Check(Utf.GetByteCount(json)<=4000000,"Indice troppo grande.");
  if(File.Exists(ListPath)){Plain(ListPath);Check(Pinned(IndexHash()),"Indice cambiato durante il lavoro. Verifica la cartella.");}
  Put(ListPath,json);Put(Pin,Digest(json));
 }
 public static void AddCopy(Package p,List<Package> list,string source,Log log){
  Validate(p);SafeFolder(Portable,true);
  string dest=SourcePath(p);
  var known=list.FirstOrDefault(x=>x.FileName==p.FileName);
  if(known!=null)Check(known.Hash==p.Hash,"Impronte in conflitto.");
  if(File.Exists(dest))VerifyFile(p,dest);
  else{
   var d=new DriveInfo(Path.GetPathRoot(dest));
   long free=d.AvailableFreeSpace-(d.Name.Equals(Path.GetPathRoot(Environment.SystemDirectory),StringComparison.OrdinalIgnoreCase)?Math.Max(10,Prefs().ReserveGB):1)*GiB;
   long max=Math.Min(1200L*1048576,free);Check(max>1048576,"Spazio insufficiente per l’archivio portatile. Verifica lo spazio vicino al programma.");
   string tmp=Path.Combine(Portable,Guid.NewGuid().ToString("N")+"."+p.Type);
   try{
    if(source==null){
     Check(!LocalVendor(p.Id),"Usa il pacchetto del produttore.");
     using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))Fetch(p.Id,p.Url,f,max);
    }else{
     Plain(source);Check(new FileInfo(source).Length<=max,"Spazio insufficiente o installer oltre il limite.");File.Copy(source,tmp);
    }
    string sign=VerifyFile(p,tmp);log.Info("Software",p.FileName+" • "+sign+" • SHA256 "+p.Hash);
    File.Move(tmp,dest);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  if(known==null){list.Add(p);SavePortable(list);}
 }
 public static string StageLocal(Package p,Log log){
  if(File.Exists(Cached(p)))return Prepare(p,log,Cached(p));
  Check(PortableList().Any(x=>x.FileName==p.FileName&&x.Hash==p.Hash),"Pacchetto assente o indice cambiato. Ripeti la ricerca locale.");
  return Prepare(p,log,SourcePath(p));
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