using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace Ramdac {
public static partial class Tests {
 static Package ArchiveFixture(string version){
  return new Package{Id="7zip.7zip",Arch="x64",Type="exe",Version=version,Hash=PM.Hash(PM.Exe),Url="https://7-zip.org/a/7z"+version.Replace(".","")+"-x64.exe"};
 }
 static void PortableTests(){
  string root=PM.Root;
  PM.Check(PM.Testing&&root.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase),"Archivio solo in ambiente isolato");
  try{
   PM.Root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"rpm-"+Guid.NewGuid().ToString("N").Substring(0,12))).FullName;
   var item=ArchiveFixture("24.09");
   Reject(()=>PM.SavePortable(new List<Package>{item}),"C5 • nessuna attivazione con file assente");
   Assert(!File.Exists(PM.ListPath),"C5 • l’indice incompleto non è pubblicato");
   var first=PM.SourcePath(item);File.Copy(PM.Exe,first);
   var list=new List<Package>{item};
   PM.SavePortable(list);
   var next=ArchiveFixture("25.00");File.Copy(PM.Exe,PM.SourcePath(next));
   list.Add(next);
   using(var hold=new FileStream(Path.Combine(PM.Root,"Indice04.sha256"),FileMode.Open,FileAccess.Read,FileShare.Read))
    Reject(()=>PM.SavePortable(list),"C5 • impronta protetta non aggiornabile");
   Assert(PM.PortableList().Single().Version==item.Version,"C5 • guasto alla scrittura dell’impronta, vecchio indice leggibile offline");
   foreach(bool stopAfter in new[]{false,true}){
    bool interrupted=false;
    try{PM.SavePortable(list,activated=>{if(activated==stopAfter)throw new OperationCanceledException();});}
    catch(OperationCanceledException){interrupted=true;}
    var reopened=PM.PortableList();
    Assert(interrupted&&reopened.Count==(stopAfter?2:1)&&reopened.All(p=>PM.Hash(PM.SourcePath(p))==p.Hash),
     "C5 • riapertura offline "+(stopAfter?"dopo lo":"prima dello")+" scambio dell’indice, insieme interamente verificabile");
   }
   PM.SavePortable(list);
   PM.Put(PM.ListPath,PM.Json(new[]{item}));
   Reject(()=>PM.PortableList(),"C5 • dopo conferma il vecchio indice non è più autorizzato");
   PM.Put(PM.ListPath,PM.Json(list));
   long gib=PM.GiB;
   Assert(PM.PortableBudget(@"D:\RPM",200*gib,0,@"C:\",10)>gib,"C4 • 200 GiB su D senza riserva di installazione su C");
   Reject(()=>PM.PortableBudget(@"C:\RPM",7*gib,0,@"C:\",10),"C4 • 7 GiB su C sotto la riserva");
   Reject(()=>PM.PortableBudget(@"D:\RPM",200*gib,5*gib,@"C:\",10),"C4 • quota piena su D anche con 200 GiB liberi");
   var extra=Path.Combine(PM.Portable,"esempio.tmp");
   var size=PM.PortableBytes(PM.Portable);
   File.WriteAllBytes(extra,new byte[100]);
   Assert(PM.PortableBytes(PM.Portable)==size+100,"C4 • i temporanei sono conteggiati");
   string original=PM.Portable;
   PM.SelectPortable(Path.Combine(root,"B"));
   Assert(!PM.PortableList().Any()&&PM.Portable!=original&&PM.Repo!=PM.Portable,"C4 • archivio alternativo persistente, separato dalla cache");
   Reject(()=>PM.SelectPortable(PM.Repo),"C4 • impossibile puntare alla cache protetta");
   PM.SelectPortable("");
   Assert(PM.PortableList().Count==2,"C4 • ritorno al percorso predefinito e alle impronte originali");
   string bundle=Path.Combine(root,"E");
   var log=new Log(null);
   PM.OfflineApps=true;
   var export=PM.ExportArchive(bundle,new List<Package>(),log);
   string index=Path.Combine(bundle,"Indice.json");
   Assert(export.Accepted==2&&export.Hash==PM.Hash(index),"C3 • esportazione offline con impronta separata");
   PM.SelectPortable(Path.Combine(root,"B"));
   Reject(()=>PM.ImportArchive(index,new string('A',64),log),"C3 • impronta esterna diversa, tutto respinto");
   File.WriteAllText(Path.Combine(bundle,next.FileName),"alterato");
   var imported=PM.ImportArchive(index,export.Hash,log);
   Assert(imported.Accepted==1&&imported.Errors.Single().Contains("SHA-256")&&PM.PortableList().Single().Version==item.Version,
    "C3 • copia corrotta isolata e altra copia disponibile");
   File.Copy(PM.Exe,Path.Combine(bundle,next.FileName),true);
   foreach(bool stopAfter in new[]{false,true}){
    bool interrupted=false;
    try{PM.ImportArchive(index,export.Hash,log,null,activated=>{if(activated==stopAfter)throw new OperationCanceledException();});}
    catch(OperationCanceledException){interrupted=true;}
    var restarted=PM.PortableList();
    Assert(interrupted&&restarted.Count==(stopAfter?2:1)&&restarted.All(p=>PM.Hash(PM.SourcePath(p))==p.Hash),
     "C5 • importazione interrotta "+(stopAfter?"dopo":"prima")+" l’attivazione, riapertura dal disco offline");
   }
   var again=PM.ImportArchive(index,export.Hash,log);
   Assert(again.Reused==2&&again.Accepted==2&&PM.PortableList().Count==2,"C3 • ripresa con riuso solo dopo verifica");
   Directory.CreateDirectory(PM.Repo);
   Assert(PM.StageLocal(item,log)==PM.Cached(item)&&PM.Hash(PM.Cached(item))==item.Hash,"C3 • nuova verifica e staging separato senza installazione");
   var savedIndex=File.ReadAllText(PM.ListPath);
   File.AppendAllText(PM.ListPath," ");string warning="";
   var cache=PM.LocalPackages();cache.AddRange(PM.ReadPortableOrWarn(s=>warning=s));
   Assert(cache.Single().Hash==item.Hash&&warning.Contains("Indice")&&PM.VerifiedLocal(cache.Single())==PM.Cached(item),
    "C3 • indice portatile illeggibile, cache protetta utilizzabile e origine esclusa visibile");
   PM.Put(PM.ListPath,savedIndex);
   File.WriteAllText(PM.SourcePath(next),"alterato");
   Reject(()=>PM.StageLocal(next,log),"C3 • file alterato dopo importazione rifiutato prima dello staging");
   var repaired=PM.ImportArchive(index,export.Hash,log);
   Assert(repaired.Accepted==2&&PM.Hash(PM.SourcePath(next))==next.Hash,"C3 • recupero della copia integra da archivio esterno");
   var prior=ArchiveFixture("23.00");
   var installed=ArchiveFixture("22.00");
   var protectedVersion=ArchiveFixture("21.00");
   var apps=new List<App>{new App{Id=item.Id,Arch=item.Arch,Version=installed.Version}};
   var rules=new Dictionary<string,Policy>{{item.Code,new Policy{Good=protectedVersion.Version}}};
   PM.Put(PM.Policies,PM.Json(rules));
   var known=PM.PortableList();
   foreach(var p in new[]{prior,installed,protectedVersion})PM.AddCopy(p,known,PM.Exe,log);
   var preview=PM.Obsolete(known,rules,apps).ToList();
   Assert(preview.Single().Version==prior.Version&&PM.PortableList().Count==5,"C4 • anteprima senza modifiche, protette le ultime due, installata e confermata");
   var hash=PM.IndexHash();
   PM.Put(PM.Active,"attivo");
   Reject(()=>PM.CleanArchive(preview,apps,hash),"C4 • piano attivo, nessuna pulizia");
   File.Delete(PM.Active);
   Reject(()=>PM.CleanArchive(new List<Package>{item},apps,hash),"C4 • negata eliminazione di versione protetta");
   Reject(()=>PM.CleanArchive(preview,apps,"errato"),"C4 • anteprima superata rifiutata");
   Assert(PM.IndexHash()==hash&&File.Exists(PM.SourcePath(prior)),"C4 • annullamento senza modifiche a file o indice");
   PM.CleanArchive(preview,apps,hash);
   Assert(!File.Exists(PM.SourcePath(prior))&&PM.PortableList().Count==4&&PM.PortableList().All(p=>PM.Hash(PM.SourcePath(p))==p.Hash),
    "C4 • rimossa solo la versione approvata dopo aver attivato l’indice coerente");
   PM.SelectPortable(bundle);
   Reject(()=>PM.PortableList(),"C3 • cartella trasferita, manca l’impronta indipendente");
   var same=PM.ImportArchive(index,export.Hash,log);
   Assert(same.Accepted==2&&same.Reused==2&&PM.PortableList().Count==2,"C3 • cartella trasferita verificata in sede senza ricopiare gli installer");
   var malformed=ArchiveFixture("25.10");malformed.Url="https://invalid.invalid/setup.exe";
   var unsigned=new Package{Id="Google.Chrome",Arch="x64",Type="msi",Version="140.0",Hash=PM.Hash(PM.Exe),
    Url="https://dl.google.com/dl/chrome/install/googlechromestandaloneenterprise64.msi"};
   File.Copy(PM.Exe,Path.Combine(bundle,unsigned.FileName));
   PM.Put(index,PM.Json(new[]{item,malformed,unsigned}));
   var partial=PM.ImportArchive(index,PM.Hash(index),log);
   Assert(partial.Accepted==1&&partial.Errors.Count==2&&partial.Errors.Any(e=>e.Contains("Firma"))&&PM.PortableList().Single().Id==item.Id,
    "C3 • origine esclusa e firma obbligatoria mancante, conservato il pacchetto indipendente");
   System.Windows.Forms.ListView grid;
   using(var window=Dashboard.DownloadWindow(System.Drawing.SystemFonts.MessageBoxFont,PM.Variants("Mozilla Firefox"),"volume simulato",out grid)){
    Assert(grid.CheckedItems.Count==8&&grid.Columns.Count==4,"C3 • scelta delle otto varianti Firefox per lingua, architettura e formato");
   }
  }finally{PM.Root=root;PM.OfflineApps=false;}
 }
}
}