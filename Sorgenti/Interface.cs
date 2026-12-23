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
   if(args.Length==1&&args[0]=="/test"){Tests.RunAll();return 0;}
   if(args.Length==1&&args[0]=="/audit"){Init();Audit();return 0;}
   if(args.Length==2&&new[]{"/run","/boot","/show"}.Contains(args[0])){Worker(args[0],args[1]);return 0;}
   if(args.Length!=0)return 2;
   Application.ThreadException+=(s,e)=>MessageBox.Show(Err(e.Exception),"RAMDAC • Operazione interrotta",MessageBoxButtons.OK,MessageBoxIcon.Error);
   Application.Run(new Dashboard());return 0;
  }catch(Exception e){
   if(args.Length==0)MessageBox.Show(Err(e),"RAMDAC");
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
   Scan(l,new Dictionary<string,object>());
  }catch(Exception e){l.Error("Sessione",e);j.State="Analisi incompleta";throw;}
  finally{Save(j);l.Report(j);}
 }
 public static void OpenFile(string file){Plain(file);Process.Start(new ProcessStartInfo(file){UseShellExecute=true});}
 public static bool Results(Plan j){
  string dir=Folder(j.Id),txt=File.ReadAllText(StateFile(j,"Sessione.txt"));
  bool ack=false;
  using(var f=new Form{Text="RAMDAC | Risultato della manutenzione",StartPosition=FormStartPosition.CenterScreen,Size=new Size(850,580),MinimumSize=new Size(670,400),Font=new Font("Segoe UI",10)}){
   var b=Dashboard.Bar();b.Dock=DockStyle.Bottom;
   var top=new Label{Dock=DockStyle.Top,Height=88,Padding=new Padding(14,12,0,0),ForeColor=Color.White,BackColor=txt.Contains("[ERRORE]")?Color.Maroon:txt.Contains("[AVVISO]")||j.Need?Color.DarkGoldenrod:Color.Teal,Text=j.Host+"    /    "+j.State+"     •     "+j.Id+"\r\nApplicazioni aggiornate: "+j.Changed.Count+"      |      Patch selezionate: "+j.Updates.Count+"      |      Riavvio richiesto: "+(j.Need?"sì":"non rilevato")};
   var box=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Text=txt,BackColor=Color.White};
   Dashboard.ButtonFor(b,"Solo anomalie",()=>box.Text=String.Join("\r\n",File.ReadAllLines(Path.Combine(dir,"Sessione.txt")).Where(x=>x.Contains("[AVVISO]")||x.Contains("[ERRORE]"))));
   Dashboard.ButtonFor(b,"Tutto",()=>box.Text=txt);
   Dashboard.ButtonFor(b,"Report HTML",()=>OpenFile(Path.Combine(dir,"Report.html")));
   Dashboard.ButtonFor(b,"Conferma lettura",()=>{ack=true;f.Close();});
   f.Controls.Add(box);f.Controls.Add(top);f.Controls.Add(b);f.ShowDialog();
  }return ack;
 }
}
public partial class Dashboard:Form {
 static Color Navy=Color.FromArgb(21,46,66),Teal=Color.FromArgb(0,104,99);
 public static FlowLayoutPanel Bar(){return new FlowLayoutPanel{Height=57,Dock=DockStyle.Top,Padding=new Padding(6),BackColor=Color.FromArgb(231,239,243),AutoScroll=true,WrapContents=false};}
 public static Button ButtonFor(Control c,string label,Action action){
  var b=new Button{Text=label,AutoSize=true,FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Teal,Height=34,Padding=new Padding(6,1,6,1),Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>{try{action();}catch(Exception x){Error(x);}};c.Controls.Add(b);return b;
 }
 public static void Error(Exception e){MessageBox.Show(PM.Err(e),"RAMDAC • Verifica richiesta",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 public static bool Ask(string text){return MessageBox.Show(text,"RAMDAC • Conferma",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
 public static void Info(string text){MessageBox.Show(text,"RAMDAC",MessageBoxButtons.OK,MessageBoxIcon.Information);}
 public static ListView Grid(bool checks,params string[] cols){
  var l=new ListView{View=View.Details,FullRowSelect=true,GridLines=false,Dock=DockStyle.Fill,CheckBoxes=checks,HideSelection=false,MultiSelect=false,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",10)};
  foreach(var col in cols){var a=col.Split(':');l.Columns.Add(a[0],Int32.Parse(a[1]));}return l;
 }
 public static ListViewItem Row(ListView l,object obj,params string[] items){
  var it=new ListViewItem(items){Tag=obj,BackColor=l.Items.Count%2==1?Color.FromArgb(242,247,249):Color.White};l.Items.Add(it);return it;
 }
 TabControl tabs=new TabControl{Dock=DockStyle.Fill,Padding=new Point(16,8)};
 Label head=new Label{Dock=DockStyle.Top,Height=78,BackColor=Navy,ForeColor=Color.White,Padding=new Padding(16,12,0,0),Font=new Font("Segoe UI",11)};
 Label status=new Label{Dock=DockStyle.Bottom,Height=37,Padding=new Padding(10,8,0,0),BackColor=Navy,ForeColor=Color.White};
 ListView apps=Grid(true,"Applicazione:275","Installata:128","Arch.:62","Disponibile:130","Esito:345","Produttore:190");
 ListView patches=Grid(true,"Aggiornamento:540","KB:135","Classificazione / motivo:325");
 ListView history=Grid(false,"Sessione:255","Stato:210","Sistema:360","Conferma app:145");
 ListView repo=Grid(true,"Profilo:240","Arch.:70","Lingua:95","Formato:90","Ultima locale:160","Stato:300");
 ListView controls=Grid(false,"Verifica:255","Risultato:790");
 TextBox output=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,BackColor=Color.White};
 DateTimePicker start=Picker(0),reboot=Picker(90),end=Picker(180);
 CheckBox restart=new CheckBox{Text="Riavvia solo se necessario, nel minuto scelto",AutoSize=true};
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
  var pg=new TabPage(name){BackColor=Color.White};var b=Bar();
  pg.Controls.Add(grid);pg.Controls.Add(new Label{Dock=DockStyle.Top,Text=tip,Height=49,Padding=new Padding(10,5,8,2),ForeColor=Navy});pg.Controls.Add(b);tabs.TabPages.Add(pg);return b;
 }
 public Dashboard(){
  Text="RAMDAC   /   Server Patch Manager     •     0.1 pilota";Font=new Font("Segoe UI",10);Size=new Size(1130,760);MinimumSize=new Size(905,590);StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Dpi;
  head.Text="RAMDAC    /    PATCH MANAGER      •      "+Environment.MachineName+"\r\nApertura in sola lettura. Nessuna installazione automatica.";
  Controls.Add(tabs);Controls.Add(status);Controls.Add(head);
  var b=Page("Server",controls,"1. Controlla il server.   2. Seleziona le offerte in Windows e Applicazioni.   3. Rivedi il piano prima di confermare.");
  ButtonFor(b,"Rileggi server",RefreshHost);ButtonFor(b,"Importa profilo",ImportProfile);ButtonFor(b,"Analisi completa con report",()=>RunJob(()=>PM.Audit(),()=>{RefreshHistory();tabs.SelectedIndex=5;}));
  ButtonFor(b,"Annulla piano / riavvio",()=>{Require();if(Ask("Annullare il piano in attesa o il solo riavvio residuo?")){PM.Cancel();RefreshHost();}});
  ButtonFor(b,"Chiudi sessione interrotta",()=>{Require();if(Ask("Hai verificato che nessuna installazione o verifica sia ancora in corso? Il piano non verrà ripreso.")){PM.Recover();RefreshHost();}});
  b=Page("Windows",patches,"Usa la sorgente Windows configurata. Solo aggiornamenti assegnati di sicurezza, critici e definizioni. SQL richiede una selezione esplicita. Scorri a destra per i motivi di esclusione.");
  ButtonFor(b,"Cerca aggiornamenti",SearchWU);ButtonFor(b,"Seleziona Windows",()=>{foreach(ListViewItem it in patches.Items)it.Checked=((Patch)it.Tag).Group=="Windows";});ButtonFor(b,"Deseleziona",()=>ClearChecked(patches));
  patches.ItemCheck+=(s,e)=>{if(!((Patch)patches.Items[e.Index].Tag).Allowed)e.NewValue=CheckState.Unchecked;};
  b=Page("Applicazioni",apps,"Inventario macchina 32/64 bit. Scegli la fonte. La ricerca online considera solo i profili supportati. Le altre applicazioni restano visibili. Java è manuale.");
  ButtonFor(b,"Cerca online",()=>SearchApps(false));ButtonFor(b,"Usa archivio locale",()=>SearchApps(true));ButtonFor(b,"Seleziona offerte",()=>{foreach(ListViewItem it in apps.Items)it.Checked=offers.ContainsKey(((App)it.Tag).Code);});ButtonFor(b,"Deseleziona",()=>ClearChecked(apps));
  ButtonFor(b,"Sospensioni e versioni",()=>Review(inventory.Where(x=>x.Id!="").ToList(),null));
  apps.ItemCheck+=(s,e)=>{if(!offers.ContainsKey(((App)apps.Items[e.Index].Tag).Code))e.NewValue=CheckState.Unchecked;};
  SchedulePage();RepoPage();HistoryPage();
  b=Page("Registro",output,"Dettagli della finestra corrente. Le manutenzioni salvano anche TXT, HTML, JSON e log per area nella cronologia.");
  ButtonFor(b,"Pulisci vista",()=>output.Clear());
  Shown+=(s,e)=>RefreshHost();
  FormClosing+=(s,e)=>{if(busy){e.Cancel=true;Info("Operazione in corso. Attendi prima di chiudere.");}};
  var timer=new System.Windows.Forms.Timer{Interval=15000};
  timer.Tick+=(s,e)=>{if(!ready||busy||String.IsNullOrEmpty(last))return;
   var path=Path.Combine(PM.Folder(last),"finita");if(File.Exists(path)){string id=last;last="";var j=PM.Read<Plan>(PM.Record(id));if(PM.Results(j))PM.Put(PM.StateFile(j,"letto"),DateTime.Now.ToString());RefreshHost();}};
  timer.Start();
 }
 void ImportProfile(){
  Require();var d=new OpenFileDialog{Filter="Profilo JSON|*.json"};if(d.ShowDialog()!=DialogResult.OK)return;
  var p=PM.Read<Settings>(d.FileName);p.Validate();
  if(!Ask("Applicare le preferenze su questo server? Ore "+p.Hour+":"+p.Minute.ToString("00")+" • riserva "+p.ReserveGB+" GB • esclusioni "+String.Join(", ",p.Exclude)))return;
  using(PM.Lock()){PM.Free();PM.Put(Path.Combine(PM.Root,"Profilo.json"),PM.Json(p));}
  RefreshHost();
 }
 void Require(){PM.Check(ready,"Apri come amministratore e controlla la cartella dati.");}
 void ClearChecked(ListView list){foreach(ListViewItem i in list.Items)i.Checked=false;}
 void Write(string line){
  if(InvokeRequired){BeginInvoke(new Action<string>(Write),line);return;}
  output.AppendText(line+"\r\n");status.Text=line;
 }
 Log Live(string dir){return new Log(dir){Echo=Write};}
 async void RunJob(Action work,Action done){
  if(busy)return;busy=true;tabs.Enabled=false;UseWaitCursor=true;status.Text="Operazione in corso…";
  try{await Task.Run(work);done();}
  catch(Exception e){Write(PM.Err(e));Error(e);}
  finally{tabs.Enabled=true;UseWaitCursor=false;busy=false;if(status.Text=="Operazione in corso…")status.Text="Operazione terminata.";}
 }
 void RefreshHost(){
  offers.Clear();patches.Items.Clear();apps.Items.Clear();controls.Items.Clear();backup.Checked=false;good.Checked=false;
  ready=false;host=null;
  RunJob(()=>{
   if(PM.Admin){PM.Init();preferences=PM.Prefs();ready=true;}
   inventory=PM.Inventory();host=PM.Inspect();
  },()=>{
   head.Text="RAMDAC    /    "+Environment.MachineName+"     •     "+(ready?"Amministratore":"Apri come amministratore")+"\r\n"+host.Summary();
   Row(controls,null,"Sistema",host.Name);Row(controls,null,"Sorgente aggiornamenti",host.Source);
   Row(controls,null,"Avvio",System.Management.ManagementDateTimeConverter.ToDateTime(host.Boot).ToString());
   Row(controls,null,"Servizi in esecuzione",host.Running.Count.ToString());Row(controls,null,"Condivisioni dati",String.Join(", ",host.Shares));
   Row(controls,null,"Applicazioni HKLM",inventory.Count+" installazioni • "+inventory.Count(a=>a.Id!="")+" con profilo");
   Row(controls,null,"Fuso orario",TimeZoneInfo.Local.DisplayName);
   Row(controls,null,"Riavvio automatico",host.Role>=4||!host.Write?"Bloccato per ruolo / sistema":"Solo pianificato e senza sessioni utente");
   Row(controls,null,"Autorizzazioni",ready?"Archivio riservato ad amministratori e SYSTEM":"Solo consultazione");
   Row(controls,null,"Operazioni esterne","Verificare manualmente backup, GPO e altri strumenti di gestione.");
   if(ready){
    DateTime dt=DateTime.Today.AddHours(preferences.Hour).AddMinutes(preferences.Minute);if(dt<DateTime.Now.AddMinutes(10))dt=dt.AddDays(1);
    start.Value=dt;reboot.Value=dt.AddMinutes(preferences.RestartOffset);end.Value=dt.AddMinutes(preferences.WindowMinutes);
    Row(controls,null,"Profilo","Riserva "+preferences.ReserveGB+" GB  •  Esclusioni: "+String.Join(", ",preferences.Exclude));
    Row(controls,null,"Criteri Windows rilevati",PM.PolicyCheck());
    if(File.Exists(PM.Active)){
     string id=File.ReadAllText(PM.Active);var j=PM.Read<Plan>(PM.Record(id));Row(controls,null,"Manutenzione aperta",id+" • "+j.State);
     if(j.User==PM.Sid)last=id;
    }else Row(controls,null,"Manutenzione aperta","Nessuna");
    RefreshHistory();FillRepo();
    if(!asked&&!File.Exists(PM.Active)){
     asked=true;
     var pending=history.Items.Cast<ListViewItem>().Select(row=>(Plan)row.Tag).FirstOrDefault(p=>p.Review&&p.User==PM.Sid&&p.Changed.Any(y=>inventory.Any(a=>a.Code==y.Code&&a.Version==y.Version)));
     if(pending!=null)BeginInvoke(new Action(()=>{if(Ask("Sessione "+pending.Id+". Vuoi confermare le versioni attualmente installate o segnalare problemi? Scegli No per rimandare."))Review(pending.Changed,pending);}));
    }
   }
   RenderApps();Write("Inventario aggiornato. "+host.Summary());
  });
 }
 void RenderApps(){
  apps.Items.Clear();
  foreach(var a in inventory){Package p;offers.TryGetValue(a.Code,out p);var it=Row(apps,a,a.Name,a.Version,a.Arch,p==null?"":p.Version,a.Status,a.Vendor);if(p!=null)it.ForeColor=Teal;}
 }
 void SearchWU(){
  Require();patches.Items.Clear();List<Patch> list=null;
  terms.Clear();RunJob(()=>{var map=new Dictionary<string,object>();list=PM.Scan(Live(null),map);foreach(var p in list.Where(x=>x.License!="")){dynamic u=map[p.Key];terms[p.License]=(string)u.EulaText;}},()=>{
   foreach(var p in list.OrderByDescending(x=>x.Allowed)){var it=Row(patches,p,p.Name,p.KB,p.Reason);it.ForeColor=p.Allowed?Teal:Color.DimGray;}
   Write("Windows • "+list.Count+" offerte, "+list.Count(x=>x.Allowed)+" ammesse.");
  });
 }
 bool localOnly;
 void SearchApps(bool local){
  Require();offers.Clear();localOnly=local;
  RunJob(()=>{
   inventory=PM.Inventory();var r=PM.Rules();
   foreach(var a in inventory.Where(x=>x.Id!="")){
    try{
     if(preferences.Exclude.Contains(a.Id)){a.Status="Esclusa dal profilo";continue;}var pol=PM.Rule(r,a.Code);
     var pkg=local?PM.FindLocal(a,""):PM.Lookup(a.Id,a.Arch,a.Lang,PM.Latest(a.Id),a.Id=="Google.Chrome"?"msi":a.Kind);
     if(pkg==null){a.Status="Nessun pacchetto in archivio";continue;}
     if(PM.Blocked(pol,pkg.Version)){a.Status="Sospesa o esclusa • disponibile "+pkg.Version;continue;}
     if(PM.Ver(pkg.Version)<=PM.Ver(a.Version)){a.Status=local?"Nessuna più recente in archivio":"Nessuna più recente nel catalogo";continue;}
     offers.Add(a.Code,pkg);a.Status=(local?"Locale • ":"Online • ")+new Uri(pkg.Url).Host;
    }catch(Exception e){a.Status="Da verificare • vedi Registro";Write(a.Name+" • "+PM.Err(e));}
   }
  },()=>{RenderApps();Write(offers.Count+" offerte applicative • "+inventory.Count(x=>x.Status.StartsWith("Da verificare"))+" ricerche da verificare.");});
 }
 void SchedulePage(){
  var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(17)};
  var b=Page("Piano",panel,"Il piano usa esclusivamente le righe selezionate. Gli installer delle app vengono preparati adesso. Windows scarica durante la finestra. Orari locali del server.");
  ButtonFor(b,"Rivedi piano",()=>Preview(false,false));ButtonFor(b,"Installa ora senza riavvio",()=>Preview(true,false));ButtonFor(b,"Pianifica…",()=>Preview(true,true));
  foreach(var item in new[]{new{Title="Inizio",Picker=start},new{Title="Riavvio",Picker=reboot},new{Title="Fine finestra",Picker=end}}){
   var row=new FlowLayoutPanel{Height=44,Width=520};row.Controls.Add(new Label{Width=175,Text=item.Title,Padding=new Padding(2,5,0,0)});row.Controls.Add(item.Picker);panel.Controls.Add(row);
  }
  reboot.Enabled=false;restart.CheckedChanged+=(s,e)=>reboot.Enabled=restart.Checked;
  panel.Controls.Add(restart);panel.Controls.Add(good);panel.Controls.Add(backup);
  panel.Controls.Add(new Label{Width=770,Height=135,Padding=new Padding(0,18,0,0),ForeColor=Navy,Text="La modalità immediata non avvia riavvii e usa una finestra di 3 ore. Lascia aperta la finestra.\r\n\r\nPer il riavvio pianificato esegui il logoff di tutti gli utenti, anche le sessioni RDP disconnesse. Nessun recupero fuori orario. I criteri di Windows e gli agenti esterni possono operare autonomamente."});
 }
 Plan Draft(bool scheduled){
  Require();PM.Check(host!=null,"Rileggi il server.");
  var j=new Plan{Id=PM.NewId(),User=PM.Sid,Host=Environment.MachineName,Boot=host.Boot,Source=host.Source,OS=host.Name,Zone=TimeZoneInfo.Local.Id};
  j.Reserve=preferences.ReserveGB;
  j.Updates=patches.CheckedItems.Cast<ListViewItem>().Select(x=>(Patch)x.Tag).ToList();
  foreach(ListViewItem it in apps.CheckedItems){var a=(App)it.Tag;j.Apps.Add(new Choice{Before=a,Target=offers[a.Code]});}
  j.Start=scheduled?PM.Stamp(MinuteTime(start)):PM.Now;j.Reboot=scheduled&&restart.Checked?PM.Stamp(MinuteTime(reboot)):0;
  j.End=scheduled?PM.Stamp(MinuteTime(end)):j.Start+180*PM.Minute;
  PM.Check(j.Apps.Count+j.Updates.Count>0,"Seleziona almeno un aggiornamento.");
  return j;
 }
 string Summary(Plan j){
  return j.Host+"   |   "+j.OS+"\r\n"+j.Source+"\r\nInizio: "+PM.Local(j.Start)+"   •   Fine: "+PM.Local(j.End)+"\r\nRiavvio: "+(j.Reboot>0?PM.Local(j.Reboot).ToString():"escluso dal tool")+"\r\n\r\n"+String.Join("\r\n",j.Apps.Select(x=>x.Before.Name+"   "+x.Before.Version+" → "+x.Target.Version+"   "+x.Target.Arch+"  "+new Uri(x.Target.Url).Host+(x.Before.Id=="7zip.7zip"?" • ammesso senza firma con SHA-256":"")))+"\r\n"+String.Join("\r\n",j.Updates.Select(x=>x.Group+"   "+x.Name));
 }
 bool Confirm(string title,string text,string label){
  using(var f=new Form{Size=new Size(820,525),StartPosition=FormStartPosition.CenterParent,Text=title,Font=Font}){
   var bar=Bar();bar.Dock=DockStyle.Bottom;bool ok=false;
   ButtonFor(bar,"Chiudi",()=>f.Close());if(label!="")ButtonFor(bar,label,()=>{ok=true;f.Close();});
   f.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,Text=text,ScrollBars=ScrollBars.Vertical,BackColor=Color.White});f.Controls.Add(bar);f.ShowDialog(this);return ok;
  }
 }
 void Preview(bool execute,bool scheduled){
  Plan j=Draft(execute?scheduled:true);
  if(!execute){Confirm("Anteprima pianificazione",Summary(j),"");return;}
  PM.Check(backup.Checked,"Verifica il backup e le condizioni del server prima di procedere.");
  PM.Check(scheduled||!restart.Checked,"Deseleziona il riavvio oppure scegli Pianifica.");
  PM.Check(host.Write,"Sistema in sola analisi.");
  if(scheduled)PM.Window(j,PM.Now);
  if(j.Updates.Any(x=>x.Group=="SQL")){if(!Ask("Autorizzi gli aggiornamenti SQL selezionati? Possono arrestare istanze e interrompere i gestionali."))return;j.AllowSql=true;}
  foreach(var license in j.Updates.Where(x=>x.License!="").Select(x=>x.License).Distinct()){
   if(!Confirm("Condizioni Microsoft • approvazione necessaria",terms[license],"Accetto per le patch selezionate"))return;
  }
  if(!Confirm("Verifica selezione",Summary(j)+"\r\n\r\nLa preparazione scarica e verifica i pacchetti. Seguirà una conferma finale.","Prepara e verifica"))return;
  bool mark=good.Checked;
  Directory.CreateDirectory(PM.Folder(j.Id));var log=Live(PM.Folder(j.Id));
  RunJob(()=>{
   try{
    using(PM.Lock()){
     PM.Free();PM.CheckHost(j,PM.Inspect());log.Info("Sessione","Preparazione per "+j.Host);
     foreach(var c in j.Apps){
      var a=c.Before;var old=PM.FindLocal(a,a.Version);
      if(old==null&&!localOnly)try{
       old=PM.Lookup(a.Id,a.Arch,a.Lang,a.Version,a.Id=="Google.Chrome"?"msi":a.Kind);
       PM.Prepare(old,log,null);
      }catch(Exception x){old=null;log.Warn("Software",a.Name+": copia precedente non recuperata. "+PM.Err(x));}
      if(old==null){c.AllowMissing=true;log.Warn("Software",a.Name+": manca installer precedente.");}else PM.VerifyFile(old,PM.Cached(old));
      PM.Check(!localOnly||File.Exists(PM.Cached(c.Target)),"Installer locale non trovato");PM.Prepare(c.Target,log,null);
     }
    }
   }catch(Exception e){log.Error("Sessione",e);j.State="Preparazione fallita";PM.Save(j);log.Report(j);throw;}
  },()=>BeginInvoke(new Action(()=>Authorize(j,scheduled,mark,log))));
 }
 void Authorize(Plan j,bool scheduled,bool mark,Log log){
  string notes=String.Join("\r\n",j.Apps.Select(c=>c.Before.Name+(c.AllowMissing?" • ATTENZIONE, manca la versione precedente":" • installer precedente disponibile")));
  if(!Confirm("Autorizzazione finale",Summary(j)+"\r\n\r\n"+notes+"\r\nLa copia dell’installer non garantisce il downgrade.\r\n"+(mark?"Versioni iniziali confermate come funzionanti.":"Nessuna conferma di funzionamento.")+"\r\nSei nella versione pilota. Usa una VM di prova.",scheduled?"Programma intervento":"Installa senza riavvio")){
   j.State="Non autorizzata";PM.Save(j);log.Info("Sessione",j.State);log.Report(j);RefreshHistory();return;
  }
  backup.Checked=false;good.Checked=false;
  if(!scheduled){j.Start=PM.Now;j.End=j.Start+180*PM.Minute;}
  RunJob(()=>{
   if(mark)using(PM.Lock()){PM.Free();var r=PM.Rules();foreach(var c in j.Apps)PM.Mark(PM.Rule(r,c.Before.Code),c.Before.Version,false);PM.Put(PM.Policies,PM.Json(r));}
   if(scheduled)PM.Queue(j,log);else PM.Run(j,log);
  },()=>{
   if(scheduled){last=j.Id;Info("Piano "+j.Id+" registrato. Avvio: "+PM.Local(j.Start)+". Puoi chiudere il programma.");}
   else PM.Results(j);
   BeginInvoke(new Action(RefreshHost));
  });
 }
}}
