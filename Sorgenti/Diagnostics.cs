using System;
using System.IO;
using System.Management;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Globalization;
using System.Net;
namespace Ramdac {
public class WEvent {
 public DateTime When;public string Title,Client,Key;public int Result,Op,Hr;
 public string Status {get{return PM.Operation(Result);}}
 public string Action {get{return Op==1?"Installazione":Op==2?"Rimozione":"Operazione "+Op;}}
 public bool Defender {get{return Regex.IsMatch(Title,@"(?i)Defender|2267602|4052623");}}
 public bool Cumulative {get{return Op==1&&Result==2&&Regex.IsMatch(Title,"(?i)cumulative|cumulativ[oa]")&&Regex.IsMatch(Title,"(?i)Windows Server|Windows 10|Windows 11")&&!Regex.IsMatch(Title,@"(?i)\.NET|preview|anteprima|Internet Explorer|Dynamic Update");}}
}
public class Diagnosis {
 public string[] FileNames=new string[0];
 public bool Wua,Cbs,RegistryWU,Files,MSI,Rename,Domain;
 public List<string> Title=new List<string>(),Ids=new List<string>();
 public string Error="";
 public bool Pending{get{return Wua||Cbs||RegistryWU;}}
 public string Summary(){return String.Join(" • ",new[]{Wua?"Windows Update Agent":null,Cbs?"CBS":null,RegistryWU?"Registro Windows Update":null}.Where(x=>x!=null));}
 public IEnumerable<string> Lines(){
  yield return "Richiesta di riavvio Windows: "+(Pending?"sì • "+Summary():"non rilevata");
  foreach(string n in Title)yield return "Confermata da Windows Update • "+n;
  if(Pending&&Title.Count==0)yield return "Nessuna singola KB attribuibile con certezza.";
  if(Error!="")yield return "Dettaglio incompleto: "+Error;
  yield return "Indizi separati (non identificano da soli il responsabile)";
  yield return "Operazioni su file pendenti: "+YN(Files)+" • MSI in corso: "+YN(MSI);
  yield return "Rinomina computer: "+YN(Rename)+" • modifiche dominio: "+YN(Domain);
 }
 static string YN(bool val){return val?"sì":"non rilevato";}
}
public static partial class PM {
 public static string Operation(int code){string[] labels={"Non avviata","In corso / completamento non confermato","Riuscita","Con errori","Fallita","Annullata"};return code>=0&&code<labels.Length?labels[code]:"Esito "+code;}
 public static Diagnosis Diagnose(bool full){
  var d=new Diagnosis();
  dynamic inf=Com("Microsoft.Update.SystemInfo");
  d.Wua=(bool)inf.RebootRequired;
  d.Cbs=Exists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending");
  d.RegistryWU=Exists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
  if(!full)return d;
  try{
   string cc=@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\";
   var f=Registry.GetValue(cc+"Session Manager","PendingFileRenameOperations",null) as string[];
   d.Files=f!=null&&f.Any(x=>!String.IsNullOrWhiteSpace(x));
   if(d.Files)d.FileNames=f.Where(n=>!String.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   d.MSI=Exists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\InProgress");
   var a=Convert.ToString(Registry.GetValue(cc+@"ComputerName\ActiveComputerName","ComputerName",""));
   var b=Convert.ToString(Registry.GetValue(cc+@"ComputerName\ComputerName","ComputerName",""));
   d.Rename=a!=""&&b!=""&&!a.Equals(b,StringComparison.OrdinalIgnoreCase);
   string net=@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Netlogon";
   d.Domain=Registry.GetValue(net,"JoinDomain",null)!=null||Registry.GetValue(net,"AvoidSpnSet",null)!=null;
   if(d.Pending){
    dynamic sess=Com("Microsoft.Update.Session");dynamic search=sess.CreateUpdateSearcher();search.Online=false;
    dynamic result=search.Search("IsInstalled=1");
    Check((int)result.ResultCode==2,"Ricerca locale WUA incompleta");
    foreach(dynamic up in result.Updates){
     if((bool)up.RebootRequired){d.Title.Add((string)up.Title);d.Ids.Add((string)up.Identity.UpdateID);}
    }
   }
  }catch(Exception e){d.Error=Err(e);}
  return d;
 }
 public static void ExplainReboot(Log log){
  try{var d=Diagnose(true);foreach(var line in d.Lines())log.Info("Riavvio",line);if(d.Error!="")log.Warn("Riavvio",d.Error);}
  catch(Exception e){log.Warn("Riavvio","Verifica parziale: "+Err(e));}
 }
 public static List<WEvent> HistoryWU(){
  dynamic sess=Com("Microsoft.Update.Session");dynamic search=sess.CreateUpdateSearcher();search.Online=false;
  int count=Math.Min(2000,(int)search.GetTotalHistoryCount());var rows=new List<WEvent>();
  for(int n=0;n<count;n+=100){
   dynamic batch=search.QueryHistory(n,Math.Min(100,count-n));
   foreach(dynamic item in batch){
    var w=new WEvent{Title=Convert.ToString(item.Title),Client=Convert.ToString(item.ClientApplicationID),When=(DateTime)item.Date,Key=(string)item.UpdateIdentity.UpdateID,Result=(int)item.ResultCode,Op=(int)item.Operation,Hr=(int)item.HResult};
    rows.Add(w);
   }
  }
  return rows;
 }
 public static void DiagnosticReport(Log l){
  ExplainReboot(l);
  try{
   var rows=HistoryWU();
   l.Info("Windows","Ultimo cumulativo OS con esito positivo fra gli eventi letti: "+LastCumulative(rows));
   foreach(var w in rows.Where(x=>!x.Defender).Take(20))l.Info("Windows",w.When+" • "+w.Action+" • "+w.Status+" • "+w.Client+" • "+w.Title);
  }catch(Exception e){l.Warn("Windows","Cronologia locale incompleta: "+Err(e));}
 }
 public static string LastCumulative(List<WEvent> list){
  var row=list.FirstOrDefault(x=>x.Cumulative);return row==null?"nessuno identificato":row.When+" • "+row.Title;
 }
}
public partial class Dashboard {
 ListView events=Grid(false,"Data WUA:160","Esito:245","Operazione:125","Client:155","Riavvio attuale:130","HRESULT:115","Titolo:900");
 CheckBox filter=new CheckBox{Checked=true,Text="Nascondi Defender",AutoSize=true,Padding=new Padding(8,5,0,0)};
 TextBox searchHist=new TextBox{Width=140};
 List<WEvent> wu;Diagnosis diag;
 void DiagnosticsPage(){
  var bar=Page("Storico WU",events,"Cronologia locale, fino a 2.000 operazioni. Filtra per KB o titolo. Doppio clic per causa, eventi e tentativi successivi. Il client non identifica l’utente che ha richiesto la patch.");
  ButtonFor(bar,"Leggi cronologia",()=>LoadDiag(true));
  ButtonFor(bar,"Motivo riavvio",()=>LoadDiag(false));
  bar.Controls.Add(filter);bar.Controls.Add(FieldCaption("Cerca KB o titolo"));bar.Controls.Add(searchHist);
  ButtonFor(bar,"Ultimo cumulativo",()=>{if(wu!=null)Info(PM.LastCumulative(wu));else Info("Leggi prima la cronologia.");});
  filter.CheckedChanged+=(s,e)=>ShowEvents();searchHist.TextChanged+=(s,e)=>ShowEvents();
  events.ItemActivate+=(s,e)=>{if(events.SelectedItems.Count>0){var w=(WEvent)events.SelectedItems[0].Tag;string detailText="";RunJob(()=>detailText=PM.WindowsDetail(w,wu),()=>Confirm("Esito Windows Update • "+w.Status,detailText,""));}};
 }
 void LoadDiag(bool history){
  PM.Check(PM.Admin,"Apri come amministratore per leggere la diagnostica Windows.");RunJob(()=>{diag=PM.Diagnose(true);if(history)wu=PM.HistoryWU();},()=>{
   ShowEvents();Write(String.Join(" • ",diag.Lines()));
   if(!history)Confirm("Riavvio • "+Environment.MachineName,String.Join("\r\n\r\n",diag.Lines())+(diag.Files?"\r\n\r\nPercorsi in attesa di sostituzione, spostamento o rimozione. Questi nomi non identificano con certezza il responsabile.\r\n"+String.Join("\r\n",diag.FileNames):"")+"\r\n\r\nSe un installer ha richiesto il riavvio (3010), trovi il suo nome nel registro dell’intervento.","");
   else Write("Cronologia: "+events.Items.Count+" visibili su "+wu.Count+". Ultimo cumulativo riuscito: "+PM.LastCumulative(wu));
  });
 }
 void ShowEvents(){
  events.BeginUpdate();events.Items.Clear();
  if(wu!=null)foreach(var w in wu.Where(x=>(!filter.Checked||!x.Defender)&&x.Title.IndexOf(searchHist.Text,StringComparison.OrdinalIgnoreCase)>=0)){
   Row(events,w,w.When.ToString("dd/MM/yyyy HH:mm"),w.Status,w.Action,w.Client,diag!=null&&diag.Ids.Contains(w.Key,StringComparer.OrdinalIgnoreCase)?"Richiesto per KB":"—","0x"+w.Hr.ToString("X8"),w.Title);
  }
  events.EndUpdate();
 }
}
}