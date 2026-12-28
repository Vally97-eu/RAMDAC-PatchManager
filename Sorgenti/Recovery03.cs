using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
namespace Ramdac {
public static partial class PM {
 internal static void VerifyWindows(Plan j,Log log,IWindowsAgent agent,bool recovery){
  if(j.Windows06==null)return;
  var run=j.Windows06;
  Check(run.Items.Count==j.Updates.Count&&run.Items.Select((row,i)=>row.Position==i&&row.Key==j.Updates[i].Key).All(x=>x),
   "Gli esiti Windows non corrispondono alla selezione approvata. Verificare il registro.");
  j.Live.Total=j.Updates.Count+j.Apps.Count;
  foreach(var row in run.Items.Where(x=>!x.Attempted&&x.State==WindowsState.Pending))
   MarkWindows(j,log,row,WindowsState.NotRun,"Interruzione prima dell’installazione");
  run.Count(j.Live);
  var attempted=run.Items.Where(x=>x.Attempted&&x.State!=WindowsState.Failed).ToList();
  if(attempted.Count==0)return;
  HashSet<string> installed=null;
  var pending=new List<Patch>();
  string error="";
  try{
   installed=InstalledKeys(agent);
   if(!recovery){
    pending=Scan(new Log(null),new Dictionary<string,object>(),agent);
    if(pending.Any(x=>x.Allowed))log.Warn("Windows","Scansione successiva: restano offerte ammesse.");
   }
  }catch(Exception e){
   error="Verifica Windows incompleta • "+Err(e);log.Error("Windows",e);
  }
  foreach(var row in attempted){
   bool offered=pending.Any(x=>x.Key==row.Key);
   bool verified=error==""&&!offered&&installed.Contains(row.Key);
   string reason=error!=""?error:offered?"Ancora offerto dopo l’installazione":
    !verified?"Identità e revisione non confermate localmente":"Identità e revisione confermate localmente";
   bool attributed=!String.IsNullOrWhiteSpace(row.InstallerCode);
   if(attributed)reason+=" • "+row.InstallerCode;
   else if(verified)reason+=" • risultato WUA interrotto, autore dell’installazione non accertato";
   WindowsState state=!verified?WindowsState.Uncertain:attributed?WindowsState.Installed:WindowsState.PresentAtRecovery;
   if(row.State!=state||row.Reason!=reason)MarkWindows(j,log,row,state,reason);
  }
  run.Count(j.Live);
 }
 public static bool CanClose(Plan j,long now){
  if(j==null||j.Start<=0||j.End<=j.Start||now<j.Start)return false;
  switch(j.State){
   case "Pianificata":return now>=j.Start+Math.Max(1,j.Grace)*Minute;
   case "Riavvio richiesto":return j.Reboot>0&&now>RestartTime(j)+10*Minute;
   case "Attesa riavvio":return j.Reboot>0&&now>=RestartTime(j)+Minute;
   case "In esecuzione":return true;
   default:return false;
  }
 }
 public static void CheckInterrupted(string id){
  Check(File.Exists(Active)&&File.ReadAllText(Active)==id,"Lo stato dell’intervento è cambiato. Aggiorna i dati.");
  var j=Read<Plan>(Record(id));
  Check(j.Host==Environment.MachineName&&j.Id==id&&CanClose(j,Now)&&!File.Exists(StateFile(j,"finita")),"Intervento non recuperabile in questo momento.");
  Check(!Busy(),"Windows sta completando un’altra operazione. Attendi prima di riprovare.");
  foreach(var c in j.Apps){
   string n=Path.GetFileNameWithoutExtension(c.Target.FileName);
   Check(Process.GetProcessesByName(n).Length==0,"È ancora in esecuzione un installer. Ricontrolla più tardi.");
  }
  if(j.Deferred){
   dynamic service=Scheduler();
   dynamic folder=service.GetFolder("\\");
   foreach(dynamic item in folder.GetTasks(1)){
    if(String.Equals((string)item.Name,TaskName(j,"run"),StringComparison.OrdinalIgnoreCase)||String.Equals((string)item.Name,TaskName(j,"boot"),StringComparison.OrdinalIgnoreCase)){
     int state=(int)item.State;
     Check(state==1||state==3,"Attività in corso, in coda o stato incerto. Attendi e aggiorna.");
    }
   }
  }
 }
 public static string InterruptedText(Plan j){
  var lines=new List<string>{"Intervento del "+Local(j.Start).ToString("dd/MM/yyyy 'alle' HH:mm")+" su "+j.Host,"Ultimo stato registrato • "+j.State,""};
  foreach(var c in j.Apps){
   var done=j.Changed.Any(a=>a.Code==c.Before.Code&&Ver(a.Version)==Ver(c.Target.Version));
   lines.Add(c.Before.Name+"  →  "+c.Target.Version+"     "+(done?"Versione rilevata dopo l’installazione":"Esito da verificare"));
  }
  if(j.Windows06!=null)lines.Add(WindowsSummary(j));
  else foreach(var u in j.Updates)lines.Add((String.IsNullOrEmpty(u.KB)?u.Name:u.KB)+"     Esito da verificare nel registro Windows");
  return String.Join("\r\n",lines);
 }
}
public partial class Dashboard {
 string laterId="";
 void ResumeIfNeeded(){
  if(!ready||busy||!File.Exists(PM.Active))return;
  try{
   string id=File.ReadAllText(PM.Active);
   if(laterId==id)return;
   Plan j=PM.Read<Plan>(PM.Record(id));
   if(PM.ClosingState(j)){
    RunJob(()=>PM.Recover(id),()=>{
     Write("Chiusura completata per "+id+". Consulta la cronologia per i risultati.");
     RefreshHistory();
    });
    return;
   }
   if(!PM.CanClose(j,PM.Now))return;
   using(PM.Lock())PM.CheckInterrupted(id);
   laterId=id;
   bool close=false;
   using(var f=new Layout06{Text="Ramdac Patch Manager   /   Intervento incompleto",Font=Font,Size=new Size(740,470),StartPosition=FormStartPosition.CenterParent,MinimizeBox=false}){
    var description=new Label{Dock=DockStyle.Top,Height=88,Padding=new Padding(14,10,12,4),ForeColor=Navy,Text="Non risulta una conclusione registrata. Prima di archiviare controlla che nessun installer sia ancora attivo. L’archiviazione conserva i log e avvia una nuova analisi. Non ripete installazioni e non riavvia il server."};
    var report=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Text=PM.InterruptedText(j),BackColor=Color.White};
    var b=Bar();b.Dock=DockStyle.Bottom;
    ButtonFor(b,"Visualizza registro",()=>Confirm("Registro dell’intervento",File.ReadAllText(PM.StateFile(j,"Sessione.txt")),""));
    ButtonFor(b,"Archivia e analizza",()=>{if(MessageBox.Show(f,"Hai verificato in Gestione attività che non ci siano installer attivi? L’intervento verrà archiviato come «Da verificare».","Conferma archiviazione",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes){close=true;f.Close();}});
    ButtonFor(b,"Rimanda",()=>f.Close());f.Controls.Add(report);f.Controls.Add(description);f.Controls.Add(b);f.ShowDialog(this);
   }
   if(close){
    laterId="";RunJob(()=>{PM.Recover(id);PM.Audit();},()=>{BeginInvoke(new Action(()=>OpenSection06("history")));BeginInvoke(new Action(RefreshHost));});
   }else Write("Intervento conservato. Per riesaminarlo scegli Server → Aggiorna dati.");
  }catch(IOException){Write("Il motore è occupato o i dati sono inaccessibili. Ricontrolla tra poco.");}
  catch(Exception e){Write("Intervento lasciato aperto • "+PM.Err(e));}
 }
}
}
