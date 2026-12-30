using System;
using System.Collections.Generic;
using System.Linq;

namespace Ramdac {
 sealed partial class SimWindows {
  public Action DuringVerification;
  public bool MissingDate;
  public List<long> ReadTimes=new List<long>();
  public DefenderSample ReadSignatures(int milliseconds){
   ReadTimes.Add(Utc);
   if(ReadTimes.Count==2&&DuringVerification!=null)DuringVerification();
   string text=Signatures.Dequeue();
   if(text=="negato")throw new UnauthorizedAccessException("Accesso negato");
   if(text=="lento"){WaitSignatures(milliseconds);throw new TimeoutException("Timeout del provider simulato");}
   return new DefenderSample{Version=text,Updated=MissingDate?"":Dates.Count>0?Dates.Dequeue():new DateTime(Utc,DateTimeKind.Utc).ToString("o")};
  }
  public void WaitSignatures(int milliseconds){Utc+=milliseconds*TimeSpan.TicksPerMillisecond;}
  public Queue<string> Signatures=new Queue<string>();
 }
 public static partial class Tests {
  const string Goal="1.467.199.0";
  static SimOffer SignatureOffer(string version){
   return new SimOffer(710,"2267602","Security Intelligence Update for Microsoft Defender Antivirus - KB2267602 (Version "+version+")");
  }
  static SimWindows SignatureMachine(SimOffer offer,params string[] versions){
   return new SimWindows{Offers={offer},Utc=PM.Now,Signatures=new Queue<string>(versions)};
  }
  static void ReviewTests(){
   var offer=SignatureOffer(Goal);var j=WindowsPlan(offer);
   var agent=SignatureMachine(offer,Goal,Goal);agent.MissingDate=true;
   PM.InstallWindows(j,new Log(null),agent);
   Assert(agent.Installs==0&&j.Live.Excluded==1&&PM.WindowsSummary(j).Contains("Data di aggiornamento"),"D1 • versioni coperte anche senza data");
   j=WindowsPlan(offer);agent=SignatureMachine(offer,Goal,Goal);agent.BadDownload=offer.Id;
   Reject(()=>PM.InstallWindows(j,new Log(null),agent),"D5 • errore di download");
   PM.VerifyWindows(j,new Log(null),agent,true);
   Assert(agent.Installs==0&&j.Live.Failed==1&&j.Live.Ok==0&&PM.WindowsSummary(j).Contains("Copertura confermata")&&
    PM.WindowsSummary(j).Contains("0x80240017"),"D5 • download fallito e firme presenti al recupero");
   var first=new SimOffer(710,"710","Windows Server A"){EulaAccepted=false,EulaText="A"};
   var second=new SimOffer(711,"711","Windows Server B"){EulaAccepted=false,EulaText="B"};
   j=WindowsPlan(first,second);
   agent=new SimWindows{Offers={first,second},BeforeEffect=()=>PM.Check(!first.EulaAccepted,"Ruolo cambiato")};
   Reject(()=>PM.InstallWindows(j,new Log(null),agent),"P1 • blocco tra due licenze");
   Assert(first.EulaAccepted&&!second.EulaAccepted&&agent.Downloads==0,"P1 • nuova verifica per ogni licenza");
   foreach(string title in new[]{"Security Update SQL Server 2019 arm64","Microsoft Defender Antivirus x86"})
    Assert(!new SimOffer(712,"712",title).Selection().Allowed,"O3 • piattaforma discordante "+title);
   var failure=new System.Runtime.InteropServices.COMException("File non trovato (0x80070002)",unchecked((int)0x80070002));
   string message=new WuaSearchException("ricerca",Inventory06.Reason(failure),"servizi",failure).Message;
   Assert(message.Split(new[]{"0x80070002"},StringSplitOptions.None).Length==2,"O7 • errore ripetuto dalla sorgente e dalla ricerca");
  }
  static void ConfirmedSignature(){
   var offer=SignatureOffer(Goal);
   var j=WindowsPlan(offer);j.Deferred=true;
   var machine=SignatureMachine(offer,"1.467.198.0",Goal);
   var log=new Log(PM.Folder(j.Id));
   PM.ApplyApproved(j,log,machine,(plan,l)=>{});
   machine.Offers.Clear();
   PM.VerifyWindows(j,log,machine,false);
   var saved=PM.Read<Plan>(PM.Record(j.Id));
   string note=PM.WindowsSummary(j);
   Assert(machine.Installs==1&&j.Live.Ok==1&&saved.Live.Ok==1&&note.Contains("firme confermate")&&
    note.Contains("WUA 2")&&note.Contains("0x00000000"),"D2 • avvio pianificato e conferma locale anche senza corrispondenza WUA");
  }
  static void SignatureBoundaries(){
   foreach(var target in new[]{"1.467.10.0","1.467.10.0 o 1.467.11.0"}){
    var offer=SignatureOffer(target);
    offer.Title=offer.Title.Replace("Security Intelligence Update for","Aggiornamento dell’intelligence sulla sicurezza per").Replace("Version ","Versione ");
    var j=WindowsPlan(offer);
    var machine=SignatureMachine(offer,"1.467.9.0","1.467.11.0");
    var log=new Log(PM.Folder(j.Id));PM.InstallWindows(j,log,machine);PM.CompleteChecks(j);
    Assert(machine.Installs==1&&j.Live.Ok==0&&j.Live.Remaining==0&&PM.CompletionState(j,log,"Completata")==Outcome.Incomplete&&
     PM.WindowsSummary(j).Contains(target.Contains(" o ")?"ambigua":"senza attribuzione"),"D3 • .9 inferiore a .10, firma superiore e obiettivo "+target);
   }
   foreach(string title in new[]{"Microsoft Defender Antivirus Platform","Engine Microsoft Defender Antivirus","Microsoft Defender Antivirus"}){
    var offer=SignatureOffer(Goal);offer.Title=title+" (Version "+Goal+")";
    var j=WindowsPlan(offer);var machine=SignatureMachine(offer);
    PM.InstallWindows(j,new Log(PM.Folder(j.Id)),machine);
    Assert(machine.ReadTimes.Count==0&&j.Live.Ok==1,"D3 • verifica firme esclusa per "+title);
   }
  }
  static void SignaturePolling(){
   var offer=SignatureOffer(Goal);
   var j=WindowsPlan(offer);
   var machine=SignatureMachine(offer,"1.467.8.0","1.467.9.0","1.467.10.0",Goal);
   var start=machine.Utc;
   PM.InstallWindows(j,new Log(PM.Folder(j.Id)),machine);
   Assert(machine.ReadTimes.Select(x=>(x-start)/TimeSpan.TicksPerSecond).SequenceEqual(new long[]{0,0,5,15})&&j.Live.Ok==1,"D4 • riletture a 5 e 15 secondi dall’inizio");
   foreach(string error in new[]{"negato","lento","margine","annullato","inferiori"}){
    j=WindowsPlan(offer);machine=SignatureMachine(offer,"1.467.8.0",error,"1.467.8.0","1.467.8.0");
    if(error=="margine"||error=="annullato"||error=="inferiori"){
     machine=SignatureMachine(offer,"1.467.8.0","1.467.8.0","1.467.8.0","1.467.8.0");
     if(error=="margine")machine.DuringVerification=()=>machine.Utc=j.End-TimeSpan.TicksPerSecond*4;
     if(error=="annullato")machine.DuringVerification=()=>PM.Put(PM.StateFile(j,"annullato"),"Simulazione");
    }
    PM.InstallWindows(j,new Log(PM.Folder(j.Id)),machine);
    Assert(machine.ReadTimes.Count==(error=="inferiori"?4:2)&&j.Live.Uncertain==1&&
     PM.WindowsSummary(j).ToLowerInvariant().Contains(error=="lento"?"timeout":error=="annullato"?"annullat":error),"D4 • nessun successo improprio • "+error);
   }
  }
  static void SignatureReboot(){
   var offer=SignatureOffer(Goal);
   var j=WindowsPlan(offer);
   var machine=SignatureMachine(offer,"negato",Goal);
   machine.RebootRequired=true;
   var log=new Log(PM.Folder(j.Id));PM.InstallWindows(j,log,machine);
   Assert(j.Need&&j.Live.Covered==1&&j.Live.Ok==0&&machine.ReadTimes.Count==2&&PM.WindowsSummary(j).Contains("senza attribuzione"),
    "D6 • verifica anche se richiesto riavvio, campione iniziale non disponibile");
   j.State="Riavvio richiesto";
   machine.Signatures.Enqueue(Goal);
   PM.VerifyWindows(j,log,machine,false);
   Assert(machine.ReadTimes.Count==3&&j.Live.Covered==1&&j.Live.Ok==0&&PM.WindowsSummary(j).Contains("Dopo il riavvio"),
    "D6 • nuovo campione dopo il riavvio, senza seconda installazione");
  }
  static void FailedSignature(){
   var offer=SignatureOffer(Goal);var j=WindowsPlan(offer);
   var machine=SignatureMachine(offer,"1.467.198.0",Goal);
   machine.BadInstall=offer.Id;
   var log=new Log(PM.Folder(j.Id));
   Reject(()=>PM.InstallWindows(j,log,machine),"D5 • errore WUA");
   string summary=PM.WindowsSummary(j);
   Assert(j.Live.Ok==0&&j.Live.Failed==1&&summary.Contains("Copertura confermata")&&summary.Contains("0x80240017")&&
    summary.Contains("WUA 4"),"D5 • fallimento WUA conservato anche con firme aggiornate esternamente");
  }
  static void RecoverSignature(){
   foreach(bool missing in new[]{false,true}){
    var offer=SignatureOffer(Goal);var j=WindowsPlan(offer);
    var machine=SignatureMachine(offer,"1.467.198.0","negato");
    machine.Interrupt=true;
    var log=new Log(PM.Folder(j.Id));
    Reject(()=>PM.InstallWindows(j,log,machine),"D6 • risultato dell’installer non disponibile");
    var saved=PM.Read<Plan>(PM.Record(j.Id));
    if(missing)saved.Windows06.Items[0].BeforeSignatures=null;
    string baseline=PM.Json(saved.Windows06.Items[0].BeforeSignatures);
    PM.Save(saved);
    for(int round=1;round<=2;round++){
     saved=PM.Read<Plan>(PM.Record(j.Id));
     var external=SignatureMachine(offer,Goal);
     PM.VerifyWindows(saved,log,external,true);PM.Save(saved);
     var outcome=PM.ReadOutcome(saved);string counts="0 installati ora, 1 presente al recupero";
     Assert(saved.Live.Ok==0&&saved.Live.Remaining==0&&saved.Live.PresentAtRecovery==1&&outcome.Counts.Contains(counts)&&
      PM.Json(saved.Windows06.Items[0].BeforeSignatures)==baseline&&external.ReadTimes.Count==1&&!PM.RestartRequested(saved,true),
      "D6 • campione iniziale conservato e presenza esterna al recupero "+round);
     Assert(outcome.Events.Count(x=>x.Message.Contains("Presente al recupero"))==1&&
      Log.ReportHtml(saved,outcome).Contains(counts)&&PM.Status05(saved).Contains("Presente al recupero"),"D6 • log senza duplicati, stato e HTML "+round);
     using(var history=new System.Windows.Forms.ListView())
      Assert(Dashboard.AddHistoryRow(history,saved).SubItems[2].Text==outcome.Counts,"D6 • cronologia "+round);
     using(var dialog=PM.ResultDialog(saved))
      Assert(dialog.Controls.OfType<System.Windows.Forms.Label>().Single().Text.Contains(counts)&&
       dialog.Controls.OfType<System.Windows.Forms.TextBox>().Single().Text.Contains("Presente al recupero"),"D6 • finestra "+round);
     Reject(()=>PM.InstallWindows(saved,log,external),"D6 • nessun rilancio "+round);
     Assert(machine.Installs==1&&external.Installs==0,"D6 • un solo avvio WUA");
    }
   }
  }
  public static void DefenderTests(){
   FailedSignature();RecoverSignature();SignatureReboot();
   SignatureBoundaries();SignaturePolling();
   ConfirmedSignature();
   foreach(string before in new[]{Goal,"1.467.200.0"}){
    var offer=SignatureOffer(Goal);
    var j=WindowsPlan(offer);
    var machine=new SimWindows{Offers={offer},Utc=PM.Now};
    machine.Signatures.Enqueue(before);machine.Signatures.Enqueue(before);
    PM.InstallWindows(j,new Log(PM.Folder(j.Id)),machine);
    Assert(machine.Installs==0&&j.Live.Excluded==1&&j.Live.Ok==0&&!PM.RestartRequested(j,true),"D1 • firme già presenti o superate prima dell’avvio");
   }
  }
 }
}
