using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Ramdac {
public static partial class Tests {
 static void CatalogTests(){
  var header="PackageIdentifier: 7zip.7zip\nPackageVersion: 24.09\nInstallerType: exe\nInstallers:\n";
  var binary="- Architecture: x86\n  InstallerUrl: https://7-zip.org/a/7z2409.exe\n  InstallerSha256: ";
  var x86=binary+new string('A',64)+"\n";
  var other=binary+new string('B',64)+"\n";
  Reject(()=>PM.FromYaml(header+x86+other,"7zip.7zip","x86","24.09","exe"),"C2 • manifest ambiguo con due impronte, nessuna scelta implicita");
  Reject(()=>PM.FromYaml(header.Replace("InstallerType: exe","InstallerType: msi")+x86,"7zip.7zip","x86","24.09","exe"),"C2 • tipo dichiarato diverso dall’estensione");
  Reject(()=>PM.FromYaml(header+x86.Replace("- Architecture","- Scope: user\n  Architecture"),"7zip.7zip","x86","24.09","exe"),"C2 • nessun installer utente");
  Reject(()=>PM.FromYaml(header.Replace("Installers:","InstallerLocale: de-DE\nInstallers:")+x86,"7zip.7zip","x86","24.09","exe"),"C2 • lingua ereditata non prevista");
  string languageReason="";
  try{PM.FromYaml(header+x86.Replace("- Architecture","- InstallerLocale: de-DE\n  Architecture"),"7zip.7zip","x86","24.09","exe");}
  catch(Exception e){languageReason=e.Message;}
  Assert(languageReason.Contains("lingua"),"C2 • motivo specifico per lingua non determinabile nel profilo");
  Assert(PM.FromYaml(header+x86+x86,"7zip.7zip","x86","24.09","exe").Arch=="x86"&&Environment.Is64BitProcess,"C2 • variante x86 su RPM x64, duplicati identici");
  var reader=TestApp("Adobe Acrobat Reader - Italiano","24.1","Adobe","x86");
  var pack=new Package{Id=PM.Reader32,Version="25.1",Arch="x86",Type="exe",Hash=new string('A',64),
   Url="https://ardownload2.adobe.com/pub/adobe/reader/win/AcrobatDC/2501/AcroRdrDC2501_en_US.exe"};
  Assert(!PM.Compatible(reader,pack),"C2 • Reader italiano rifiuta en-US");
  pack.Url=pack.Url.Replace("_en_US","_MUI");
  Assert(PM.Compatible(reader,pack),"C2 • Reader italiano riconosce MUI");
  var profiles=new[]{
   TestApp("Java 8 Update 471","8.0.4710.9","Oracle Corporation","x86"),
   reader,
   TestApp("VMware Tools","10.2.0","VMware, Inc.","x64"),
   TestApp("Acronis Cyber Protect","26.11.43641","Acronis","x64"),
   TestApp("Microsoft Visual C++ 2015-2022 Redistributable (x86)","14.1","Microsoft Corporation","x86")
  };
  var targets=new[]{
   new Package{Version="8.0.5030.1",Url="https://javadl.oracle.com/webapps/download/AutoDL?BundleId=1_2"},
   pack,new Package{Version="12.0",Url="https://local.invalid/approved.exe"},
   new Package{Version="27.0"}, // sola osservazione sintetica in console, nessun installer né ID
   new Package{Version="14.2",Url="https://download.visualstudio.microsoft.com/download/vc_redist.x86.exe"}
  };
  for(int n=0;n<profiles.Length;n++){
   var app=profiles[n];var target=targets[n];
   target.Id=app.Id;target.Hash=new string('C',64);target.Type="exe";
   target.Arch=app.Arch=="x86"?"x64":"x86";
   var choice=new Choice{Before=app,Target=target};
   var mismatch=PM.AssessApplication(app,target,false);
   Assert(mismatch.Newer&&!mismatch.Compatible&&!mismatch.Authorized&&mismatch.Reason.Contains("architettura"),"C6 • "+app.Name+" più recente, architettura incompatibile");
   Reject(()=>PM.RequireApplication(choice,true,false,1),"C6 • consenso insufficiente per variante errata "+app.Name);
   target.Arch=app.Arch;
   var result=PM.AssessApplication(app,target,false);
   if(app.Id==""){
    Assert(result.Newer&&!result.Authorized&&result.Reason.Contains("Console Acronis"),"C6 • Acronis variante corrispondente, solo console senza fonte RPM");
    Reject(()=>PM.RequireApplication(choice,true,false,1),"C6 • nessun installer per Acronis");
   }else{
    Assert(result.Newer&&result.Compatible&&!result.Authorized&&result.Reason.Contains("consenso"),"C6 • "+app.Name+" compatibile ma senza consenso");
    PM.RequireApplication(choice,true,false,1);
   }
   Reject(()=>PM.RequireApplication(choice,false,false,1),"C6 • autorizzazione mancante per "+app.Name);
  }
  var vm=new Choice{Before=profiles[2],Target=targets[2]};
  Reject(()=>PM.RequireApplication(vm,true,true,1),"C2 • VMware Tools mai pianificato");
  Reject(()=>PM.RequireApplication(vm,true,false,2),"C2 • VMware Tools solo intervento dedicato");
  targets[0].Version="17.0";
  Reject(()=>PM.RequireApplication(new Choice{Before=profiles[0],Target=targets[0]},true,false,1),"C2 • Java non cambia famiglia");
  var first=PM.AssessApplication(null,pack,true);
  Assert(!first.Authorized&&first.Reason.Contains("Prima installazione"),"C2 • prima installazione esclusa dal piano");
  var fox=TestApp("Mozilla Firefox ESR (x86 it)","140.0","Mozilla","x86");fox.Kind="msi";
  var wrong=new Package{Id="Mozilla.Firefox.ESR",Arch="x86",Lang="en-US",Version="141.0",Type="msi"};
  Assert(!PM.Compatible(fox,wrong),"C2 • rifiuta lingua inglese al posto dell’italiano");
  wrong.Lang="it";wrong.Type="exe";
  Assert(!PM.Compatible(fox,wrong),"C2 • conserva MSI per Firefox");
  wrong.Type="msi";wrong.Id="Mozilla.Firefox";
  Assert(!PM.Compatible(fox,wrong),"C2 • rifiuta cambio canale ESR");
  string before=PM.Root;
  try{
   PM.Root=Path.Combine(before,"C1");
   Directory.CreateDirectory(PM.Root);
   CacheChecks();
  }finally{PM.Root=before;}
 }
 static void CacheChecks(){
  long clock=1704067200; // 01/01/2024 UTC
  string id="Google.Chrome";
  int calls=0;
  Func<string,string> fetch=key=>{calls++;return "120.0";};
  Func<Func<string,string>,CatalogSession> search=request=>new CatalogSession(false,()=>clock,request,Console.WriteLine);
  var missing=new CatalogSession(true,()=>clock,fetch,Console.WriteLine).Find(id);
  Assert(!missing.Usable&&missing.Version==""&&calls==0&&missing.Description.Contains("assente"),"C1 • cache assente in modalità locale, nessuna richiesta");
  var initial=search(fetch).Find(id);
  Assert(initial.Usable&&initial.Version=="120.0"&&initial.Description.Contains("WinGet")&&initial.Description.Contains("2024"),"C1 • versione da fonte datata");
  clock+=3599;
  var cached=search(fetch).Find(id);
  Assert(cached.Usable&&cached.Description.Contains("cache")&&calls==1,"C1 • riapertura entro un’ora senza richiesta");
  clock++;
  var fail=search(key=>{calls++;throw new IOException("HTTP 403");});
  var denied=fail.Find(id);fail.Find(id);
  Assert(!denied.Usable&&denied.Description.Contains("403")&&denied.Version=="120.0"&&calls==2,"C1 • 403 su cache scaduta, sola consultazione e richiesta unica");
  var chrome=new App{Id=id,Version="110.0",Arch="x86",Kind="exe",Name="Google Chrome"};
  bool review;
  Assert(PM.ApplicationOffer(chrome,new Policy(),null,fail,out review)==null&&review&&chrome.Status.Contains("403")&&chrome.Status.Contains("120.0"),
   "C1 • la versione consultabile non genera una proposta installabile");
  var packages=new[]{new Package{Id=id,Arch="x64",Version="122.0",Type="msi"}};
  Assert(PM.ApplicationOffer(chrome,new Policy(),packages,null,out review)==null&&!review&&chrome.Status.Contains("architettura")&&chrome.Status.Contains("122.0"),
   "C2 • ricerca in archivio spiega l’esclusione di una variante più recente");
  var file=Path.Combine(PM.Root,"Versioni04.json");
  var saved=File.ReadAllText(file);
  foreach(var error in new[]{"HTTP 429","rete non disponibile","risposta parziale"}){
   var stale=search(key=>{throw new IOException(error);}).Find(id);
   Assert(!stale.Usable&&stale.Description.Contains(error)&&stale.Description.Contains("non aggiornata")&&stale.Version=="120.0"&&File.ReadAllText(file)==saved,
    "C1 • "+error+", ultima copia datata conservata e non autorizzabile");
  }
  var quota=Path.Combine(PM.Root,"Quota04.json");
  PM.Put(quota,PM.Json(new ApiBudget{Remaining=0,Reset=clock+60}));
  var blocked=search(fetch).Find(id);
  Assert(!blocked.Usable&&blocked.Description.Contains("quota esaurita")&&blocked.Version=="120.0"&&calls==2,"C1 • quota esaurita senza interrogazione");
  clock+=60;
  Assert(search(fetch).Find(id).Usable&&calls==3,"C1 • ripresa alla scadenza con orologio controllato");
  var publicFile=Path.Combine(PM.CatalogDir,"Versioni.json");
  clock+=5;
  PM.Put(publicFile,PM.Json(new Dictionary<string,VersionNote>{{id,new VersionNote{Version="999.0",Time=clock}}}));
  var trusted=search(fetch).Find(id);
  Assert(trusted.Usable&&trusted.Version=="120.0"&&trusted.Description.Contains("cache")&&calls==3,
   "C1 • una copia portatile più recente non sostituisce la cache validata né consuma quota");
  PM.Put(file,"{}");
  var transport=new CatalogSession(true,()=>clock,fetch,Console.WriteLine).Find(id);
  Assert(!transport.Usable&&transport.Version=="999.0"&&transport.Description.Contains("portatile")&&calls==3,"C1 • copia portatile solo informativa dopo riapertura");
  string first=new string('a',40),second=new string('b',40);
  var folders=PM.Json(new[]{new{name="a",sha=first,type="dir"},new{name="b",sha=second,type="dir"}});
  Func<string,bool,string> tree=(sha,partial)=>PM.Json(new{sha=sha,truncated=partial,tree=new[]{
   new{type="blob",path=(sha==first?"A/App/1.2/A.App":"B/Tool/1.0/B.Tool")+".installer.yaml"}}});
  var index=Path.Combine(PM.CatalogDir,"Indice.txt");PM.Put(index,"Old.Tool");
  Reject(()=>PM.UpdateCatalogIndex("*",Console.WriteLine,url=>url.Contains("contents")?folders:url.Contains(first)?tree(first,false):tree(second,true)),
   "C1 • secondo gruppo WinGet troncato");
  Assert(File.ReadAllText(index)=="Old.Tool"&&!File.Exists(Path.Combine(PM.CatalogDir,"Gruppo-a.txt")),"C1 • nessun salvataggio anticipato di indice o cursore");
  Reject(()=>PM.UpdateCatalogIndex("*",Console.WriteLine,url=>url.Contains("contents")?folders:tree(first,false).TrimEnd('}')),
   "C1 • documento troncato anche se contiene un percorso valido");
  Assert(File.ReadAllText(index)=="Old.Tool","C1 • copia precedente leggibile dopo interruzione");
  PM.UpdateCatalogIndex("*",Console.WriteLine,url=>url.Contains("contents")?folders:tree(url.Contains(first)?first:second,false));
  Assert(PM.PublicIds().OrderBy(x=>x).SequenceEqual(new[]{"A.App","B.Tool","Old.Tool"}),"C1 • pubblicazione solo dopo entrambi i gruppi integri");
  PM.UpdateCatalogIndex("*",Console.WriteLine,url=>{if(!url.Contains("contents"))throw new Exception("gruppo riutilizzabile");return folders;});
  Assert(PM.PublicIds().Count==3,"C1 • riuso dei gruppi invariati");
  using(var dashboard=new Dashboard())dashboard.CheckCatalogView(Assert);
 }
}
public partial class Dashboard {
 internal void CheckCatalogView(Action<bool,string> check){
  if(!PM.Testing)throw new InvalidOperationException();
  ready=true;
  findCatalog.Text="Chrome";
  check(cat.Items.Count==1&&cat.Items[0].ToolTipText.Contains("2024")&&cat.Items[0].ToolTipText.Contains("WinGet")&&
   cat.Items[0].ToolTipText.Contains("non aggiornata"),"C1 • fonte, data e limiti della versione in catalogo");
  check(cat.Items[0].ToolTipText.Contains("Prima installazione"),"C2 • catalogo senza prodotto riconosciuto, sola preparazione");
  inventory.Add(new App{Id=PM.Reader64,Name="Adobe Acrobat Reader (64-bit)",Arch="x64",Version="24.1",Kind="exe"});
  findCatalog.Text="Adobe Acrobat Reader";
  var reader=cat.Items.Cast<System.Windows.Forms.ListViewItem>().Single(x=>x.SubItems[2].Text==PM.Reader64);
  check(reader.SubItems[1].Text.Contains("24.1")&&reader.SubItems[1].Text.Contains("x64"),"C2 • Reader x64 identificato senza attribuire la versione alla variante x86");
 }
}
}
