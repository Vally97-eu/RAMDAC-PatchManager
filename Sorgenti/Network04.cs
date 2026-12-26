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
 public static string VersionFile{get{return Path.Combine(Root,"Versioni04.json");}}
 public static Dictionary<string,VersionNote> KnownVersions(){
  return !File.Exists(VersionFile)?new Dictionary<string,VersionNote>():
   Read<Dictionary<string,VersionNote>>(VersionFile).Where(x=>CatalogId(x.Key)&&x.Value!=null&&Num(x.Value.Version)&&x.Value.Time>0)
    .ToDictionary(x=>x.Key,x=>x.Value);
 }
 public static CatalogSession CatalogSearch(bool local,Action<string> warning){
  return new CatalogSession(local||OfflineApps,ApiBudget.Seconds,RemoteLatest,warning);
 }
 public static string Latest(string id){
  // L'archivio può scaricare solo da una verifica in corso o da una voce locale ancora valida.
  var result=CatalogSearch(OfflineApps,null).Find(id);
  Check(result.Usable,result.Description);
  return result.Version;
 }
 static readonly Dictionary<string,Lazy<string>> mem=new Dictionary<string,Lazy<string>>();
 public static void BeginSearch(){mem.Clear();}
 static string Once(string id,string url){
  Lazy<string> response;
  if(!mem.TryGetValue(url,out response)){
   response=new Lazy<string>(()=>Text(id,url));
   if(mem.Count<120)mem[url]=response;
  }
  return response.Value;
 }
}

public sealed class CatalogResult {
 public string Version="",Description="";
 public bool Usable;
}

public sealed class CatalogSession {
 const int Lifetime=3600;
 readonly bool offline;
 readonly Func<long> time;
 readonly Func<string,string> request;
 readonly Action<string> warning;
 readonly Dictionary<string,VersionNote> saved,shared;
 readonly Dictionary<string,CatalogResult> attempts=new Dictionary<string,CatalogResult>();
 readonly bool writable;

 public CatalogSession(bool local,Func<long> clock,Func<string,string> fetch,Action<string> warn){
  offline=local;time=clock;request=fetch;warning=warn??delegate{};
  try{saved=PM.KnownVersions();writable=true;}
  catch(Exception e){saved=new Dictionary<string,VersionNote>();warning("Cache locale illeggibile • "+PM.Err(e));}
  try{shared=PM.ReadPublicVersions(PM.CatalogDir);}
  catch(Exception e){shared=new Dictionary<string,VersionNote>();warning("Catalogo portatile illeggibile • "+PM.Err(e));}
 }
 static string Source(string id){return PM.Mozilla(id)?"Mozilla":"WinGet";}
 static string Date(VersionNote note){
  return new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(note.Time).ToLocalTime().ToString("dd/MM/yyyy HH:mm");
 }
 public CatalogResult Peek(string id){
  long now=time();
  VersionNote item,copy;
  bool valid=saved.TryGetValue(id,out item)&&item.Time<=now;
  // Una copia trasferita è solo informativa, anche quando dichiara una data più recente.
  bool portable=shared.TryGetValue(id,out copy)&&copy.Time<=now&&(!valid||now-item.Time>=Lifetime&&copy.Time>item.Time);
  if(portable)item=copy;
  else if(!valid)return new CatalogResult{Description="Versione assente • "+Source(id)};
  bool fresh=!portable&&now-item.Time<Lifetime;
  return new CatalogResult{Version=item.Version,Usable=fresh,Description=Source(id)+(portable?" • copia portatile ":" • cache ")+Date(item)+
   (fresh?"":" • non aggiornata, solo consultazione")};
 }
 public CatalogResult Find(string id){
  PM.Check(PM.CatalogId(id)&&!PM.LocalVendor(id),"Versione online non disponibile per questo prodotto.");
  CatalogResult result;
  if(attempts.TryGetValue(id,out result))return result;
  result=Peek(id);
  if(!result.Usable&&!offline){
   try{
    long now=time();var quota=PM.Quota();
    if(!PM.Mozilla(id)&&quota.Blocked(now))throw new InvalidOperationException(quota.Describe(now));
    string version=request(id);
    PM.Check(PM.Num(version),"Versione assente o parziale, verifica il catalogo.");
    var note=new VersionNote{Version=version,Time=now};
    result=new CatalogResult{Version=version,Usable=true,Description=Source(id)+" • online "+Date(note)};
    Save(id,note);
   }catch(Exception e){result.Description+=" • "+PM.Err(e);}
  }
  attempts[id]=result;
  return result;
 }
 void Save(string id,VersionNote note){
  if(writable)try{
   saved[id]=note;
   PM.Put(PM.VersionFile,PM.Json(saved));
  }catch(Exception e){warning("Cache locale non aggiornata • "+PM.Err(e));}
  if(!PM.IDs.Contains(id))return;
  try{
   // Mantenere anche le altre voci importate. I file portatili non alimentano la cache operativa.
   PM.SafeFolder(PM.CatalogDir,true);
   var versions=PM.ReadPublicVersions(PM.CatalogDir);
   versions[id]=note;
   PM.Put(Path.Combine(PM.CatalogDir,"Versioni.json"),PM.Json(versions));
  }catch(Exception e){warning("Copia portatile non aggiornata • "+PM.Err(e));}
 }
}
}
