using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.IO.Compression;
using System.Net;
using System.Text;
using Microsoft.Win32;

namespace Ramdac {
public static partial class PM {
 [STAThread]public static int Main(string[] args){
  try{
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   ServicePointManager.CheckCertificateRevocationList=true;
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(args.Length==1&&args[0]=="/anteprima"){
    Testing=true;Root=Path.Combine(Path.GetTempPath(),"RPM-Test-"+Guid.NewGuid().ToString("N"));
    Application.Run(new Dashboard(true));return 0;
   }
   if(args.Length==1&&args[0]=="/esempio"){Testing=true;Root=Path.Combine(Path.GetTempPath(),"RPM-Test-"+Guid.NewGuid().ToString("N"));Results(Tests.Sample());return 0;}
   if(args.Length==1&&args[0]=="/test"){Tests.RunAll();return 0;}
   if(args.Length==1&&args[0]=="/audit"){Init();Audit();return 0;}
   if(args.Length==2&&new[]{"/run","/boot","/show"}.Contains(args[0])){if(args[0]=="/run")Task.Run(()=>Worker(args[0],args[1])).GetAwaiter().GetResult();else Worker(args[0],args[1]);return 0;}
   if(args.Length!=0)return 2;
   Application.ThreadException+=(s,e)=>MessageBox.Show(Err(e.Exception),"Ramdac Patch Manager • Operazione interrotta",MessageBoxButtons.OK,MessageBoxIcon.Error);
   Application.Run(new Dashboard());return 0;
  }catch(Exception e){
   if(args.Length==0)MessageBox.Show(Err(e),"Ramdac Patch Manager");
   else Console.Error.WriteLine(e.ToString());return 1;
  }
 }
 public static void Audit(){
  var j=new Plan{Id=NewId(),Host=Environment.MachineName,User=Sid,State="Analisi"};
  Directory.CreateDirectory(Folder(j.Id));var l=new Log(Folder(j.Id));
  try{
   var h=Inspect();j.OS=h.Name;j.Boot=h.Boot;j.Need=h.Reboot;j.Source=h.Source;
   l.Info("Controlli",h.Summary()+" "+h.Source);
   foreach(var a in Inventory())l.Info("Software",a.Name+" "+a.Version+" "+a.Arch+" • "+a.Status);
   DiagnosticReport(l);Scan(l,new Dictionary<string,object>());
  }catch(Exception e){l.Error("Sessione",e);j.State="Analisi incompleta";throw;}
  finally{Save(j);l.Report(j);}
 }
 public static void OpenFile(string file){Plain(file);Process.Start(new ProcessStartInfo(file){UseShellExecute=true});}
 public static bool Results(Plan j){
  using(var f=ResultDialog(j))return f.ShowDialog()==DialogResult.OK;
 }
 public static Form ResultDialog(Plan j){
  var result=ReadOutcome(j);
  var notes=new List<string>(result.Diagnostics);
  if(result.State!=j.State)notes.Add("Stato salvato nel piano: "+j.State);
  string export=StateFile(j,"Esportazione.txt");
  try{
   if(File.Exists(export)){Plain(Folder(j.Id));Plain(export);notes.Add("Esportazione • "+File.ReadAllText(export));}
  }catch(Exception e){notes.Add("Diagnostica dell’esportazione non leggibile. "+Err(e));}

  var f=new Layout06{Text="Ramdac Patch Manager | Risultato della manutenzione",StartPosition=FormStartPosition.CenterScreen,
   Size=new Size(850,580),Font=new Font("Segoe UI",10)};
  var b=Dashboard.Bar();b.Dock=DockStyle.Bottom;
  var top=new Label{Dock=DockStyle.Top,Height=78,Padding=new Padding(10,8,0,0),AutoEllipsis=true,
   ForeColor=Color.White,UseMnemonic=false,
   BackColor=result.Severity==Severity.Error?Color.Maroon:result.Severity==Severity.Warning?Color.SaddleBrown:Color.Teal,
   Text=result.State+"    /    "+result.Counts+(notes.Count==0?"":"    •    Leggi le note")+"\r\n"+
    j.Host+"    /    "+j.Id+"\r\nApplicazioni aggiornate: "+j.Changed.Count+"    |    Patch: "+j.Updates.Count+
    "    |    Riavvio richiesto: "+(j.Need?"sì":"non rilevato")};
  var box=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,
   BackColor=Color.White,AccessibleName="Dettagli della sessione"};
  string heading=String.Join("\r\n",notes.Concat(new[]{Status05(j)}).Where(x=>!String.IsNullOrEmpty(x)));
  Action<bool> display=only=>{
   var lines=(only?result.Anomalies:result.Events).Select(FormatEntry);
   box.Text=(heading==""?"":heading+"\r\n\r\n")+String.Join("\r\n",lines.DefaultIfEmpty(
    only?"Nessuna anomalia tra gli eventi leggibili.":"Nessun evento leggibile."));
  };
  display(false);
  Dashboard.ButtonFor(b,"Solo anomalie",()=>display(true));
  Dashboard.ButtonFor(b,"Tutto",()=>display(false));
  if(!Testing&&!Path.GetDirectoryName(Exe).Equals(Root,StringComparison.OrdinalIgnoreCase))
   Dashboard.ButtonFor(b,"Report HTML",()=>OpenFile(Path.Combine(CopyForReader(j,result),"Report.html")));
  Dashboard.ButtonFor(b,"Conferma lettura",()=>{f.DialogResult=DialogResult.OK;f.Close();});
  f.Controls.Add(box);f.Controls.Add(top);f.Controls.Add(b);
  return f;
 }
}
public partial class Dashboard:Form {
 static Color Navy=Color.FromArgb(21,46,66),Teal=Color.FromArgb(0,104,99);
 public static FlowLayoutPanel Bar(){return new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Top,Padding=new Padding(6),BackColor=Color.FromArgb(231,239,243),WrapContents=true};}
 public static Button ButtonFor(Control c,string label,Action action){
  var b=new Button{Text=label,UseVisualStyleBackColor=false,AutoSize=true,FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Teal,Height=34,Padding=new Padding(6,1,6,1),Cursor=Cursors.Hand};
  // In tema classico il testo disabilitato usa un colore di sistema su fondo chiaro.
  Color enabledColor=b.BackColor;
  b.EnabledChanged+=(s,e)=>{
   if(!b.Enabled){enabledColor=b.BackColor;b.BackColor=SystemColors.Control;}
   else b.BackColor=enabledColor;
  };
  b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>{try{action();}catch(Exception x){if(PM.Testing&&b.FindForm() is Dashboard&&((Dashboard)b.FindForm()).testWindow06)throw;Error(x);}};c.Controls.Add(b);return b;
 }
 public static void Error(Exception e){MessageBox.Show(PM.Err(e),"Ramdac Patch Manager • Verifica richiesta",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 public static bool Ask(string text){return MessageBox.Show(text,"Ramdac Patch Manager • Conferma",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
 public static void Info(string text){MessageBox.Show(text,"Ramdac Patch Manager",MessageBoxButtons.OK,MessageBoxIcon.Information);}
 public static ListView Grid(bool checks,params string[] cols){
  var l=new ListView{ShowItemToolTips=true,View=View.Details,FullRowSelect=true,GridLines=false,Dock=DockStyle.Fill,CheckBoxes=checks,HideSelection=false,MultiSelect=false,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",10)};
  foreach(var col in cols){var a=col.Split(':');l.Columns.Add(a[0],Int32.Parse(a[1]));}
  Sortable(l);Layout06.AdaptGrid(l);return l;
 }
 public static ListViewItem Row(ListView l,object obj,params string[] items){
  var it=new ListViewItem(items){ToolTipText=String.Join(" • ",items.Where(x=>!String.IsNullOrEmpty(x))),Tag=obj,BackColor=l.Items.Count%2==1?Color.FromArgb(242,247,249):Color.White};l.Items.Add(it);return it;
 }
 readonly Panel tabs=new Panel{Dock=DockStyle.Fill,Visible=false};
 Label head=new Label{Dock=DockStyle.Top,Height=64,BackColor=Navy,ForeColor=Color.White,Padding=new Padding(16,8,0,0),Font=new Font("Segoe UI",11)};
 Label status=new Label{Dock=DockStyle.Bottom,AutoEllipsis=true,Height=29,Padding=new Padding(10,4,0,0),BackColor=Navy,ForeColor=Color.White};
 ListView apps=Grid(true,"Applicazione:215","Installata:115","Arch.:62","Disponibile:118","Esito:157","Modalità:145","Produttore:151","Fonte arch.:150");
 ListView patches=Grid(true,"Aggiornamento:540","KB:135","Classificazione / motivo:325");
 ListView history=Grid(false,"Sessione:255","Stato:210","Registro:165","Sistema:360","Conferma app:145");
 ListView repo=Grid(true,"Prodotto:244","Versione portatile:169","Copie portatili:132","Cache server:125","Per questo server:250");
 ListView controls=Grid(false,"Verifica:255","Risultato:790");
 TextBox output=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,BackColor=Color.White};
 DateTimePicker start=Picker(0),reboot=Picker(90),end=Picker(180);
 CheckBox restart=new CheckBox{Text="Autorizzo un riavvio se necessario, all’ora scelta (solo pianificazione)",AutoSize=true};
 CheckBox early05=new CheckBox{Text="Anticipa il riavvio al termine degli aggiornamenti. L’ora scelta diventa il limite massimo.",AutoSize=true,Enabled=false};
 CheckBox backup=new CheckBox{Text="Ho verificato backup, finestra autorizzata, dipendenze e assenza di conflitti con GPO, RMM e altri installer.",AutoSize=true};
 CheckBox good=new CheckBox{Text="Confermo funzionanti le versioni installate delle app selezionate. Proteggile se recuperabili.",AutoSize=true};
 HostInfo host;List<App> inventory=new List<App>();Dictionary<string,Package> offers=new Dictionary<string,Package>();
 Settings preferences=new Settings();bool asked;Dictionary<string,string> terms=new Dictionary<string,string>();
 bool busy,ready;string last="";
 static DateTimePicker Picker(int mins){
  DateTime dt=DateTime.Today.AddHours(22);if(dt<DateTime.Now.AddMinutes(10))dt=dt.AddDays(1);
  return new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy HH:mm",Width=180,Value=dt.AddMinutes(mins),ShowUpDown=true};
 }
 static DateTime MinuteTime(DateTimePicker p){return p.Value.Date.AddHours(p.Value.Hour).AddMinutes(p.Value.Minute);}
 FlowLayoutPanel Page(string name,Control grid,string tip){
  var pg=SectionPanel06(sectionNames06.Single(x=>x.Value==name).Key);var b=Bar();pg.Controls.Add(grid);pg.Controls.Add(b);guides.Add(new Guide(pg,b,tip));return b;
 }
 public Dashboard():this(false){}
 internal Dashboard(bool demo,bool isolated=false){
  Text="Ramdac Patch Manager     •     "+Release.Name+"   •   "+Environment.MachineName+"";Font=new Font("Segoe UI",10);Size=new Size(1230,805);MinimumSize=new Size(480,340);StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Dpi;
  head.Text="Ramdac Patch Manager      •      "+Environment.MachineName+"\r\nLettura inventario in corso. Nessuna installazione automatica.";
  Controls.Add(status);status.DoubleClick+=(s,e)=>{if(watching05!=null)Show05(watching05);};head.Visible=false;Controls.Add(head);
  string file=PM.Testing&&(!demo||isolated)?null:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RAMDAC-PM","Vista.txt");
  if(demo){
   InitGuide06(true,file);ReadInventory06();
   Shown+=(s,e)=>FitWindow();
   status.Text="Simulazione isolata · nessuna azione reale";
   return;
  }
  ServerPage();
  FlowLayoutPanel b;
  b=Page("Windows",patches,"Usa la sorgente Windows configurata. Solo aggiornamenti assegnati di sicurezza, critici e definizioni. SQL richiede una selezione esplicita. Ctrl+D mostra i dettagli.");
  ButtonFor(b,"Cerca aggiornamenti",SearchWU);ButtonFor(b,"Seleziona patch Windows",()=>{foreach(ListViewItem it in patches.Items){var p=(Patch)it.Tag;it.Checked=p.Allowed&&p.Group=="Windows";}if(patches.CheckedItems.Count==0)Info("Nessuna patch Windows selezionabile. Usa Cerca aggiornamenti e controlla i motivi di esclusione.");});ButtonFor(b,"Deseleziona",()=>ClearChecked(patches));
  patches.ItemCheck+=(s,e)=>{if(!((Patch)patches.Items[e.Index].Tag).Allowed)e.NewValue=CheckState.Unchecked;};
  ApplicationsPage();
  SchedulePage();RepoPage();HistoryPage();
  b=Page("Registro",output,"Dettagli della finestra corrente. Le manutenzioni salvano anche TXT, HTML, JSON e log per area nella cronologia.");
  ButtonFor(b,"Pulisci vista",()=>output.Clear());DiagnosticsPage();CatalogPage();GuidedTabs();InitGuide06(false,file);
  Shown+=(s,e)=>{if(!PM.Testing){FitWindow();RefreshHost();}};
  FormClosing+=(s,e)=>{if(busy){e.Cancel=true;Info("Operazione in corso. Attendi prima di chiudere.");}};
  var timer=new System.Windows.Forms.Timer{Interval=15000};
  timer.Tick+=(s,e)=>{
   if(!ready||busy||!Enabled||String.IsNullOrEmpty(last))return;
   try{
    string id=last;var path=Path.Combine(PM.Folder(id),"finita");
    if(File.Exists(path)){
     if(File.Exists(PM.Active)&&File.ReadAllText(PM.Active)==id){ResumeIfNeeded();return;}
     var j=PM.Read<Plan>(PM.Record(id));last="";ResetCancel();ShowSession06(j);
     if(!File.Exists(PM.StateFile(j,"letto"))&&PM.Results(j))PM.Put(PM.StateFile(j,"letto"),DateTime.Now.ToString());
     RefreshHost();
    }else if(File.Exists(PM.Active)&&File.ReadAllText(PM.Active)==id){
     var j=PM.Read<Plan>(PM.Record(id));
     if(j.State!=cancelState||j.Id!=cancelId){ShowCancel(j);ShowSession06(j);}
     if(ContainsFocus&&(PM.ClosingState(j)||PM.CanClose(j,PM.Now))&&laterId!=id){
      try{using(PM.Lock()){} }catch(IOException){return;}
      ResumeIfNeeded();
     }
    }else {last="";ResetCancel();RefreshHistory();Restore06();}
   }catch(IOException){return;}catch(Exception x){last="";ResetCancel();Write("Aggiorna i dati per verificare lo stato. "+PM.Err(x));}
  };
  if(!PM.Testing)timer.Start();FormClosed+=(s,e)=>{timer.Stop();timer.Dispose();controls.Dispose();advice.Dispose();};
 }
 void ImportProfile(){
  Require();var d=new OpenFileDialog{Filter="Profilo JSON|*.json"};if(d.ShowDialog(this)!=DialogResult.OK)return;
  var p=PM.Read<Settings>(d.FileName);p.Validate();
  if(!AllowReset06(true,true)||!Ask("Applicare le preferenze su questo server? Ore "+p.Hour+":"+p.Minute.ToString("00")+" • riserva "+p.ReserveGB+" GB • esclusioni "+String.Join(", ",p.Exclude)))return;
  using(PM.Lock()){PM.Free();PM.Put(Path.Combine(PM.Root,"Profilo.json"),PM.Json(p));}
  RefreshHost();
 }
 void Require(){PM.Check(ready,PM.Admin?"Solo consultazione. Vedi Registro per la causa e riprova con Server → Aggiorna dati.":"Apri come amministratore e controlla la cartella dati.");}
 void ClearChecked(ListView list){foreach(ListViewItem i in list.Items)i.Checked=false;}
 string batch05="";
 public static string Count05(int done,int n){return n<=0?"":(done*100L/n)+"%  •  "+done+"/"+n+" elementi elaborati   /   ";}
 IEnumerable<T> Track05<T>(IEnumerable<T> rows,Func<T,string> label){
  var all=rows.ToList();int index=0;
  foreach(var item in all){
   string prefix=Count05(index,all.Count),value=label(item);
   BeginInvoke(new Action(()=>{batch05=prefix;status.Text=prefix+value;}));
   yield return item;index++;
  }
  if(index>0)BeginInvoke(new Action(()=>{batch05=Count05(index,all.Count);status.Text=batch05+"Verifica degli esiti";}));
 }
 void Write(string line){
  if(InvokeRequired){BeginInvoke(new Action<string>(Write),line);return;}
  output.AppendText(line+"\r\n");status.Text=watching05==null?batch05+line:"Doppio clic per avanzamento   /   "+line;
 }
 Log Live(string dir){return new Log(dir){Echo=Write};}
 async void RunJob(Action work,Action done,Action<Exception> failed=null){
  if(busy||demo06)return;busy=true;sections06.Enabled=false;tabs.Enabled=false;guide06.Enabled=false;UseWaitCursor=watching05==null;if(watching05==null)status.Text="Operazione in corso…";
  try{await Task.Run(work);done();}
  catch(Exception e){if(failed!=null)failed(e);Write(PM.Err(e));Error(e);}
  finally{if(batch05!=""){batch05="";status.Text="Esiti delle operazioni nel Registro.";}if(watching05!=null)Link05(null);if(ready)quotaLabel.Text=offline.Checked?"Modalità locale":PM.QuotaText();tabs.Enabled=true;sections06.Enabled=true;guide06.Enabled=true;UseWaitCursor=false;busy=false;ShowInventory06();if(status.Text=="Operazione in corso…")status.Text="Operazione terminata.";}
 }
 void RefreshHost(){
  if(demo06||busy)return;
  ReadInventory06();
  draft06.Invalidate();draft06.Updates.Clear();picked.Clear();
  draft06.Windows="Windows · ricerca da avviare";draft06.Apps="Applicazioni · ricerca da avviare";
  last="";ResetCancel();offers.Clear();patches.Items.Clear();apps.Items.Clear();controls.Items.Clear();backup.Checked=false;good.Checked=false;
  inventory=new List<App>();ready=false;host=null;wu=null;diag=null;events.Items.Clear();rdp.Checked=false;dcAllow.Checked=false;hvAllow.Checked=false;restart.Checked=false;
  RunJob(()=>{
   if(PM.Admin){
    try{PM.Init();preferences=PM.Prefs();ready=true;}
    catch(Exception x){Write("Solo consultazione. Controlla la cartella operativa e il profilo. "+PM.Err(x));}
   }
   var inspection=Task.Run(()=>PM.Inspect());
   var programs=Task.Run(()=>PM.Inventory());
   try{
    if(!Task.WaitAll(new Task[]{inspection,programs},12000))Write("Lettura operativa scaduta. Aggiorna i dati prima di creare il piano.");
   }catch(AggregateException e){Write("Lettura operativa parziale. "+PM.Err(e.GetBaseException()));}
   if(programs.Status==TaskStatus.RanToCompletion)inventory=programs.Result;
   if(inspection.Status==TaskStatus.RanToCompletion)host=inspection.Result;
  },()=>{
   if(host==null){
    head.Text="Controlli operativi non disponibili. Vedi Registro. Consultazione e inventario indipendenti.";head.Visible=true;
    if(ready){RefreshHistory();Restore06();BeginInvoke(new Action(ResumeIfNeeded));FillRepo();}
    return;
   }
   head.Text="Ramdac Patch Manager    /    "+Environment.MachineName+"     •     "+(ready?"Amministratore":PM.Admin?"Solo consultazione • vedi Registro":"Apri come amministratore")+"\r\n"+host.Summary();
   Text="Ramdac Patch Manager "+Release.Name+"   •   "+Environment.MachineName+(ready?"":"   •   Solo consultazione");
   Row(controls,null,"Server",Environment.MachineName+" • "+(ready?"Amministratore":"Solo consultazione")+" • "+Release.Name);
   Row(controls,null,"Stato",host.Summary());
   Row(controls,null,"Sistema",host.Name);
   Row(controls,null,"Archivio portatile",PM.Portable);
   Row(controls,null,"Catalogo",PM.CatalogDir);
   string warning=String.Join("   •   ",new[]{!ready?"Solo lettura • vedi Registro":"",host.Reboot?"Riavvio richiesto":"",host.GB<preferences.ReserveGB?"Spazio insufficiente per installare":"",host.BlockReason}.Where(x=>x!=""));
   head.Height=36;head.BackColor=Color.FromArgb(141,57,25);head.Text=warning;head.Visible=warning!="";
   if(ready&&host.GB<preferences.ReserveGB)Row(controls,null,"Spazio insufficiente","Installazioni bloccate • "+host.GB+" GB interi liberi su "+Path.GetPathRoot(Environment.SystemDirectory)+" • richiesti "+preferences.ReserveGB+" GB").ForeColor=Color.Maroon;Row(controls,null,"Sorgente aggiornamenti",host.Source);
   Row(controls,null,"Avvio",System.Management.ManagementDateTimeConverter.ToDateTime(host.Boot).ToString());
   Row(controls,null,"Servizi in esecuzione",host.Running.Count.ToString());Row(controls,null,"Condivisioni dati",String.Join(", ",host.Shares));
   Row(controls,null,"Applicazioni macchina e utente",inventory.Count+" installazioni • "+inventory.Count(a=>a.Id!="")+" con profilo");
   Row(controls,null,"Fuso orario",TimeZoneInfo.Local.DisplayName);
   Row(controls,null,"Ruoli e fonti",host.RoleDetails);
   Row(controls,null,"Interventi",host.Eligible?"Disponibili con i controlli del piano":host.BlockReason);
   Row(controls,null,"Riavvio automatico",!host.Eligible?"Bloccato per ruolo / sistema":host.Hyper?"Solo pianificato con consenso e VM spente":host.Role>=4?"Solo con consenso DC e controlli aggiuntivi":"Solo pianificato • sessioni bloccanti salvo deroga RDP");
   Row(controls,null,"Riavvio pendente",host.RestartIssue!=""?host.RestartIssue:host.Reboot?"Sì • apri Verifica riavvio per i dettagli":"No");
   if(ready){Row(controls,null,"Cache protetta",PM.Repo);Row(controls,null,"Report portatili",Path.Combine(Path.GetDirectoryName(PM.Exe),"Report",Environment.MachineName));}
   dcAllow.Visible=host.Role>=4&&host.Eligible;hvAllow.Visible=host.Hyper&&host.Eligible;rdp.Visible=host.Role==3&&host.Write;
   restart.Enabled=host.Eligible;
   Row(controls,null,"Autorizzazioni",ready?"Cartella operativa • "+PM.Root:"Solo consultazione");
   Row(controls,null,"Operazioni esterne","Verificare manualmente backup, GPO e altri strumenti di gestione.");
   if(ready){
    try{
     string prior=PM.OlderPlan();if(prior!=""){Write("Chiudi il piano con la versione precedente • "+prior);Row(controls,null,"Piano precedente",prior);}
    }catch(Exception ex){Write("Non posso escludere un piano precedente. Verifica prima di installare. "+PM.Err(ex));Row(controls,null,"Piano precedente","Stato incerto. Vedi Registro.");}
    DateTime dt=DateTime.Today.AddHours(preferences.Hour).AddMinutes(preferences.Minute);if(dt<DateTime.Now.AddMinutes(10))dt=dt.AddDays(1);
    start.Value=dt;reboot.Value=dt.AddMinutes(preferences.RestartOffset);end.Value=dt.AddMinutes(preferences.WindowMinutes);
    Row(controls,null,"Profilo","Riserva "+preferences.ReserveGB+" GB  •  Esclusioni: "+String.Join(", ",preferences.Exclude));
    Row(controls,null,"Criteri Windows rilevati",PM.PolicyCheck());
    if(File.Exists(PM.Active)){
     string id=File.ReadAllText(PM.Active);var j=PM.Read<Plan>(PM.Record(id));Row(controls,null,"Manutenzione aperta",id+" • "+j.State);
     if(j.User==PM.Sid)last=id;ShowCancel(j);BeginInvoke(new Action(ResumeIfNeeded));
    }else Row(controls,null,"Manutenzione aperta","Nessuna");
    RefreshHistory();Restore06();FillRepo();SyncLast();
    if(!asked&&!File.Exists(PM.Active)){
     asked=true;
     var pending=history.Items.Cast<ListViewItem>().Select(row=>(Plan)row.Tag).FirstOrDefault(p=>p.Review&&p.User==PM.Sid&&p.Changed.Any(y=>inventory.Any(a=>a.Code==y.Code&&a.Version==y.Version)));
     if(pending!=null)BeginInvoke(new Action(()=>{if(Ask("Sessione "+pending.Id+". Vuoi confermare le versioni attualmente installate o segnalare problemi? Scegli No per rimandare."))Review(pending.Changed,pending);}));
    }
   }
   ResetFind();RenderApps();Write("Inventario aggiornato. "+host.Summary());
   if(ready&&archiveProblem!="")Write("Archivio rilevato • verifica Indice.json tramite Archivio → Importa archivio.");
  });
 }
 void SearchWU(){
  Require();if(!AllowReset06(true,false))return;PM.Check(!archiveGuide06,"Esci da Solo archivio locale per cercare patch Windows.");draft06.Updates.Clear();SourceStatus06(true,"ricerca in corso…");patches.Items.Clear();List<Patch> list=null;
  draft06.Invalidate();terms.Clear();
  RunJob(()=>list=PM.Scan(Live(null),new Dictionary<string,object>(),new WindowsAgent(),terms),()=>{
   foreach(var p in list.OrderByDescending(x=>x.Allowed)){var it=Row(patches,p,p.Name,p.KB,p.Reason);it.ForeColor=p.Allowed?Teal:Color.DimGray;}
   SourceStatus06(true,list.Count==0?"nessun aggiornamento":list.Count+" offerte, "+list.Count(x=>x.Allowed)+" ammesse");
   Write("Windows • "+list.Count+" offerte, "+list.Count(x=>x.Allowed)+" ammesse.");
  },e=>{
   patches.Items.Clear();terms.Clear();draft06.Updates.Clear();
   SourceStatus06(true,"ricerca fallita · "+PM.Err(e));
  });
 }
 bool localOnly;
 void SearchApps(bool local){
  Require();
  if(!AllowReset06(false,true))return;
  PM.Check(local||!offline.Checked,"È attiva la modalità locale.");offers.Clear();apps.Items.Clear();ResetFind();localOnly=local;SourceStatus06(false,"ricerca in corso…");
  int errors=0;
  RunJob(()=>{
   inventory=PM.Inventory();var r=PM.Rules();PM.BeginSearch();
   var sources=PM.LocalPackages();if(local)sources.AddRange(PM.ReadPortableOrWarn(Write));
   var catalog=local?null:PM.CatalogSearch(false,Write);
   foreach(var app in inventory.Where(x=>x.Id==""))Write(app.Name+" • "+app.Status);
   foreach(var a in Track05(inventory.Where(x=>x.Id!=""),x=>"Controllo "+x.Name)){
    try{
     if(preferences.Exclude.Contains(a.Id))a.Status="Esclusa dal profilo";
     else{
      bool needsReview;
      var pkg=PM.ApplicationOffer(a,PM.Rule(r,a.Code),local||PM.LocalVendor(a.Id)?sources:null,catalog,out needsReview);
      if(needsReview)errors++;
      if(pkg!=null&&host==null){errors++;a.Status="Compatibilità non verificata • aggiorna i dati del server. Archivio consultabile.";}
      else if(pkg!=null){PM.RequirePlatform(host.Build,pkg);offers.Add(a.Code,pkg);}
     }
    }catch(Exception e){errors++;a.Status="Errore • "+PM.Err(e);}
    Write(a.Name+" • "+a.Status);
   }
  },()=>{onlineChecked=!local;RenderApps();FillRepo();
   SourceStatus06(false,(local?"archivio · ":"online · ")+offers.Count+" offerte selezionabili"+
    (local&&archiveProblem!=""?" · indice escluso, solo cache · vedi Registro":"")+(errors>0?" · "+errors+" da verificare":"")+" · motivi in Applicazioni");
   Write(offers.Count+" offerte applicative • "+errors+" ricerche da verificare.");},e=>SourceStatus06(false,"ricerca fallita · "+PM.Err(e)));
 }
}}
