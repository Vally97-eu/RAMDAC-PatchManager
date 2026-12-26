using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Diagnostics;
using System.Drawing;
namespace Ramdac {
public static partial class PM {
 public static bool CatalogId(string id){return id!=null&&id.Length<=155&&Regex.IsMatch(id,@"\A[a-zA-Z0-9][A-Za-z0-9_+-]*(\.[A-Za-z0-9_+-]+)+\z");}
 public static string MapId(App a){
  return Digest((a.Vendor+"|"+Regex.Replace(a.Name,@"\b\d+(\.\d+)+\b","").Trim()+"|"+a.Arch).ToLowerInvariant());
 }
 public static string MapFile{get{return Path.Combine(Root,"Associazioni03.json");}}
 public static Dictionary<string,string> Links(){
  return File.Exists(MapFile)?Read<Dictionary<string,string>>(MapFile):new Dictionary<string,string>();
 }
 public static string IndexFile{get{return Path.Combine(Root,"Catalogo03.txt");}}
 public static List<string> Index(){
  var local=File.Exists(IndexFile)?File.ReadAllLines(IndexFile).Where(CatalogId):Enumerable.Empty<string>();
  return local.Concat(PublicIds()).Concat(IDs).Concat(new[]{"Microsoft.Edge","Microsoft.EdgeWebView2Runtime","Microsoft.OneDrive","Microsoft.Teams","Microsoft.PowerToys","Microsoft.VisualStudioCode","Microsoft.WindowsTerminal","Microsoft.Sysinternals.ProcessExplorer","Microsoft.Sysinternals.Autoruns","Microsoft.VCRedist.2013.x86","Microsoft.VCRedist.2013.x64","Oracle.VirtualBox","WinDirStat.WinDirStat","voidtools.Everything","JAMSoftware.TreeSize.Free","FileZilla.Client","FileZilla.Server","Ghisler.TotalCommander","Greenshot.Greenshot","ShareX.ShareX","IrfanSkiljan.IrfanView","FastStone.ImageViewer","GIMP.GIMP","Inkscape.Inkscape","Foxit.FoxitReader","TheDocumentFoundation.LibreOffice","PDF24.Creator","KeePassXCTeam.KeePassXC","DominikReichl.KeePass","Bitwarden.Bitwarden","VideoLAN.VLC","WiresharkFoundation.Wireshark","Apache.OpenOffice","Python.Python.3.12","Win32OpenSSL.Light","Logitech.OptionsPlus","Nextcloud.NextcloudDesktop","Microsoft.AzureCLI","Microsoft.SQLServerManagementStudio","DBBrowserForSQLite.DBBrowserForSQLite","DBeaver.DBeaver.Community","Zabbix.Agent.2","TortoiseSVN.TortoiseSVN","Fortinet.FortiClientVPN","OpenVPNTechnologies.OpenVPN","WireGuard.WireGuard","AnyDeskSoftwareGmbH.AnyDesk","TeamViewer.TeamViewer","Wazuh.WazuhAgent","Mozilla.Thunderbird","Brave.Brave","Opera.Opera","Audacity.Audacity","CPUID.CPU-Z","CrystalDewWorld.CrystalDiskInfo","Dell.CommandUpdate","Telerik.Fiddler.Classic","Zulip.Zulip","EclipseAdoptium.Temurin.17.JRE","Microsoft.DotNet.DesktopRuntime.8"}).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x).ToList();
 }
 public static IEnumerable<string> Paths(string data){
  return InstallerIds(new[]{Parse<CatalogEntry>(data)});
 }
 static IEnumerable<string> InstallerIds(IEnumerable<CatalogEntry> entries){
  const string suffix=".installer.yaml";
  foreach(var entry in entries){
   if(entry.type!=null&&entry.type!="blob"||!entry.path.EndsWith(suffix,StringComparison.Ordinal))continue;
   string id=entry.path.Substring(0,entry.path.Length-suffix.Length).Split('/').Last();
   if(CatalogId(id))yield return id;
  }
 }
 class CatalogTree {
  public string sha{get;set;}
  public bool? truncated{get;set;}
  public CatalogEntry[] tree{get;set;}
 }
 class CatalogEntry {
  public string type{get;set;}
  public string path{get;set;}
 }
 const int TreeLimit=40000000;
 public static void DownloadIndex(string letter,Action<string> progress){
  UpdateCatalogIndex(letter,progress,url=>{
   using(var ms=new MemoryStream()){
    Fetch("index",url,ms,TreeLimit);
    return Utf.GetString(ms.GetBuffer(),0,(int)ms.Length).TrimStart('\uFEFF');
   }
  });
 }
 public static void UpdateCatalogIndex(string letter,Action<string> progress,Func<string,string> request){
  const string baseUrl="https://api.github.com/repos/microsoft/winget-pkgs/";
  Check(Regex.IsMatch(letter,@"\A[a-z0-9*]\z"),"Seleziona un’iniziale valida.");
  SafeFolder(CatalogDir,true);
  var dirs=Parse<Dictionary<string,object>[]>(request(baseUrl+"contents/manifests"));
  Check(dirs!=null&&dirs.Length<1000,"Elenco gruppi WinGet assente o parziale.");
  var all=new HashSet<string>(PublicIds(),StringComparer.OrdinalIgnoreCase);
  var markers=new Dictionary<string,string>();
  int complete=0;
  string index=Path.Combine(CatalogDir,"Indice.txt");
  foreach(var d in dirs){
   string name=(string)d["name"];if((string)d["type"]!="dir"||letter!="*"&&!name.Equals(letter,StringComparison.OrdinalIgnoreCase))continue;
   if(!Regex.IsMatch(name,@"\A[a-z0-9]\z"))continue;
   string marker=Path.Combine(CatalogDir,"Gruppo-"+name+".txt");
   string sha=(string)d["sha"];Check(Regex.IsMatch(sha,@"\A[0-9a-f]{40}\z"),"Riferimento GitHub non valido");
   if(File.Exists(marker))Plain(marker);
   if(File.Exists(marker)&&File.Exists(index)&&new FileInfo(marker).Length<=64&&File.ReadAllText(marker)==sha){complete++;continue;}
   progress("Catalogo WinGet • gruppo "+name+" • "+all.Count+" identificativi");
   string data=request(baseUrl+"git/trees/"+sha+"?recursive=1");
   var tree=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=TreeLimit,RecursionLimit=32}.Deserialize<CatalogTree>(data);
   Check(tree!=null&&tree.sha==sha&&tree.truncated==false&&tree.tree!=null,"Risposta WinGet parziale o inattesa per "+name+". Indice precedente conservato.");
   Check(tree.tree.All(x=>x!=null&&!String.IsNullOrEmpty(x.type)&&!String.IsNullOrEmpty(x.path)),"Gruppo WinGet incompleto. Indice precedente conservato.");
   var ids=InstallerIds(tree.tree).Distinct().ToList();
   Check(ids.Count>0,"Gruppo WinGet non interpretabile: "+name+". Indice precedente conservato.");
   all.UnionWith(ids);
   markers.Add(marker,sha);complete++;
  }
  Check(complete>0,"Nessun indice recuperato. Controlla Registro oppure usa Cerca e associa.");
  // Prima l'indice completo. Se manca un marcatore dopo un arresto, quel gruppo sarà solo richiesto di nuovo.
  if(markers.Count>0){
   string content=String.Join("\r\n",all.OrderBy(x=>x));
   Check(all.Count<=100000&&Utf.GetByteCount(content)<8000000,"Indice eccessivo. Copia precedente conservata.");
   Put(index,content);
   foreach(var pair in markers)Put(pair.Key,pair.Value);
  }
  progress("Catalogo WinGet • gruppi completi "+complete+" • "+all.Count+" ID. Possono restare nomi storici.");
 }
 static string Clean(string s){return Regex.Replace(s.ToLowerInvariant(),@"[^a-z0-9+]","");}
 public static string Suggest(App a,List<string> ids){
  string n=Clean(Regex.Replace(a.Name,@"(?i)\((x64|x86|32-bit|64-bit)\)|\b\d+(\.\d+)+\b","")),vendor=Clean(a.Vendor);
  if(n.Length<4)return "";
  return ids.Where(id=>{
   var parts=id.Split('.');string title=Clean(parts[parts.Length-1]);
   return title.Length>=4&&(n==title||n==Clean(id)||n.StartsWith(title)&&vendor.Contains(Clean(parts[0])));
  }).OrderByDescending(id=>vendor.Contains(Clean(id.Split('.')[0]))).FirstOrDefault()??"";
 }
}
public static partial class PM{
 public static List<string> PublicIds(){
  string path=Path.Combine(CatalogDir,"Indice.txt");
  if(!File.Exists(path))return new List<string>();
  SafeFolder(CatalogDir,false);Plain(path);Check(new FileInfo(path).Length<8000000,"Indice pubblico troppo grande.");
  return File.ReadAllLines(path).Where(CatalogId).Take(100000).ToList();
 }
 public static string StrongMatch(App a,List<string> ids){
  string vendor=Clean(a.Vendor),name=Clean(Regex.Replace(a.Name,@"\b\d+(\.\d+)+\b",""));
  if(vendor.Length<3||name.Length<4)return "";
  var possible=ids.Where(id=>CatalogId(id)&&Clean(id.Split('.')[0])==vendor&&(Clean(id.Split('.').Last())==name||Clean(id)==name)).Distinct().Take(2).ToList();
  return possible.Count==1?possible[0]:"";
 }
 public static Dictionary<string,VersionNote> ReadPublicVersions(string dir){
  var file=Path.Combine(dir,"Versioni.json");
  if(!File.Exists(file))return new Dictionary<string,VersionNote>();
  SafeFolder(dir,false);Plain(file);
  return Read<Dictionary<string,VersionNote>>(file).Where(x=>IDs.Contains(x.Key)&&x.Value!=null&&Num(x.Value.Version)&&x.Value.Time>0&&x.Value.Time<=ApiBudget.Seconds()).ToDictionary(x=>x.Key,x=>x.Value);
 }
 public static string SharedFile{get{return Path.Combine(CatalogDir,"Associazioni.json");}}
 public static Dictionary<string,string> SharedLinks(){
  if(!File.Exists(SharedFile))return new Dictionary<string,string>();
  SafeFolder(CatalogDir,false);Plain(SharedFile);
  return Read<Dictionary<string,string>>(SharedFile).Where(k=>Regex.IsMatch(k.Key,"^[A-F0-9]{64}$")&&CatalogId(k.Value)).ToDictionary(x=>x.Key,x=>x.Value);
 }
}
public partial class Dashboard {
 ListView cat=Grid(false,"Prodotto:244","Installata:110","Identificativo:246","Catalogo:115","Stato:275","Fonte e data:365");
 TextBox findCatalog=new TextBox{Width=150,AccessibleName="Cerca prodotto o ID"};
 CheckBox unknown=new CheckBox{AutoSize=true,Text="Software da identificare"};
 Label quotaLabel=FieldCaption("");
 Dictionary<string,string> mapping=new Dictionary<string,string>();
 List<string> ids=new List<string>();
 void CatalogPage(){
  var bar=Page("Catalogo",cat,"Cerca un prodotto e aggiungilo alla selezione in Archivio. I prodotti senza profilo si possono solo monitorare. Le versioni online vengono riutilizzate per un’ora.");
  bar.Controls.Add(FieldCaption("Cerca"));bar.Controls.Add(findCatalog);bar.Controls.Add(unknown);bar.Controls.Add(quotaLabel);
  ButtonFor(bar,"Aggiungi all’archivio",()=>{
   Require();var a=CatSelection();PM.Check(!unknown.Checked&&a.Id!=""&&!PM.LocalVendor(a.Id),"Seleziona un prodotto con profilo scaricabile nel catalogo principale.");
   fullRepo.Checked=true;OpenSection06("archive");
   foreach(ListViewItem it in repo.Items)if((string)it.Tag==PM.Product(a.Id)){it.Checked=true;it.Selected=true;it.EnsureVisible();}
   Write("Prodotto selezionato. Controlla le spunte e scegli Scarica selezionati.");
  });
  ButtonFor(bar,"Identifica software",()=>{Require();findCatalog.Clear();unknown.Checked=true;RenderCatalog();SearchLinked(true);});
  ButtonFor(bar,"Aggiorna indice",()=>{
   Require();if(!Ask("Aggiornare l’indice pubblico? Il primo download può richiedere centinaia di MB. I gruppi completi e invariati vengono riutilizzati."))return;
   RunJob(()=>{using(PM.Lock()){PM.Free();PM.DownloadIndex("*",Write);}},RenderCatalog);
  });
  ButtonFor(bar,"Cerca e associa",Link);
  ButtonFor(bar,"Rimuovi associazione",()=>{
   Require();var a=CatSelection();PM.Check(unknown.Checked,"Attiva Software da identificare.");
   using(PM.Lock()){PM.Free();var links=PM.Links();links.Remove(PM.MapId(a));PM.Put(PM.MapFile,PM.Json(links));var shared=PM.SharedLinks();if(shared.Remove(PM.MapId(a)))PM.Put(PM.SharedFile,PM.Json(shared));}RenderCatalog();
  });
  ButtonFor(bar,"Controlla associati",()=>{Require();findCatalog.Clear();unknown.Checked=true;RenderCatalog();SearchLinked(false);});
  ButtonFor(bar,"Apri scheda su GitHub",()=>{
   var a=CatSelection();string id=cat.SelectedItems[0].SubItems[2].Text;
   PM.Check(!offline.Checked&&PM.CatalogId(id)&&!PM.LocalVendor(id),"Seleziona una voce con ID disponibile online.");
   Process.Start("https://github.com/microsoft/winget-pkgs/tree/master/manifests/"+id.Substring(0,1).ToLowerInvariant()+"/"+id.Replace(".","/").Replace("+","%2B"));
  });
  findCatalog.TextChanged+=(s,e)=>RenderCatalog();unknown.CheckedChanged+=(s,e)=>RenderCatalog();
 }
 App CatSelection(){PM.Check(cat.SelectedItems.Count==1,"Seleziona una riga.");return (App)cat.SelectedItems[0].Tag;}
 void RenderCatalog(){
  cat.BeginUpdate();
  try{
   cat.Items.Clear();if(!ready)return;
   quotaLabel.Text=offline.Checked?"Modalità locale":PM.QuotaText();
   mapping=PM.Links();
   try{ids=PM.Index();foreach(var pair in PM.SharedLinks())if(!mapping.ContainsKey(pair.Key))mapping.Add(pair.Key,pair.Value);}
   catch(Exception x){ids=PM.IDs.ToList();Write("Indice non leggibile. "+PM.Err(x));}
   var catalog=PM.CatalogSearch(true,Write);
   string query=findCatalog.Text.Trim();
   Func<string,bool> match=s=>s.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
   if(!unknown.Checked){
    foreach(var id in PM.IDs.OrderBy(PM.Product)){
     string product=PM.Product(id);
     if(!match(product)&&!match(id))continue;
     var a=new App{Id=id,Name=product};
     var note=PM.LocalVendor(id)?new CatalogResult{Description="Pacchetto fornito dal tecnico"}:catalog.Peek(id);
     var current=inventory.Where(x=>id==x.Id).Select(x=>x.Version+" "+x.Arch+" "+PM.AppLanguage(x)).ToList();
     string mode=PM.LocalVendor(id)?"Installer manuale":current.Count==0?"Variante non rilevata • Prima installazione solo manuale":
      PM.Advanced(id)?"Aggiornamento • consenso separato":"Verifica compatibilità in Applicazioni";
     Row(cat,a,product,String.Join(", ",current),id,note.Version,mode,note.Description);
    }
    if(query.Length>=2)foreach(string id in ids.Where(x=>!PM.IDs.Contains(x)&&match(x)).Take(300)){
     var note=catalog.Peek(id);
     Row(cat,new App{Id=id,Name=id},id,"",id,note.Version,"Solo monitoraggio",note.Description);
    }
   }else foreach(var a in inventory.Where(x=>x.Id==""||PM.LocalVendor(x.Id))){
    string id;bool linked=mapping.TryGetValue(PM.MapId(a),out id)&&PM.CatalogId(id);
    if(!linked)id=PM.Suggest(a,ids);
    if(!match(a.Name)&&!match(a.Vendor)&&!match(id))continue;
    var note=linked?catalog.Peek(id):new CatalogResult();
    Row(cat,a,a.Name,a.Version,id,note.Version,linked?"Associazione salvata • solo verifica":id==""?"Da identificare":"Suggerimento da confermare",note.Description);
   }
  }finally{cat.EndUpdate();}
 }
 void ExportPublic(string target){
  PM.SafeFolder(target,true);PM.Put(Path.Combine(target,"Indice.txt"),String.Join("\r\n",PM.Index()));
  PM.Put(Path.Combine(target,"Versioni.json"),PM.Json(PM.ReadPublicVersions(PM.CatalogDir)));
  PM.Put(Path.Combine(target,"Associazioni.json"),PM.Json(PM.SharedLinks()));
 }
 void ImportPublic(string dir){
  var index=Path.Combine(dir,"Indice.txt");if(!File.Exists(index))return;
  PM.SafeFolder(dir,false);PM.Plain(index);PM.Check(new FileInfo(index).Length<8000000,"Indice eccessivo.");
  var names=PM.PublicIds().Concat(File.ReadAllLines(index).Where(PM.CatalogId)).Distinct().Take(100000);
  PM.SafeFolder(PM.CatalogDir,true);PM.Put(Path.Combine(PM.CatalogDir,"Indice.txt"),String.Join("\r\n",names));
  var versions=PM.ReadPublicVersions(PM.CatalogDir);
  foreach(var item in PM.ReadPublicVersions(dir))if(!versions.ContainsKey(item.Key)||item.Value.Time>versions[item.Key].Time)versions[item.Key]=item.Value;
  PM.Put(Path.Combine(PM.CatalogDir,"Versioni.json"),PM.Json(versions));
  var links=Path.Combine(dir,"Associazioni.json");if(!File.Exists(links))return;
  PM.Plain(links);var old=PM.SharedLinks();
  foreach(var pair in PM.Read<Dictionary<string,string>>(links))
   if(Regex.IsMatch(pair.Key,"^[A-F0-9]{64}$")&&PM.CatalogId(pair.Value)&&!old.ContainsKey(pair.Key))old.Add(pair.Key,pair.Value);
  PM.Put(PM.SharedFile,PM.Json(old));
 }
 void Link(){
  Require();PM.Check(unknown.Checked,"Attiva Software da identificare e seleziona un programma.");var a=CatSelection();
  using(var f=new Layout06{Size=new Size(780,480),Text="Solo verifica versioni • "+a.Name+" • "+a.Vendor,Font=Font,StartPosition=FormStartPosition.CenterParent}){
   var field=new TextBox{Dock=DockStyle.Top,AccessibleName="Cerca o scrivi un identificativo"};
   var results=new ListBox{Dock=DockStyle.Fill,AccessibleName="Identificativi trovati"};
   var selected=new TextBox{Dock=DockStyle.Bottom,AccessibleName="Identificativo selezionato",ReadOnly=true,
    Multiline=true,WordWrap=true,ScrollBars=ScrollBars.Vertical,Height=Font.Height*2+8};
   results.SelectedIndexChanged+=(s,e)=>selected.Text=results.SelectedItem as string??"";
   field.TextChanged+=(s,e)=>{selected.Clear();results.Items.Clear();results.Items.AddRange(ids.Where(x=>x.IndexOf(field.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0).Take(350).Cast<object>().ToArray());};
   field.Text=cat.SelectedItems[0].SubItems[2].Text;
   if(field.Text=="")field.Text=a.Name.Split(' ')[0];
   Action choose=()=>{if(results.SelectedItem!=null)field.Text=(string)results.SelectedItem;};
   results.DoubleClick+=(s,e)=>choose();
   results.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;choose();}};
   var bar=Bar();bar.Dock=DockStyle.Bottom;
   ButtonFor(bar,"Conferma ID scritto o selezionato",()=>{
    string id=results.SelectedItem==null?field.Text.Trim():(string)results.SelectedItem;
    PM.Check(PM.CatalogId(id),"Formato previsto Editore.Prodotto");
    if(!Ask("Associare "+a.Name+" a "+id+" per le ricerche di sola lettura?"))return;
    using(PM.Lock()){PM.Free();var links=PM.Links();links[PM.MapId(a)]=id;PM.Put(PM.MapFile,PM.Json(links));if(Ask("Conservare questa associazione anche nel catalogo portatile? Saranno condivisi l’ID pubblico e l’impronta di nome, editore e architettura.")){PM.SafeFolder(PM.CatalogDir,true);var shared=PM.SharedLinks();shared[PM.MapId(a)]=id;PM.Put(PM.SharedFile,PM.Json(shared));}}f.Close();
   });
   f.Controls.Add(results);f.Controls.Add(field);f.Controls.Add(selected);f.Controls.Add(bar);f.ShowDialog(this);RenderCatalog();
  }
 }
 void SearchLinked(bool discover){
  var rows=cat.Items.Cast<ListViewItem>().ToList();
  var jobs=new Dictionary<ListViewItem,string>();
  foreach(var row in rows){
   var app=(App)row.Tag;string id;
   if(!mapping.TryGetValue(PM.MapId(app),out id)&&discover)id=PM.StrongMatch(app,ids);
   if(PM.CatalogId(id))jobs[row]=id;
  }
  if(jobs.Count==0){Info("Nessuna corrispondenza certa. Verifica i suggerimenti con Cerca e associa oppure aggiorna l’indice.");return;}
  bool local=offline.Checked;var result=new Dictionary<string,CatalogResult>();
  RunJob(()=>{
   PM.BeginSearch();
   var search=PM.CatalogSearch(local,Write);
   foreach(var id in jobs.Values.Distinct()){
    try{
     var value=search.Find(id);
     if(local&&value.Version==""){
      var item=portable.Where(x=>x.Id==id).OrderByDescending(x=>PM.Ver(x.Version)).FirstOrDefault();
      if(item!=null)value=new CatalogResult{Version=item.Version,Description="Indice dell’archivio • sola consultazione, data non disponibile"};
     }
     result[id]=value;
     if(!value.Usable)Write(id+" • "+value.Description);
    }catch(Exception e){Write(id+" • "+PM.Err(e));}
   }
  },()=>{
   foreach(var job in jobs){
    var row=job.Key;var app=(App)row.Tag;CatalogResult note;row.SubItems[2].Text=job.Value;
    if(!result.TryGetValue(job.Value,out note))note=new CatalogResult{Description="Ricerca non riuscita • vedi Registro"};
    row.SubItems[3].Text=note.Version;
    row.SubItems[4].Text=!note.Usable?"Verifica manuale • "+note.Description:!PM.Num(app.Version)?"Confronto manuale":
     PM.Ver(note.Version)>PM.Ver(app.Version)?"Più recente • verifica manuale":"Nessuna più recente";
    row.SubItems[5].Text=note.Description;
    row.ToolTipText=String.Join(" • ",row.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(x=>x.Text));
   }
   RefreshSort(cat);Write("Versioni disponibili per la consultazione: "+result.Values.Count(v=>v.Version!="")+". Le associazioni non autorizzano installazioni.");
  });
 }
}
}
