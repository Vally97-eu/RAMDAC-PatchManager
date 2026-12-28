using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Collections.Generic;
namespace Ramdac {
public partial class Dashboard {
 public void VerifyConsents06(Action<bool,string> check){
  if(!PM.Testing)throw new InvalidOperationException();
  foreach(var consent in new[]{restart,early05,rdp,dcAllow,hvAllow,good,backup}){
   check(consent.FindForm()==this&&!consent.Checked,"U03 • consenso presente e inizialmente disattivato • "+consent.Text);
  }
  check(!early05.Enabled&&!rdp.Enabled&&!dcAllow.Enabled&&!reboot.Enabled,
   "U03 • nessuna opzione di riavvio abilitata senza autorizzazione");
 }

 public void Verify03(Action<bool,string> check){
  if(!PM.Testing)throw new InvalidOperationException();
  // Inventario 0.5 indipendente dalla posizione delle sezioni e dall'ordine dei pulsanti.
  var expected=new[]{
   "server.info server.refresh server.reboot server.report server.acronis server.import server.export server.cancel",
   "windows.search windows.select windows.clear",
   "apps.online apps.local apps.select apps.clear apps.manage apps.details apps.holds",
   "plan.preview plan.now plan.schedule",
   "archive.select archive.download archive.update archive.details archive.export archive.import archive.verify archive.space archive.open archive.disk",
   "history.refresh history.summary history.open history.diagnostics history.review",
   "log.clear",
   "wu.history wu.reboot wu.latest",
   "catalog.add catalog.identify catalog.update catalog.link catalog.unlink catalog.check catalog.github"
  }.SelectMany(group=>group.Split(' ')).ToArray();
  check(expected.Distinct().Count()==47,"U03 • 47 identificativi distinti dal censimento 0.5");
  var commands=Inside(this).OfType<Button>().ToLookup(button=>button.Name);
  foreach(string id in expected){
   var matches=commands[id].ToArray();
   check(matches.Length==1&&matches[0].TabStop&&!String.IsNullOrWhiteSpace(matches[0].Text)
    &&!String.IsNullOrWhiteSpace(matches[0].AccessibleDescription),
    "U03 • comando univoco con tasto Tab e descrizione accessibile • "+id);
  }
  check(!cancelJob.Enabled,"Annullamento disattivato a riposo");
  check(!Inside(this).OfType<Button>().Any(b=>b.Text.StartsWith("Avanzati")||b.Text.StartsWith("Recupero")),"Nessun secondo elenco o recupero sempre visibile");
  var a=new App{Id=PM.Java,Name="Java 8 Update 471",Vendor="Oracle",Version="8.0.4710.9",Arch="x86",Kind="exe"};
  var b0=new App{Name="Non gestita",Vendor="Azienda",Arch="x64",Version="4.0"};
  inventory.Add(a);inventory.Add(b0);
  offers[a.Code]=new Package{Id=a.Id,Arch=a.Arch,Version="8.0.5130.4",Hash=new string('A',64),Type="exe",Url="https://javadl.oracle.com/webapps/download/AutoDL?BundleId=x"};
  DisplayApps();check(apps.Items.Count==2,"Inventario senza duplicati");
  onlyNew.Checked=true;check(apps.Items.Count==1,"Filtro aggiornamenti");
  check(apps.Items[0].SubItems[5].Text=="Con conferma","Java riconosciuto come profilo con conferma");
  findApp.Text="oracle";check(apps.Items.Count==1,"Ricerca per produttore");
  IntPtr handle=apps.Handle;check(handle!=IntPtr.Zero,"Griglia applicazioni caricata");
  apps.Items[0].Checked=true;
  findApp.Text="xyz";check(apps.Items.Count==0,"Filtro senza corrispondenze");
  check(picked.Contains(a)&&HiddenCount()==1,"Filtro conserva la selezione nascosta");
  ready=true;host=Tests.LegacyHost(17763);
  var sample=Draft(false);ready=false;
  check(sample.Apps.Count==1&&sample.Apps[0].Before!=a&&PM.Json(sample.Apps[0].Before)==PM.Json(a)&&Summary(sample).Contains("1 app selezionata nascosta"),"Anteprima esplicita la selezione nascosta");
  findApp.Clear();onlyNew.Checked=false;new RowOrder(apps).Select(3);
  check(apps.CheckedItems.Count==1&&apps.CheckedItems[0].Tag==a,"Ordinamento conserva la selezione");
  check(HiddenCount()==0,"Nessuna spunta nascosta dopo aver tolto il filtro");
  ShowCancel(new Plan{State="Attesa riavvio",Id="PROVA"});
  check(cancelJob.Enabled&&cancelWhy.Text.Contains("soltanto il riavvio"),"Annullamento del solo riavvio in attesa");
  ShowCancel(new Plan{State="In esecuzione",Id="PROVA"});
  check(!cancelJob.Enabled,"Impossibile annullare una installazione in corso");
  check(!fullRepo.Checked,"Archivio iniziale compatibile");
  ResetFind();inventory.Clear();offers.Clear();DisplayApps();
 }
}
public static partial class Tests {
 static void V3(){
  using(var f=new Dashboard())f.Verify03(Assert);
  string baseUrl="https://api.github.com/repos/microsoft/winget-pkgs/";
  foreach(string path in new[]{"contents/manifests","contents/manifests/","contents/manifests/a/Adobe","git/trees/"+new string('a',40)+"?recursive=1"})
   Assert(PM.Trusted("index",new Uri(baseUrl+path),true),"Indice autorizzato "+path);
  foreach(string path in new[]{"contents/manifests-test","contents","git/trees/main","git/trees/"+new string('a',40)+"?x=3"})
   Assert(!PM.Trusted("index",new Uri(baseUrl+path),false),"Indice rifiutato "+path);
  string url="https://ardownload2.adobe.com/pub/adobe/acrobat/win/AcrobatDC/2400220687/AcroRdrDCx642400220687_MUI.exe";
  Assert(PM.Trusted(PM.Reader64,new Uri(url),false),"Reader x64 nella directory Acrobat");
  Assert(!PM.Trusted(PM.Reader32,new Uri(url),false),"Reader x86 separato da x64");
  Assert(!PM.Trusted(PM.Reader64,new Uri(url.Replace("AcroRdrDCx64","AcrobatDCx64")),false),"Nessun installer Acrobat generico");
  string yaml="PackageIdentifier: "+PM.Reader64+"\nPackageVersion: 24.002.20687\nInstallers:\n  - Architecture: x64\n    InstallerUrl: "+url+"\n    InstallerSha256: "+new string('B',64)+"\n";
  Assert(PM.FromYaml(yaml,PM.Reader64,"x64","24.002.20687","exe").Url==url,"Lettura manifest Reader x64");
  Assert(RowOrder.Values("8.9.9","8.10.1",false)<0,"Ordinamento numerico crescente");
  Assert(RowOrder.Values("8.9.9","8.10.1",true)>0,"Ordinamento numerico decrescente");
  Assert(RowOrder.Values("","8.9.9",true)>0&&RowOrder.Values("—","1.2",false)>0,"Disponibilità vuote in fondo");
  var installed=new[]{new App{Id=PM.Java,Arch="x86",Kind="exe"},new App{Id="Mozilla.Firefox",Arch="x64",Kind="exe",Lang="it"}};
  Assert(Dashboard.CompatibleRow(installed,new App{Id=PM.Java,Arch="x86",Kind="exe"}),"Include Java x86 su host x64");
  Assert(!Dashboard.CompatibleRow(installed,new App{Id=PM.Java,Arch="x64",Kind="exe"}),"Esclude Java x64 estraneo");
  foreach(string l in new[]{"it","en-US"})foreach(string k in new[]{"exe","msi"})
   Assert(Dashboard.CompatibleRow(installed,new App{Id="Mozilla.Firefox",Arch="x64",Lang=l,Kind=k})==(l=="it"&&k=="exe"),"Filtro Firefox "+l+" "+k);
  long now=PM.Now;
  var j=new Plan{State="Pianificata",Start=now-PM.Minute,End=now+120*PM.Minute,Reboot=now+50*PM.Minute};
  Assert(!PM.CanClose(j,now),"Piano ancora valido");
  Assert(PM.CanClose(j,j.Start+5*PM.Minute),"Piano scaduto");
  j.State="Attesa riavvio";Assert(!PM.CanClose(j,now),"Riavvio in attesa");
  j.State="Riavvio richiesto";Assert(!PM.CanClose(j,j.Reboot+9*PM.Minute),"Attesa verifica boot");
  Assert(PM.CanClose(j,j.Reboot+11*PM.Minute),"Verifica boot scaduta");
  j.State="In esecuzione";Assert(PM.CanClose(j,now),"Intervento da verificare prima del recupero");
  j.State="Completata";Assert(!PM.CanClose(j,now),"Nessun recupero dopo completamento");
  var user=new SecurityIdentifier("S-1-5-21-99-22-11-1000");
  Assert(PM.SafeRule(new FileSystemAccessRule(user,FileSystemRights.ReadAndExecute,AccessControlType.Allow)),"Consenti lettura");
  Assert(!PM.SafeRule(new FileSystemAccessRule(user,FileSystemRights.Modify,AccessControlType.Allow)),"Nessuna scrittura estranea nel motore");
 }
}
}