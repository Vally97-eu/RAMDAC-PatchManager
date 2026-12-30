using System;
using System.Collections.Generic;
using System.Linq;

namespace Ramdac {
 // Solo gli accessi a WUA e ai controlli macchina variano fra simulatore e motore.
 internal interface IWindowsAgent : IDefenderSource {
  HostInfo Context();
  string SearchPhase {get;}
  string Services();
  object Search(bool installed);
  object Collection();
  object Worker(bool install);
  long Utc {get;}
  void Guard(Plan j);
 }
 sealed partial class WindowsAgent : IWindowsAgent {
  public HostInfo Context(){return PM.Inspect();}
  public string SearchPhase {get;private set;}
  public string Services(){
   var status=new List<string>();
   foreach(string id in new[]{"wuauserv","BITS","CryptSvc"}){
    try{
     using(var service=new System.ServiceProcess.ServiceController(id))
      status.Add(id+"="+service.Status);
    }catch(Exception e){status.Add(id+" non rilevabile • "+e.GetBaseException().Message);}
   }
   return String.Join(", ",status);
  }
  static dynamic Session(){
   dynamic session=PM.Com("Microsoft.Update.Session");
   session.ClientApplicationID="Ramdac Patch Manager";
   return session;
  }
  public object Search(bool installed){
   SearchPhase="inizializzazione sessione WUA";
   dynamic session=Session();
   SearchPhase="selezione sorgente configurata";
   dynamic search=session.CreateUpdateSearcher();
   search.Online=!installed;
   SearchPhase=installed?"ricerca installati":"ricerca WUA";
   return search.Search(installed?"IsInstalled=1 and Type='Software'":"IsInstalled=0 and IsHidden=0 and Type='Software'");
  }
  public object Collection(){return PM.Com("Microsoft.Update.UpdateColl");}
  public object Worker(bool install){
   return install?Session().CreateUpdateInstaller():Session().CreateUpdateDownloader();
  }
  public long Utc {get{return PM.Now;}}
  public void Guard(Plan j){
   PM.GuardEffect(j);
  }
 }

 public enum WindowsState { Pending, NotRun, Excluded, Uncertain, Failed, Installed, PresentAtRecovery, Covered }
 public sealed class WindowsItem {
  public string Key,Reason,InstallerCode="",DownloadError="";
  public int Position;
  public WindowsState State;
  public bool Attempted;
  public DefenderSample BeforeSignatures,AfterSignatures;
  public string SignatureConflict="";

  public string Describe(Plan j){
   Patch p=j.Updates[Position];
   string status=State==WindowsState.Covered?"Firme coperte":State==WindowsState.PresentAtRecovery?"Presente al recupero":State==WindowsState.Installed?"Installato ora":State==WindowsState.Failed?"Fallito":
    State==WindowsState.Excluded?"Escluso":State==WindowsState.Uncertain?"Da verificare":State==WindowsState.Pending?"In attesa":"Non eseguito";
   return status+" • "+p.KB+" "+p.Name+" ["+Key+"] • "+Reason+
    (BeforeSignatures==null?"":" • "+BeforeSignatures.Describe())+(AfterSignatures==null?"":" • "+AfterSignatures.Describe());
  }
 }
 public sealed class WindowsRun {
  public List<WindowsItem> Items=new List<WindowsItem>();
  public int AppOk,AppFailed;

