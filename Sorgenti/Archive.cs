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
 void RepoPage(){
  var b=Page("Archivio",repo,"Vedi i pacchetti compatibili con le installazioni rilevate, inclusi quelli a 32 bit su Windows a 64 bit. Per preparare un altro PC mostra il catalogo completo. La modifica del filtro azzera le spunte.");
  ButtonFor(b,"Scegli disco",Volume);ButtonFor(b,"Seleziona compatibili",PickCompatible);
  b.Controls.Add(fullRepo);fullRepo.CheckedChanged+=(s,e)=>{try{if(ready)FillRepo();}catch(Exception x){Error(x);}};
  ButtonFor(b,"Scarica selezionati",Download);ButtonFor(b,"Esporta",Export);ButtonFor(b,"Importa pacchetti",Import);ButtonFor(b,"Apri archivio",()=>{Require();PM.OpenFile(PM.Repo);});
 }
 void FillRepo(){
  var items=PM.LocalPackages();repo.Items.Clear();
  foreach(string id in PM.IDs)foreach(string arch in new[]{"x64","x86"})
   foreach(string lang in PM.Mozilla(id)?new[]{"it","en-US"}:new[]{""})
    foreach(string type in (PM.Mozilla(id)||id=="7zip.7zip"||id=="VideoLAN.VLC")?new[]{"exe","msi"}:new[]{PM.Kind(id)}){
     if(!PM.Fits(id,arch)||PM.LocalVendor(id))continue;
     var a=new App{Id=id,Arch=arch,Lang=lang,Kind=type};
     if(!fullRepo.Checked&&!CompatibleRow(inventory,a))continue;
     var matches=items.Where(p=>p.Code==a.Code&&p.Type==type).OrderByDescending(x=>PM.Ver(x.Version)).ToList();
     Row(repo,a,id,arch,lang,type,matches.Count==0?"—":matches.First().Version,matches.Count+" copie");
    }
 }
 List<App> SelectedRepo(){
  Require();var rows=repo.CheckedItems.Cast<ListViewItem>().Select(x=>(App)x.Tag).ToList();
  PM.Check(rows.Count>0,"Seleziona almeno un profilo.");return rows;
 }
 void Download(){
  var rows=SelectedRepo();int ok=0;
  RunJob(()=>{
   using(PM.Lock()){
    PM.Free();var cache=new Dictionary<string,string>();
    foreach(var a in rows)try{
     if(!cache.ContainsKey(a.Id))cache[a.Id]=PM.Latest(a.Id);
     var p=PM.Lookup(a.Id,a.Arch,a.Lang,cache[a.Id],a.Kind);PM.Prepare(p,Live(null),null);ok++;
    }catch(Exception e){Write(a.Code+" • "+PM.Err(e));}
   }
  },()=>{FillRepo();Info("Pacchetti verificati: "+ok+" su "+rows.Count+". Per i dettagli apri Registro.");});
 }
 void Export(){
  var rows=SelectedRepo();var dialog=new FolderBrowserDialog{Description="Destinazione del repository. Verrà creata una nuova sottocartella."};
  if(dialog.ShowDialog()!=DialogResult.OK)return;
  string dest=Path.Combine(dialog.SelectedPath,"RPM-"+PM.NewId()),sha="";
  RunJob(()=>{
   using(PM.Lock()){
    PM.Free();var items=PM.LocalPackages().Where(x=>rows.Any(a=>a.Code==x.Code&&a.Kind==x.Type)).ToList();
    PM.Check(items.Count>0,"Nessun installer locale per la selezione.");Directory.CreateDirectory(dest);
    foreach(var p in items){PM.VerifyFile(p,PM.Cached(p));File.Copy(PM.Cached(p),Path.Combine(dest,p.FileName));}
    var file=Path.Combine(dest,"Indice.json");PM.Put(file,PM.Json(items));sha=PM.Hash(file);
   }
  },()=>Confirm("Copia l’impronta su un canale fidato separato",dest+"\r\n\r\nSHA-256 indice:\r\n"+sha,""));
 }
 void Import(){
  Require();var select=new OpenFileDialog{Filter="Indice repository|Indice.json"};if(select.ShowDialog()!=DialogResult.OK)return;
  string src=select.FileName,expected="";
  using(var f=new Form{Size=new Size(740,165),Text="Incolla SHA-256 ricevuto separatamente dal tecnico che ha preparato l’archivio",StartPosition=FormStartPosition.CenterParent}){
   var field=new TextBox{Dock=DockStyle.Top,Font=Font};var b=Bar();b.Dock=DockStyle.Bottom;
   ButtonFor(b,"Verifica e importa",()=>{expected=field.Text.Trim().ToUpperInvariant();f.Close();});f.Controls.Add(field);f.Controls.Add(b);f.ShowDialog(this);
  }
  if(expected=="")return;
  RunJob(()=>{
   using(PM.Lock()){
    PM.Free();PM.Plain(src);PM.Check(new FileInfo(src).Length<1000000,"Indice troppo grande.");
    string index=Path.Combine(PM.Root,"ingresso-"+Guid.NewGuid().ToString("N")+".json");
    try{
     File.Copy(src,index);PM.Check(PM.Hash(index)==expected,"Impronta indice non corrispondente.");
     var packages=PM.Read<List<Package>>(index);PM.Check(packages.Count<=120,"Troppi file");
     foreach(var p in packages){PM.Validate(p);PM.Prepare(p,Live(null),Path.Combine(Path.GetDirectoryName(src),p.FileName));}
    }finally{if(File.Exists(index))File.Delete(index);}
   }
  },()=>{FillRepo();Info("Importazione completata e verificata.");});
 }
 void HistoryPage(){
  var b=Page("Cronologia",history,"Seleziona una sessione per aprire i risultati o confermare le versioni. Il pulsante ZIP produce una diagnostica ridotta senza inventario né log grezzi. Controllala prima di condividerla.");
  ButtonFor(b,"Aggiorna",()=>{Require();RefreshHistory();});ButtonFor(b,"Riepilogo",ShowReport);
  ButtonFor(b,"Apri cartella",()=>PM.OpenFile(PM.CopyForReader(SelectedJob())));ButtonFor(b,"Diagnostica ZIP",Diagnostic);
  ButtonFor(b,"Conferma / segnala problemi",()=>{var j=SelectedJob();Review(j.Changed,j);});
  history.DoubleClick+=(s,e)=>{try{ShowReport();}catch(Exception x){Error(x);}};
 }
 void RefreshHistory(){
  history.Items.Clear();
  foreach(var file in Directory.GetDirectories(PM.Hist).OrderByDescending(x=>x)){
   try{
    PM.Plain(file);string record=Path.Combine(file,"Piano.json");if(!File.Exists(record))continue;
    var j=PM.Read<Plan>(record);PM.Check(j.Id==Path.GetFileName(file),"Sessione incoerente");
    Row(history,j,j.Id,j.State,j.OS,j.Review?"Da verificare":"—");
   }catch(Exception e){Write("Cronologia: "+PM.Err(e));}
  }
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
  if(dialog.ShowDialog()!=DialogResult.OK)return;
  var data=File.ReadAllLines(PM.StateFile(j,"Eventi.jsonl")).Select(x=>PM.Parse<Entry>(x)).ToList();
  var summary=new StringBuilder("RAMDAC 0.3 | "+j.OS+" | "+j.State+"\r\n");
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
   using(var f=new Form{Size=new Size(970,520),MinimumSize=new Size(760,350),StartPosition=FormStartPosition.CenterParent,Text="RAMDAC | Versioni attualmente installate",Font=Font}){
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
     foreach(ListViewItem item in grid.Items){
      App a=(App)item.Tag;PM.Mark(PM.Rule(r,a.Code),a.Version,!all&&item.Checked);
     }
     PM.Put(PM.Policies,PM.Json(r));
     if(j!=null){j.Review=false;PM.Save(j);var log=new Log(PM.Folder(j.Id));log.Info("Software","Revisione operatore completata. Segnalazioni: "+(all?0:grid.CheckedItems.Count));foreach(ListViewItem it in grid.CheckedItems)if(!all)log.Warn("Software","Sospensione "+((App)it.Tag).Name+" "+((App)it.Tag).Version);log.Report(j);}
     f.Close();
    };
    ButtonFor(bottom,"Tutte funzionanti",()=>save(true));ButtonFor(bottom,"Salva eccezioni",()=>save(false));
    ButtonFor(bottom,"Riprendi selezionata",()=>{
     PM.Check(grid.SelectedItems.Count==1,"Evidenzia una riga.");var a=(App)grid.SelectedItems[0].Tag;var pol=PM.Rule(r,a.Code);
     if(Ask("Riprendere le offerte successive per "+a.Name+"? Le versioni segnalate restano escluse.")){pol.Hold=false;PM.Put(PM.Policies,PM.Json(r));f.Close();}
    });
    ButtonFor(bottom,"Trova copia buona",()=>{
     PM.Check(grid.SelectedItems.Count==1,"Evidenzia una riga.");App a=(App)grid.SelectedItems[0].Tag;var pol=PM.Rule(r,a.Code);
     PM.Check(pol.Good!="","Nessuna conferma precedente.");var p=PM.FindLocal(a,pol.Good);PM.Check(p!=null,"Installer non disponibile.");
     PM.VerifyFile(p,PM.Cached(p));Info("Copia verificata: "+p.FileName+"\r\nIl downgrade è manuale. Verifica prima dati, profili e procedura del produttore.");
     Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"/select,\""+PM.Cached(p)+"\"");
    });
    f.Controls.Add(grid);f.Controls.Add(top);f.Controls.Add(bottom);f.ShowDialog(this);
   }
   offers.Clear();ResetFind();inventory=cur;RenderApps();RefreshHistory();FillRepo();
  }
 }
}}
