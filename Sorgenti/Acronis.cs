using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
namespace Ramdac {
public class AList {public AItem[] items{get;set;}public APaging paging{get;set;}}
public class APaging{public string next{get;set;}}
public class AItem {public AContext context{get;set;}public AStatus aggregate{get;set;}public APolicy[] policies{get;set;}}
public class AContext{public string id{get;set;}public string name{get;set;}public string type{get;set;}public string tenant_id{get;set;}}
public class APolicy{public string type{get;set;}public string last_run{get;set;}public string last_success_run{get;set;}public string next_run{get;set;}}
public class AStatus{public string status{get;set;}}
public static partial class PM {
 internal const long BackupLifetime=30*TimeSpan.TicksPerMinute;
 internal static void CheckPlannedBackup(Plan j,bool scheduled,long utc){
  CheckBackupAt(j,utc);
  if(scheduled)CheckBackupAt(j,j.Start);
 }
 internal static void CheckAuthorization(Plan j,bool scheduled,long utc,Log log){
  try{CheckPlannedBackup(j,scheduled,utc);}
  catch(InvalidOperationException e){
   j.State="Non autorizzata";Save(j);log.Error("Controlli",e);TryReport(j,log);throw;
  }
 }
 public static void CheckBackupAt(Plan j,long utc){
  if(String.IsNullOrEmpty(j.BackupNote)&&!j.BackupBlocked&&j.BackupCheckedUtc==0&&j.BackupExpiresUtc==0)return;
  Check(!j.BackupBlocked&&j.BackupCheckedUtc>0&&utc>=j.BackupCheckedUtc,
   "Controllo Acronis negativo, incompleto o con data futura. Aggiorna la verifica.");
  Check(utc-j.BackupCheckedUtc<BackupLifetime&&utc<j.BackupExpiresUtc,
   "Verifica Acronis scaduta o non valida all’orario previsto. Ripeti il controllo prima di procedere.");
 }
}
public class Backup {
 public long ValidUntil=DateTime.MaxValue.Ticks;
 public void Attach(Plan plan){
  plan.BackupNote=CheckTime.ToLocalTime()+" • "+Note;
  plan.BackupCheckedUtc=CheckTime.Ticks;
  plan.BackupExpiresUtc=Math.Min(ValidUntil,CheckTime.Ticks+PM.BackupLifetime);
  plan.BackupBlocked=Stop;
 }
 public bool Stop;public string Note="";
 public DateTime CheckTime,LastAttempt;public string Context="";
 public static DateTime ParseDate(string v){
  DateTime dt;
  if(String.IsNullOrEmpty(v)||!Regex.IsMatch(v,@"(Z|[+-]\d\d:\d\d)$"))return DateTime.MinValue;
  return DateTime.TryParse(Regex.Replace(v,@"(\.\d{7})\d+","$1"),CultureInfo.InvariantCulture,DateTimeStyles.AdjustToUniversal|DateTimeStyles.AssumeUniversal,out dt)?dt:DateTime.MinValue;
 }
 public static Backup Analyze(string json,string host,string tenant,int hours,DateTime now){
  PM.Check(hours>=1&&hours<=168,"Soglia non valida.");
  var parsed=PM.Parse<AList>(json);
  PM.Check(parsed.items!=null&&(parsed.paging==null||String.IsNullOrEmpty(parsed.paging.next)),"Risposta vuota o paginata. Usare JSON limitato alla macchina.");
  var list=parsed.items.Where(x=>x.context!=null&&x.context.type=="resource.machine"&&String.Equals(x.context.tenant_id,tenant,StringComparison.Ordinal)&&String.Equals((x.context.name??"").Split('.')[0],host,StringComparison.OrdinalIgnoreCase)).ToList();
  PM.Check(list.Count==1,"Nessuna corrispondenza univoca per tenant e nome del server.");
  var m=list[0];var a=new Backup{CheckTime=now};
  string status=m.aggregate==null?"":m.aggregate.status;
  var plans=(m.policies??new APolicy[0]).Where(x=>x.type=="policy.backup.machine").ToList();
  PM.Check(plans.Count!=0,"Nessun piano macchina nella risposta.");
  a.Note=host+" • stato aggregato: "+status;
  a.Stop=!(String.Equals(status,"ok",StringComparison.OrdinalIgnoreCase)||String.Equals(status,"healthy",StringComparison.OrdinalIgnoreCase));
  if(a.Stop)a.Note+="\r\nLo stato complessivo della macchina non conferma la protezione. Potrebbe riguardare anche altre attività.";
  int index=0;
  foreach(var p in plans){
   a.Note+="\r\nPiano macchina "+(++index);
   var dt=ParseDate(p.last_success_run);var last=ParseDate(p.last_run);
   bool suspect=dt==DateTime.MinValue||dt>now||now-dt>TimeSpan.FromHours(hours)||last==DateTime.MinValue||last>dt;
   a.Stop|=suspect;
   if(!suspect)a.ValidUntil=Math.Min(a.ValidUntil,dt.Ticks+hours*60L*PM.Minute+1);
   if(last>a.LastAttempt)a.LastAttempt=last;
   if(dt==DateTime.MinValue)a.Note+=" • successo assente o data non valida";
   else if(dt>now)a.Note+=" • data futura, verifica orologio e fuso";
   else if(now-dt>TimeSpan.FromHours(hours))a.Note+=" • ultimo successo oltre la soglia di "+hours+" ore";
   if(last==DateTime.MinValue)a.Note+=" • ultimo tentativo senza data attendibile";
   else if(last>dt&&dt!=DateTime.MinValue)a.Note+=" • tentativo successivo al successo, potrebbe essere ancora attivo";
   a.Note+="\r\nUltimo successo: "+(dt==DateTime.MinValue?"ignoto":dt.ToLocalTime().ToString())+" • esecuzione: "+(last==DateTime.MinValue?"ignota":last.ToLocalTime().ToString())+(suspect?" • verificare":"");
  }
  a.Note+="\r\n"+(a.Stop?"STOP • Causa del mancato backup non accertata. Controlla l’attività corrispondente nella console Acronis.":"Copia recente segnalata. Controllare ancora attività in corso e destinazioni in console.");
  return a;
 }
 public static bool ValidHost(string dc){return Regex.IsMatch(dc??"",@"\A[a-z0-9][a-z0-9-]{0,62}\.acronis\.com\z");}
 public static string Load(string dc,string token){
  PM.Check(ValidHost(dc)&&!String.IsNullOrWhiteSpace(token)&&!Regex.IsMatch(token,@"\s"),"Specificare il solo host del datacenter Acronis e un token temporaneo valido.");
  var r=(HttpWebRequest)WebRequest.Create("https://"+dc+"/api/resource_management/v4/resource_statuses?type=resource.machine");
  r.Timeout=25000;r.ReadWriteTimeout=25000;r.AllowAutoRedirect=false;r.Headers[HttpRequestHeader.Authorization]="Bearer "+token;
  using(var rsp=(HttpWebResponse)r.GetResponse()){
   PM.Check(rsp.StatusCode==HttpStatusCode.OK,"Il datacenter non ha confermato la richiesta.");
   using(var s=rsp.GetResponseStream())using(var buf=new MemoryStream()){
    byte[] b=new byte[32768];int n;while((n=s.Read(b,0,b.Length))>0){PM.Check(buf.Length+n<8000000,"Limitare la risposta al tenant cliente.");buf.Write(b,0,n);}return Encoding.UTF8.GetString(buf.ToArray());
   }
  }
 }
}
public partial class Dashboard {
 Backup backupResult;
 void CheckBackup(){
  Require();
  using(var f=new Layout06{Text="Acronis • consultazione facoltativa",Width=800,Height=545,Font=Font,StartPosition=FormStartPosition.CenterParent}){
   var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(12)};
   var dc=new TextBox{Width=460};var token=new TextBox{Width=460,UseSystemPasswordChar=true};var tenant=new TextBox{Width=460};
   var hours=new NumericUpDown{Minimum=1,Maximum=168,Value=24};
   Action<string,Control> field=(s,c)=>{c.AccessibleName=s;panel.Controls.Add(new Label{Text=s,AutoSize=true});panel.Controls.Add(c);};
   panel.Controls.Add(new Label{Width=730,Height=85,Text="Usa solo credenziali API temporanee di lettura dedicate al cliente. Il token resta in memoria durante la richiesta. In alternativa importa la risposta JSON resource_statuses. Il controllo è puntuale. Verifica nella console le copie locale e cloud e i processi attivi."});
   field("Tenant ID restituito nell’oggetto context",tenant);field("Soglia in ore",hours);field("Host API del cliente (es. eu2-cloud.acronis.com)",dc);field("Bearer token senza prefisso • mai la password",token);
   string file=null;bool query=false;
   var bar=Bar();bar.Dock=DockStyle.Bottom;
   ButtonFor(bar,"Verifica via API",()=>{query=true;f.Close();});
   ButtonFor(bar,"Importa risposta JSON",()=>{using(var d=new OpenFileDialog{Filter="Risposta Acronis|*.json"})if(d.ShowDialog(f)==DialogResult.OK){file=d.FileName;f.Close();}});
   ButtonFor(bar,"Console agenti",()=>Process.Start("https://cloud.acronis.com/"));
   f.Controls.Add(panel);f.Controls.Add(bar);f.ShowDialog(this);
   if(file==null&&!query)return;
   string ten=tenant.Text.Trim(),site=dc.Text.Trim().ToLowerInvariant(),key=token.Text.Trim();int ttl=(int)hours.Value;token.Clear();
   backupResult=new Backup{Stop=true,Note="Controllo Acronis incompleto."};
   RunJob(()=>{
    try{
     PM.Check(ten!="","Tenant richiesto.");
     if(!query)PM.Check(new FileInfo(file).Length<8000000,"File troppo grande.");
     string response=query?Backup.Load(site,key):File.ReadAllText(file);
     backupResult=Backup.Analyze(response,Environment.MachineName,ten,ttl,DateTime.UtcNow);
     if(backupResult.Stop)backupResult.Context="\r\n\r\nEventi Acronis locali vicini all’ultimo tentativo (±5 minuti)\r\n"+PM.BackupEvents(backupResult.LastAttempt);
     backupResult.Note=(query?"API":"JSON fornito dal tecnico")+" • "+backupResult.Note;
    }finally{key=null;}
   },()=>{Write(backupResult.Note);Confirm("Verifica Acronis",backupResult.Note+backupResult.Context,"");});
  }
 }
}
}