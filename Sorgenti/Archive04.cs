using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
namespace Ramdac {
public partial class Dashboard {
 CheckBox offline=new CheckBox{Text="Solo archivio locale",AutoSize=true};
 Label amount=FieldCaption("");
 List<Package> portable=new List<Package>();
 string archiveProblem="";
 void RepoPage(){
  var b=Page("Archivio",repo,"Una riga per prodotto. Per altri server mostra tutti i prodotti e scarica le varianti supportate. Cambiare il filtro dei prodotti azzera le spunte. Doppio clic per i dettagli.");
  fullRepo.Text="Mostra tutti i prodotti";
  b.Controls.Add(fullRepo);b.Controls.Add(offline);b.Controls.Add(amount);
  fullRepo.CheckedChanged+=(s,e)=>{if(ready)DrawRepo();};
  offline.CheckedChanged+=(s,e)=>{
   if(offline.Checked&&ready&&!archiveGuide06&&!AllowReset06(false,true)){offline.Checked=false;return;}
   if(!offline.Checked)archiveGuide06=false;PM.OfflineApps=offline.Checked;UpdateNetwork();
   if(ready&&offline.Checked){offers.Clear();ResetFind();RenderApps();Write("Modalità locale attiva. In Applicazioni scegli Cerca in archivio.");}};
  ButtonFor(b,"Seleziona compatibili",PickCompatible);
  ButtonFor(b,"Scarica selezionati",()=>StartDownload(false));
  ButtonFor(b,"Aggiorna archivio",()=>StartDownload(true));
  ButtonFor(b,"Dettagli tecnici",RepoDetails);
  ButtonFor(b,"Esporta archivio",Export);
  ButtonFor(b,"Importa archivio",Import);
  ButtonFor(b,"Verifica integrità",VerifyArchive);
  ButtonFor(b,"Gestisci spazio",Space);
  ButtonFor(b,"Apri archivio",()=>{Require();PM.SafeFolder(PM.Portable,true);PM.OpenFile(PM.Portable);});
  ButtonFor(b,"Scegli disco",Volume);
  repo.ItemActivate+=(s,e)=>{try{RepoDetails();}catch(Exception x){Error(x);}};
 }
 void UpdateNetwork(){
  foreach(var key in Inside(tabs).OfType<Button>().Where(x=>new[]{"Cerca online","Scarica selezionati","Aggiorna archivio","Aggiorna indice","Apri scheda su GitHub"}.Contains(x.Text)))key.Enabled=!offline.Checked;
  quotaLabel.Text=offline.Checked?"Modalità locale • nessuna ricerca online":PM.QuotaText();
  Write(offline.Checked?"Ricerche online delle app disattivate. Windows Update e Acronis sono separati.":"Ricerca online disponibile.");
 }
 void FillRepo(){
  archiveProblem="";portable.Clear();
  try{portable=PM.PortableList();}
  catch(Exception e){archiveProblem=PM.Err(e);Write(archiveProblem);}
  DrawRepo();
 }
 void DrawRepo(){
  repo.Items.Clear();
  var local=PM.LocalPackages();
  var products=PM.IDs.Where(x=>!PM.LocalVendor(x)).Select(PM.Product).Distinct().OrderBy(x=>x);
  foreach(var name in products){
   var variants=PM.Variants(name);
   var compatible=variants.Where(x=>CompatibleRow(inventory,x)).ToList();
   if(!fullRepo.Checked&&compatible.Count==0)continue;
   var copies=portable.Where(p=>PM.Product(p.Id)==name).ToList();
   var versions=copies.OrderByDescending(x=>PM.Ver(x.Version)).Select(p=>p.Version).Distinct().ToList();
   int count=local.Count(x=>PM.Product(x.Id)==name);
   string state=compatible.Count==0?"Per altri server":copies.Any(p=>inventory.Any(a=>PM.Compatible(a,p)))?"In indice • da verificare":"Da preparare";
   Row(repo,name,name,versions.FirstOrDefault()??"—",copies.Count.ToString(),count.ToString(),state);
  }
  amount.Text=archiveProblem!=""?"Indice da verificare • Importa archivio":repo.Items.Count==0?"Nessun profilo visibile • attiva Mostra tutti i prodotti":portable.Count+" pacchetti portatili • "+local.Count+" nella cache del server";
 }
 void RepoDetails(){
  Require();PM.Check(repo.SelectedItems.Count==1,"Seleziona un prodotto.");
  var name=(string)repo.SelectedItems[0].Tag;var local=PM.LocalPackages();
  var lines=PM.Variants(name).Select(a=>{
   Func<Package,bool> match=p=>p.Code==a.Code&&p.Type==a.Kind;
   return a.Id+"   "+a.Arch+"   "+a.Lang+"   "+a.Kind+(CompatibleRow(inventory,a)?"   • su questo server":"")+"\r\nPortatile   "+String.Join(", ",portable.Where(match).Select(p=>p.Version))+"     |   Cache locale   "+String.Join(", ",local.Where(match).Select(p=>p.Version));
  });
  Confirm(name+" • Dettagli tecnici",String.Join("\r\n\r\n",lines)+"\r\n\r\nArchivio portatile   "+PM.Portable+"\r\nCache del server   "+PM.Repo,"");
 }
 internal static Layout06 DownloadWindow(Font font,List<App> variants,string space,out ListView grid){
  var dialog=new Layout06{Size=new Size(810,490),Text="Archivio • Varianti da preparare",StartPosition=FormStartPosition.CenterParent,Font=font};
  var list=Grid(true,"Prodotto:310","Architettura:140","Lingua:115","Formato:125");
  grid=list;list.AccessibleName="Varianti da scaricare";
  foreach(var a in variants)Row(list,a,a.Name,a.Arch,a.Lang==""?"—":a.Lang,a.Kind.ToUpperInvariant()).Checked=true;
  var bar=Bar();bar.Dock=DockStyle.Bottom;
  dialog.CancelButton=ButtonFor(bar,"Annulla",dialog.Close);
  ButtonFor(bar,"Deseleziona tutte",()=>{foreach(ListViewItem row in list.Items)row.Checked=false;});
  ButtonFor(bar,"Scarica senza installare",()=>{
   PM.Check(list.CheckedItems.Count>0,"Scegli almeno una variante.");
   dialog.DialogResult=DialogResult.OK;
  });
  dialog.Controls.Add(list);
  dialog.Controls.Add(new TextBox{Dock=DockStyle.Top,Height=font.Height*4+10,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
   Text="Verifico i pacchetti e riutilizzo le copie integre. Alcune varianti potrebbero non essere disponibili.\r\n"+space,AccessibleName="Destinazione e disponibilità"});
  dialog.Controls.Add(bar);
  return dialog;
 }
 void StartDownload(bool refresh){
  Require();PM.Check(!offline.Checked,"Disattiva Solo archivio locale per scaricare.");
  var products=refresh?portable.Select(p=>PM.Product(p.Id)).Distinct().ToList():repo.CheckedItems.Cast<ListViewItem>().Select(x=>(string)x.Tag).ToList();
  bool every=fullRepo.Checked||refresh;
  var rows=products.SelectMany(x=>PM.Variants(x)).Where(x=>every||CompatibleRow(inventory,x)).ToList();
  PM.Check(rows.Count>0,"Nessun prodotto da scaricare. Seleziona un prodotto o mostra tutti i prodotti.");
  ListView grid;
  using(var dialog=DownloadWindow(Font,rows,PM.SpaceSummary(PM.Portable),out grid)){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   rows=grid.CheckedItems.Cast<ListViewItem>().Select(row=>(App)row.Tag).ToList();
  }
  int ok=0,skip=0;
  RunJob(()=>{
   using(PM.Lock()){
    PM.Free();PM.BeginSearch();var list=PM.PortableList();var cache=PM.LocalPackages();
    var catalog=PM.CatalogSearch(false,Write);
    PM.SafeFolder(PM.Portable,true);
    var failed=new HashSet<string>();
    foreach(var a in Track05(rows,x=>"Archivio • "+x.Code)){
     if(failed.Contains(a.Id))continue;
     try{
      string version;
      try{
       var item=catalog.Find(a.Id);PM.Check(item.Usable,item.Description);version=item.Version;Write(a.Id+" • "+item.Description);
      }catch{failed.Add(a.Id);throw;}
      Func<Package,bool> same=p=>p.Code==a.Code&&p.Type==a.Kind&&p.Version==version;
      var matches=list.Concat(cache).Where(same).ToList();
      PM.Check(matches.Select(p=>p.Hash).Distinct().Count()<=1,"Più impronte per la stessa variante. Verifica le copie prima del riuso.");
      var existing=list.FirstOrDefault(same);
      if(existing!=null&&File.Exists(PM.SourcePath(existing))){
       try{PM.VerifyFile(existing,PM.SourcePath(existing));skip++;continue;}
       catch(Exception e){Write(existing.FileName+" • "+PM.Err(e)+" • Cerco una copia integra.");}
      }
      var local=cache.FirstOrDefault(same);
      var selected=existing??local??PM.Lookup(a.Id,a.Arch,a.Lang,version,a.Kind);
      PM.StageArchiveCopy(selected,list,local==null?null:PM.Cached(local),Live(null));ok++;
     }catch(Exception e){Write(a.Code+" "+a.Kind+" • "+PM.Err(e));}
    }
    if(ok>0)PM.CommitCopies(list,Live(null));
   }
  },()=>{FillRepo();RenderCatalog();Info("Aggiunte o ripristinate  "+ok+"   •   Già presenti e verificate  "+skip+"   •   Da controllare  "+(rows.Count-ok-skip)+"\r\nConsulta Registro per i dettagli. Ripeti per completare i pacchetti mancanti.\r\n"+PM.QuotaText());});
 }
 void VerifyArchive(){
  Require();int n=0,total=0;string hash="";
  RunJob(()=>{using(PM.Lock()){
   var files=PM.PortableList(out hash);total=files.Count;PM.Check(total>0,"Archivio portatile vuoto.");
   foreach(var p in Track05(files,x=>"Verifica • "+x.FileName))try{Write(p.FileName+" • "+PM.VerifyFile(p,PM.SourcePath(p),true));n++;}catch(Exception x){Write(p.FileName+" • "+PM.Err(x));}
   PM.Check(PM.IndexHash()==hash,"Indice modificato durante la verifica. Ripeti il controllo.");
  }},()=>Confirm("Verifica archivio",n+" pacchetti validi su "+total+". Vedi Registro."+(n==total?"\r\n\r\nConserva separatamente l’impronta SHA-256 di Indice.json\r\n"+hash:"\r\nNon trasferire le copie con errori."),""));
 }
 void Export(){
  Require();var dialog=new FolderBrowserDialog{Description="Destinazione della copia portatile. Sono esclusi report, configurazione e dati dei clienti."};
  if(dialog.ShowDialog(this)!=DialogResult.OK)return;
  bool cache=PM.LocalPackages().Any(x=>!PM.LocalVendor(x.Id))&&Ask("Includere nella copia anche gli installer pubblici della cache protetta di questo server, comprese le versioni precedenti? Verifica licenze e destinazione prima di trasferire i pacchetti.");
  string dest=Path.Combine(dialog.SelectedPath,"RAMDAC-"+PM.NewId());
  ArchiveResult result=null;
  RunJob(()=>{using(PM.Lock()){
   var local=cache?PM.LocalPackages():new List<Package>();
   result=PM.ExportArchive(Path.Combine(dest,"Archivio"),local,Live(null),name=>Write("Esportazione • "+name));
   try{ExportPublic(Path.Combine(dest,"Catalogo"));}
   catch(Exception e){result.Exclude("Catalogo pubblico non esportato • "+PM.Err(e),Live(null));}
  }},()=>Confirm("Esito esportazione",dest+"\r\n"+result.Summary()+
    (result.Hash==""?"\r\nNessun indice di pacchetti esportato.":"\r\nSul secondo server scegli Importa archivio e apri Archivio\\Indice.json. Comunica separatamente questa impronta SHA-256\r\n"+result.Hash)+
    "\r\n\r\nIl catalogo pubblico è separato. Non autorizza installazioni.",""));
 }
 void Import(){
  Require();var select=new OpenFileDialog{Filter="Indice archivio|Indice.json",InitialDirectory=Directory.Exists(PM.Portable)?PM.Portable:PM.Home04};
  if(select.ShowDialog(this)!=DialogResult.OK)return;
  string src=select.FileName,expected="";
  using(var f=new Layout06{Size=new Size(740,240),Text="Verifica dell’archivio",Font=Font,StartPosition=FormStartPosition.CenterParent}){
   var field=Layout06.HashInput();field.Dock=DockStyle.Top;field.Height=Font.Height*3+8;
   var b=Bar();b.Dock=DockStyle.Bottom;
   ButtonFor(b,"Verifica e importa",()=>{expected=field.Text.Trim().ToUpperInvariant();f.Close();});
   f.Controls.Add(field);f.Controls.Add(new Label{Dock=DockStyle.Top,Padding=new Padding(8),Text="Incolla l’impronta SHA-256 di Indice.json ricevuta separatamente dal tecnico."});
   f.Controls.Add(b);f.ShowDialog(this);
  }
  if(expected=="")return;
  ArchiveResult result=null;
  RunJob(()=>{using(PM.Lock()){
   result=PM.ImportArchive(src,expected,Live(null),name=>Write("Verifica e importazione • "+name));
   string from=Path.GetDirectoryName(src);
   if(!String.Equals(src,PM.ListPath,StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(from).Equals("Archivio",StringComparison.OrdinalIgnoreCase)){
    try{ImportPublic(Path.Combine(Path.GetDirectoryName(from),"Catalogo"));}
    catch(Exception e){result.Exclude("Catalogo pubblico non importato • "+PM.Err(e),Live(null));}
   }
  }},()=>{FillRepo();RenderCatalog();Info(result.Summary()+(result.Accepted==0?"\r\nIndice dei pacchetti invariato.":"\r\nOra scegli Applicazioni → Cerca in archivio."));});
 }
 void Space(){
  Require();
  List<Package> old;string hash;
  using(PM.Lock()){
   PM.Free();var list=PM.PortableList(out hash);old=PM.Obsolete(list,PM.Rules(),inventory).ToList();
  }
  string info="Archivio portatile\r\n"+PM.SpaceSummary(PM.Portable)+"\r\n\r\nCache protetta\r\n"+PM.SpaceSummary(PM.Repo)+
   "\r\n\r\nConservo le due versioni più recenti per variante, le installate e le confermate su questo server. La cache protetta resta invariata."+
   (old.Count==0?"\r\nNessuna copia obsoleta.":"\r\nPrima di eliminare queste copie, controlla se servono per altri server.\r\n\r\n"+String.Join("\r\n",old.Select(p=>p.FileName)));
  if(!Confirm("Gestione spazio",info,old.Count>0?"Elimina le "+old.Count+" copie elencate":"")||old.Count==0)return;
  RunJob(()=>{using(PM.Lock())PM.CleanArchive(old,PM.Inventory(),hash);},()=>{FillRepo();Info("Pulizia completata. "+PM.SpaceSummary(PM.Portable));});
 }
}
}