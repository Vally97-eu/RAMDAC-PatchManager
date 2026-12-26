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
 }
}
}
