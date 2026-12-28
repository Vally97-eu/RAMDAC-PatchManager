using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace Ramdac {
public static partial class Tests {
 static int count;
 static void Assert(bool q,string title){if(!q)throw new Exception("TEST FALLITO: "+title);Console.WriteLine("OK "+title);count++;}
 static void Reject(Action a,string title){bool failed=false;try{a();}catch{failed=true;}Assert(failed,title);}
 // Caso consultabile anche da /esempio senza aprire la finestra operativa.
 public static Plan Sample(){
  PM.Check(PM.Testing&&PM.Root.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase),"Esempio riservato ai test");
  var sample=new Plan{Id=PM.NewId(),Host="SIMULAZIONE",OS="Server di prova",State="Completata"};
  sample.Live.Checked=true;
  var dir=PM.Folder(sample.Id);
  Directory.CreateDirectory(dir);
  var log=new Log(dir);
  log.Info("Sessione","La parola [ERRORE] in questo esempio è solo testo.");
  PM.Save(sample);
  PM.Put(PM.StateFile(sample,"finita"),sample.State);
  log.Report(sample);
  return sample;
 }
 static void BackupTests(){
  var now=new DateTime(2026,1,1,12,0,0,DateTimeKind.Utc);
  var plan=new Plan{Id=PM.NewId(),Start=now.Ticks+PM.Minute};
  PM.CheckBackupAt(plan,now.Ticks);
  var reading=new Backup{CheckTime=now,Note="Simulazione"};
  reading.Attach(plan);
  PM.CheckBackupAt(plan,now.Ticks);
  Directory.CreateDirectory(PM.Folder(plan.Id));PM.Save(plan);
  var resumed=PM.Read<Plan>(PM.Record(plan.Id));
  Assert(resumed.BackupCheckedUtc==now.Ticks,"W6 lettura persistita, riaperta senza rinnovo");
  Reject(()=>PM.CheckBackupAt(resumed,now.Ticks+30*PM.Minute),"W6 lettura scaduta al primo minuto escluso");
  Reject(()=>PM.CheckBackupAt(resumed,now.Ticks-1),"W6 orologio arretrato");
  reading.Stop=true;reading.Attach(plan);
  Reject(()=>PM.CheckBackupAt(plan,now.Ticks),"W6 esito negativo");
  Reject(()=>PM.CheckBackupAt(new Plan{BackupNote="nota precedente"},now.Ticks),"W6 nota storica non equivale a verifica");
  reading.Stop=false;reading.ValidUntil=now.Ticks+PM.Minute;reading.Attach(plan);
  Reject(()=>PM.CheckBackupAt(plan,plan.Start),"W6 scadenza della copia prima dei 30 minuti");
 }
 public static void RunAll(){
  PM.Testing=true;
  long t=DateTime.UtcNow.Ticks,m=PM.Minute;
  var j=new Plan{Id=PM.NewId(),Host="VM-TEST",OS="Windows Server SIMULATO",Start=t+2*m,Reboot=t+26*m,End=t+60*m};
  PM.Window(j,t);
  Assert(PM.OnTime(j.Start,j.Start),"Avvio esatto");
  Assert(!PM.OnTime(0,t),"Nessun riavvio senza orario");
  Assert(!PM.OnTime(j.Reboot,j.Reboot-1),"Mai anticipare");
  Assert(!PM.OnTime(j.Reboot,j.Reboot+m),"Orario scaduto");
  Assert(PM.Enough(j,t),"Margine sufficiente");
  Assert(!PM.Enough(j,t+17*m),"Blocco margine insufficiente");
  Reject(()=>PM.Window(j,j.Start),"Niente recupero tardivo");
  j.End=j.Reboot;Reject(()=>PM.Window(j,t),"Finestra troppo corta");
  Assert(PM.Ver("7.10")>PM.Ver("7.9.9"),"Confronto numerico");
  Assert(PM.Ver("24.09")==PM.Ver("24.9.0.0"),"Normalizzazione versioni");
  Reject(()=>PM.Ver("7.2-beta"),"No prerelease");
  Assert(!PM.Trusted("7zip.7zip",new Uri("http://7-zip.org/a/7z2409.exe"),false),"No HTTP");
  Assert(!PM.Trusted("7zip.7zip",new Uri("https://7-zip.org.evil.invalid/a/7z2409.exe"),false),"No domini simili");
  Assert(!PM.Trusted("7zip.7zip",new Uri("https://evil.invalid@7-zip.org/a/7z2409.exe"),false),"No credenziali URL");
  Assert(!PM.Trusted("7zip.7zip",new Uri("https://github.com/x/y/z"),true),"No progetti diversi");
  Assert(!PM.Trusted("7zip.7zip",new Uri("https://foo.invalid/7z.exe"),true),"No redirect esterno");
  Assert(!PM.Trusted("Google.Chrome",new Uri("https://dl.google.com:444/chrome/googlechromestandaloneenterprise64.msi"),false),"Porta non standard");
  string yaml="PackageIdentifier: 7zip.7zip\nPackageVersion: '24.09'\nInstallerType: exe\nInstallers:\n- Architecture: x86\n  InstallerUrl: https://7-zip.org/a/7z2409.exe\n  InstallerSha256: "+new string('A',64)+"\n- Architecture: x64\n  InstallerUrl: https://7-zip.org/a/7z2409-x64.exe\n  InstallerSha256: "+new string('B',64)+"\nManifestType: installer\n";
  var pkg=PM.FromYaml(yaml,"7zip.7zip","x64","24.09","exe");
  Assert(pkg.Hash==new string('B',64),"SHA corretto per architettura");
  Reject(()=>PM.FromYaml(yaml,"7zip.7zip","x64","24.08","exe"),"Versione errata");
  Reject(()=>PM.FromYaml(yaml.Replace("7-zip.org","test.invalid"),"7zip.7zip","x64","24.09","exe"),"URL sotto dominio diverso");
  Reject(()=>PM.FromYaml(yaml.Replace("InstallerSha256: ","InstallerSha256: X"),"7zip.7zip","x64","24.09","exe"),"Hash non valido");
  Reject(()=>PM.FromYaml(yaml,"7zip.7zip","x64","24.09","msi"),"Nessuna conversione MSI implicita");
  Reject(()=>PM.Folder(@"..\outside"),"No percorso esterno");
  Assert(PM.Classification("Windows Server 2019",true,true,false,true,false)=="Windows","Offerta server");
  Assert(PM.Classification("Security Update SQL Server 2019",true,true,false,true,false)=="SQL","SQL separato");
  foreach(string bad in new[]{"Preview","driver","Feature update","firmware","Exchange","SharePoint","anteprima","Office"})
   Assert(PM.Classification("Windows Server "+bad,true,true,false,true,false)=="Escluso","Filtro "+bad);
  Assert(PM.Classification("Windows Server",true,true,true,true,false)!="Windows","Facoltativo escluso");
  Assert(PM.Classification("Windows Server",true,true,false,false,false)!="Windows","EULA non accettata");
  Assert(PM.Classification("Windows Server",true,true,false,true,true)!="Windows","Nessun prompt SYSTEM");
  Assert(PM.Classification("Windows Server",false,true,false,true,false)!="Windows","Categoria non ammessa");
  var h=new HostInfo{Build=17763,Server=true};
  Assert(h.Write,"Server 2019 in profilo pilota");h.Hyper=true;Assert(!h.Write,"Hyper-V richiede consenso dedicato");h.Hyper=false;h.Cluster=true;Assert(!h.Write,"Blocco cluster");h.Cluster=false;h=LegacyHost(7601);Assert(h.Write,"L1 • Server 2008 R2 SP1 con desktop verificato");h.Build=20348;h.Server=false;Assert(!h.Write,"Blocco client");
  var a=new App{Name="7-Zip 24.09 (x64)",Vendor="Igor Pavlov",Version="24.09",Arch="x64"};PM.Identify(a);Assert(a.Id=="7zip.7zip","Inventario 7-Zip");
  var fox=new App{Name="Mozilla Firefox ESR (x64 it)",Version="140.1.0",Arch="x64",Vendor="Mozilla"};PM.Identify(fox);Assert(fox.Lang=="it"&&fox.Id.EndsWith(".ESR"),"Canale Firefox ESR italiano");
  var java=new App{Name="Java 8",Version="8.0"};PM.Identify(java);Assert(java.Id==""&&java.Status.Contains("manuale"),"Protezione Java");
  var r=new Policy();PM.Mark(r,"1.0",false);PM.Mark(r,"2.0",true);
  Assert(r.Good=="1.0"&&r.Hold,"Protezione ultima buona");
  r.Hold=false;Assert(PM.Blocked(r,"2.0")&&!PM.Blocked(r,"2.1"),"Ripresa senza riproporre versione esclusa");
  j.Apps.Add(new Choice{Before=a,Target=pkg});j.Changed.Add(a);
  Assert(PM.Parse<Plan>(PM.Json(j)).Apps[0].Target.Hash==pkg.Hash,"Salvataggio e ripresa piano");
  string dir=Path.Combine(Path.GetTempPath(),"RPM-Test-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);PM.Root=dir;
  var log=new Log(dir);log.Info("Sessione","Prova & <script> test");log.Warn("Software","Esempio avviso");
  j.State="Simulazione";log.Report(j);log.Report(j);
  string report=File.ReadAllText(Path.Combine(dir,"Report.html"));
  Assert(report.Contains("&lt;script&gt;")&&!report.Contains("<script>"),"Escape HTML");
  Assert(report.Contains("1 avvisi"),"Anomalia in evidenza");
  Assert(PM.Read<List<Entry>>(Path.Combine(dir,"Eventi.json")).Count==2,"Log JSON");
  Reject(()=>PM.VerifyFile(pkg,Path.Combine(dir,"Eventi.json")),"Pacchetto con contenuto errato");
  Assert(PM.Digest("abc")=="BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD","Impronta EULA");
  Reject(()=>new Settings{ReserveGB=3}.Validate(),"Riserva minima");
  Reject(()=>new Settings{WindowMinutes=5}.Validate(),"Limite finestra importata");
  Reject(()=>new Settings{Exclude=new[]{"Fake"}}.Validate(),"Profili arbitrari rifiutati");
  new Settings().Validate();Assert(PM.Prefs().ReserveGB==10,"Profilo predefinito");
  foreach(string id in PM.IDs)Assert(!PM.Trusted(id,new Uri("https://fake.invalid/setup.exe"),false),"Origine esclusa per "+id);
  Reject(()=>PM.Validate(new Package{Id="7zip.7zip",Arch="x86",Version="24.08",Type="exe",Url="https://7-zip.org/a/7z2409-x64.exe",Hash=new string('A',64)}),"Versione e file discordanti");
  using(var f=new Dashboard())f.VerifyConsents06(Assert);
  var path=Path.Combine(dir,"a.txt");PM.Put(path,"a");PM.Put(path,"b");Assert(File.ReadAllText(path)=="b","Sostituzione file di stato");
  using(PM.Lock())Reject(()=>{using(PM.Lock()){}}, "Esclusione manutenzioni simultanee");
  var control=new HostInfo{Build=14393,Server=true};
  Assert(control.Write,"Profilo 2016");control.Build=20348;Assert(control.Write,"Profilo 2022");
  var s=new Plan{Start=t+m*3,End=t+m*120,Reboot=0};PM.Window(s,t);
  Assert(!PM.Enough(s,s.End-9*m),"Fine senza riavvio controllata");
  var badApp=new App{Name="Google Chrome",Version="1.0",Vendor="Sconosciuto"};PM.Identify(badApp);Assert(badApp.Id=="","Nessun match per sola somiglianza");
  var p0=new Policy();PM.Mark(p0,"3.0",false);PM.Mark(p0,"3.0",true);Assert(p0.Good==""&&p0.Hold,"Revoca versione confermata");
  Assert(PM.Classification("Visual C++ Windows Server",true,true,false,true,false)=="Escluso","Runtime separato");
  V2();V3();V4();PortableTests();CatalogTests();V5();PlanTests();BackupTests();WindowsTests();
  OutcomeTests();ClosureTests();InventoryTests();GuideTests();LayoutTests();
  Assert(File.ReadAllText(PM.StateFile(Sample(),"Report.html")).Contains("0 errori"),"Esempio sintetico • INFO con marcatore nel testo");
  Assert(File.ReadAllText(PM.StateFile(Sample(),"Report.html")).Contains("Ramdac Patch Manager (RPM)"),"R1 nome visibile nel report");
  Console.WriteLine("SUPERATI: "+count);
 }
}}
