using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace Ramdac {
public partial class Dashboard {
 Inventory06 overview06;
 int reading06;
 Label inventoryText06,windowsText06,appsText06,sessionText06;
 string inventoryStatus06="Inventario in attesa";
 string session06="";
 string checkedSummary06="";
 bool simulatedFailure06,simulatedPending06;
 int submissions06;
 readonly List<Patch> samples06=new List<Patch>();

 async void ReadInventory06(){
  int request=++reading06;
  draft06.Invalidate();
  overview06=null;
  inventoryStatus06="Lettura locale in corso…";
  ShowInventory06();
  try{
   var result=demo06?new Inventory06{
    Summary="DEMO-01 · Windows Server 2022 Standard · VM · membro del dominio",
    Details="Dati sintetici · build 20348 x64 · nessun DC · Hyper-V non determinato\r\nC sistema · 32 GB liberi. D archivio · 200 GB liberi."}
    :await Inventory06.ReadAsync(PM.Portable);
   if(request!=reading06||IsDisposed)return;
   overview06=result;
   inventoryStatus06=result.Summary;
  }catch(Exception e){
   if(request!=reading06||IsDisposed)return;
   inventoryStatus06="Inventario parziale. Ripeti la lettura. "+PM.Err(e);
  }
  ShowInventory06();
 }
 void ShowInventory06(){
  if(inventoryText06==null||inventoryText06.IsDisposed)return;
  inventoryText06.Text=inventoryStatus06+(demo06?"":ready?" · Accesso amministrativo":PM.Admin?" · Inizializzazione o sola lettura":" · Senza privilegi amministrativi")+
   (overview06==null?"":"\r\n"+overview06.Conflict(host)+(draft06.Details&&draft06.Step==1?"\r\n"+overview06.Details:""));
 }
 bool archiveGuide06;
 void BeginArchive06(Func<bool> confirm){
  if(Blocked06())return;
  if((patches.CheckedItems.Count>0||draft06.Updates.Count>0||picked.Count>0)&&!confirm())return;
  archiveGuide06=true;
  ClearChecked(patches);patches.Items.Clear();terms.Clear();samples06.Clear();
  draft06.Updates.Clear();picked.Clear();offers.Clear();localOnly=true;
  draft06.Windows="Windows · escluso dal percorso archivio";
  draft06.Apps="Applicazioni · importa e verifica le copie, poi scegli Cerca applicazioni in archivio";
  offline.Checked=true;
  Navigate06(2);OpenSection06("archive");
  status.Text="Importa e verifica l’archivio. Torna alla guida per scegliere i pacchetti locali.";
 }
 void Pages06(int step){
  if(step==0){
   inventoryText06=Note06("");ShowInventory06();
   Action06("local","Aggiorna questo server   →   Ricerca e piano guidato",()=>Navigate06(1));
   Action06("prepare","Prepara archivio portatile",()=>OpenSection06("archive"));
   Action06("offline","Installa offline",()=>BeginArchive06(()=>Ask("Passare all’archivio e rimuovere le spunte Windows e applicazioni?")));
   Action06("scheduled","Pianificazione",()=>OpenSection06("server"));
   Action06("history","Cronologia",()=>OpenSection06("history"));
   sessionText06=Note06(session06);
   Action06("refresh","Rileggi inventario",ReadInventory06,true);
   if(!demo06&&monitorId06!="")Action06("monitor","Ultima sessione",OpenMonitor06,true);
   return;
  }
  if(step<7)Action06("back","&Indietro",()=>Navigate06(step-1),true);
  switch(step){
   case 1:
    inventoryText06=Note06("");ShowInventory06();
    Option06("Dettagli avanzati e fonti",draft06.Details,x=>{draft06.Details=x;ShowInventory06();});
    Action06("refresh","Rileggi inventario",ReadInventory06);
    Action06("server","Server, profili e backup Acronis",()=>OpenSection06("server"));
    break;
   case 2:
    windowsText06=Note06(draft06.Windows);
    Action06("wu","Cerca aggiornamenti Windows",()=>Search06(true,false)).Enabled=!offline.Checked;
    appsText06=Note06(draft06.Apps);
    Action06("online","Cerca applicazioni online",()=>Search06(false,false)).Enabled=!offline.Checked;
    Action06("localapps","Cerca applicazioni in archivio",()=>Search06(false,true));
    Action06("archive","Archivio · importa, verifica o scegli il disco",()=>OpenSection06("archive"));
    Action06("catalog","Catalogo software",()=>OpenSection06("catalog"));
    Action06("windows","Windows · offerte e storico",()=>OpenSection06("windows"));
    if(demo06&&offline.Checked)Action06("exitlocal","Esci dalla modalità locale",()=>{offline.Checked=false;archiveGuide06=false;Navigate06(2);});
    if(offline.Checked)Note06("Solo archivio locale. Per cambiare modalità apri Archivio.");
    if(demo06)Option06("Simula errore della ricerca Windows",simulatedFailure06,x=>simulatedFailure06=x);
    break;
   case 3: Selection06();break;
   case 4: Timing06();break;
   case 5:
    Note06(checkedSummary06);
    Note06("I controlli operativi saranno ripetuti alla preparazione. Il riepilogo non autorizza installazioni.");
    break;
   case 6:
    Note06(checkedSummary06);
    Note06("Rivedi tutte le voci. "+(demo06?"La conferma simula un solo invio.":"Seguiranno i consensi previsti, la preparazione e l’autorizzazione finale."));
    Action06("approve",demo06?"Conferma simulazione":"Procedi ai consensi",Submit06,true);
    return;
   case 7:
    sessionText06=Note06(session06);
    if(demo06)Action06("reconnect",draft06.Reboot?"Simula riconnessione":"Simula fine attività",()=>{simulatedPending06=true;Navigate06(8);},true);
    else {
     Action06("sessions","Apri cronologia",()=>OpenSection06("history"),true);
     Action06("monitor","Avanzamento e registri",OpenMonitor06,true);
    }
    return;
   case 8:
    if(demo06){
     Note06(simulatedPending06?"Esito in attesa di verifica. La connessione non dimostra il completamento.":session06);
     if(simulatedPending06)Action06("verify","Verifica esito simulato",VerifyDemo06,true);
    }else{
     sessionText06=Note06(session06);
     Action06("sessions","Cronologia e report",()=>OpenSection06("history"),true);
    }
    return;
  }
  string[] next={"","Vai alla ricerca","Scegli aggiornamenti","Imposta orario","Verifica piano","Riepilogo"};
  Action06("next",next[step],()=>{
   if(step==3)PM.Check(draft06.Applications.Count+draft06.Updates.Count>0,"Seleziona almeno un aggiornamento.");
   if(step==4||step==5)CheckDraft06();
   Navigate06(step+1);
   if(step==5)draft06.Check(Signature06());
  },true);
 }
 void SourceStatus06(bool windows,string message){
  if(windows)draft06.Windows="Windows · "+message;else draft06.Apps="Applicazioni · "+message;
  var label=windows?windowsText06:appsText06;
  if(label!=null&&!label.IsDisposed)label.Text=windows?draft06.Windows:draft06.Apps;
 }
 void Search06(bool windows,bool local){
  if(busy)return;
  PM.Check(!archiveGuide06||local&&!windows,"Esci dalla modalità archivio per cercare online.");
  PM.Check(!offline.Checked||local&&!windows,"È attiva la modalità locale.");
  draft06.Invalidate();
  if(!demo06){
   if(windows)SearchWU();else SearchApps(local);
   return;
  }
  if(!AllowReset06(windows,!windows))return;
  if(windows){
   samples06.Clear();draft06.Updates.Clear();
   if(simulatedFailure06){SourceStatus06(true,"ricerca fallita · sorgente simulata non disponibile");return;}
   samples06.Add(new Patch{Name="Aggiornamento cumulativo · esempio",Group="Windows",Allowed=true,Key="demo"});
   samples06.Add(new Patch{Name="SQL Server · esempio",Group="SQL",Allowed=false,Reason="Escluso dalla prova"});
  }else{
   draft06.Applications.Clear();
   inventory=new List<App>{new App{Name="Editor di prova",Id="demo",Version="1.0"}};
   offers[inventory[0].Code]=new Package{Id="demo",Version="1.1",Hash=new string('0',64)};
   localOnly=local;
  }
  SourceStatus06(windows,"una proposta ammessa"+(local?" in archivio":""));
 }
 void Selection06(){
  Note06(draft06.Windows+"\r\n"+draft06.Apps);
  var updates=demo06?samples06:patches.Items.Cast<ListViewItem>().Select(i=>(Patch)i.Tag).ToList();
  if(!demo06){
   draft06.Updates.Clear();
   foreach(ListViewItem item in patches.CheckedItems)draft06.Updates.Add((Patch)item.Tag);
  }
  foreach(var p in updates){
   if(!p.Allowed){Note06(p.Name+" · escluso · "+p.Reason);continue;}
   Option06(p.Group+" · "+p.Name,draft06.Updates.Contains(p),value=>{
    if(value)draft06.Updates.Add(p);else draft06.Updates.Remove(p);
    if(!demo06)patches.Items.Cast<ListViewItem>().Single(i=>i.Tag==p).Checked=value;
   });
  }
  foreach(var a in inventory.Where(x=>offers.ContainsKey(x.Code))){
   Option06(a.Name+" · "+a.Version+" → "+offers[a.Code].Version+(localOnly?" · archivio":""),
    draft06.Applications.Contains(a),value=>{
     if(value)draft06.Applications.Add(a);else draft06.Applications.Remove(a);
     if(!demo06)DisplayApps();
    });
  }
  if(!updates.Any(p=>p.Allowed)&&offers.Count==0)Note06("Nessuna proposta selezionabile. Controlla l’esito delle ricerche.");
  Action06("apps","Applicazioni · dettagli, esclusioni e sospensioni",()=>OpenSection06("apps"));
 }
 void Time06(string label,DateTimePicker original){
  Note06(label);
  var field=Picker(0);field.Value=original.Value;field.Dock=DockStyle.Top;field.AccessibleName=label;
  field.ValueChanged+=(s,e)=>{original.Value=field.Value;draft06.Invalidate();};
  content06.Controls.Add(field);
 }
 void Timing06(){
  Note06("Immediato · tre ore senza riavvio. Per scegliere gli orari attiva la pianificazione.");
  Option06("Pianifica l’intervento",draft06.Scheduled,value=>{
   draft06.Scheduled=value;
   if(!value)restart.Checked=false;
   Navigate06(4);
  });
  if(draft06.Scheduled){
   Time06("Inizio (ora locale)",start);Time06("Fine finestra",end);
   Option06("Autorizzo il riavvio se necessario. Interromperà la connessione.",restart.Checked,value=>{
    restart.Checked=value;Navigate06(4);
   });
   if(restart.Checked)Time06("Riavvio",reboot);
  }
  Option06(backup.Text,backup.Checked,value=>backup.Checked=value);
  Action06("plan","Piano · consensi speciali, versioni e orari",()=>OpenSection06("plan"));
 }
 string Signature06(){
  var d=draft06;
  return PM.Json(new object[]{d.Scheduled,d.Start,d.Restart,d.End,d.Reboot,d.Backup,
    d.Updates.OrderBy(x=>x.Key),d.Applications.OrderBy(a=>a.Code).Select(a=>new {a.Code,a.Version,Target=offers.ContainsKey(a.Code)?offers[a.Code]:null}),
    good.Checked,early05.Checked,rdp.Checked,dcAllow.Checked,hvAllow.Checked,localOnly,offline.Checked});
 }
 void CheckDraft06(){
  var d=draft06;
  PM.Check(d.Updates.Count+d.Applications.Count>0,"Piano vuoto. Torna alla selezione.");
  PM.Check(d.Backup,"Verifica il backup e le condizioni del server.");
  PM.Check(d.Scheduled||!d.Reboot,"Disattiva il riavvio nel Piano o seleziona la pianificazione.");
  if(d.Scheduled)PM.Window(new Plan{Start=PM.Stamp(d.Start),End=PM.Stamp(d.End),Reboot=d.Reboot?PM.Stamp(d.Restart):0},PM.Now);
  if(!demo06){
   CheckRoles06(host);
   var plan=Draft(d.Scheduled);
   PM.Check(host.Eligible&&!host.Reboot&&PM.InstallSpace(host.GB,plan.Reserve),"Controlla ruolo, spazio su sistema e riavvio pendente in Server.");
   plan.State="Anteprima";
   checkedSummary06="Controlli preliminari superati · "+Summary(plan);
  }else checkedSummary06=Machine06+" · controlli simulati superati\r\n"+
    String.Join("\r\n",d.Updates.Select(x=>x.Name).Concat(d.Applications.Select(x=>x.Name+" → "+offers[x.Code].Version)))+
    (d.Scheduled?"\r\nInizio "+d.Start+" · Fine "+d.End:"\r\nImmediato, tre ore");
  checkedSummary06+=d.Reboot?"\r\nRiavvio autorizzato · "+d.Restart+". RDP e Supremo si disconnetteranno.":"\r\nNessun riavvio automatico.";
 }
 void CheckRoles06(HostInfo current){
  PM.Check(current!=null,"Dati operativi non disponibili. Ripeti Aggiorna dati in Server.");
  PM.Check(overview06!=null,"Attendi la lettura o rileggi l’inventario prima della verifica.");
  string conflict=overview06.Conflict(current);
  PM.Check(conflict=="",conflict);
 }
 void Submit06(){
  PM.Check(!busy&&draft06.Take(Signature06()),"Ripeti la verifica del piano prima di confermare.");
  if(!demo06){Navigate06(4);Preview(true,draft06.Scheduled);return;}
  submissions06++;
  session06="Simulazione · installazione in corso. "+(draft06.Reboot?"Riavvio e disconnessione simulati.":"Nessun riavvio.");
  Navigate06(7);
 }
 string monitorId06="";
 void OpenMonitor06(){
  Require();
  PM.Check(monitorId06!="","Attendi la registrazione del piano.");
  Show05(PM.Read<Plan>(PM.Record(monitorId06)));
 }
 void ShowSession06(Plan plan){
  monitorId06=plan.Id;
  var outcome=PM.ReadOutcome(plan);
  session06=plan.Id+" · "+outcome.State+" · "+outcome.Counts+"\r\n"+PM.Status05(plan);
  if(sessionText06!=null&&!sessionText06.IsDisposed)sessionText06.Text=session06;
  if(!section06&&draft06.Step==7&&PM.ClosingState(plan)&&File.Exists(PM.StateFile(plan,"finita")))BeginInvoke(new Action(()=>{if(!section06&&draft06.Step==7)Navigate06(8);}));
 }
 void Restore06(){
  var plan=history.Items.Cast<ListViewItem>().Select(row=>(Plan)row.Tag)
   .FirstOrDefault(j=>j.Host==Environment.MachineName&&j.User==PM.Sid);
  if(File.Exists(PM.Active)){
   string id=File.ReadAllText(PM.Active);
   plan=PM.Read<Plan>(PM.Record(id));
   PM.Check(plan.Id==id,"Piano attivo incoerente.");
   ShowCancel(plan);
   if(plan.User==PM.Sid)last=id;
  }
  if(plan==null)return;
  ShowSession06(plan);

 }
 void VerifyDemo06(){
  simulatedPending06=false;
  Plan sample=Tests.Sample();
  session06="Simulazione · verifica finale · "+PM.ReadOutcome(sample).State;
  Navigate06(8);
 }
}
}
