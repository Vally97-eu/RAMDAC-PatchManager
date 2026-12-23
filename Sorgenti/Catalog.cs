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
  return local.Concat(IDs).Concat(new[]{"Microsoft.Edge","Microsoft.EdgeWebView2Runtime","Microsoft.OneDrive","Microsoft.Teams","Microsoft.PowerToys","Microsoft.VisualStudioCode","Microsoft.WindowsTerminal","Microsoft.Sysinternals.ProcessExplorer","Microsoft.Sysinternals.Autoruns","Microsoft.VCRedist.2013.x86","Microsoft.VCRedist.2013.x64","Oracle.VirtualBox","WinDirStat.WinDirStat","voidtools.Everything","JAMSoftware.TreeSize.Free","FileZilla.Client","FileZilla.Server","Ghisler.TotalCommander","Greenshot.Greenshot","ShareX.ShareX","IrfanSkiljan.IrfanView","FastStone.ImageViewer","GIMP.GIMP","Inkscape.Inkscape","Foxit.FoxitReader","TheDocumentFoundation.LibreOffice","PDF24.Creator","KeePassXCTeam.KeePassXC","DominikReichl.KeePass","Bitwarden.Bitwarden","VideoLAN.VLC","WiresharkFoundation.Wireshark","Apache.OpenOffice","Python.Python.3.12","Win32OpenSSL.Light","Logitech.OptionsPlus","Nextcloud.NextcloudDesktop","Microsoft.AzureCLI","Microsoft.SQLServerManagementStudio","DBBrowserForSQLite.DBBrowserForSQLite","DBeaver.DBeaver.Community","Zabbix.Agent.2","TortoiseSVN.TortoiseSVN","Fortinet.FortiClientVPN","OpenVPNTechnologies.OpenVPN","WireGuard.WireGuard","AnyDeskSoftwareGmbH.AnyDesk","TeamViewer.TeamViewer","Wazuh.WazuhAgent","Mozilla.Thunderbird","Brave.Brave","Opera.Opera","Audacity.Audacity","CPUID.CPU-Z","CrystalDewWorld.CrystalDiskInfo","Dell.CommandUpdate","Telerik.Fiddler.Classic","Zulip.Zulip","EclipseAdoptium.Temurin.17.JRE","Microsoft.DotNet.DesktopRuntime.8"}).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x).ToList();
 }
 public static IEnumerable<string> Paths(string data){
  foreach(Match m in Regex.Matches(data,"\"path\"\\s*:\\s*\"[^\"\\r\\n]*/([A-Za-z0-9.+_-]+)\\.installer\\.yaml\""))
    if(CatalogId(m.Groups[1].Value))yield return m.Groups[1].Value;
 }
 public static void DownloadIndex(string letter,Action<string> progress){
  string baseUrl="https://api.github.com/repos/microsoft/winget-pkgs/";
  Check(Regex.IsMatch(letter,@"\A[a-z0-9*]\z"),"Seleziona un’iniziale valida.");
  var dirs=Parse<Dictionary<string,object>[]>(Text("index",baseUrl+"contents/manifests"));
  var all=new HashSet<string>(Index(),StringComparer.OrdinalIgnoreCase);
  int complete=0,partial=0;
  foreach(var d in dirs){
   string name=(string)d["name"];if((string)d["type"]!="dir"||letter!="*"&&!name.Equals(letter,StringComparison.OrdinalIgnoreCase))continue;
   string sha=(string)d["sha"];Check(Regex.IsMatch(sha,"^[0-9a-f]{40}$"),"Riferimento GitHub non valido");
   progress("Catalogo • lettera "+name+" • "+all.Count+" identificativi");
   using(var ms=new MemoryStream()){
    Fetch("index",baseUrl+"git/trees/"+sha+"?recursive=1",ms,40000000);
    string data=Utf.GetString(ms.GetBuffer(),0,(int)ms.Length);
    var ids=Paths(data).Distinct().ToList();
    if(ids.Count==0)continue;
    all.UnionWith(ids);
    if(Regex.IsMatch(data,"\"truncated\"\\s*:\\s*true")){partial++;progress("Risposta parziale per "+name);}
    else complete++;
    Put(IndexFile,String.Join("\r\n",all.OrderBy(x=>x)));
   }
  }
  Check(complete+partial>0,"Nessun indice recuperato. Usa ID manuale o altra lettera.");
  progress("Catalogo • gruppi completi "+complete+", parziali "+partial+" • "+all.Count+" ID. Possono restare nomi storici.");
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
public partial class Dashboard {
 ListView cat=Grid(false,"Software:275","Installata:120","Identificativo:270","Catalogo:140","Stato:390");
 ComboBox letters=new ComboBox{Width=55,DropDownStyle=ComboBoxStyle.DropDownList};
 Dictionary<string,string> mapping=new Dictionary<string,string>();
 List<string> ids=new List<string>();
 void CatalogPage(){
  var b=Page("Catalogo",cat,"Associazioni di sola consultazione. Scegli l’iniziale dell’editore o * per l’indice GitHub. I suggerimenti sono locali. Nessun comando di terzi viene eseguito.");
  letters.Items.AddRange("*abcdefghijklmnopqrstuvwxyz0123456789".Select(x=>(object)x.ToString()).ToArray());letters.SelectedIndex=1;b.Controls.Add(FieldCaption("Iniziale editore"));b.Controls.Add(letters);
  ButtonFor(b,"Aggiorna indice",()=>{Require();string k=(string)letters.SelectedItem;if(k=="*"&&!Ask("L’indice esteso può richiedere centinaia di MB di traffico e tempo. Continuare?"))return;RunJob(()=>{using(PM.Lock()){PM.Free();PM.DownloadIndex(k,Write);}},RenderCatalog);});
  ButtonFor(b,"Cerca e associa",Link);ButtonFor(b,"Rimuovi associazione",()=>{Require();var a=CatSelection();using(PM.Lock()){PM.Free();var links=PM.Links();links.Remove(PM.MapId(a));PM.Put(PM.MapFile,PM.Json(links));}RenderCatalog();});
  ButtonFor(b,"Controlla associati",SearchLinked);
  ButtonFor(b,"Apri scheda su GitHub",()=>{var a=CatSelection();string id;PM.Check(mapping.TryGetValue(PM.MapId(a),out id)&&PM.CatalogId(id),"Prima conferma l’associazione.");Process.Start("https://github.com/microsoft/winget-pkgs/tree/master/manifests/"+id.Substring(0,1).ToLowerInvariant()+"/"+id.Replace(".","/").Replace("+","%2B"));});
 }
 App CatSelection(){PM.Check(cat.SelectedItems.Count==1,"Seleziona un’applicazione.");return (App)cat.SelectedItems[0].Tag;}
 void RenderCatalog(){
  cat.Items.Clear();if(!ready)return;
  mapping=PM.Links();ids=PM.Index();
  foreach(var a in inventory.Where(x=>x.Id==""||PM.LocalVendor(x.Id))){
   string id;bool linked=mapping.TryGetValue(PM.MapId(a),out id)&&PM.CatalogId(id);
   if(!linked)id=PM.Suggest(a,ids);
   Row(cat,a,a.Name,a.Version,id,"",linked?"Associazione salvata":id==""?"ID da indicare":"Suggerimento • verificare editore e canale");
  }
 }
 void Link(){
  Require();var a=CatSelection();
  using(var f=new Form{Size=new Size(780,480),Text="Solo verifica versioni • "+a.Name+" • "+a.Vendor,Font=Font,StartPosition=FormStartPosition.CenterParent}){
   var field=new TextBox{Dock=DockStyle.Top};var results=new ListBox{Dock=DockStyle.Fill};
   field.TextChanged+=(s,e)=>{results.Items.Clear();results.Items.AddRange(ids.Where(x=>x.IndexOf(field.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0).Take(350).Cast<object>().ToArray());};
   field.Text=cat.SelectedItems[0].SubItems[2].Text;
   if(field.Text=="")field.Text=a.Name.Split(' ')[0];
   results.DoubleClick+=(s,e)=>{if(results.SelectedItem!=null)field.Text=(string)results.SelectedItem;};
   var bar=Bar();bar.Dock=DockStyle.Bottom;
   ButtonFor(bar,"Conferma ID scritto o selezionato",()=>{
    string id=results.SelectedItem==null?field.Text.Trim():(string)results.SelectedItem;
    PM.Check(PM.CatalogId(id),"Formato previsto Editore.Prodotto");
    if(!Ask("Associare "+a.Name+" a "+id+" per le ricerche di sola lettura?"))return;
    using(PM.Lock()){PM.Free();var links=PM.Links();links[PM.MapId(a)]=id;PM.Put(PM.MapFile,PM.Json(links));}f.Close();
   });
   f.Controls.Add(results);f.Controls.Add(field);f.Controls.Add(bar);f.ShowDialog(this);RenderCatalog();
  }
 }
 void SearchLinked(){
  Require();
  var list=cat.Items.Cast<ListViewItem>().Where(x=>mapping.ContainsKey(PM.MapId((App)x.Tag))).ToList();
  PM.Check(list.Count>0,"Conferma prima gli abbinamenti.");
  var names=list.Select(x=>mapping[PM.MapId((App)x.Tag)]).Distinct().ToList();
  var versions=new Dictionary<string,string>();
  RunJob(()=>{foreach(var id in names)try{versions[id]=PM.Latest(id);}catch(Exception e){Write(id+" • "+PM.Err(e));}},()=>{
   foreach(var row in list){
    var a=(App)row.Tag;string v;
    if(!versions.TryGetValue(mapping[PM.MapId(a)],out v)){row.SubItems[4].Text="Vedi Registro";continue;}
    row.SubItems[3].Text=v;row.SubItems[4].Text=!PM.Num(a.Version)?"Confronto manuale":PM.Ver(v)>PM.Ver(a.Version)?"Più recente • verificare manualmente":"Nessuna più recente nel catalogo";
   }
   RefreshSort(cat);Write("Controllati "+versions.Count+" abbinamenti diversi su "+names.Count);
  });
 }
}
}