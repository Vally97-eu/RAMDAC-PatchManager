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
  offline.CheckedChanged+=(s,e)=>{if(!offline.Checked)archiveGuide06=false;PM.OfflineApps=offline.Checked;UpdateNetwork();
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
   string state=compatible.Count==0?"Per altri server":copies.Any(p=>inventory.Any(a=>PM.Compatible(a,p)))?"Variante presente":"Da preparare";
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
 void StartDownload(bool refresh){
  Require();PM.Check(!offline.Checked,"Disattiva Solo archivio locale per scaricare.");
  var products=refresh?portable.Select(p=>PM.Product(p.Id)).Distinct().ToList():repo.CheckedItems.Cast<ListViewItem>().Select(x=>(string)x.Tag).ToList();
  bool every=fullRepo.Checked||refresh;
  var rows=products.SelectMany(x=>PM.Variants(x)).Where(x=>every||CompatibleRow(inventory,x)).ToList();
  PM.Check(rows.Count>0,"Nessun prodotto da scaricare. Seleziona un prodotto o mostra tutti i prodotti.");
  if(!Ask((every?"Tutte le varianti supportate":"Solo varianti per questo server")+" • "+rows.Count+" verifiche.\r\nScarico solo i file mancanti. Alcuni produttori potrebbero non offrire tutte le varianti. Continuare?"))return;
  int ok=0,skip=0;
  RunJob(()=>{
   using(PM.Lock()){
    PM.Free();PM.BeginSearch();var list=PM.PortableList();var cache=PM.LocalPackages();
    var failed=new HashSet<string>();
    foreach(var a in Track05(rows,x=>"Archivio • "+x.Code)){
     if(failed.Contains(a.Id))continue;
     try{
      string version;
      try{version=PM.Latest(a.Id);}catch{failed.Add(a.Id);throw;}
      Func<Package,bool> same=p=>p.Code==a.Code&&p.Type==a.Kind&&p.Version==version;
      var existing=list.FirstOrDefault(same);
      if(existing!=null&&File.Exists(PM.SourcePath(existing))){PM.VerifyFile(existing,PM.SourcePath(existing));skip++;continue;}
      var local=cache.FirstOrDefault(same);
      var selected=existing??local??PM.Lookup(a.Id,a.Arch,a.Lang,version,a.Kind);
      PM.AddCopy(selected,list,local==null?null:PM.Cached(local),Live(null));ok++;
     }catch(Exception e){Write(a.Code+" "+a.Kind+" • "+PM.Err(e));}
    }
   }
  },()=>{FillRepo();RenderCatalog();Info("Aggiunte  "+ok+"   •   Già presenti e verificate  "+skip+"   •   Da controllare  "+(rows.Count-ok-skip)+"\r\nConsulta Registro per i dettagli. Ripeti per completare i pacchetti mancanti.\r\n"+PM.QuotaText());});
 }
 void VerifyArchive(){
  Require();int n=0,total=0;string hash="";
  RunJob(()=>{using(PM.Lock()){
   var files=PM.PortableList();total=files.Count;PM.Check(total>0,"Archivio portatile vuoto.");hash=PM.IndexHash();
   foreach(var p in Track05(files,x=>"Verifica • "+x.FileName))try{Write(p.FileName+" • "+PM.VerifyFile(p,PM.SourcePath(p)));n++;}catch(Exception x){Write(p.FileName+" • "+PM.Err(x));}
  }},()=>Confirm("Verifica archivio",n+" pacchetti validi su "+total+". Vedi Registro."+(n==total?"\r\n\r\nConserva separatamente l’impronta SHA-256 di Indice.json\r\n"+hash:"\r\nNon trasferire le copie con errori."),""));
 }
 void Export(){
  Require();var dialog=new FolderBrowserDialog{Description="Destinazione della copia portatile. Sono esclusi report, configurazione e dati dei clienti."};
  if(dialog.ShowDialog(this)!=DialogResult.OK)return;
  bool cache=PM.LocalPackages().Any(x=>!PM.LocalVendor(x.Id))&&Ask("Includere nella copia anche gli installer pubblici della cache protetta di questo server, comprese le versioni precedenti? Verifica licenze e destinazione prima di trasferire i pacchetti.");
  string dest=Path.Combine(dialog.SelectedPath,"RAMDAC-"+PM.NewId()),sha="";
  RunJob(()=>{using(PM.Lock()){
   PM.Free();var list=PM.PortableList();string dir=Path.Combine(dest,"Archivio");PM.SafeFolder(dir,true);
   var local=cache?PM.LocalPackages().Where(x=>!PM.LocalVendor(x.Id)&&!list.Any(y=>y.FileName==x.FileName)).ToList():new List<Package>();
   list.AddRange(local);
   foreach(var p in Track05(list,x=>"Esportazione • "+x.FileName)){
    string origin=local.Contains(p)?PM.Cached(p):PM.SourcePath(p);
    string target=Path.Combine(dir,p.FileName);PM.Plain(origin);File.Copy(origin,target);PM.VerifyFile(p,target);
   }
   ExportPublic(Path.Combine(dest,"Catalogo"));
   string index=Path.Combine(dir,"Indice.json");PM.Put(index,PM.Json(list));sha=PM.Hash(index);
  }},()=>Confirm("Esportazione completata",dest+"\r\n\r\nSul secondo server scegli Importa archivio e apri Archivio\\Indice.json. Comunica separatamente questa impronta SHA-256\r\n"+sha+"\r\n\r\nIl catalogo pubblico è separato. Non autorizza installazioni.",""));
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
  int count=0;
  RunJob(()=>{using(PM.Lock()){
   PM.Free();var incoming=PM.Manifest(src,expected);string from=Path.GetDirectoryName(src);
   bool same=String.Equals(src,PM.ListPath,StringComparison.OrdinalIgnoreCase);
   var list=same?incoming:PM.PortableList();
   foreach(var p in Track05(incoming,x=>"Verifica prima dell’importazione • "+x.FileName)){var file=Path.Combine(from,p.FileName);PM.VerifyFile(p,file);}
   if(same){PM.Check(PM.IndexHash()==expected,"Indice cambiato durante la verifica.");PM.Put(Path.Combine(PM.Root,"Indice04.sha256"),expected);}
   else foreach(var p in Track05(incoming,x=>"Importazione • "+x.FileName))PM.AddCopy(p,list,Path.Combine(from,p.FileName),Live(null));
   count=incoming.Count;
   if(!same&&Path.GetFileName(from).Equals("Archivio",StringComparison.OrdinalIgnoreCase)){
    try{ImportPublic(Path.Combine(Path.GetDirectoryName(from),"Catalogo"));}catch(Exception e){Write("Catalogo pubblico non importato • "+PM.Err(e));}
   }
  }},()=>{FillRepo();RenderCatalog();Info(count+" pacchetti verificati. Ora scegli Applicazioni → Cerca in archivio.");});
 }
 void Space(){
  Require();using(PM.Lock()){
   PM.Free();var list=PM.PortableList();var old=PM.Obsolete(list,PM.Rules(),inventory).ToList();
   long sum=list.Select(p=>new FileInfo(PM.SourcePath(p))).Where(x=>x.Exists).Sum(x=>x.Length);
   string info="Archivio portatile   "+(sum/1048576.0).ToString("F1")+" MB\r\nConservo le due versioni più recenti per variante, le installate e le confermate su questo server. La cache protetta resta invariata.\r\n\r\n"+String.Join("\r\n",old.Select(p=>p.FileName));
   if(!Confirm("Gestione spazio",info,old.Count>0?"Elimina le copie elencate":""))return;
   if(!Ask("Eliminare "+old.Count+" copie obsolete soltanto dall’archivio portatile? Controlla se servono per altri server."))return;
   foreach(var p in old){var file=PM.SourcePath(p);if(File.Exists(file)){PM.Plain(file);PM.VerifyFile(p,file);File.Delete(file);}list.Remove(p);PM.SavePortable(list);}
   FillRepo();
  }
 }
}
}