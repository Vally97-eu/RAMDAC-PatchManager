using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
namespace Ramdac {
public class ApiBudget{
 public int Remaining=-1,Limit=60;
 public long Reset,Wait;
 public static long Seconds(){return (long)(DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds;}
 public bool Blocked(long t){return Wait>t||Remaining==0&&Reset>t;}
 public string Describe(long t){
  long next=Math.Max(Wait,Remaining==0?Reset:0);
  if(Blocked(t))return "GitHub • "+(Remaining==0?"quota esaurita":"pausa richiesta")+". Riprova dopo "+Clock(next)+". Puoi usare l’archivio locale.";
  return Remaining<0||Reset<=t?"GitHub • quota da verificare":"GitHub • "+Remaining+" su "+Limit+" disponibili all’ultimo controllo. Rinnovo "+Clock(Reset);
 }
 static string Clock(long seconds){return new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(seconds).ToLocalTime().ToString("dd/MM HH:mm:ss");}
 public void Apply(string left,string limit,string reset,string delay,int code,long now){
  int i;long r;
  if(Int32.TryParse(left,out i)&&i>=0&&Int64.TryParse(reset,out r)&&r>0&&r<now+604800){Remaining=i;Reset=r;}
  if(Int32.TryParse(limit,out i)&&i>0)Limit=i;
  if(Int32.TryParse(delay,out i)&&i>0)Wait=now+Math.Min(i,86400);
  else if(code==429&&!Blocked(now))Wait=now+60;
 }
}
public class VersionNote{public string Version="";public long Time;}
public static partial class PM{
 public static bool OfflineApps;
 static string BudgetFile{get{return Path.Combine(Root,"Quota04.json");}}
 public static ApiBudget Quota(){
  try{return File.Exists(BudgetFile)?Read<ApiBudget>(BudgetFile):new ApiBudget();}catch{return new ApiBudget();}
 }
 public static string QuotaText(){return Quota().Describe(ApiBudget.Seconds());}
 static void RecordBudget(HttpWebResponse r){
  if(r.ResponseUri.Host!="api.github.com")return;
  var q=Quota();var h=r.Headers;
  q.Apply(h["X-RateLimit-Remaining"],h["X-RateLimit-Limit"],h["X-RateLimit-Reset"],h["Retry-After"],(int)r.StatusCode,ApiBudget.Seconds());
  Put(BudgetFile,Json(q));
 }
 public static string HttpHint(int code){
  switch(code){
   case 401:return "Autenticazione rifiutata. Verifica credenziali e scadenza.";
   case 403:return "Accesso rifiutato. Verifica autorizzazioni, proxy e limiti del servizio.";
   case 404:return "Risorsa assente. Ricontrolla prodotto, canale e versione.";
   case 407:return "Il proxy richiede autenticazione. Verifica la configurazione di rete.";
   case 429:return "Troppe richieste. Attendi prima di riprovare.";
   default:return code>=500?"Errore del servizio remoto. Riprova più tardi.":"Richiesta rifiutata dal servizio.";
  }
 }
 static HttpWebResponse Response04(HttpWebRequest req){
  Check(!OfflineApps,"Modalità locale. Deseleziona Solo archivio locale per collegarti.");
  bool gh=req.RequestUri.Host=="api.github.com";
  if(gh){
   var budget=Quota();long now=ApiBudget.Seconds();
   if(budget.Blocked(now))throw new InvalidOperationException(QuotaText());
   if(req.RequestUri.AbsolutePath!="/rate_limit"&&(budget.Remaining<0||budget.Reset<=now)){
    var probe=(HttpWebRequest)WebRequest.Create("https://api.github.com/rate_limit");
    probe.UserAgent=req.UserAgent;probe.AllowAutoRedirect=false;probe.Timeout=10000;
    using(var test=Response04(probe)){
     Check(test.StatusCode==HttpStatusCode.OK,"Controllo quota non riuscito. Verifica il proxy.");
     using(var reader=new StreamReader(test.GetResponseStream())){
      var content=new char[32768];int length=reader.ReadBlock(content,0,content.Length);
      Check(length<content.Length,"Risposta quota troppo grande.");
      var data=Parse<Dictionary<string,object>>(new string(content,0,length));
      var core=(Dictionary<string,object>)((Dictionary<string,object>)data["resources"])["core"];
      var quota=Quota();quota.Apply(core["remaining"].ToString(),core["limit"].ToString(),core["reset"].ToString(),"",200,now);
      Put(BudgetFile,Json(quota));
     }
    }
    if(Quota().Blocked(ApiBudget.Seconds()))throw new InvalidOperationException(QuotaText());
   }
  }
  try{
   var res=(HttpWebResponse)req.GetResponse();
   try{if(gh)RecordBudget(res);return res;}catch{res.Dispose();throw;}
  }catch(WebException e){
   using(var bad=e.Response as HttpWebResponse){
    if(bad==null)throw;
    if(gh)RecordBudget(bad);
    int code=(int)bad.StatusCode;
    throw new InvalidOperationException(req.RequestUri.Host+" • HTTP "+code+" • "+(gh&&Quota().Blocked(ApiBudget.Seconds())?QuotaText():HttpHint(code)));
   }
  }
 }
 public static Dictionary<string,VersionNote> KnownVersions(){
  try{return Read<Dictionary<string,VersionNote>>(Path.Combine(Root,"Versioni04.json"))??new Dictionary<string,VersionNote>();}catch{return new Dictionary<string,VersionNote>();}
 }
 public static string Latest(string id){
  Check(CatalogId(id)&&!LocalVendor(id),"Versione online non disponibile per questo prodotto.");
  var versions=KnownVersions();VersionNote old;long now=ApiBudget.Seconds();
  if(versions.TryGetValue(id,out old)&&Num(old.Version)&&now>=old.Time&&now-old.Time<3600)return old.Version;
  Check(!OfflineApps,"Ricerca online disattivata.");
  var v=RemoteLatest(id);versions[id]=new VersionNote{Version=v,Time=now};
  Put(Path.Combine(Root,"Versioni04.json"),Json(versions));
  if(IDs.Contains(id)){
   try{SafeFolder(CatalogDir,true);Put(Path.Combine(CatalogDir,"Versioni.json"),Json(versions.Where(x=>IDs.Contains(x.Key)).ToDictionary(x=>x.Key,x=>x.Value)));}
   catch(IOException){}catch(UnauthorizedAccessException){}
  }
  return v;
 }
 static readonly Dictionary<string,string> mem=new Dictionary<string,string>();
 public static void BeginSearch(){mem.Clear();}
 static string Once(string id,string url){
  string value;if(!mem.TryGetValue(url,out value)){value=Text(id,url);if(mem.Count<120)mem[url]=value;}return value;
 }
}
}