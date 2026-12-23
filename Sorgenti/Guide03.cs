using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
namespace Ramdac {
public partial class Dashboard {
 readonly ToolTip advice=new ToolTip{AutoPopDelay=18000,InitialDelay=350,ReshowDelay=100,ShowAlways=true};
 readonly List<Guide> guides=new List<Guide>();
 readonly Dictionary<string,string> help=new Dictionary<string,string>{
 {"Informazioni server","Apre la tabella con sistema, spazio, servizi, condivisioni, cartelle e criteri rilevati."},
 {"Aggiorna dati","Rilegge lo stato e ripropone eventuali interventi incompleti. Azzera le selezioni e gli orari modificati."},
 {"Verifica riavvio","Mostra perché Windows chiede il riavvio, le eventuali KB e i file in attesa. Non riavvia."},
 {"Genera report","Salva inventario, richieste di riavvio e offerte Windows in Cronologia. Per le versioni delle app usa Applicazioni."},
 {"Controlla backup Acronis","Legge una risposta JSON o l’API del cliente. Controlla anche destinazioni e attività nella console."},
 {"Esporta configurazione","Salva orari, riserva ed esclusioni nella cartella Configurazioni. Non copia gli interventi."},
 {"Importa configurazione","Sostituisce orari proposti, esclusioni e spazio minimo con quelli del file JSON. Chiede conferma."},
 {"Annulla intervento","Nessun intervento in attesa da annullare."},
 {"Cerca aggiornamenti","Legge le patch dalla sorgente configurata. Non installa."},
 {"Seleziona patch Windows","Spunta le patch ammesse e toglie le spunte SQL."},
 {"Deseleziona","Toglie tutte le spunte, anche dalle righe nascoste."},
 {"Cerca online","Cerca nuove versioni delle app supportate su Internet."},
 {"Cerca in archivio","Cerca nuove versioni solo tra gli installer salvati."},
 {"Seleziona automatici","Spunta le app visibili senza conferma individuale."},
 {"Gestisci applicazione","Spiega la scelta, importa un file o apre il sito del produttore."},
 {"Gestisci sospensioni","Verifica versioni e blocchi o riattiva gli aggiornamenti."},
 {"Anteprima piano","Mostra selezione e orari previsti. Non installa."},
 {"Installa ora senza riavvio","Chiede conferma, poi mostra l’avanzamento. Se serve un riavvio dovrai farlo tu."},
 {"Programma intervento","Usa gli orari scelti. Puoi autorizzare il riavvio a fine aggiornamenti o a un’ora precisa."},
 {"Scegli disco","Cambia solo la cache protetta usata per installare."},
 {"Dettagli tecnici","Mostra varianti, formato e architettura del prodotto."},
 {"Aggiorna archivio","Ricerca le novità di tutti i prodotti archiviati."},
 {"Verifica integrità","Verifica le copie e mostra l’impronta da trasferire."},
 {"Gestisci spazio","Mostra spazio usato e propone copie obsolete da eliminare."},
 {"Esporta archivio","Copia installer e catalogo senza report e piani."},
 {"Importa archivio","Controlla Indice.json e integra le copie verificate."},
 {"Aggiungi all’archivio","Seleziona il prodotto. Poi scegli Scarica selezionati."},
 {"Identifica software","Cerca le app senza profilo e confronta gli abbinamenti certi."},
 {"Seleziona compatibili","Spunta le app compatibili. Dopo Cerca online, solo le novità."},
 {"Scarica selezionati","Salva e verifica i pacchetti. Non avvia l’installazione."},
 {"Esporta","Copia i file spuntati. Conserva l’impronta a parte."},
 {"Importa pacchetti","Verifica l’impronta e copia i pacchetti in archivio."},
 {"Apri archivio","Mostra la cartella degli installer in Esplora file."},
 {"Aggiorna","Rilegge gli interventi eseguiti con RAMDAC su questo server."},
 {"Riepilogo","Mostra il risultato. Doppio clic sulla sessione per avanzamento e log in diretta."},
 {"Apri cartella","Copia e apre report e log accanto al programma."},
 {"Diagnostica ZIP","Prepara un file ridotto. Controllalo prima di inviarlo."},
 {"Conferma / segnala problemi","Segnala quali versioni sospendere. Non le disinstalla."},
 {"Pulisci vista","Svuota il testo in questa finestra. I registri salvati in Cronologia restano disponibili."},
 {"Leggi cronologia","Mostra fino a 2.000 operazioni di Windows Update."},
 {"Motivo riavvio","Mostra le KB che chiedono il riavvio. Non riavvia."},
 {"Ultimo cumulativo","Cerca l’ultima patch cumulativa di sistema riuscita."},
 {"Aggiorna indice","Scarica i gruppi nuovi o cambiati. Può richiedere tempo."},
 {"Cerca e associa","Salva il collegamento tra software e voce del catalogo."},
 {"Rimuovi associazione","Scollega la voce del catalogo. Il software resta installato."},
 {"Controlla associati","Confronta le versioni sul catalogo. Non installa nulla."},
 {"Apri scheda su GitHub","Apre nel browser il riferimento pubblico del prodotto."}
 };
 class Guide {
  public TabPage Page;public FlowLayoutPanel Bar;public string Tip;
  public Guide(TabPage page,FlowLayoutPanel bar,string tip){Page=page;Bar=bar;Tip=tip;}
 }
 Button cancelJob;
 Label cancelWhy;
 string cancelId="",cancelState="";
 void ResetCancel(){cancelId="";cancelState="";cancelJob.Enabled=false;cancelWhy.Text=help[cancelJob.Text];cancelJob.AccessibleDescription=cancelWhy.Text;advice.SetToolTip(cancelJob,cancelWhy.Text);}
 void ShowCancel(Plan j){
  ResetCancel();cancelId=j.Id;cancelState=j.State;
  if(j.State=="Pianificata"||j.State=="Attesa riavvio"){
   cancelJob.Enabled=true;
   cancelWhy.Text=j.State=="Pianificata"?"Annulla l’attività del "+PM.Local(j.Start).ToString("g")+" prima che inizi. Non rimuove gli installer.":"Annulla soltanto il riavvio in attesa. Le modifiche già eseguite restano sul server.";
  }else cancelWhy.Text="Intervento aperto • "+j.State+". Le installazioni avviate non si possono interrompere qui.";
  cancelJob.AccessibleDescription=cancelWhy.Text;advice.SetToolTip(cancelJob,cancelWhy.Text);
 }
 void ServerPage(){
  var room=new Panel{Dock=DockStyle.Fill};
  var b=Page("Server",room,"Controlla il server. Cerca le patch in Windows e le versioni in Applicazioni. In Piano controlla la selezione prima di confermare.");
  ButtonFor(b,"Informazioni server",ServerDetails);
  ButtonFor(b,"Aggiorna dati",()=>{laterId="";RefreshHost();});
  ButtonFor(b,"Verifica riavvio",()=>LoadDiag(false));
  ButtonFor(b,"Genera report",()=>{Require();RunJob(()=>PM.Audit(),()=>{RefreshHistory();tabs.SelectedIndex=5;Write("Analisi salvata. Seleziona la sessione e apri la cartella.");});});
  ButtonFor(b,"Controlla backup Acronis",CheckBackup);
  ButtonFor(b,"Importa configurazione",ImportProfile);
  ButtonFor(b,"Esporta configurazione",()=>{
   Require();string dir=Path.Combine(PM.Home04,"Configurazioni");PM.SafeFolder(dir,true);
   var path=Path.Combine(dir,"Profilo-"+PM.NewId()+".json");
   PM.Put(path,PM.Json(PM.Prefs()));Info("Profilo salvato in "+path);
  });
  cancelJob=ButtonFor(b,"Annulla intervento",()=>{
   Require();string id=cancelId,state=cancelState;
   if(Ask(cancelWhy.Text+"\r\n\r\nConfermi per "+id+"?")){PM.Cancel(id,state);RefreshHost();}
  });
  cancelJob.EnabledChanged+=(s,e)=>cancelJob.BackColor=cancelJob.Enabled?KindColor(cancelJob.Text):Color.FromArgb(210,220,224);
  cancelJob.Enabled=false;
 }
 void ServerDetails(){
  if(controls.Items.Count==0){Info("Nessuna informazione disponibile. Premi Aggiorna dati e controlla il Registro.");return;}
  using(var f=new Form{Text="Informazioni server   /   "+Environment.MachineName,Font=Font,StartPosition=FormStartPosition.CenterParent,Size=FitBounds(Screen.FromControl(this).WorkingArea,new Size(1130,600)).Size}){
   var view=Grid(false,"Verifica:238","Risultato:780");
   foreach(ListViewItem row in controls.Items)view.Items.Add((ListViewItem)row.Clone());
   view.DoubleClick+=(s,e)=>{if(view.SelectedItems.Count==1)Info(view.SelectedItems[0].ToolTipText);};
   view.Resize+=(s,e)=>view.Columns[1].Width=Math.Max(450,view.ClientSize.Width-view.Columns[0].Width-26);
   var foot=Bar();foot.Dock=DockStyle.Bottom;
   ButtonFor(foot,"Chiudi",()=>f.Close());foot.Controls.Add(new Label{AutoSize=true,Text="Doppio clic sulla riga per leggere il valore completo.",Padding=new Padding(8,8,0,0)});
   f.Controls.Add(view);f.Controls.Add(foot);f.ShowDialog(this);
  }
 }
 static Color KindColor(string text){
  if(text=="Annulla intervento"||text=="Installa ora senza riavvio"||text=="Programma intervento")return Color.FromArgb(152,63,29);
  if(text.StartsWith("Scarica")||text.StartsWith("Importa")||text.StartsWith("Esporta")||text=="Aggiorna archivio"||text=="Gestisci spazio"||text=="Aggiorna indice"||text=="Scegli disco"||text=="Genera report"||text=="Apri cartella"||text=="Diagnostica ZIP"||text=="Cerca e associa"||text=="Rimuovi associazione"||text=="Conferma / segnala problemi"||text=="Gestisci sospensioni")return Teal;
  return Color.FromArgb(33,79,111);
 }
 public static string Step(int n){
  string[] hints={"1   Controlla il server","2   Scegli le patch di Windows","3   Seleziona le applicazioni","4   Rivedi il piano","Archivio locale","5   Controlla gli esiti","Registro della finestra","Cronologia Windows Update","Catalogo software"};
  return hints[n];
 }
 void GuidedTabs(){
  tabs.Multiline=true;
  foreach(Guide g in guides)WireGuide(g);
  var ribbon=new Panel{Dock=DockStyle.Top,BackColor=Color.FromArgb(221,235,240),Height=30};
  var stage=new Label{Dock=DockStyle.Fill,ForeColor=Navy,Padding=new Padding(12,4,0,0),AutoEllipsis=true,Font=new Font(Font,FontStyle.Bold)};
  ribbon.Controls.Add(stage);
  foreach(string key in new[]{"Intervento","File e impostazioni","Consultazione e scelta"}){
   ribbon.Controls.Add(new Label{Dock=DockStyle.Right,Text="■  "+key,TextAlign=ContentAlignment.MiddleLeft,Width=TextRenderer.MeasureText("■  "+key,Font).Width+15,ForeColor=KindColor(key=="Intervento"?"Programma intervento":key=="File e impostazioni"?"Esporta":"")});
  }
  Action step=()=>{if(tabs.SelectedIndex>=0)stage.Text=Step(tabs.SelectedIndex);};
  tabs.SelectedIndexChanged+=(s,e)=>step();step();
  Controls.Add(ribbon);Controls.SetChildIndex(ribbon,1);
 }
 void WireGuide(Guide g){
  bool server=g.Page==tabs.TabPages[0];
  var bar=g.Bar;var pg=g.Page;
  var buttons=bar.Controls.OfType<Button>().ToArray();
  var pad=new Panel{Dock=server?DockStyle.Fill:DockStyle.Top,AutoScroll=true,BackColor=Color.FromArgb(241,246,248),Height=150};
  var line=new Panel{Dock=DockStyle.Top,Height=48,BackColor=Color.White};
  var intro=new Label{Dock=DockStyle.Fill,Padding=new Padding(9,4,5,3),ForeColor=Navy,Text=g.Tip};
  var compact=new CheckBox{Dock=DockStyle.Right,Width=144,Text="Vista compatta",ForeColor=Navy,Cursor=Cursors.Hand};
  line.Controls.Add(intro);if(!server)line.Controls.Add(compact);
  var reasons=new List<Label>();
  foreach(Button key in buttons){
   key.Name=Commands06.Id(pg.Text,key.Text);
   var why=new Label{ForeColor=Navy,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,Text=help[key.Text]};
   key.AccessibleDescription=why.Text;key.BackColor=key==cancelJob?Color.FromArgb(210,220,224):KindColor(key.Text);key.AutoSize=false;key.Padding=new Padding(4,0,4,0);
   key.UseVisualStyleBackColor=false;advice.SetToolTip(key,why.Text);if(key==cancelJob)cancelWhy=why;
   pad.Controls.Add(key);pad.Controls.Add(why);reasons.Add(why);
  }
  bar.Visible=bar.Controls.Count>0;
  if(server){pg.Controls.RemoveAt(0);}
  pg.Controls.Add(pad);pg.Controls.SetChildIndex(pad,server?0:1);pg.Controls.Add(line);
  bool changing=false;
  Action layout=()=>{
   if(changing||pg.ClientSize.Width<100)return;
   changing=true;
   try{
    pad.SuspendLayout();pad.AutoScrollPosition=Point.Empty;
    int width=Math.Max(260,pg.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-12);
    int h=pg.Font.Height;
    int caption=TextRenderer.MeasureText(g.Tip,pg.Font,new Size(Math.Max(180,width-(server?16:compact.Width+10)),999),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height;
    line.Height=Math.Max(h+12,caption+12);
    int x=4,y=4;
    int cols=!server&&width>=h*43?2:1;
    int cell=width/cols;
    int buttonW=server?Math.Min(cell/2,h*14):Math.Min(cell*39/100,h*10);
    int rowH=0;
    for(int i=0;i<buttons.Length;i++){
     var key=buttons[i];var reason=reasons[i];
     reason.Visible=!compact.Checked;
     if(compact.Checked){
      int w=Math.Min(width-6,TextRenderer.MeasureText(key.Text,pg.Font).Width+22);
      if(x+w>width){x=4;y+=h+18;}
      key.SetBounds(x,y,w,h+13);x+=w+5;
     }else{
      if(i%cols==0){
       rowH=h*2+(server?16:10);
       for(int a=i;a<Math.Min(i+cols,buttons.Length);a++){
        rowH=Math.Max(rowH,TextRenderer.MeasureText(reasons[a].Text,pg.Font,new Size(Math.Max(90,cell-buttonW-20),999),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+10);
        rowH=Math.Max(rowH,TextRenderer.MeasureText(buttons[a].Text,pg.Font,new Size(Math.Max(60,buttonW-16),999),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+12);
       }
      }
      x=6+(i%cols)*cell;key.SetBounds(x,y+3,buttonW,Math.Max(h+12,rowH-8));
      reason.SetBounds(x+buttonW+10,y,Math.Max(90,cell-buttonW-20),rowH-2);
      if(i%cols==cols-1||i==buttons.Length-1)y+=rowH;
     }
    }
    int total=compact.Checked?y+h+18:y+3;
    if(!server)pad.Height=Math.Min(total,Math.Max(h*3+12,pg.ClientSize.Height*(buttons.Length>=9?49:41)/100));
    pad.AutoScrollMinSize=new Size(0,total);
   }finally{pad.ResumeLayout(true);changing=false;}
  };
  pg.Resize+=(s,e)=>layout();pg.VisibleChanged+=(s,e)=>layout();compact.CheckedChanged+=(s,e)=>layout();
  if(server)cancelWhy.TextChanged+=(s,e)=>layout();
  layout();
 }
}
}