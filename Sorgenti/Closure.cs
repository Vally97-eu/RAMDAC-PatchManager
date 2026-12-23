using System;
using System.IO;
using System.Linq;

namespace Ramdac {
public static partial class PM {
 // La copia HTML è rigenerabile. Un guasto qui non cambia lo stato del lavoro.
 static void TryReport(Plan j,Log l){
  try{l.Report(j);}
  catch(Exception e){
   ClosureNotice(j,l,"Report.html o esportazione non aggiornati. Verificare spazio e accesso, poi rigenerare il report. "+Err(e));
  }
 }
 static void ClosureNotice(Plan j,Log l,string message){
   string note=DateTime.Now.ToString("s")+" • "+message;
   try{Put(StateFile(j,"Esportazione.txt"),note);}
   catch(Exception failure){note+=" • Diagnostica non salvata. "+Err(failure);}
   try{if(l.Echo!=null)l.Echo(note);}
   catch(Exception failure){note+=" • Notifica non riuscita. "+Err(failure);}
   System.Diagnostics.Trace.WriteLine(note);
 }
 static void ClosingEvent(Plan j,Log l){
  try{
   // Non ricreare registri assenti e non concatenare un evento a una riga troncata.
   var path=StateFile(j,"Eventi.jsonl");
   using(var stream=File.OpenRead(path)){
    Check(stream.Length>0,"Registro vuoto.");
    stream.Seek(-1,SeekOrigin.End);
    Check(stream.ReadByte()=='\n',"Ultima riga incompleta.");
   }
   Check(File.Exists(StateFile(j,"Sessione.txt")),"Registro testuale assente.");
   var last=Parse<Entry>(File.ReadLines(path).Last(s=>!String.IsNullOrWhiteSpace(s)));
   string level=j.State=="Annullata"?"AVVISO":"INFO";
   if(last.Area=="Sessione"&&last.Level==level&&last.Message==j.State)return;
   string counts=j.Live.Counts()+" • "+j.Live.Restart;
   if(j.Live.Start!=0&&last.Message!=counts)l.Info("Sessione",counts);
   l.Add("Sessione",level,j.State);
  }catch(Exception e){
   ClosureNotice(j,l,"Controllare il registro. Evento conclusivo non confermato. "+Err(e));
  }
 }
 // Il piano terminale salvato è il punto di ripresa. Non ricalcolarlo sui log
 // eventualmente cambiati e non farlo passare per una chiusura manuale.
 public static bool ClosingState(Plan j){
  switch(j.State){
   case "Completata":case "Con avvisi":case "Con errori":
   case "Da verificare":case "Verifica incompleta":
   case "Annullata":case "Pianificazione fallita":return true;
   default:return false;
  }
 }
 public static void Finish(Plan j,Log l,string state){
  using(Lock())FinishLocked(j,l,state);
 }
 static void FinishLocked(Plan j,Log l,string state){
  string operation="lettura piano";
  try{
   var saved=Read<Plan>(Record(j.Id));
   Check(saved.Id==j.Id&&saved.Host==j.Host,"Piano diverso dalla sessione richiesta.");
   string done=StateFile(j,"finita");
   bool confirmed=File.Exists(done);
   if(ClosingState(saved)){
    j=saved;
   }else{
    Check(!confirmed,"Piano aperto con conferma di fine già presente.");
    Check(File.ReadAllText(Active)==j.Id,"Sessione attiva cambiata.");
    operation="salvataggio piano";
    j.State=CompletionState(j,l,state);
    Check(ClosingState(j),"Stato conclusivo non valido.");
    Stop05(j,l,j.State);Save(j);
   }
   operation="conferma della chiusura";
   if(confirmed){
    Check(File.ReadAllText(done)==j.State,"Stato del piano e conferma di fine discordanti.");
   }else{
    if(j.Live.Start!=0)WritePulse05(j);
    ClosingEvent(j,l);
    Put(done,j.State);
   }
   operation="rilascio del blocco locale";
   try{if(File.ReadAllText(Active)==j.Id)File.Delete(Active);}
   catch(FileNotFoundException){/* Già rilasciato prima dell’interruzione. */}
  }catch(Exception e){
   string message="Chiusura sospesa durante "+operation+" per "+j.Id+". Verificare spazio e accessi, poi aggiornare i dati del server senza rilanciare il piano. "+Err(e);
   ClosureNotice(j,l,message);
   throw new InvalidOperationException(message,e);
  }
  TryReport(j,l);
 }
}
}
