using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace Ramdac {
public static partial class Tests {
 static Plan OutcomeSample(){
  var j=new Plan{Id=PM.NewId(),State="In esecuzione",Host="VM-TEST"};
  j.Live.Checked=true;
  Directory.CreateDirectory(PM.Folder(j.Id));
  return j;
 }
 static void EndSample(Plan j){
  PM.Save(j);
  PM.Put(PM.Active,j.Id);
  PM.Finish(j,new Log(PM.Folder(j.Id)),"Completata");
 }
 public static void OutcomeTests(){
  var j=OutcomeSample();
  var log=new Log(PM.Folder(j.Id));
  log.Add("Software","OK","Versione verificata");
  log.Info("Sessione","Testo [ERRORE] e [AVVISO]");
  EndSample(j);
  Assert(j.State=="Completata","T01 INFO con marcatori nel messaggio non altera la chiusura");

  j=OutcomeSample();
  EndSample(j);
  Assert(j.State=="Verifica incompleta","T03 Chiusura senza registri, nessuna falsa conferma");
  var result=PM.ReadOutcome(j);
  Assert(result.State=="Verifica incompleta"&&result.Diagnostics.Count!=0,"T03 L’evento finale non sana il registro iniziale mancante");

  j=OutcomeSample();
  log=new Log(PM.Folder(j.Id));
  log.Info("Sessione","[ERRORE]");
  j.Need=true;
  Assert(PM.CompletionState(j,log,"Completata")=="Con avvisi","T01 Riavvio pendente senza avvisi");
  j.Need=false;
  log.Warn("Windows","[ERRORE] nel messaggio");
  Assert(PM.CompletionState(j,log,"Completata")=="Con avvisi","T01 Solo avvisi");
  log.Add("Software","ERRORE","Problema simulato");
  EndSample(j);
  result=PM.ReadOutcome(j);
  Assert(result.State=="Con errori"&&result.Errors==1&&result.Warnings==1&&result.Anomalies.Count()==2&&result.Severity==Severity.Error,"T01 Errori prevalenti, conteggi e filtro");

  foreach(string state in new[]{"In esecuzione","Interrotta","Annullata","Pianificazione fallita","Da verificare","Riavvio richiesto"}){
   j.State=state;
   Assert(PM.ReadOutcome(j).State==state&&PM.CompletionState(j,log,state)==state,"T02 Stato preservato • "+state);
  }
  j=OutcomeSample();
  log=new Log(PM.Folder(j.Id));
  log.Info("Sessione","Verifiche");
  j.State="Completata";
  Assert(PM.ReadOutcome(j).State=="Verifica incompleta","T02 Nessun successo senza finita");
  PM.Put(PM.StateFile(j,"finita"),"Annullata");
  Assert(PM.ReadOutcome(j).State=="Verifica incompleta","T02 Nessun successo con conferma incoerente");
  PM.Put(PM.StateFile(j,"finita"),j.State);
  j.Live.Start=PM.Now;
  j.Live.Checked=false;
  Assert(PM.CompletionState(j,log,"Completata")=="Verifica incompleta","T02 Verifiche finali non eseguite");
  j.Live.Checked=true;
  Assert(PM.ReadOutcome(j).State=="Verifica incompleta","T02 Avanzamento ancora aperto");
  j.Live.End=PM.Now;
  j.Live.Waiting=true;
  Assert(PM.ReadOutcome(j).State=="Verifica incompleta","T02 Attesa di riavvio");
  j.Live.Waiting=false;
  Assert(PM.ReadOutcome(j).State=="Completata","T02 Conferma valida");

  string json=PM.StateFile(j,"Eventi.jsonl"),text=PM.StateFile(j,"Sessione.txt");
  string original=File.ReadAllText(text);
  File.Delete(text);
  result=PM.ReadOutcome(j);
  Assert(result.State=="Completata"&&result.Events.Count==1&&result.Diagnostics.Any(x=>x.Contains("Sessione.txt")),"T03 Solo JSONL, limite del testo esplicito");
  PM.Put(text,original.Replace("[INFO]","[ERRORE]"));
  result=PM.ReadOutcome(j);
  Assert(result.State=="Completata"&&result.Errors==0&&result.Diagnostics.Any(x=>x.Contains("discordante")),"T03 Precedenza dei livelli JSONL su testo discordante");
  File.Delete(json);
  PM.Put(text,original.Replace("Verifiche","[ERRORE] nel messaggio")+original.Replace("[INFO]","[AVVISO]"));
  string before=PM.Hash(text);
  result=PM.ReadOutcome(j);
  Assert(j.State=="Completata"&&result.State=="Verifica incompleta"&&result.Errors==0&&result.Warnings==1&&result.Diagnostics.Any(x=>x.Contains("parziale"))&&PM.Hash(text)==before,"T03 Testo storico intatto, fonte parziale, solo livello strutturato");
  File.Delete(text);
  result=PM.ReadOutcome(j);
  Assert(result.State=="Verifica incompleta"&&result.Events.Count==0&&result.Diagnostics.Count>=2,"T03 Entrambi i registri assenti");

  PM.Put(json,"");
  Assert(PM.ReadOutcome(j).Diagnostics.Any(x=>x.Contains("vuoto")),"T04 JSONL vuoto");
  var row=new Entry{Area="Sessione",Time="2026-01-02 03:04:05",Message="Errore noto",Level="ERRORE"};
  string first=PM.Json(row);
  row.Level="AVVISO";
  string last=PM.Json(row);
  row.Level="NUOVO";
  foreach(string broken in new[]{"{","null",PM.Json(row),"{\"Level\":\"INFO\"}"}){
   PM.Put(json,first+"\r\n"+broken+"\r\n"+last);
   result=PM.ReadOutcome(j);
   Assert(result.State=="Verifica incompleta"&&result.Errors==1&&result.Warnings==1&&result.Diagnostics.Any(x=>x.Contains("riga 2")),"T04 Riga interna malformata o livello sconosciuto, anomalie prima e dopo • "+broken);
  }
  PM.Put(json,first+"\r\n"+last.Substring(0,last.Length-1));
  result=PM.ReadOutcome(j);
  Assert(result.State=="Verifica incompleta"&&result.Errors==1&&result.Diagnostics.Any(x=>x.Contains("riga 2")),"T04 Ultima riga troncata");
  using(File.Open(json,FileMode.Open,FileAccess.Read,FileShare.None)){
   result=PM.ReadOutcome(j);
   Assert(result.State=="Verifica incompleta"&&result.Diagnostics.Any(x=>x.Contains("Eventi.jsonl")),"T05 Lettura negata simulata con blocco esclusivo");
  }
  string html=PM.StateFile(j,"Report.html");
  log.Report(j);
  Assert(File.ReadAllText(html).Contains("Verifica incompleta"),"T04 Report consultabile con riga troncata");
  PM.Put(json,"");
  log.Report(j);
  Assert(File.ReadAllText(html).Contains("vuoto"),"T04 Report senza eventi leggibili");

  j=OutcomeSample();
  log=new Log(PM.Folder(j.Id));
  log.Info("Sessione","Campione");
  EndSample(j);
  html=PM.StateFile(j,"Report.html");
  using(File.Open(html,FileMode.Open,FileAccess.Read,FileShare.None)){
   Reject(()=>log.Report(j),"T05 Scrittura HTML negata simulata con blocco esclusivo");
   Assert(PM.ReadOutcome(j).State=="Completata","T05 Esito indipendente dall’esportazione");
  }
  log.Report(j);
  Assert(File.ReadAllText(html).Contains("Completata"),"T05 Report rigenerabile");

  const string detail="È & <azione> \"prova\"";
  log.Info("Sessione","Finto [ERRORE]");
  log.Warn("Windows",detail);
  log.Add("Software","ERRORE","Problema simulato");
  log.Report(j);
  string content=File.ReadAllText(html);
  Assert(content.Contains("Con errori")&&content.Contains(System.Net.WebUtility.HtmlEncode("1 errori · 1 avvisi"))&&
   content.Contains("Anomalie (2)")&&content.Contains("&amp; &lt;azione&gt; &quot;prova&quot;")&&!content.Contains("<azione>"),"T08 HTML, stato ricalcolato, conteggi e codifica");
  Assert(Watch05.Lines05(original.Replace("Verifiche","[ERRORE]"),false,0,0,true)=="","T08 Il monitor ignora il marcatore nel corpo di un INFO");
  Assert(PM.ReadOutcome(j).State=="Con errori","T08 Anomalie inserite dopo la chiusura");
  PM.Put(PM.StateFile(j,"Esportazione.txt"),"Copia di esempio fallita");
  using(var form=PM.ResultDialog(j)){
   form.ShowInTaskbar=false;
   form.Opacity=0;
   form.Show();
   var title=form.Controls.OfType<Label>().Single().Text;
   var box=form.Controls.OfType<TextBox>().Single();
   var buttons=form.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>();
   Assert(title.Contains("Con errori")&&title.Contains("1 errori · 1 avvisi")&&box.Text.Contains(detail)&&box.Text.Contains("Copia di esempio fallita"),"T08 Finestra reale, testo, stato, conteggi e diagnostica");
   buttons.Single(b=>b.Text=="Solo anomalie").PerformClick();
   Assert(box.Text.Contains(detail)&&box.Text.Contains("Problema simulato")&&!box.Text.Contains("Finto"),"T08 Filtro sulla finestra reale");
   buttons.Single(b=>b.Text=="Tutto").PerformClick();
   Assert(box.Text.Contains("Finto")&&!buttons.Any(b=>b.Text=="Report HTML"),"T08 Ritorno a Tutto e nessuna esportazione reale durante la prova");
  }
  using(var history=new ListView()){
   var item=Dashboard.AddHistoryRow(history,j);
   Assert(item.SubItems[1].Text=="Con errori"&&item.SubItems.Cast<ListViewItem.ListViewSubItem>().Any(s=>s.Text=="1 errori · 1 avvisi"),"T08 Cronologia con stato e conteggi del riepilogo");
  }

  string legacy="{\"Id\":\""+PM.NewId()+"\",\"State\":\"Pianificata\",\"Deferred\":true,\"Start\":639000000000000000}";
  j=PM.Parse<Plan>(legacy);
  Directory.CreateDirectory(PM.Folder(j.Id));
  PM.Put(PM.Record(j.Id),legacy);
  html=PM.StateFile(j,"Report.html");
  PM.Put(html,"<html>Report precedente</html>");
  string saved=PM.Hash(html);
  j=PM.Read<Plan>(PM.Record(j.Id));
  using(var form=PM.ResultDialog(j)){
   Assert(form.Controls.OfType<Label>().Single().Text.Contains("Pianificata")&&j.Deferred&&j.Start==639000000000000000L&&PM.Hash(html)==saved&&File.ReadAllText(PM.Record(j.Id))==legacy,"T09 Piano 0.5 e report precedente intatti anche senza registri");
  }
 }
}}

