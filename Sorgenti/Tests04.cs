using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
namespace Ramdac {
public static partial class Tests {
 static void V4(){
  Assert(PM.Testing&&PM.Root.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase),"Prove in ambiente isolato");
  var chrome=PM.Variants("Google Chrome");
  Assert(chrome.Count==2&&chrome.All(x=>x.Kind=="msi"),"Chrome unico prodotto per due MSI");
  Assert(PM.Variants("Adobe Acrobat Reader").Count==2,"Reader separa l’architettura");
  Assert(PM.Variants("Mozilla Firefox").Count==8,"Firefox stabile • varianti lingua e formato");
  Assert(PM.Variants("Mozilla Firefox ESR").All(x=>x.Id.EndsWith(".ESR")),"Firefox ESR separato");
  Assert(PM.Variants("VMware Tools").Count==0,"Nessun prelievo automatico di VMware");
  var a=new App{Id="Google.Chrome",Arch="x64",Kind="exe",Version="110.0"};
  Func<string,string,Package> make=(arch,v)=>new Package{Id=a.Id,Arch=arch,Version=v,Type="msi",Hash=new string('A',64),Url="https://dl.google.com/dl/chrome/install/googlechromestandaloneenterprise"+(arch=="x64"?"64":"")+".msi"};
  var files=new List<Package>{make("x86","180.0"),make("x64","149.0"),make("x64","150.0"),make("x64","148.0"),make("x64","110.0"),make("x64","111.0")};
  Assert(PM.MatchLocal(a,files,"").Version=="150.0","Chrome machine • EXE verso MSI compatibile");
  Assert(PM.MatchLocal(a,files,"148.0").Arch=="x64","Copie precedenti corrette");
  Assert(PM.MatchLocal(a,files.Take(1),"")==null,"Non propone x86 al posto di x64");
  var conflict=make("x64","150.0");conflict.Hash=new string('B',64);
  Reject(()=>PM.MatchLocal(a,files.Concat(new[]{conflict}),""),"Blocca due hash per una versione");
  var policies=new Dictionary<string,Policy>();policies.Add(a.Code,new Policy{Good="148.0"});
  Assert(PM.Obsolete(files,policies,new List<App>{a}).Single().Version=="111.0","Preserva ultime due, installata e confermata");
  // Indice storico 0.4 senza installer. La pubblicazione corrente richiede file verificati.
  Directory.CreateDirectory(PM.Portable);PM.Put(PM.ListPath,PM.Json(files));string hash=PM.IndexHash();
  PM.Put(Path.Combine(PM.Root,"Indice04.sha256"),hash);
  Assert(PM.PortableList().Count==files.Count,"Indice persistente accanto all’eseguibile simulato");
  Reject(()=>PM.Manifest(PM.ListPath,new string('B',64)),"Importazione con impronta errata respinta");
  File.AppendAllText(PM.ListPath," ");
  Reject(()=>PM.PortableList(),"Indice modificato non riconosciuto");
  PM.Put(PM.ListPath,PM.Json(files));Assert(PM.IndexHash()==hash,"Riscontro SHA-256 dopo ricopia");
  var source=PM.SourcePath(files.First());PM.Put(source,"dati sintetici");
  Reject(()=>PM.VerifyFile(files.First(),source),"Installer alterato respinto prima dell’esecuzione");
  var q=new ApiBudget();long t=ApiBudget.Seconds();
  q.Apply("0","60",(t+120).ToString(),"",403,t);
  Assert(q.Blocked(t)&&!q.Blocked(t+121),"Pausa e ripresa alla scadenza GitHub");
  Assert(q.Describe(t).Contains("quota esaurita"),"Messaggio specifico quota");
  q=new ApiBudget();q.Apply(null,null,null,null,403,t);
  Assert(!q.Blocked(t)&&PM.HttpHint(403).Contains("proxy"),"403 generico senza diagnosi inventata");
  q.Apply("5","60",(t+100).ToString(),"55",429,t);
  Assert(q.Blocked(t)&&!q.Blocked(t+56),"Attesa Retry-After");
  PM.OfflineApps=true;Reject(()=>PM.Latest("Google.Chrome"),"Ricerca disattivata offline");
  PM.Put(Path.Combine(PM.Root,"Versioni04.json"),PM.Json(new Dictionary<string,VersionNote>{{"Google.Chrome",new VersionNote{Version="150.0",Time=t}}}));
  Assert(PM.Latest("Google.Chrome")=="150.0","Lettura della versione dalla cache");
  PM.OfflineApps=false;
  var test=new App{Name="Notepad++",Vendor="Notepad++"};
  Assert(PM.StrongMatch(test,new List<string>{"Notepad++.Notepad++"})=="Notepad++.Notepad++","Nome ed editore univoci");
  Assert(PM.StrongMatch(test,new List<string>{"Notepad++.Notepad++","Notepad++.Test.Notepad++"})=="","Abbinamento ambiguo non automatico");
  Assert(PM.StrongMatch(test,new List<string>{"Other.Notepad++"})=="","Editore diverso rifiutato");
  Assert(PM.Meaning(unchecked((int)0x8024001E)).Contains("arresto"),"Diagnosi Windows Update interrotto");
  Assert(PM.Meaning(123)=="","Nessuna attribuzione per errore sconosciuto");
  var w=new WEvent{When=DateTime.Now,Key="aggiornamento",Result=4,Op=1};
  var later=new WEvent{When=w.When.AddMinutes(2),Key=w.Key,Result=2,Op=1};
  Assert(PM.Later(w,new[]{later}).Contains("riuscita"),"Riconoscimento successo successivo");
  later.Op=2;Assert(PM.Later(w,new[]{later}).Contains("Nessun"),"Una rimozione non è una installazione");
  Assert(PM.InstallerHint("msi",1618).Contains("in corso"),"Diagnosi MSI");
  var sample=PM.Json(new {items=new[]{new {context=new {name="srv",tenant_id="123",type="resource.machine"},aggregate=new {status="critical"},policies=new[]{new{type="policy.backup.machine",last_run="2026-12-22T01:00:00Z",last_success_run="2026-12-20T01:02:00Z"}}}}});
  var backup=Backup.Analyze(sample,"srv","123",24,new DateTime(2026,12,22,10,0,0,DateTimeKind.Utc));
  Assert(backup.Stop&&backup.Note.Contains("oltre la soglia")&&backup.Note.Contains("tentativo successivo"),"Acronis distingue motivi di stop e copia vecchia");
  using(var f=new Dashboard())f.Verify04(Assert);
 }
}
public partial class Dashboard {
 public void Verify04(Action<bool,string> check){
  if(!PM.Testing)throw new InvalidOperationException();
  Directory.CreateDirectory(PM.Repo);ready=true;inventory=PM.Variants("Google Chrome").Take(1).ToList();
  FillRepo();check(repo.Items.Count==1,"Una sola riga Chrome in archivio");
  fullRepo.Checked=true;check(repo.Items.Count>10,"Archivio esteso anche per altri server");
  RenderCatalog();check(cat.Items.Count>10,"Profili disponibili senza installazioni corrispondenti");
  findCatalog.Text="Chrome";check(cat.Items.Count==1,"Filtro catalogo");
  offline.Checked=true;check(PM.OfflineApps&&Inside(tabs).OfType<Button>().Where(b=>b.Text=="Cerca online").All(b=>!b.Enabled),"Comandi online disabilitati");
  offline.Checked=false;check(!PM.OfflineApps,"Uscita da modalità locale");
 }
}
}