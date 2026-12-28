using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Ramdac {
 // Simula soltanto la superficie COM e la macchina. Esecuzione e salvataggi sono quelli del prodotto.
 sealed class SimOffer {
  public string Id,Title,Revision="1",EulaText="";
  public object Identity {get{return new {UpdateID=Id,RevisionNumber=Int32.Parse(Revision)};}}
  // I GUID di prova non sono una tabella di identificativi prodotto Microsoft.
  public string Product="Windows Server 2019";
  public string ProductId=Guid.NewGuid().ToString();
  public string ClassificationId="0fa1201d-4330-4fa8-8ae9-b877473b6441";
  public object[] Categories {get{return new object[]{
   new {Type="Product",Name=Product,CategoryID=ProductId},
   new {Type="UpdateClassification",Name="Security Updates",CategoryID=ClassificationId}};}}
  public bool? Manual=false;
  public bool Input=false,Denied=false;
  public bool? BrowseOnly {get{if(Denied)throw new UnauthorizedAccessException("Accesso negato");return Manual;}}
  public string[] KBArticleIDs;
  public bool AutoSelectOnWebSites=true,IsMandatory=false,IsDownloaded=true,EulaAccepted=true;
  public int Impact=0;
  public bool IsInstalled=false;
  public object InstallationBehavior {get{return new {CanRequestUserInput=Input,Impact=Impact};}}
  public string[] SupersededUpdateIDs=new string[0];
  public List<SimOffer> BundledUpdates=new List<SimOffer>();
  public void AcceptEula(){EulaAccepted=true;}
  public SimOffer(int id,string kb,string title){
   Id="00000000-0000-0000-0000-"+id.ToString("D12");Title=title;KBArticleIDs=new[]{kb};
   if(title.Contains("Defender"))Product="Microsoft Defender Antivirus";
   if(title.Contains("SQL Server"))Product="SQL Server 2019";
  }
  public Patch Selection(){
   return PM.Scan(new Log(null),new Dictionary<string,object>(),new SimWindows{Offers={this}}).Single();
  }
 }
 sealed partial class SimWindows : IWindowsAgent {
  public HostInfo Host=new HostInfo{Build=17763,Server=true,X64=true,Source="WUA simulato"};
  public HostInfo Context(){return Host;}
  public string SearchPhase {get{return "ricerca WUA";}}
  public string Services(){return "wuauserv=Running, BITS=Stopped, CryptSvc=Running (simulati)";}
  public int Downloads,Installs;
  public List<SimOffer> Offers=new List<SimOffer>();
  public List<SimOffer> Updates {get;set;}
  public List<string> Executed=new List<string>();
  public List<SimOffer> Installed=new List<SimOffer>();
  public int ScanCode=2,LocalCode=2;
  public Exception SearchFailure=null;
  public List<object> Warnings=new List<object>();
  public object Search(bool installed){
   if(SearchFailure!=null)throw SearchFailure;
   return new {ResultCode=installed?LocalCode:ScanCode,Updates=installed?Installed:Offers,Warnings=Warnings};
  }
  public object Collection(){return new List<SimOffer>();}
  public object Worker(bool install){return this;}
  public long Utc {get;set;}
  public Action BeforeEffect;
  public void Guard(Plan j){if(BeforeEffect!=null)BeforeEffect();}
  public bool ForceQuiet {get;set;}
  public bool AllowSourcePrompts {get;set;}
  public bool RebootRequiredBeforeInstallation=false,IsBusy=false,RebootRequired=false;
  public Action OnPoll;
  bool pending;
  public bool IsCompleted {get{
   if(OnPoll==null)return true;
   if(!pending){pending=true;return false;}
   pending=false;OnPoll();return true;
  }}
  public object GetProgress(){return new {PercentComplete=43,CurrentUpdateIndex=0};}
  public int ResultCode=2;
  public object BeginDownload(object a,object b,object c){Downloads++;return this;}
  public Action AfterDownload;
  public object EndDownload(object job){if(AfterDownload!=null)AfterDownload();return this;}
  public object BeginInstall(object a,object b,object c){
   Installs++;Executed.AddRange(Updates.Select(x=>x.Id));return this;
  }
  public bool Interrupt=false;
  public object EndInstall(object job){
   if(Interrupt)throw new IOException("Interruzione alla restituzione del risultato WUA");
   return this;
  }
  public string BadDownload="",BadInstall="";
  public object GetUpdateResult(int i){
   bool bad=Updates[i].Id==(Installs>0?BadInstall:BadDownload);
   return new {ResultCode=bad?4:2,HResult=bad?unchecked((int)0x80240017):0,RebootRequired=false};
  }
  public void CleanUp(){}
 }
 public static partial class Tests {
  static Plan WindowsPlan(params SimOffer[] items){
   PM.Check(PM.Testing&&PM.Root.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase),"Percorso simulazione");
   var j=new Plan{Id=PM.NewId(),Host="SIMULATO",State="In esecuzione",End=PM.Now+60*PM.Minute};
   j.Updates.AddRange(items.Select(x=>x.Selection()));
   Directory.CreateDirectory(PM.Folder(j.Id));PM.Start05(j);PM.Save(j);return j;
  }
  static void WindowsEvidence(){
   var old=new SimOffer(3,"100","Windows Server");
   var replaced=new SimOffer(4,"200","Windows Server");
   var replacer=new SimOffer(5,"201","Windows Server"){SupersededUpdateIDs=new[]{replaced.Id}};
   var missing=new SimOffer(6,"300","Windows Server");
   var revision=new SimOffer(7,"400","Windows Server");
   var terms=new SimOffer(8,"500","Windows Server"){EulaAccepted=false,EulaText="v1"};
   var title=new SimOffer(9,"600","Windows Server");
   var j=WindowsPlan(old,replaced,missing,revision,terms,title);
   old.IsInstalled=true;revision.Revision="2";terms.EulaText="v2";title.Title+="!";
   var agent=new SimWindows{Offers={replacer,revision,terms,title},Installed={old}};
   PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent);
   var rows=j.Windows06.Items;
   Assert(rows[0].Reason.Contains("Già installato")&&rows[1].Reason.Contains("Superato")&&rows[1].Reason.Contains(replacer.Id)
    &&rows[2].Reason.Contains("Non più offerto"),"W2 • prove di installazione, superamento e semplice assenza distinte");
   Assert(rows[3].Reason.Contains("revisione")&&rows[4].Reason.Contains("licenza")&&rows[5].Reason.Contains("titolo")
    &&!terms.EulaAccepted&&agent.Downloads+agent.Installs==0&&j.Live.Excluded==6,"W2 • revisione, EULA e titolo diversi, nessuna sostituzione");
  }
  static void WindowsProtection(){
   var d=new SimOffer(1,"2267602","Microsoft Defender Antivirus");
   var cu=new SimOffer(2,"5143582","Windows Server 2019"){EulaAccepted=false,EulaText="v1"};
   foreach(int code in new[]{3,4}){
    var j=WindowsPlan(d,cu);var agent=new SimWindows{Offers={cu},ScanCode=code};
    Reject(()=>PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent),"W3 • ricerca WUA "+code+" interrompe la fase");
    Assert(j.Live.NotRun==2&&j.Live.Excluded==0&&!cu.EulaAccepted&&agent.Downloads+agent.Installs==0&&
     PM.WindowsSummary(j).Contains("WUA "+code),"W3 • ricerca incompleta o fallita, nessuna deduzione o licenza");
   }
   foreach(bool mixed in new[]{false,true}){
    var j=WindowsPlan(d);var agent=new SimWindows();
    if(mixed){j.Apps.Add(new Choice());j.Live.Ok=1;j.InstallerRestart05=true;}
    PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent);
    Assert(agent.Downloads+agent.Installs==0&&j.Live.Excluded==1&&j.Live.Ok==(mixed?1:0)&&
     PM.RestartRequested(j,true)==mixed,"W3 • nessuna offerta residua, riavvio solo per lavoro svolto • app "+mixed);
   }
   foreach(bool reboot in new[]{false,true}){
    var j=WindowsPlan(d);j.Apps.Add(new Choice());j.Live.Total=2;
    var agent=new SimWindows();int calls=0;
    PM.ApplyApproved(j,new Log(PM.Folder(j.Id)),agent,(plan,log)=>{
     calls++;plan.Live.Ok++;plan.Changed.Add(new App{Name="Simulazione"});
     plan.Need=plan.InstallerRestart05=reboot;
    });
    PM.CompleteChecks(j);
    Assert(calls==1&&agent.Downloads+agent.Installs==0&&j.Live.Ok==1&&
     (reboot?j.Live.NotRun:j.Live.Excluded)==1&&PM.RestartRequested(j,false)==reboot,
     "W3 • applicazione eseguita una volta, fase Windows e riavvio coerenti • "+reboot);
   }
   var pending=WindowsPlan(cu);pending.Need=true;pending.Live.Ok=1;
   PM.CompleteChecks(pending);
   Assert(!pending.Live.Checked&&pending.Live.Overall<100,"W5 • riavvio manuale o ulteriore riavvio ancora necessario");
   var tick=new DateTime(2026,1,1,1,0,0,DateTimeKind.Utc);
   foreach(bool scheduled in new[]{false,true}){
    var j=WindowsPlan(d,cu);j.Deferred=scheduled;
    new Backup{CheckTime=tick,Note="prova"}.Attach(j);PM.CheckBackupAt(j,tick.AddMinutes(29).Ticks);
    j.Start=tick.AddMinutes(2).Ticks;
    PM.CheckPlannedBackup(j,scheduled,tick.Ticks);
    PM.Save(j);var restored=PM.Read<Plan>(PM.Record(j.Id));
    int calls=0;
    var agent=new SimWindows{Offers={cu},Utc=tick.AddMinutes(30).Ticks};
    var log=new Log(PM.Folder(j.Id));
    Reject(()=>PM.ApplyApproved(restored,log,agent,(plan,l)=>calls++),"W6 • avvio scaduto dopo riapertura • "+scheduled);
    Assert(calls+agent.Installs+agent.Downloads==0,"W6 • nessun installer avviato • "+scheduled);
    Reject(()=>PM.CheckAuthorization(restored,scheduled,agent.Utc,log),"W6 • conferma scaduta • "+scheduled);
    Assert(PM.Read<Plan>(PM.Record(j.Id)).State=="Non autorizzata"&&File.Exists(PM.StateFile(j,"Report.html")),
     "W6 • blocco persistito e report rileggibile • "+scheduled);
    restored.Start=agent.Utc;
    Reject(()=>PM.CheckPlannedBackup(restored,true,tick.Ticks),"W6 • coda oltre la scadenza respinta prima della registrazione");
    bool blocked=false;
    try{PM.Ready05(restored,new HostInfo(),log,agent.Utc);}
    catch(InvalidOperationException e){blocked=e.Message.Contains("Acronis");}
    Assert(blocked,"W6 • scadenza prima di un nuovo riavvio");
    Reject(()=>PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent),"W6 • scadenza Acronis con offerta assente, pianificato "+scheduled);
    Assert(j.Live.Excluded==1&&j.Live.NotRun==1&&agent.Downloads+agent.Installs==0&&!cu.EulaAccepted,
     "W6 • filtro non aggira il blocco prima della licenza");
   }
  }
  static void WindowsGuards(){
   var sql=new SimOffer(12,"100","SQL Server 2019"){EulaAccepted=false,EulaText="v1"};
   var only=new SimOffer(13,"101","Windows Server esclusivo"){Impact=2,EulaAccepted=false,EulaText="v1"};
   var chain=new SimOffer(14,"102","Windows Server catena"){EulaAccepted=false,EulaText="v1"};
   var good=new SimOffer(15,"103","Windows Server indipendente"){EulaAccepted=false,EulaText="v1"};
   var j=WindowsPlan(sql,only,chain,good);j.Updates[0].Group="SQL";
   chain.BundledUpdates.Add(new SimOffer(16,"104","Windows Server prerequisito"));
   var agent=new SimWindows{Offers={sql,only,chain,good}};
   PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent);
   Assert(agent.Executed.SequenceEqual(new[]{good.Id})&&good.EulaAccepted&&!sql.EulaAccepted&&!only.EulaAccepted&&!chain.EulaAccepted&&
    j.Windows06.Items[2].State==WindowsState.Uncertain,"W4 • SQL, esclusività e catena modificata filtrati prima della licenza");
   var gone=new SimOffer(1,"2267602","Microsoft Defender Antivirus");
   var change=new SimOffer(2,"5143582","Windows Server 2019");
   var other=new SimOffer(3,"100","Windows Server altro");
   j=WindowsPlan(gone,change,other);
   agent=new SimWindows{Offers={change,other},AfterDownload=()=>change.Revision="2"};
   PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent);
   Assert(agent.Executed.SequenceEqual(new[]{other.Id})&&j.Windows06.Items[1].Reason.Contains("revisione")&&
    j.Live.Excluded==2,"W4 • revisione cambiata durante download, installato solo l’indipendente");
   foreach(bool install in new[]{false,true}){
    j=WindowsPlan(gone,other);agent=new SimWindows{Offers={other}};
    if(install)agent.BadInstall=other.Id;else agent.BadDownload=other.Id;
    Reject(()=>PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent),"W4 • errore WUA intercettato, installazione "+install);
    Assert(j.Windows06.Items[1].State==WindowsState.Failed&&j.Windows06.Items[1].Reason.Contains("0x80240017")&&
     j.Live.Excluded==1&&j.Live.Failed==1&&agent.Installs==(install?1:0),"W4 • HRESULT attribuito al secondo elemento dopo esclusione");
   }
  }
  static void WindowsExternal(){
   var offer=new SimOffer(77,"5143582","Windows Server 2019");
   var plan=WindowsPlan(offer);
   var log=new Log(PM.Folder(plan.Id));
   var first=new SimWindows{Offers={offer},Interrupt=true};
   Reject(()=>PM.InstallWindows(plan,log,first),"R3-01 • interruzione prima della risposta WUA");
   // Un altro processo rende disponibile la stessa revisione. RPM non riceve un esito.
   for(int round=1;round<=2;round++){
    var external=new SimOffer(77,"5143582",offer.Title){IsInstalled=true};
    var machine=new SimWindows{Installed={external}};
    var saved=PM.Read<Plan>(PM.Record(plan.Id));
    PM.VerifyWindows(saved,log,machine,true);PM.Save(saved);
    var outcome=PM.ReadOutcome(saved);
    string counts="0 installati ora, 1 presente al recupero";
    string detail="Presente al recupero • KB5143582";
    Assert(saved.Live.Ok==0&&saved.Live.Remaining==0&&saved.Live.Counts().Contains("1 presente al recupero")&&
     outcome.Counts.Contains(counts)&&!PM.RestartRequested(saved,true),"R3-01 • presenza esterna senza successo RPM, lettura "+round);
    Assert(outcome.Events.Count(x=>x.Message.Contains(detail)&&x.Level=="AVVISO")==1&&
     !outcome.Events.Any(x=>x.Message.Contains("Installato ora")),"R3-01 • log senza attribuzione o duplicati "+round);
    string html=Log.ReportHtml(saved,outcome);
    Assert(html.Contains(counts)&&html.Contains(System.Net.WebUtility.HtmlEncode(detail)),"R3-01 • HTML "+round);
    using(var history=new System.Windows.Forms.ListView())
     Assert(Dashboard.AddHistoryRow(history,saved).SubItems[2].Text==outcome.Counts,"R3-01 • cronologia "+round);
    using(var dialog=PM.ResultDialog(saved)){
     dialog.Opacity=0;dialog.ShowInTaskbar=false;dialog.Show();
     Assert(dialog.Controls.OfType<System.Windows.Forms.Label>().Single().Text.Contains(counts)&&
      dialog.Controls.OfType<System.Windows.Forms.TextBox>().Single().Text.Contains(detail),"R3-01 • finestra "+round);
    }
    Reject(()=>PM.InstallWindows(saved,log,machine),"R3-01 • rilancio bloccato "+round);
    Assert(first.Installs==1&&machine.Installs+machine.Downloads==0,"R3-01 • nessuna seconda chiamata "+round);
   }
  }
  static void WindowsRecovery(){
   foreach(bool abrupt in new[]{false,true}){
    foreach(int evidence in new[]{1,2,0}){
     var gone=new SimOffer(1,"2267602","Microsoft Defender Antivirus");
     var cu=new SimOffer(2,"5143582","Windows Server 2019");
     var j=WindowsPlan(gone,cu);j.Deferred=true;
     j.Apps.Add(new Choice());j.Live.Ok=1;
     var log=new Log(PM.Folder(j.Id));
     var machine=new SimWindows{Offers={cu},Interrupt=abrupt,RebootRequired=true};
     if(abrupt)Reject(()=>PM.InstallWindows(j,log,machine),"W7 • interruzione dopo installer e prima del risultato finale");
     else PM.InstallWindows(j,log,machine);
     var saved=PM.Read<Plan>(PM.Record(j.Id));
     string scenario=(abrupt?"W7":"W5")+" • revisione locale "+evidence;
     Assert(saved.Windows06.Items[1].Attempted&&!saved.Windows06.Items[0].Attempted&&machine.Installs==1,
      scenario+" • solo cumulativo avviato, una sola chiamata persistita");
     var second=new SimWindows{Offers={gone}};
     if(evidence!=0){cu.Revision=evidence.ToString();cu.IsInstalled=true;second.Installed.Add(cu);}
     for(int round=0;round<2;round++){
      saved=PM.Read<Plan>(PM.Record(j.Id));
      PM.VerifyWindows(saved,log,second,abrupt);PM.Save(saved);
      Assert(saved.Live.Total==3&&saved.Live.Ok==(!abrupt&&evidence==1?2:1)&&saved.Live.PresentAtRecovery==(abrupt&&evidence==1?1:0)&&saved.Live.Uncertain==(evidence==1?0:1)&&
       saved.Live.Remaining==0&&saved.Live.Excluded==1&&saved.Windows06.Items[0].Reason=="Non più offerto"&&
       saved.Windows06.Items[1].State==(evidence!=1?WindowsState.Uncertain:abrupt?WindowsState.PresentAtRecovery:WindowsState.Installed),
       scenario+" • 3 selezioni, 3 esiti, lettura "+(round+1));
     }
     Reject(()=>PM.InstallWindows(saved,log,second),scenario+" • sessione già eseguita");
     Assert(second.Downloads+second.Installs==0&&machine.Installs==1,scenario+" • nessun secondo avvio");
     saved.Live.Checked=true;
     if(abrupt||evidence!=1)Assert(PM.CompletionState(saved,log,"Completata")==Outcome.Incomplete&&saved.Live.Overall<100,
      scenario+" • nessun successo completo senza conferma");
    }
   }
   var past=WindowsPlan();
   string legacy="{\"Id\":\""+past.Id+"\",\"State\":\"Completata\",\"Updates\":[{\"Key\":\"storico/1\",\"Name\":\"Storico alpha.2\"}],\"Live\":{\"Ok\":1,\"Total\":1,\"Checked\":true}}";
   PM.Put(PM.Record(past.Id),legacy);
   past=PM.Read<Plan>(PM.Record(past.Id));
   PM.VerifyWindows(past,new Log(PM.Folder(past.Id)),new SimWindows(),true);
   Assert(past.Live.Ok==1&&past.Windows06==null&&File.ReadAllText(PM.Record(past.Id))==legacy,
    "W5 • storico alpha.2 conservato senza ricostruire risultati assenti");
  }
  static void WindowsDrift(){
   var first=new SimOffer(31,"101","Windows Server A"){EulaAccepted=false,EulaText="A"};
   var second=new SimOffer(32,"102","Windows Server B"){EulaAccepted=false,EulaText="B"};
   var agent=new SimWindows{Offers={first,second},BeforeEffect=()=>second.EulaText="C"};
   var j=WindowsPlan(first,second);
   PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent);
   Assert(agent.Executed.SequenceEqual(new[]{first.Id})&&!second.EulaAccepted&&j.Live.Excluded==1,
    "W4 • condizioni mutate tra ricerca e consenso, nessuna accettazione implicita");
   agent=new SimWindows{Offers={first},Warnings={new {HResult=unchecked((int)0x80240017)}}};
   j=WindowsPlan(first);
   Reject(()=>PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent),"W3 • avvisi WUA bloccano anche una risposta apparentemente completa");
   Assert(agent.Downloads==0&&PM.WindowsSummary(j).Contains("80240017"),"W3 • codice WUA conservato");
   j=WindowsPlan(first,second);second.Impact=2;j.Updates[1].Exclusive=true;
   Assert(PM.WindowsPlanNote(j).Contains("esclusivo"),"W4 • esclusività visibile anche nell’anteprima");
  }
  static void WindowsCallbacks(){
   var d=new SimOffer(1,"2267602","Microsoft Defender Antivirus");
   var cu=new SimOffer(2,"5143582","Windows Server 2019");
   var j=WindowsPlan(d,cu);var agent=new SimWindows{Offers={cu},LocalCode=3};
   int pulses=0;
   agent.OnPoll=()=>{
    var state=PM.Read<Pulse05>(PM.StateFile(j,"Avanzamento.json"));
    Assert(state.Detail.Contains("1 di 1")&&state.Detail.Contains("KB5143582")&&state.Percent==43&&state.Overall==33,
     "W1 • callback "+state.Phase+" solo sul cumulativo, 43% WUA e 33% piano");
    pulses++;
   };
   var log=new Log(PM.Folder(j.Id));PM.InstallWindows(j,log,agent);
   Assert(pulses==2&&j.Live.Uncertain==1&&j.Live.Ok==1&&PM.WindowsSummary(j).Contains("WUA 3"),
    "W2 • inventario locale incompleto lascia Defender da verificare");
   Assert(PM.ReadOutcome(j).Counts.Contains("1 da verificare"),"W1 • contatori disponibili anche nella riga cronologia");
  }
  public static void WindowsTests(){
   var defender=new SimOffer(1,"2267602","Microsoft Defender Antivirus");
   var cu=new SimOffer(2,"5143582","Windows Server 2019");
   var j=WindowsPlan(defender,cu);
   var agent=new SimWindows{Offers={cu}};
   PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent);
   Assert(agent.Executed.SequenceEqual(new[]{cu.Id})&&j.Live.Ok==1,"W1 • Defender assente, cumulativo KB5143582 eseguito");
   var third=new SimOffer(11,"888","Windows Server altro");
   foreach(var order in new[]{new[]{cu,defender},new[]{cu,defender,third}}){
    j=WindowsPlan(order);agent=new SimWindows{Offers={third,cu}};
    string approval=PM.Json(j.Updates);
    PM.InstallWindows(j,new Log(PM.Folder(j.Id)),agent);
    var saved=PM.Read<Plan>(PM.Record(j.Id));
    Assert(agent.Executed.SequenceEqual(order.Where(p=>p!=defender).Select(p=>p.Id))&&saved.Live.Excluded==1&&
     saved.Live.Ok==order.Length-1&&saved.Live.Remaining==0&&PM.Json(saved.Updates)==approval,"W1 • piano intatto e indici effettivi, esclusione centrale o finale");
    string html=Log.ReportHtml(saved,PM.ReadOutcome(saved));
    foreach(var item in saved.Windows06.Items){
     string label=item.Describe(saved);
     Assert(PM.Status05(saved).Contains(label)&&html.Contains(System.Net.WebUtility.HtmlEncode(label))&&
      PM.ReadOutcome(saved).Events.Any(x=>x.Message==label),"W1 • "+saved.Updates[item.Position].KB+" in riepilogo, cronologia, log e HTML");
    }
   }
   WindowsEvidence();WindowsProtection();WindowsGuards();WindowsDrift();WindowsExternal();WindowsRecovery();WindowsCallbacks();
  }
 }
}
