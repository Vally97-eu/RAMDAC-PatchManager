using System;
using System.IO;
using System.Linq;

namespace Ramdac {
public static partial class Tests {
 static Plan ClosingJob(out Log l){
  var j=new Plan{Id=PM.NewId(),Host=Environment.MachineName,State="In esecuzione",Start=PM.Now,End=PM.Now+60*PM.Minute};
  l=new Log(Directory.CreateDirectory(PM.Folder(j.Id)).FullName);
  PM.Start05(j);j.Live.Checked=true;
  PM.Save(j);PM.Put(PM.Active,j.Id);
  l.Info("Sessione","Controlli sintetici");
  return j;
 }
 public static void ClosureTests(){
  PM.Check(PM.Testing&&PM.Root.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase),"Prove solo in ambiente isolato.");
  Log l;var j=ClosingJob(out l);
  string report=PM.StateFile(j,"Report.html");
  using(File.Open(report,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   PM.Finish(j,l,"Completata");
  }
  Assert(File.ReadAllText(PM.StateFile(j,"finita"))=="Completata"&&!File.Exists(PM.Active)
    &&File.ReadAllText(PM.StateFile(j,"Esportazione.txt")).Contains("Report.html"),
    "T05 • report in uso, chiusura confermata e guasto diagnosticato");
  l.Report(PM.Read<Plan>(PM.Record(j.Id)));
  Assert(File.ReadAllText(report).Contains("Completata"),"T05 • report rigenerato dai dati conservati");
  j=ClosingJob(out l);
  using(File.Open(PM.StateFile(j,"Eventi.jsonl"),FileMode.Open,FileAccess.Read,FileShare.None)){
   PM.Finish(j,l,"Completata");
  }
  var stored=PM.Read<Plan>(PM.Record(j.Id));
  Assert(stored.State=="Verifica incompleta"&&stored.Live.Checked&&!stored.Live.Restart.Contains("manuale")
    &&File.ReadAllText(PM.StateFile(j,"finita"))==stored.State&&!File.Exists(PM.Active),
    "T05 • lettura eventi negata, esito prudente e nessuna chiusura manuale inventata");
  j=ClosingJob(out l);
  using(File.Open(PM.Record(j.Id),FileMode.Open,FileAccess.Read,FileShare.Read)){
   Reject(()=>PM.Finish(j,l,"Completata"),"T06 • salvataggio piano negato");
  }
  Assert(File.ReadAllText(PM.Active)==j.Id&&!File.Exists(PM.StateFile(j,"finita"))
    &&PM.Read<Plan>(PM.Record(j.Id)).State=="In esecuzione"
    &&PM.Read<Pulse05>(PM.StateFile(j,"Avanzamento.json")).End==0,
    "T06 • prima di Save niente conferma, rilascio o avanzamento concluso");
  PM.Finish(j,l,"Completata");
  Assert(File.ReadAllText(PM.StateFile(j,"finita"))=="Completata"&&!File.Exists(PM.Active),
    "T06 • nuovo tentativo dopo salvataggio negato");
  j=ClosingJob(out l);
  string marker=PM.StateFile(j,"finita");
  string events=PM.StateFile(j,"Eventi.jsonl");
  Directory.CreateDirectory(marker);
  Reject(()=>PM.Finish(j,l,"Completata"),"T06 • impossibile scrivere finita");
  Assert(PM.Read<Plan>(PM.Record(j.Id)).State=="Completata"&&!File.Exists(marker)
    &&File.ReadAllText(PM.Active)==j.Id,"T06 • dopo Save il piano è salvato e il blocco conservato");
  Directory.Delete(marker);
  PM.Recover(j.Id);
  Assert(File.ReadAllText(marker)=="Completata"&&!File.Exists(PM.Active)
    &&File.ReadLines(events).Select(PM.Parse<Entry>).Count(e=>e.Message=="Completata")==1,
    "T06 • recupero dopo Save senza duplicare la conclusione");
  string recorded=File.ReadAllText(events);
  PM.Finish(j,l,"Da verificare");
  Assert(File.ReadAllText(events)==recorded&&File.ReadAllText(marker)=="Completata"
    &&!File.Exists(PM.StateFile(j,"letto")),"T06 • nuovo tentativo dopo il rilascio, nessuna presa visione automatica");
  j=ClosingJob(out l);
  using(File.Open(PM.Active,FileMode.Open,FileAccess.Read,FileShare.Read)){
   Reject(()=>PM.Finish(j,l,"Completata"),"T06 • rilascio negato dopo finita");
  }
  Assert(File.ReadAllText(PM.StateFile(j,"finita"))=="Completata"&&File.ReadAllText(PM.Active)==j.Id,
    "T06 • dopo finita restano conferma e blocco");
  recorded=File.ReadAllText(PM.StateFile(j,"Eventi.jsonl"));
  PM.Recover(j.Id);
  Assert(File.ReadAllText(PM.StateFile(j,"Eventi.jsonl"))==recorded&&!File.Exists(PM.Active),
    "T06 • ripresa del solo rilascio, nessun altro evento");

  j=ClosingJob(out l);
  string other=PM.NewId();
  using(PM.Lock())Reject(()=>PM.Finish(j,l,"Completata"),"T07 • il secondo processo non ottiene il blocco del gestore");
  PM.Put(PM.Active,other);
  Reject(()=>PM.Finish(j,l,"Completata"),"T07 • rifiutata una sessione già sostituita");
  Assert(File.ReadAllText(PM.Active)==other&&!File.Exists(PM.StateFile(j,"finita")),
    "T07 • conservata la sessione diversa");
  PM.Put(PM.Active,j.Id);
  l.Echo=line=>{if(line.EndsWith("Completata"))PM.Put(PM.Active,other);};
  PM.Finish(j,l,"Completata");
  Assert(File.ReadAllText(PM.Active)==other&&File.ReadAllText(PM.StateFile(j,"finita"))=="Completata",
    "T07 • cambio di ID durante la chiusura, altra sessione conservata");
  File.Delete(PM.Active);
  foreach(string status in new[]{"Annullata","Pianificazione fallita","Da verificare"}){
   j=ClosingJob(out l);
   PM.Finish(j,l,status);
   var plan=PM.Read<Plan>(PM.Record(j.Id));
   Assert(plan.State==status&&File.ReadAllText(PM.StateFile(j,"finita"))==status&&!File.Exists(PM.Active)
      &&!File.Exists(PM.StateFile(j,"letto"))&&(status!="Da verificare"||plan.Live.Restart.Contains("manuale")),
      "T06 • stato esplicito conservato senza presa visione • "+status);
  }
  j=ClosingJob(out l);
  using(File.Open(PM.StateFile(j,"Avanzamento.json"),FileMode.Open,FileAccess.Read,FileShare.None)){
   PM.Finish(j,l,"Completata");
  }
  Assert(File.ReadAllText(PM.StateFile(j,"finita"))=="Completata"&&!File.Exists(PM.Active)
    &&PM.Read<Plan>(PM.Record(j.Id)).Live.End>0,"T06 • avanzamento occupato, piano e conferma conservati");
  PM.Put(PM.Active,other);
  recorded=File.ReadAllText(PM.StateFile(j,"Eventi.jsonl"));
  j.Reboot=PM.Now+PM.Minute;
  Reject(()=>PM.Run(j,l),"T07 • il rifiuto di un avvio occupato non entra nella chiusura");
  Assert(File.ReadAllText(PM.Active)==other&&File.ReadAllText(PM.StateFile(j,"Eventi.jsonl"))==recorded,
    "T07 • nessun evento o rilascio dopo avvio rifiutato");
  File.Delete(PM.Active);
  bool duplicate=false;
  try{PM.Run(j,l);}catch(InvalidOperationException e){duplicate=e.Message.Contains("Identificativo già utilizzato");}
  Assert(duplicate&&!File.Exists(PM.Active)&&File.ReadAllText(PM.StateFile(j,"Eventi.jsonl"))==recorded,
    "T06 • bloccato il riuso dell’ID prima di avviare il piano");
 }
}}
