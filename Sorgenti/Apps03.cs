using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
namespace Ramdac {
public partial class Dashboard {
 TextBox findApp=new TextBox{Width=175,AccessibleName="Cerca per programma o produttore"};
 CheckBox onlyNew=new CheckBox{Text="Solo aggiornamenti disponibili",AutoSize=true};
 Label appCounts=new Label{AutoSize=true,ForeColor=Navy,Padding=new Padding(8,4,0,0)};
 TextBox detail=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Bottom,Height=57,BackColor=Color.FromArgb(238,245,248),ForeColor=Navy,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None,AccessibleName="Azione consigliata"};
 HashSet<App> picked {get{return draft06.Applications;}}
 bool drawingApps,onlineChecked;
 CheckBox fullRepo=new CheckBox{Text="Mostra catalogo completo (anche per altri server)",AutoSize=true};
 public static bool CompatibleRow(IEnumerable<App> all,App profile){
  return all.Any(a=>a.Id!=""&&a.Code==profile.Code&&PM.Wanted(a)==profile.Kind);
 }
 public static string Mode(App a){
  if(PM.LocalVendor(a.Id))return "Installer manuale";
  if(PM.Advanced(a.Id))return "Con conferma";
  if(a.Id!="")return "Automatico";
  if(a.Name.StartsWith("Acronis")||a.Status.StartsWith("Protetto")||a.Status.StartsWith("Canale Microsoft"))return "Gestione esterna";
  return "Non gestito";
 }
 static string ResultFor(App a,bool offer){
  if(offer)return PM.Advanced(a.Id)?"Richiesto consenso":"Selezionabile";
  string s=a.Status;
  if(s.StartsWith("Avanzato")||s=="Profilo riconosciuto")return PM.LocalVendor(a.Id)?"Serve pacchetto":"Da cercare";
  if(s.StartsWith("Protetto")||s.StartsWith("Canale Microsoft"))return "Usa il produttore";
  if(s=="Solo inventario")return "Nessun profilo";
  if(s.StartsWith("Java"))return "Verifica manuale";
  if(s.StartsWith("Nessuna più recente"))return "Nessuna più recente";
  return s;
 }
 public static bool FilterRow(App a,string q,bool only,bool found){
  return (!only||found)&&(a.Name.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0||a.Vendor.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0);
 }
 static Label FieldCaption(string text){return new Label{Text=text,AutoSize=true,Padding=new Padding(5,5,0,0),ForeColor=Navy};}
 void ApplicationsPage(){
  var content=new Panel{Dock=DockStyle.Fill};
  content.Controls.Add(apps);content.Controls.Add(detail);
  var b=Page("Applicazioni",content,"Automatico • spunta di gruppo. Con conferma • scegli la singola app. Installer manuale • importa il file. Gestione esterna • usa il produttore. Non gestito • solo visibile. Errore • consulta Registro.");
  ButtonFor(b,"Cerca online",()=>SearchApps(false));ButtonFor(b,"Cerca in archivio",()=>SearchApps(true));
  ButtonFor(b,"Seleziona automatici",()=>{
   int n=0;
   foreach(ListViewItem it in apps.Items){var a=(App)it.Tag;if(offers.ContainsKey(a.Code)&&!PM.Advanced(a.Id)){it.Checked=true;n++;}}
   if(n==0)Info("Nessun aggiornamento automatico visibile. Cerca le versioni o modifica i filtri. I programmi con conferma richiedono una spunta individuale.");
  });
  ButtonFor(b,"Deseleziona",()=>{picked.Clear();ClearChecked(apps);CountApps();});
  ButtonFor(b,"Gestisci applicazione",ManageApp);
  ButtonFor(b,"Dettagli tecnici",()=>{
   PM.Check(apps.SelectedItems.Count==1,"Seleziona un’applicazione.");
   App a=(App)apps.SelectedItems[0].Tag;Package pkg;
   Info(Explain(a)+"\r\n\r\n"+(a.Key.StartsWith("HKCU|")?"Utente corrente • sola lettura":"Macchina • HKLM")+"\r\nArchitettura "+a.Arch+" • "+a.Evidence+"\r\nTipo rilevato "+a.Kind+" • Lingua "+(PM.AppLanguage(a)==""?"secondo il profilo":PM.AppLanguage(a))+"\r\nProfilo "+a.Id+(offers.TryGetValue(a.Code,out pkg)?"\r\nPacchetto "+pkg.FileName+"\r\nSHA-256 "+pkg.Hash:""));
  });
  ButtonFor(b,"Gestisci sospensioni",()=>Review(inventory.Where(x=>x.Id!="").ToList(),null));
  b.Controls.Add(FieldCaption("Nome o produttore"));b.Controls.Add(findApp);b.Controls.Add(onlyNew);b.Controls.Add(appCounts);
  apps.ItemCheck+=(s,e)=>{
   if(drawingApps)return;
   var a=(App)apps.Items[e.Index].Tag;
   if(!offers.ContainsKey(a.Code)){e.NewValue=CheckState.Unchecked;detail.Text=Explain(a);return;}
   if(e.NewValue==CheckState.Checked)picked.Add(a);else picked.Remove(a);CountApps();
  };
  apps.SelectedIndexChanged+=(s,e)=>{if(!drawingApps)ExplainRow();};
  findApp.TextChanged+=(s,e)=>{if(!drawingApps)DisplayApps();};
  onlyNew.CheckedChanged+=(s,e)=>{if(!drawingApps)DisplayApps();};
 }
 void ResetFind(){drawingApps=true;try{picked.Clear();onlineChecked=false;findApp.Clear();onlyNew.Checked=false;}finally{drawingApps=false;}}
 int HiddenCount(){return picked.Count-apps.Items.Cast<ListViewItem>().Count(x=>picked.Contains((App)x.Tag));}
 string PickNote(){
  int hidden=HiddenCount();
  return hidden<=0?"":hidden==1?"   •   1 app selezionata nascosta dai filtri":"   •   "+hidden+" app selezionate nascoste dai filtri";
 }
 void CountApps(){
  appCounts.Text="Visibili  "+apps.Items.Count+"   •   Selezionate  "+picked.Count+PickNote();
 }
 void RenderApps(){DisplayApps();RenderCatalog();}
 void DisplayApps(){
  drawingApps=true;apps.BeginUpdate();
  try{
   apps.Items.Clear();
   foreach(var a in inventory){
    Package p;bool available=offers.TryGetValue(a.Code,out p);
    if(!FilterRow(a,findApp.Text.Trim(),onlyNew.Checked,available))continue;
    var it=Row(apps,a,a.Name,a.Version,a.Arch,available?p.Version:"",ResultFor(a,available),Mode(a),a.Vendor,a.Evidence);
    it.Checked=picked.Contains(a)&&available;
    it.ForeColor=available?(PM.Advanced(a.Id)?Color.FromArgb(145,67,0):Teal):a.Status.StartsWith("Errore")?Color.Firebrick:Navy;
    it.ToolTipText=Explain(a);
   }
  }finally{apps.EndUpdate();drawingApps=false;}
  CountApps();ExplainRow();
 }
 string Explain(App a){
  Package p;string line=a.Name+"   •   "+Mode(a)+"   •   ";
  if(offers.TryGetValue(a.Code,out p)){
   string where=localOnly||PM.LocalVendor(a.Id)?"Archivio locale":new Uri(p.Url).Host;
   return line+where+"   •   "+a.Version+" → "+p.Version+"   •   "+a.Status+"\r\n"+(PM.Advanced(a.Id)?"Spunta questa riga e verifica le dipendenze in Piano. Serve la tua conferma.":"Spunta questa riga oppure usa Seleziona automatici. Passa a Piano per controllare prima di installare.");
  }
  if(PM.LocalVendor(a.Id))return line+a.Status+" • Usa Gestisci applicazione per importare l’installer firmato. Poi cerca in archivio. Installazione immediata e separata.";
  if(a.Name.StartsWith("Acronis"))return line+"Usa Gestisci applicazione per aprire la console Acronis nel browser.";
  if(a.Status.StartsWith("Canale Microsoft"))return line+"Usa Gestisci applicazione per aprire la pagina Microsoft.";
  if(a.Key.StartsWith("HKCU|"))return line+"Installazione dell’utente corrente. Usa il suo programma di aggiornamento. Il piano gestisce solo installazioni della macchina.";
  if(a.Id=="")return line+(a.Status.Contains("ambigua")||a.Status.StartsWith("Più")?a.Status+". ":"")+(Mode(a)=="Gestione esterna"?"Aggiorna con gli strumenti del produttore o del fornitore.":"Nessun profilo sicuro per questa installazione. In Catalogo puoi confrontare le versioni senza installare.");
  string s=ResultFor(a,false);
  return line+(s=="Da cercare"?"Scegli Cerca online o Cerca in archivio.":a.Status+(a.Status.StartsWith("Sospesa")?" • Verifica in Gestisci sospensioni.":""));
 }
 void ExplainRow(){detail.Text=apps.SelectedItems.Count==1?Explain((App)apps.SelectedItems[0].Tag):
  "Seleziona una riga per leggere come procedere. Ordina cliccando sul titolo di una colonna.\r\nI filtri conservano le spunte. Deseleziona le rimuove tutte. Una nuova ricerca azzera la selezione delle app.";}
 void ManageApp(){
  Require();PM.Check(apps.SelectedItems.Count==1,"Fai clic sul nome di un’applicazione.");
  var a=(App)apps.SelectedItems[0].Tag;
  if(PM.LocalVendor(a.Id)){VendorFile(a);return;}
  if(a.Name.StartsWith("Acronis")){Process.Start("https://cloud.acronis.com/");return;}
  if(a.Status.StartsWith("Canale Microsoft")){
   Process.Start(a.Name.Contains("WebView")?"https://developer.microsoft.com/microsoft-edge/webview2/":a.Name.Contains("OneDrive")?"https://support.microsoft.com/onedrive":"https://www.microsoft.com/edge/business/download");return;
  }
  Info(Explain(a));
 }
 void PickCompatible(){
  Require();int n=0;
  foreach(ListViewItem it in repo.Items){
   string name=(string)it.Tag;
   it.Checked=inventory.Any(a=>a.Id!=""&&PM.Product(a.Id)==name&&!preferences.Exclude.Contains(a.Id)&&(!onlineChecked||offers.ContainsKey(a.Code)));
   if(it.Checked)n++;
  }
  Write("Prodotti selezionati  "+n);if(n==0)Info("Nessuna corrispondenza. Prova Cerca online o scegli manualmente i prodotti.");
 }
}
}