  int Total(WindowsState state){return Items.Count(x=>x.State==state);}
  internal string DateIssues(){
   return String.Join(" • ",Items.Where(x=>!String.IsNullOrEmpty(x.SignatureConflict)).Select(x=>x.SignatureConflict).Distinct());
  }
  public string Counts(){
   string dates=DateIssues();
   return "Windows "+Total(WindowsState.Installed)+" installati ora, "+Pulse05.Presence(Total(WindowsState.PresentAtRecovery))+", "+Total(WindowsState.Failed)+" falliti, "+
    Total(WindowsState.Excluded)+" esclusi, "+Total(WindowsState.NotRun)+" non eseguiti, "+
    Total(WindowsState.Uncertain)+" da verificare"+Pulse05.Coverage(Total(WindowsState.Covered))+
    (dates==""?"":" • "+dates);
  }
  public void Count(Pulse05 pulse){
   pulse.Covered=Total(WindowsState.Covered);
   pulse.PresentAtRecovery=Total(WindowsState.PresentAtRecovery);
   pulse.Ok=AppOk+Total(WindowsState.Installed);
   pulse.Failed=AppFailed+Total(WindowsState.Failed);
   pulse.Excluded=Total(WindowsState.Excluded);
   pulse.Uncertain=Total(WindowsState.Uncertain);
   pulse.NotRun=Total(WindowsState.NotRun);
  }
 }
 public static partial class PM {
  static void CheckSearch(dynamic result){
   Check(result!=null,"Risultato WUA mancante");
   int code=(int)result.ResultCode;
   var warnings=new List<string>();
   foreach(dynamic item in result.Warnings)warnings.Add("0x"+((int)item.HResult).ToString("X8"));
   Check(code==2&&warnings.Count==0,"Ricerca Windows "+(code==3||warnings.Count!=0?"incompleta":"fallita")+
    " (WUA "+code+(warnings.Count>0?" • "+String.Join(", ",warnings.Distinct()):"")+"). Controllare WUA/WSUS.");
  }
  public static string WindowsSummary(Plan j){
   return j.Windows06==null?"":String.Join("\r\n",j.Windows06.Items.Select(x=>x.Describe(j)));
  }
  static void BeginWindows(Plan j,string reason){
   Check(j.Windows06==null,"Fase Windows già registrata. Verificare gli esiti senza rilanciare.");
   j.Windows06=new WindowsRun{AppOk=j.Live.Ok,AppFailed=j.Live.Failed,
    Items=j.Updates.Select((p,i)=>new WindowsItem{Position=i,Key=p.Key,Reason=reason}).ToList()};
  }
  static void MarkWindows(Plan j,Log log,WindowsItem row,WindowsState state,string reason){
   row.State=state;row.Reason=reason;
   j.Windows06.Count(j.Live);
   log.Add("Windows",state==WindowsState.Failed?"ERRORE":state==WindowsState.Installed?"OK":"AVVISO",row.Describe(j));
  }
  static string UpdateKey(dynamic update){
   Guid id=Guid.Parse((string)update.Identity.UpdateID);
   int revision=Convert.ToInt32(update.Identity.RevisionNumber);
   Check(id!=Guid.Empty&&revision>0,"Identità WUA incompleta.");
   return id.ToString("D")+"/"+revision;
  }
  static string UpdateId(string key){return (key??"").Split('/')[0];}
  static HashSet<string> InstalledKeys(IWindowsAgent agent){
   dynamic result=agent.Search(true);CheckSearch((object)result);
   var keys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(dynamic item in result.Updates)if((bool)item.IsInstalled)keys.Add(UpdateKey(item));
   return keys;
  }
  // WUA offre unità applicabili. Per i bundle preserviamo l'ordine e le revisioni dei componenti.
  static void ReadBundle(Patch parent,dynamic update,HashSet<string> path){
   foreach(dynamic part in update.BundledUpdates){
    string key=UpdateKey(part);
    Check(path.Add(key),"Dipendenza circolare: "+key);
    Check(!(bool)part.InstallationBehavior.CanRequestUserInput,"Componente interattivo: "+key);
    Check(parent.Group=="SQL"||!OfferPolicy.IsSql((string)part.Title),
     "Componente SQL fuori dal consenso: "+key);
    parent.Bundle.Add(key);
    ReadBundle(parent,part,path);
    path.Remove(key);
   }
  }
  static string DependencyProblem(Plan j,Patch p){
   if(!String.IsNullOrEmpty(p.DependencyIssue))return p.DependencyIssue;
   return p.Bundle.Any(key=>j.Updates.Any(x=>UpdateId(x.Key)==UpdateId(key)))?"Componente selezionato anche separatamente":"";
  }
  static string Restriction(Plan j,Patch p,bool preview=false){
   string problem=DependencyProblem(j,p);
   if(problem!="")return problem;
   if(String.IsNullOrWhiteSpace(p.Key))return "Identità WUA mancante";
   if(p.Exclusive&&j.Updates.Count>1)return "Aggiornamento esclusivo. Programmare da solo.";
   if(p.Group=="SQL"&&!j.AllowSql)return preview?"Richiede consenso SQL prima dell’esecuzione":"SQL non autorizzato";
   if(!p.Allowed||p.Group!="Windows"&&p.Group!="SQL")return "Offerta non ammissibile • "+p.Reason;
   if(j.Updates.Count(x=>UpdateId(x.Key)==UpdateId(p.Key))!=1)return "Identità ripetuta nel piano";
   return "";
  }
  public static string WindowsPlanNote(Plan j){
   return String.Join("\r\n",j.Updates.Select(x=>new {Item=x,Note=Restriction(j,x,true)}).Where(x=>x.Note!="")
    .Select(x=>x.Item.Name+" • "+x.Note));
  }
  static string Changed(Plan j,Patch approved,Patch current,bool afterDownload){
   if(current.Name!=approved.Name)return "Offerta modificata (titolo)";
   if(current.Terms!=approved.Terms||(afterDownload?current.License!="":current.License!=approved.License))
    return "Offerta modificata (licenza)";
   if(!current.Allowed)return current.Reason;
   if(current.KB!=approved.KB||current.Defender!=approved.Defender||current.OfferEvidence!=approved.OfferEvidence)
    return "Offerta modificata (prodotto, origine o criteri WUA). Ripetere l’analisi.";
   if(current.Group!=approved.Group||current.Exclusive!=approved.Exclusive)return "Offerta modificata (categoria o esclusività)";
   string problem=Restriction(j,approved);
   return problem!=""?problem:Restriction(j,current);
  }
  static List<WindowsItem> SelectWindows(Plan j,Log log,IWindowsAgent agent,IEnumerable<WindowsItem> candidates,List<Patch> offers,bool afterDownload=false){
   var batch=new List<WindowsItem>();
   HashSet<string> installed=null;
   string localFailure="";
   foreach(var row in candidates){
    Patch approved=j.Updates[row.Position];
    Patch current=offers.SingleOrDefault(x=>x.Key==row.Key);
    if(current!=null){
     string issue=DependencyProblem(j,current);
     if(issue==""&&!current.Bundle.SequenceEqual(approved.Bundle))issue="Composizione del pacchetto modificata";
     if(issue!=""){MarkWindows(j,log,row,WindowsState.Uncertain,"Dipendenze da verificare • "+issue);continue;}
     string reason=Changed(j,approved,current,afterDownload);
     if(reason=="")batch.Add(row);
     else MarkWindows(j,log,row,WindowsState.Excluded,reason);
     continue;
    }
    if(installed==null&&localFailure==""){
     try{installed=InstalledKeys(agent);}
     catch(Exception e){localFailure="Inventario installato non disponibile • "+Err(e);}
    }
    string id=UpdateId(row.Key);
    Patch revised=offers.FirstOrDefault(x=>UpdateId(x.Key)==id);
    Patch successor=offers.FirstOrDefault(x=>x.Supersedes.Contains(id,StringComparer.OrdinalIgnoreCase));
    if(installed!=null&&installed.Contains(row.Key))MarkWindows(j,log,row,WindowsState.Excluded,"Già installato • identità e revisione confermate localmente");
    else if(revised!=null)MarkWindows(j,log,row,WindowsState.Excluded,"Offerta modificata (revisione) • "+revised.Key);
    else if(successor!=null)MarkWindows(j,log,row,WindowsState.Excluded,"Superato • relazione WUA con "+successor.Key);
    else if(localFailure!="")MarkWindows(j,log,row,WindowsState.Uncertain,localFailure);
    else MarkWindows(j,log,row,WindowsState.Excluded,"Non più offerto");
   }
   return batch;
  }
  static string WindowsCode(dynamic result){
   int hr=(int)result.HResult;
   return "WUA "+(int)result.ResultCode+" • HRESULT 0x"+hr.ToString("X8")+(hr==0?"":" • "+Meaning(hr));
  }
  public static void InstallWindows(Plan j,Log log){InstallWindows(j,log,new WindowsAgent());}
  internal static void InstallWindows(Plan j,Log log,IWindowsAgent agent){
   if(j.Updates.Count==0)return;
   BeginWindows(j,"Verifica delle offerte in corso");
   try{Save(j);ExecuteWindows(j,log,agent);}
   catch(Exception failure){
    StopWindows(j,log,Err(failure));
    throw;
   }finally{
    if(VerifyDefender(j,log,agent,false))Save(j);
   }
  }
  static void StopWindows(Plan j,Log log,string reason){
   if(j.Updates.Count==0)return;
   if(j.Windows06==null)BeginWindows(j,reason);
   foreach(var row in j.Windows06.Items.Where(x=>x.State==WindowsState.Pending))
    MarkWindows(j,log,row,row.Attempted?WindowsState.Uncertain:WindowsState.NotRun,reason);
  }
  static void GuardWindows(Plan j,IWindowsAgent agent){
   agent.Guard(j);CheckBackupAt(j,agent.Utc);
  }
  static List<WindowsItem> ConfirmLicenses(Plan j,Log log,IWindowsAgent agent,List<WindowsItem> batch,Dictionary<string,object> map){
   GuardWindows(j,agent);
   foreach(var row in batch){
    Patch p=j.Updates[row.Position];
    if(p.License=="")continue;
    dynamic u=map[row.Key];
    string text=(string)u.EulaText;
    if(String.IsNullOrWhiteSpace(text)||Digest(text)!=p.License){
     MarkWindows(j,log,row,WindowsState.Excluded,"Offerta modificata (licenza)");continue;
    }
    GuardWindows(j,agent);
    u.AcceptEula();log.Info("Windows","EULA autorizzata per "+row.Key);
   }
   return batch.Where(x=>x.State==WindowsState.Pending).ToList();
  }
  // L’ordine della raccolta COM e quello dei titoli per le callback devono sempre coincidere.
  static object BuildCollection(Plan j,IWindowsAgent agent,List<WindowsItem> batch,Dictionary<string,object> map,out List<Patch> selected){
   dynamic collection=agent.Collection();
   selected=new List<Patch>();
   foreach(var row in batch){
    collection.Add((dynamic)map[row.Key]);
    selected.Add(j.Updates[row.Position]);
   }
   return collection;
  }
  static void DownloadFailed(Plan j,Log log,WindowsItem row,string message){
   row.DownloadError=message;
   MarkWindows(j,log,row,WindowsState.Failed,message);
  }
  static void ExecuteWindows(Plan j,Log log,IWindowsAgent agent){
   Step05(j,"Controllo offerte Windows","Verifica delle patch selezionate");
   var map=new Dictionary<string,object>();
   var offers=Scan(log,map,agent);
   var batch=SelectWindows(j,log,agent,j.Windows06.Items,offers);
   j.Windows06.Count(j.Live);Save(j);
   if(batch.Count==0){log.Info("Windows","Nessun aggiornamento Windows ancora eseguibile.");return;}
   batch=ConfirmLicenses(j,log,agent,batch,map);
   if(batch.Count==0){Save(j);log.Info("Windows","Nessuna licenza ancora valida.");return;}
   List<Patch> selected;
   dynamic coll=BuildCollection(j,agent,batch,map,out selected);
   GuardWindows(j,agent);
   dynamic worker=agent.Worker(false);worker.Updates=coll;
   log.Info("Windows","Download degli aggiornamenti approvati.");
   dynamic downloads=WindowsJob05(j,(object)worker,false,selected);
   for(int n=0;n<batch.Count;n++){
    dynamic z=downloads.GetUpdateResult(n);
    if((int)z.ResultCode!=2||!(bool)coll[n].IsDownloaded)
     DownloadFailed(j,log,batch[n],"Download fallito • "+WindowsCode(z));
   }
   int resultCode=(int)downloads.ResultCode;
   bool failures=batch.Any(x=>x.State==WindowsState.Failed);
   batch=batch.Where(x=>x.State==WindowsState.Pending).ToList();
   Check(batch.Count>0&&(resultCode==2||resultCode==3&&failures),"Download incompleto • WUA "+resultCode);

   Step05(j,"Controllo offerte Windows","Nuova verifica dopo il download");
   map.Clear();offers=Scan(log,map,agent);
   batch=SelectWindows(j,log,agent,batch,offers,true);
   foreach(var row in batch.Where(x=>!(bool)((dynamic)map[x.Key]).IsDownloaded))
    DownloadFailed(j,log,row,"Pacchetto non più disponibile dopo il download");
   BeforeDefender(j,log,agent,batch.Where(x=>x.State==WindowsState.Pending).ToList());
   batch=batch.Where(x=>x.State==WindowsState.Pending).ToList();
   if(batch.Count==0){
    Save(j);Check(j.Live.Failed==0,"Nessun pacchetto scaricato ancora disponibile.");
    log.Warn("Windows","Nessun aggiornamento confermato dopo il download.");return;
   }
   coll=BuildCollection(j,agent,batch,map,out selected);
   dynamic installer=agent.Worker(true);installer.Updates=coll;installer.ForceQuiet=true;installer.AllowSourcePrompts=false;
   GuardWindows(j,agent);
   Check(!(bool)installer.RebootRequiredBeforeInstallation&&!(bool)installer.IsBusy,"Windows richiede un riavvio preventivo o è occupato.");
   // Punto di non ritorno. In caso di interruzione il recupero può solo verificare.
   foreach(var row in batch){
    row.Attempted=true;row.Reason="Avvio registrato, risultato dell’installer da verificare";
   }
   Save(j);
   log.Info("Windows","Inizio installazione di "+batch.Count+" pacchetti.");
   CheckBackupAt(j,agent.Utc);
   dynamic results=WindowsJob05(j,(object)installer,true,selected);
   bool ok=(int)results.ResultCode==2&&j.Live.Failed==0;
   for(int n=0;n<batch.Count;n++){
    dynamic z=results.GetUpdateResult(n);bool pass=(int)z.ResultCode==2;
    batch[n].InstallerCode=WindowsCode(z);
    if(batch[n].BeforeSignatures!=null){
     // Persistiamo prima il codice WUA. Il contatore di successo richiede anche il riscontro locale.
     pass&=(int)z.HResult==0;
     if(!pass)batch[n].State=WindowsState.Failed;
     log.Info("Defender",batch[n].Key+" • "+batch[n].InstallerCode);
    }else MarkWindows(j,log,batch[n],pass?WindowsState.Installed:WindowsState.Failed,batch[n].InstallerCode);
    ok&=pass;
    Step05(j,"Verifica risultati Windows",selected[n].Name);
    if((bool)z.RebootRequired){
     j.InstallerRestart05=true;
     log.Info("Riavvio","WUA richiede un riavvio per "+batch[n].Key);
    }
   }
   j.InstallerRestart05|=(bool)results.RebootRequired;j.Need|=j.InstallerRestart05;Save(j);
   Check(ok,"Installazione Windows incompleta. Verificare i codici nel log.");
  }
 }
}
