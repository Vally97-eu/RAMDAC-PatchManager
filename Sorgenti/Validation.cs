using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace Ramdac {
public static partial class Tests {
 static App TestApp(string name,string ver,string vendor,string arch){
  var a=new App{Name=name,Version=ver,Vendor=vendor,Arch=arch};PM.Identify(a);return a;
 }
 static void V2(){
  foreach(var w in new[]{new System.Drawing.Rectangle(0,0,1024,728),new System.Drawing.Rectangle(-800,40,800,550),new System.Drawing.Rectangle(0,0,1920,1040)}){
   var b=Dashboard.FitBounds(w,new System.Drawing.Size(1130,760));
   Assert(w.Contains(b)&&b.Width>=760&&b.Height>=490,"Finestra entro l’area di lavoro "+w.Width);
  }
  var displayAcl=PM.DisplayAccess("S-1-5-21-145-230-330-545");
  Assert(displayAcl.AreAccessRulesProtected,"Accesso alle copie dei log senza ereditare le ACL degli originali");
  var testIdentities=displayAcl.GetAccessRules(true,false,typeof(System.Security.Principal.SecurityIdentifier)).Cast<System.Security.AccessControl.FileSystemAccessRule>().ToArray();
  Assert(testIdentities.Length==3&&testIdentities.Any(x=>x.IdentityReference.Value=="S-1-5-21-145-230-330-545"&&(x.FileSystemRights&System.Security.AccessControl.FileSystemRights.ReadData)!=0),"Lettura esplicita per l’operatore oltre a SYSTEM e amministratori");
  var samplePlan=new Plan{Host=Environment.MachineName,Id="20261222-124623-abcd1234"};
  Assert(PM.ReportDir(samplePlan)==Path.Combine(Path.GetDirectoryName(PM.Exe),"Report",samplePlan.Host,samplePlan.Id),"Percorso report accanto all’eseguibile");
  samplePlan.Id="..";
  Reject(()=>PM.ReportDir(samplePlan),"Rifiuta risalita di percorso report");
  samplePlan.Host="SERVER-ESTERNO";samplePlan.Id="20261222-124623-abcd1234";
  Reject(()=>PM.ReportDir(samplePlan),"Rifiuta report di altro server");
  using(var ui=new Dashboard()){
   var testTabs=ui.Controls.OfType<System.Windows.Forms.TabControl>().Single();
   Assert(testTabs.TabPages.Cast<System.Windows.Forms.TabPage>().Any(tab=>tab.Text=="Server"),"Sezione Server senza avviare l’inventario");
   Assert(new[]{"Storico WU","Catalogo"}.All(name=>testTabs.TabPages.Cast<System.Windows.Forms.TabPage>().Any(tab=>tab.Text==name)),"Schede diagnostica e catalogo");
  }
  Assert(!PM.InstallSpace(7,10),"DSSRV01 7 GB rifiutati");
  Assert(!PM.InstallSpace(9,10),"9 GB rifiutati");
  Assert(PM.InstallSpace(10,10),"10 GB ammessi");
  Assert(!PM.InstallSpace(100,9),"Minimo non riducibile sotto 10");
  Assert(!PM.InstallSpace(12,15),"Riserva personalizzata");
  Assert(PM.InstallSpace(45,10),"DSSRV05 45 GB ammessi");
  Assert(PM.Budget(209*PM.GiB,0,false,10)>0,"DSSRV01 E: consente il download");
  Reject(()=>PM.Budget(8*PM.GiB,0,true,10),"DSSRV01 C: cache bloccata");
  Reject(()=>PM.Budget(100*PM.GiB,5*PM.GiB,false,10),"Cache piena distinta dal disco");
  Assert(PM.Budget(10*PM.GiB+5000000,0,true,10)==5000000,"Download ridotto entro il limite");
  Assert(PM.Budget(3*PM.GiB,0,false,10)>0,"Archivio su altro volume");
  long t=DateTime.UtcNow.Ticks;var j=new Plan{Start=t,End=t+60*PM.Minute,Reboot=t+40*PM.Minute,Role=3};
  Assert(PM.MayStart(j,t+4*PM.Minute),"Tolleranza avvio 4 minuti");
  Assert(!PM.MayStart(j,t+5*PM.Minute),"Scadenza 5 minuti");
  Assert(!PM.MayStart(j,t-1),"No avvio anticipato");
  Assert(!PM.OnTime(j.Reboot,j.Reboot+PM.Minute),"Nessuna deroga al minuto di riavvio");
  Assert(PM.Enough(j,t+29*PM.Minute),"Sole app • margine 11 minuti");
  j.Updates.Add(new Patch());Assert(!PM.Enough(j,t+29*PM.Minute),"Windows • margine 11 minuti insufficiente");
  Reject(()=>new Settings{StartToleranceMinutes=16}.Validate(),"Massimo ritardo ammesso");
  Reject(()=>new Settings{StartToleranceMinutes=0}.Validate(),"Avvio almeno un minuto");
  Assert(!PM.BlocksSession(4,2,true),"Sessione RDP disconnessa con deroga");
  Assert(PM.BlocksSession(4,2,false),"Sessione RDP disconnessa standard");
  Assert(PM.BlocksSession(4,0,true),"Console disconnessa bloccante");
  Assert(PM.BlocksSession(4,-1,true),"Protocollo ignoto bloccante");
  Assert(PM.BlocksSession(0,2,true),"Utente RDP attivo sempre bloccante");
  var h=new HostInfo{Build=14393,Server=true,Role=4};
  Assert(!PM.CanReboot(j,h),"Ruolo cambiato");
  j.Role=4;Assert(!PM.CanReboot(j,h),"DC senza consenso");
  j.PermitDC=true;Assert(!PM.CanReboot(j,h),"Servizi DC assenti");
  h.Running.AddRange(new[]{"NTDS","Netlogon","DFSR"});Assert(!PM.CanReboot(j,h),"Condivisioni DC assenti");
  h.Shares.AddRange(new[]{"SYSVOL","NETLOGON"});Assert(PM.CanReboot(j,h),"Prerequisiti DC locali presenti");
  j.IgnoreDisconnected=true;Assert(!PM.CanReboot(j,h),"Deroga RDP vietata al DC");
  j.IgnoreDisconnected=false;h.Hyper=true;Assert(!PM.CanReboot(j,h),"Hyper-V senza consenso dedicato");
  h.Hyper=false;h.Cluster=true;Assert(!PM.CanReboot(j,h),"Nodi cluster esclusi");
  Assert(TestApp("Mozilla Firefox 73.0.1 (x64 it)","73.0.1","Mozilla","x64").Id=="Mozilla.Firefox","DSSRV05 Firefox con versione");
  Assert(TestApp("Mozilla Firefox (x64 it)","94.0.1","Mozilla","x64").Id=="Mozilla.Firefox","DSSRV01 Firefox senza versione");
  Assert(TestApp("Notepad++ (64-bit x64)","8.2.1","Notepad++ Team","x64").Id=="Notepad++.Notepad++","DSSRV05 Notepad++");
  Assert(TestApp("Mozilla Firefox 73.0.1 (x64 it)","73.0.1","Mozilla","x86").Id=="","Architettura errata");
  Assert(TestApp("Adobe Acrobat Reader - Italiano","26.003.22110","Adobe Systems Incorporated","x86").Id==PM.Reader32,"Reader italiano x86");
  Assert(TestApp("Adobe Acrobat Pro","26.003.22110","Adobe Inc.","x64").Id=="","No conversione Acrobat Pro");
  Assert(TestApp("Java 8 Update 503 (64-bit)","8.0.5030.1","Oracle Corporation","x64").Id==PM.Java,"DSSRV01 JRE");
  Assert(TestApp("Java 8 Update 471","8.0.4710.9","Oracle Corporation","x86").Id==PM.Java,"DSSRV05 JRE");
  Assert(TestApp("Java 8 Update 471","8.0.4710.9","Altro","x86").Id=="","JRE editore errato");
  Assert(TestApp("VMware Tools","10.2.0.7253323","VMware, Inc.","x64").Id==PM.VM,"VMware riconosciuto");
  Assert(TestApp("PDFCreator","3.5.0","pdfforge GmbH","x64").Id==PM.PDF,"PDFCreator");
  Assert(TestApp("Acronis Cyber Protect","26.11.43641","Acronis","x64").Id=="","Agente Acronis protetto");
  Assert(TestApp("SAP Business One Client (64-bit)","10.0","SAP","x64").Id=="","SAP mai automatico");
  Assert(PM.Hint("SAP Business One Client (64-bit)")=="x64","Hint SAP nome corretto");
  Assert(PM.Hint("Notepad++ (64-bit x64)")=="x64","Hint binario Notepad");
  Assert(PM.Hint("Prodotto x64 x86")=="?","Architettura ambigua");
  using(var f=File.OpenRead(PM.Exe))Assert(PM.ReadArch(f)=="x64","Parsing PE x64 binario compilato");
  Assert(PM.Advanced(PM.Java)&&PM.Advanced(PM.VM)&&PM.Advanced(PM.Reader32),"Consenso separato software avanzati");
  Assert(PM.LocalVendor(PM.PDF)&&PM.LocalVendor(PM.VM),"Nessun URL esterno per installatori locali");
  Assert(PM.Trusted(PM.Java,new Uri("https://javadl.oracle.com/webapps/download/AutoDL?BundleId=1_2"),false),"Origine Java consentita");
  Reject(()=>PM.MoreValidation(new Package{Id=PM.Java,Arch="x86",Version="17.0"}),"Mai cambiare famiglia Oracle");
  Assert(PM.Trusted(PM.Reader32,new Uri("https://ardownload2.adobe.com/pub/adobe/reader/win/AcrobatDC/123/AcroRdrDC123_MUI.exe"),false),"Adobe Reader HTTPS");
  Assert(!PM.Trusted(PM.Reader32,new Uri("https://ardownload2.adobe.com/pub/adobe/acrobat/setup.exe"),false),"Acrobat non è Reader");
  Assert(!PM.Fits(PM.Reader32,"x64"),"Nessuna sostituzione Reader 32→64");
  Assert(PM.CatalogId("Microsoft.VCRedist.2015+.x64"),"ID manifest con +");
  Assert(!PM.CatalogId("../App.Test")&&!PM.CatalogId("test.example/command"),"Associazioni senza traversal");
  Assert(PM.Paths("{\"path\": \"Test/Tool/1.2/Test.Tool.installer.yaml\"}").Single()=="Test.Tool","Parsing albero GitHub");
  Assert(PM.Suggest(new App{Name="WinDirStat 2.1",Vendor="WinDirStat"},new List<string>{"WinDirStat.WinDirStat"})=="WinDirStat.WinDirStat","Suggerimento locale");
  var row=new WEvent{Title="Aggiornamento Microsoft Defender -2267602 KB"};Assert(row.Defender,"Filtro Defender italiano");
  row.Title="Update KB2267602";Assert(row.Defender,"Filtro Defender inglese");
  row.Title="2026-12 Cumulative Update for Windows Server 2016 (KB5143581)";row.Result=1;row.Op=1;
  Assert(!row.Cumulative,"Esito 1 escluso dai cumulativi riusciti");
  row.Result=2;Assert(row.Cumulative,"Esito 2 ammesso");row.Op=2;Assert(!row.Cumulative,"Rimozione esclusa");
  row.Op=1;row.Title="Aggiornamento cumulativo .NET Framework per Windows Server 2019";Assert(!row.Cumulative,"Cumulativo .NET escluso");
  var d=new Diagnosis{Cbs=true,Wua=true,RegistryWU=true};Assert(d.Pending&&d.Lines().Any(x=>x.Contains("certezza")),"Nessuna KB inventata");
  d.Title.Add("KB5143581");Assert(d.Lines().Any(x=>x.Contains("KB5143581")),"DSSRV01 KB confermata");
  Assert(!new Diagnosis{Files=true}.Pending,"File pendenti non equivalenti a richiesta WUA");
  var now=new DateTime(2026,12,22,10,0,0,DateTimeKind.Utc);
  var sample=PM.Json(new {items=new[]{new {context=new {name="dc01.example.local",tenant_id="123",type="resource.machine"},aggregate=new {status="ok"},policies=new[]{new{type="policy.backup.machine",last_run="2026-12-22T01:00:00Z",last_success_run="2026-12-22T01:02:00Z"}}}}});
  Assert(!Backup.Analyze(sample,"DC01","123",24,now).Stop,"Backup recente sintetico");
  Assert(Backup.Analyze(sample,"DC01","123",2,now).Stop,"Backup oltre soglia");
  Assert(Backup.Analyze(sample.Replace("01:00:00Z","08:00:00Z"),"DC01","123",24,now).Stop,"Attività successiva non confermata");
  Assert(Backup.Analyze(sample.Replace("\"ok\"","\"critical\""),"DC01","123",24,now).Stop,"Stato critico");
  Reject(()=>Backup.Analyze(sample,"DC01","456",24,now),"Acronis tenant errato");
  Reject(()=>Backup.Analyze(sample,"DC02","123",24,now),"Acronis host errato");
  Assert(!Backup.ValidHost("cloud.acronis.com.evil.invalid")&&Backup.ValidHost("eu2-cloud.acronis.com"),"Acronis destinazione");
 }
}
}