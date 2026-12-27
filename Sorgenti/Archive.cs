using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Text;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Ramdac {
public partial class Dashboard {
 void HistoryPage(){
  var b=Page("Cronologia",history,"Doppio clic su una sessione per avanzamento e registri in diretta, incluso CBS. Riepilogo apre il risultato. Controlla la diagnostica prima di condividerla.");
  ButtonFor(b,"Aggiorna",()=>{Require();RefreshHistory();});ButtonFor(b,"Riepilogo",ShowReport);
  ButtonFor(b,"Apri cartella",()=>{var j=SelectedJob();PM.OpenFile(PM.CopyForReader(j,PM.ReadOutcome(j)));});ButtonFor(b,"Diagnostica ZIP",Diagnostic);
  ButtonFor(b,"Conferma / segnala problemi",()=>{var j=SelectedJob();Review(j.Changed,j);});
  history.ItemActivate+=(s,e)=>{try{Show05(SelectedJob());}catch(Exception x){Error(x);}};
 }
 void RefreshHistory(){
  history.Items.Clear();
  foreach(var file in Directory.GetDirectories(PM.Hist).OrderByDescending(x=>x)){
   try{
    PM.Plain(file);string record=Path.Combine(file,"Piano.json");if(!File.Exists(record))continue;
    var j=PM.Read<Plan>(record);PM.Check(j.Id==Path.GetFileName(file),"Sessione incoerente");
    AddHistoryRow(history,j);
   }catch(Exception e){Write("Cronologia: "+PM.Err(e));}
  }
 }
 internal static ListViewItem AddHistoryRow(ListView list,Plan j){
  var result=PM.ReadOutcome(j);
  return Row(list,j,j.Id,result.State,result.Counts,j.OS,j.Review?"Da verificare":"—");
 }
 Plan SelectedJob(){
  Require();PM.Check(history.SelectedItems.Count==1,"Seleziona una sessione.");
  return PM.Read<Plan>(PM.Record(((Plan)history.SelectedItems[0].Tag).Id));
 }
 void ShowReport(){
  var j=SelectedJob();if(PM.Results(j)&&File.Exists(PM.StateFile(j,"finita")))PM.Put(PM.StateFile(j,"letto"),DateTime.Now.ToString());
 }
 void Diagnostic(){
  var j=SelectedJob();
  var dialog=new SaveFileDialog{FileName="Diagnostica-"+j.Id+".zip",Filter="Archivio|*.zip"};
  if(dialog.ShowDialog(this)!=DialogResult.OK)return;
  var result=PM.ReadOutcome(j);
  var data=result.Events;
  var summary=new StringBuilder("Ramdac Patch Manager "+Release.Name+" | "+j.OS+" | "+result.State+" | "+result.Counts+"\r\n");
  foreach(var e in data){
   string codes=String.Join(" ",Regex.Matches(e.Message,@"(?i)\b(0x[0-9a-f]{8}|KB[0-9]{6,9}|HTTP [0-9]{3}|codice [0-9]{1,6})\b").Cast<Match>().Select(m=>m.Value));
   summary.AppendLine(e.Time+" | "+e.Area+" | "+e.Level+" | "+codes);
  }
  foreach(var c in j.Apps)summary.AppendLine(c.Target.Id+" "+c.Before.Version+" → "+c.Target.Version);
  using(var zip=ZipFile.Open(dialog.FileName,ZipArchiveMode.Create)){
   using(var writer=new StreamWriter(zip.CreateEntry("Diagnostica.txt").Open(),Encoding.UTF8))writer.Write(summary.ToString());
  }Info("ZIP creato. Include orari, sistema operativo, codici ed eventuali versioni dei profili aggiornati.");
 }
 void Review(List<App> list,Plan j){
  Require();PM.Check(list.Count>0,"Nessuna versione applicativa da confermare.");
  using(PM.Lock()){
   PM.Free();
   var cur=PM.Inventory();var r=PM.Rules();var found=cur.Where(a=>a.Id!=""&&list.Any(x=>x.Code==a.Code&&x.Version==a.Version)).ToList();
   PM.Check(found.Count>0,"Le versioni sono cambiate. Ripeti l’inventario.");
   bool changed=false;
   using(var f=new Layout06{Size=new Size(970,520),StartPosition=FormStartPosition.CenterParent,Text="Ramdac Patch Manager | Versioni attualmente installate",Font=Font}){
    var grid=Grid(true,"Programma:270","Attuale:140","Buona confermata:165","Stato:165","Installer buono:150");
    foreach(var a in found){
     var pol=PM.Rule(r,a.Code);var old=pol.Good==""?null:PM.FindLocal(a,pol.Good);
     var item=Row(grid,a,a.Name,a.Version,pol.Good,pol.Hold?"Sospesa":"Attiva",old==null?"Assente":"In archivio");
     item.Checked=pol.Hold;
    }
    var top=new Label{Dock=DockStyle.Top,Height=68,Padding=new Padding(8),Text="Spunta SOLO le applicazioni problematiche. Salva eccezioni le sospende e conferma tutte le altre visibili. Le versioni diverse da quelle della sessione sono escluse. Se non sei sicuro chiudi senza salvare."};
    var bottom=Bar();bottom.Dock=DockStyle.Bottom;
    Action<bool> save=all=>{
     if(!Ask(all?"Confermare tutte le versioni visibili, rimuovendo le relative sospensioni?":"Sospendere "+grid.CheckedItems.Count+" versioni e confermare le altre "+(grid.Items.Count-grid.CheckedItems.Count)+"? Nessuna disinstallazione."))return;
     if(!AllowReset06(false,true))return;
     foreach(ListViewItem item in grid.Items){
      App a=(App)item.Tag;PM.Mark(PM.Rule(r,a.Code),a.Version,!all&&item.Checked);
     }
     PM.Put(PM.Policies,PM.Json(r));changed=true;
     if(j!=null){j.Review=false;PM.Save(j);var log=new Log(PM.Folder(j.Id));log.Info("Software","Revisione operatore completata. Segnalazioni: "+(all?0:grid.CheckedItems.Count));foreach(ListViewItem it in grid.CheckedItems)if(!all)log.Warn("Software","Sospensione "+((App)it.Tag).Name+" "+((App)it.Tag).Version);log.Report(j);}
     f.Close();
    };
    ButtonFor(bottom,"Tutte funzionanti",()=>save(true));ButtonFor(bottom,"Salva eccezioni",()=>save(false));
    ButtonFor(bottom,"Riprendi selezionata",()=>{
     PM.Check(grid.SelectedItems.Count==1,"Evidenzia una riga.");var a=(App)grid.SelectedItems[0].Tag;var pol=PM.Rule(r,a.Code);
     if(Ask("Riprendere le offerte successive per "+a.Name+"? Le versioni segnalate restano escluse.")&&AllowReset06(false,true)){pol.Hold=false;PM.Put(PM.Policies,PM.Json(r));changed=true;f.Close();}
    });
    ButtonFor(bottom,"Trova copia buona",()=>{
     PM.Check(grid.SelectedItems.Count==1,"Evidenzia una riga.");App a=(App)grid.SelectedItems[0].Tag;var pol=PM.Rule(r,a.Code);
     PM.Check(pol.Good!="","Nessuna conferma precedente.");var p=PM.FindLocal(a,pol.Good);PM.Check(p!=null,"Installer non disponibile.");
     PM.VerifyFile(p,PM.Cached(p));Info("Copia verificata: "+p.FileName+"\r\nIl downgrade è manuale. Verifica prima dati, profili e procedura del produttore.");
     Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"/select,\""+PM.Cached(p)+"\"");
    });
    f.Controls.Add(grid);f.Controls.Add(top);f.Controls.Add(bottom);f.ShowDialog(this);
   }
   AfterReview06(changed,cur);
  }
 }
 void AfterReview06(bool changed,List<App> cur){
  if(!changed)return;
  offers.Clear();ResetFind();inventory=cur;RenderApps();RefreshHistory();FillRepo();
  SourceStatus06(false,"regole aggiornate, ripeti la ricerca");
 }
}}
