using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Ramdac {
public sealed class ArchiveResult {
 public int Accepted,Reused;
 public string Hash="";
 public readonly List<string> Errors=new List<string>();
 internal void Exclude(string problem,Log log){
  Errors.Add(problem);log.Warn("Software",problem);
 }
 public string Summary(){
  return Accepted+" verificati • "+Reused+" riutilizzati • "+Errors.Count+" esclusioni"+
   (Errors.Count>0?"\r\nVedi Registro per i dettagli.":"");
 }
}

public static partial class PM {
 // File non ancora referenziati dall’indice. Un nome già in uso è immutabile,
 // salvo il ripristino dei byte esatti di una copia danneggiata nota.
 static bool CopyArchiveFile(Package item,string folder,string source,Package known,Log log){
  Validate(item);
  Check(!LocalVendor(item.Id),"Installer riservato al produttore. Usa l’importazione assistita.");
  Check(known==null||known.Hash==item.Hash,"Impronte in conflitto.");
  string dest=Path.Combine(folder,item.FileName);
  if(source!=null){
   VerifyFile(item,source,true);
   if(String.Equals(source,dest,StringComparison.OrdinalIgnoreCase))return false;
  }
  bool repair=false;
  if(File.Exists(dest)){
   Plain(dest);
   if(Hash(dest)==item.Hash){VerifyFile(item,dest,source!=null);return false;}
   Check(known!=null,"Il file esistente ha un’impronta diversa. Verifica la cartella prima di procedere.");
   repair=true;
  }
  long limit=PortableBudget(folder);
  string temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+"."+item.Type);
  try{
   using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    if(source==null){
     Check(!OfflineApps&&!Testing,"Download escluso in modalità locale o di prova.");
     Fetch(item.Id,item.Url,output,limit);
    }else using(var input=File.OpenRead(source)){
     Check(input.Length<=limit,"Spazio o quota insufficienti nella destinazione, oppure pacchetto troppo grande.");
     input.CopyTo(output);
    }
    output.Flush(true);
   }
   string signature=VerifyFile(item,temp,source!=null);
   log.Info("Software",item.FileName+" • "+signature+" • SHA256 "+item.Hash);
   if(repair)File.Replace(temp,dest,null);else File.Move(temp,dest);
   return true;
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 static void TransferCopies(IEnumerable<Package> incoming,List<Package> target,string folder,Func<Package,string> file,
  ArchiveResult result,Log log,Action<string> progress){
  foreach(var p in incoming){
   if(progress!=null)progress(p.FileName);
   try{
    Package known=target.FirstOrDefault(x=>x.FileName==p.FileName);
    if(!CopyArchiveFile(p,folder,file(p),known,log))result.Reused++;
    if(known==null)target.Add(p);
    result.Accepted++;
   }catch(Exception e){result.Exclude(p.FileName+" • "+Err(e),log);}
  }
 }
 internal static void StageArchiveCopy(Package p,List<Package> list,string source,Log log){
  var known=list.FirstOrDefault(x=>x.FileName==p.FileName);
  CopyArchiveFile(p,Portable,source,known,log);
  if(known==null)list.Add(p);
 }
 internal static void CommitCopies(List<Package> list,Log log){
  var valid=PortableList();
  var keep=valid.Where(p=>list.Any(x=>x.FileName==p.FileName&&x.Hash==p.Hash)).ToList();
  foreach(var old in keep){
   try{VerifyFile(old,SourcePath(old),true);}
   catch(Exception e){
    list.RemoveAll(x=>x.FileName==old.FileName);
    log.Warn("Software",old.FileName+" escluso dall’indice • "+Err(e));
   }
  }
  Check(list.Count>0,"Nessun pacchetto verificato. Indice precedente invariato.");
  SavePortable(list);
 }
 public static ArchiveResult ExportArchive(string folder,List<Package> cache,Log log,Action<string> progress=null){
  Free();
  var result=new ArchiveResult();
  var list=PortableList();
  var target=new List<Package>();
  var extra=cache.Where(p=>!LocalVendor(p.Id)&&!list.Any(x=>x.FileName==p.FileName));
  SafeFolder(folder,true);
  Check(!Directory.EnumerateFileSystemEntries(folder).Any(),"Esporta in una destinazione nuova.");
  TransferCopies(list.Concat(extra),target,folder,p=>list.Contains(p)?SourcePath(p):Cached(p),result,log,progress);
  if(target.Count>0)result.Hash=PublishArchive(folder,target,false);
  return result;
 }
 public static ArchiveResult ImportArchive(string index,string expected,Log log,Action<string> progress=null,Action<bool> checkpoint=null){
  Free();
  var result=new ArchiveResult();
  string from=Path.GetDirectoryName(index);
  var incoming=Manifest(index,expected,error=>result.Exclude(error,log));
  bool same=String.Equals(Path.GetFullPath(index),ListPath,StringComparison.OrdinalIgnoreCase);
  var target=same?new List<Package>():PortableList();
  SafeFolder(Portable,true);
  TransferCopies(incoming,target,Portable,p=>Path.Combine(from,p.FileName),result,log,progress);
  if(result.Accepted==0)return result;
  // Una copia locale già guasta non rende inutilizzabili gli altri pacchetti.
  // Non si eliminano i file esclusi, che restano disponibili per la diagnosi.
  foreach(var old in target.ToArray()){
   try{VerifyFile(old,SourcePath(old),true);}
   catch(Exception e){target.Remove(old);result.Exclude(old.FileName+" • "+Err(e),log);}
  }
  result.Hash=PublishArchive(Portable,target,true,checkpoint,same?expected:null);
  return result;
 }
 public static void CleanArchive(List<Package> confirmed,List<App> apps,string expected){
  Free();
  string actual;
  var current=PortableList(out actual);
  Check(expected==actual,"Archivio cambiato. Controlla di nuovo l’anteprima di pulizia.");
  var removable=Obsolete(current,Rules(),apps).ToList();
  var old=removable.Where(p=>confirmed.Any(x=>x.FileName==p.FileName&&x.Hash==p.Hash)).ToList();
  Check(old.Count==confirmed.Count&&old.Count>0,"Le versioni protette sono cambiate. Ripeti l’anteprima di pulizia.");
  foreach(var p in old)VerifyFile(p,SourcePath(p),true);
  PublishArchive(Portable,current.Except(old).ToList(),true,null,expected);
  foreach(var p in old){
   string file=SourcePath(p);
   VerifyFile(p,file,true);
   File.Delete(file);
  }
 }
 public static string VerifiedLocal(Package p){
  string cache=Cached(p);
  if(File.Exists(cache)){
   VerifyFile(p,cache,true);
   return cache;
  }
  Check(PortableList().Any(x=>x.FileName==p.FileName&&x.Hash==p.Hash&&x.Url==p.Url),
   "Pacchetto assente o indice cambiato. Ripeti la ricerca locale.");
  string file=SourcePath(p);
  VerifyFile(p,file,true);
  return file;
 }
}
}