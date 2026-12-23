using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Ramdac {
public partial class Dashboard {
 CheckBox rdp=new CheckBox{Text="Consenti solo sessioni RDP disconnesse (rischio perdita lavoro aperto)",AutoSize=true};
 CheckBox dcAllow=new CheckBox{Text="DC • ho verificato replica, DNS, backup e disponibilità di un altro DC",AutoSize=true};
 CheckBox hvAllow=new CheckBox{Text="Host Hyper-V isolato • autorizzo manutenzione con tutte le VM spente e senza riavvio",AutoSize=true};
 public static Rectangle FitBounds(Rectangle w,Size desired){
  int width=Math.Min(desired.Width,Math.Max(1,w.Width-24)),height=Math.Min(desired.Height,Math.Max(1,w.Height-34));
  return new Rectangle(w.Left+(w.Width-width)/2,w.Top+(w.Height-height)/2,width,height);
 }
 void FitWindow(){
  Rectangle w=Screen.FromControl(this).WorkingArea;
  MinimumSize=new Size(Math.Min(w.Width-24,820),Math.Min(w.Height-34,490));
  Bounds=FitBounds(w,Size);
  tabs.Multiline=true;
 }
 void SyncLast(){
  foreach(var row in history.Items.Cast<ListViewItem>().Take(30)){
   try{
    var j=(Plan)row.Tag;
    if(j.Host!=Environment.MachineName||j.User!=PM.Sid)continue;
    var file=PM.StateFile(j,"Report.html");
    if(!File.Exists(file))continue;
    var dest=Path.Combine(PM.ReportDir(j),"Report.html");
    if(!File.Exists(dest)||File.GetLastWriteTimeUtc(file)>File.GetLastWriteTimeUtc(dest))PM.CopyForReader(j);
   }catch(Exception e){Write("Esportazione locale • "+PM.Err(e));break;}
  }
 }
 bool Permissions(Plan j,bool scheduled){
  PM.Check(host.Eligible,"Sistema in sola analisi.");
  PM.Check(PM.InstallSpace(host.GB,j.Reserve),"Spazio sul sistema insufficiente. Liberi "+host.GB+" GB interi, richiesti "+j.Reserve+" GB.");
  PM.Check(!host.Reboot,"Riavvio già richiesto. Apri Server → Riavvio? e verifica le KB.");
  if(backupResult!=null){
   PM.Check(!backupResult.Stop,"Controllo Acronis negativo o incompleto. Verifica e aggiorna la lettura.");
   PM.Check((DateTime.UtcNow-backupResult.CheckTime).TotalMinutes<30,"Lettura Acronis scaduta. Aggiorna la verifica.");
  }
  PM.Check(!host.Hyper||j.PermitHost&&j.Reboot==0,"Host Hyper-V: conferma la fermata di tutte le VM, senza riavvio.");
  if(j.PermitHost&&!Ask("Confermi la manutenzione dell’host non in cluster? Le VM devono restare spente per tutto l’intervento."))return false;
  if(j.Reboot>0&&host.Role>=4){
   PM.Check(j.PermitDC,"Autorizzazione DC assente.");
   if(!Ask("Riavvio del controller di dominio "+j.Host+". Hai verificato il secondo DC e che non siano programmati interventi contemporanei?"))return false;
  }
  if(j.IgnoreDisconnected&&!Ask("Una sessione RDP disconnessa può avere dati non salvati. Confermi la deroga per questo solo intervento?"))return false;
  var special=j.Apps.Where(c=>PM.Advanced(c.Before.Id)).ToList();
  if(special.Count==0)return true;
  PM.Check(!special.Any(c=>PM.LocalVendor(c.Before.Id))||(!scheduled&&j.Apps.Count==1&&j.Updates.Count==0),"VMware Tools e PDFCreator richiedono un intervento immediato dedicato, senza altre patch.");
  foreach(var c in special){
   string id=c.Target.Id;
   string why=id==PM.Java?"Verifica licenza Oracle, compatibilità, UniFi e dipendenze Java. Solo JRE 8 della stessa architettura.":
    id==PM.VM?"Rischio interruzione rete, driver, VSS e sessione RDP. Usa console hypervisor, backup verificato e nessuna attività in corso.":
    id==PM.PDF?"Verifica licenza, driver della stampante PDF e code inattive. Solo MSI aziendale originale.":
    PM.Reader(id)?"Controlla licenza e canale Reader DC, lingua MUI e che non sia presente Acrobat Pro.":
    id==PM.RAR?"Conferma licenza e lingua del pacchetto disponibile.":
    "Verifica canale, configurazione, licenza e compatibilità di servizi o script dipendenti.";
   if(!Ask(c.Before.Name+" → "+c.Target.Version+"\r\n"+why+"\r\nOrigine: "+(PM.LocalVendor(id)?"Pacchetto fornito dal tecnico":c.Target.Url)+"\r\nAutorizzi questa applicazione?"))return false;
  }
  j.Advanced=true;return true;
 }
 void AdvancedPanel(){
  Require();
  using(var f=new Form{Text="Aggiornamenti avanzati • seleziona il software",Size=new Size(930,560),StartPosition=FormStartPosition.CenterParent,Font=Font}){
   var g=Grid(false,"Prodotto:310","Installata:120","Modalità:445");
   foreach(var a in inventory){
    string status="";
    if(PM.Advanced(a.Id))status=PM.LocalVendor(a.Id)?"Pacchetto locale firmato • intervento dedicato":"Cerca online e spunta singolarmente in Applicazioni";
    else if(a.Name.StartsWith("Acronis"))status="Console Acronis • verifica attività e aggiornamento agente";
    else if(a.Status.Contains("guida avanzata"))status="Aggiornamento tramite canale Microsoft";
    if(status!="")Row(g,a,a.Name,a.Version,status);
   }
   Func<App> current=()=>{PM.Check(g.SelectedItems.Count==1,"Seleziona un prodotto dall’elenco.");return (App)g.SelectedItems[0].Tag;};
   var bar=Bar();bar.Dock=DockStyle.Bottom;
   ButtonFor(bar,"Importa VMware / PDFCreator",()=>{var a=current();PM.Check(PM.LocalVendor(a.Id),"Seleziona VMware Tools o PDFCreator.");f.Close();BeginInvoke(new Action(()=>VendorFile(a)));});
   ButtonFor(bar,"Console Acronis",()=>Process.Start("https://cloud.acronis.com/"));
   ButtonFor(bar,"Canale Microsoft",()=>{
    string n=current().Name;PM.Check(n.StartsWith("Microsoft "),"Seleziona un prodotto Microsoft.");
    Process.Start(n.Contains("WebView")?"https://developer.microsoft.com/microsoft-edge/webview2/":n.Contains("OneDrive")?"https://support.microsoft.com/onedrive":"https://www.microsoft.com/edge/business/download");
   });
   ButtonFor(bar,"Chiudi",()=>f.Close());f.Controls.Add(g);f.Controls.Add(bar);f.ShowDialog(this);
  }
 }
 void VendorFile(App a){
  var dialog=new OpenFileDialog{Filter=a.Id==PM.VM?"Installer VMware Tools|*.exe":"PDFCreator MSI aziendale|*.msi"};
  if(dialog.ShowDialog()!=DialogResult.OK)return;
  string src=dialog.FileName;
  using(var f=new Form{Text="Pacchetto fornito dal tecnico • "+a.Id,Width=770,Height=335,StartPosition=FormStartPosition.CenterParent,Font=Font}){
   var hash=new TextBox{Width=690};var ver=new TextBox{Width=220};
   var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,Padding=new Padding(8)};
   panel.Controls.Add(new Label{Text="Installa solo pacchetti originali verificati separatamente. Controlla architettura "+a.Arch+" e canale. Inserisci la versione numerica prevista nel registro dopo l’aggiornamento "+a.Version+".",Width=680,Height=58});
   panel.Controls.Add(ver);panel.Controls.Add(new Label{Text="SHA-256 ottenuto da una fonte fidata indipendente",AutoSize=true});panel.Controls.Add(hash);
   bool ok=false;ButtonFor(panel,"Valida e archivia",()=>{ok=true;f.Close();});f.Controls.Add(panel);f.ShowDialog(this);if(!ok)return;
   string type=PM.Kind(a.Id);
   var p=new Package{Id=a.Id,Arch=a.Arch,Lang="",Version=ver.Text.Trim(),Url="https://local.invalid/approved."+type,Type=type,Hash=hash.Text.Trim().ToUpperInvariant()};
   PM.Validate(p);PM.Check(PM.Ver(p.Version)>=PM.Ver(a.Version),"Una versione precedente all’attuale non può essere importata qui.");
   PM.Check(a.Id!=PM.VM||Regex.IsMatch(Path.GetFileName(src),@"(?i)^(VMware-tools-.*-x86_64|setup64)\.exe$"),"Richiesto installer originale VMware Tools x64.");
   PM.Check(a.Id!=PM.PDF||Path.GetFileName(src).StartsWith("PDFCreator",StringComparison.OrdinalIgnoreCase),"Nome del pacchetto inatteso.");
   RunJob(()=>{using(PM.Lock()){PM.Free();PM.Prepare(p,Live(null),src);}},()=>Info("Pacchetto archiviato. In Applicazioni seleziona Usa archivio locale e verifica il piano."));
  }
 }
}
}