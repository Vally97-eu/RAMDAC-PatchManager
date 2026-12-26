using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Ramdac {
public enum Severity { Normal, Warning, Error }

public sealed class Outcome {
 public const string Incomplete="Verifica incompleta";
 public string State {get; private set;}
 public Severity Severity {get; private set;}
 public int Errors {get; private set;}
 public int Warnings {get; private set;}
 string patchCounts="";
 public string Counts {get{return Errors+" errori · "+Warnings+" avvisi"+patchCounts;}}
 public IList<Entry> Events {get; private set;}
 public IList<string> Diagnostics {get; private set;}
 public IEnumerable<Entry> Anomalies {get{return Events.Where(e=>e.Level=="AVVISO"||e.Level=="ERRORE");}}

 internal static Outcome Decide(Plan plan,string state,bool closing,bool confirmed,bool reliable,List<Entry> events,List<string> notes){
  var result=new Outcome{State=state,Events=events.AsReadOnly(),Diagnostics=notes.AsReadOnly()};
  if(plan.Windows06!=null){
   var rows=plan.Windows06.Items;
   result.patchCounts=" · Windows "+rows.Count(x=>x.State==WindowsState.Installed)+" installati ora, "+
    rows.Count(x=>x.State==WindowsState.Failed)+" falliti, "+rows.Count(x=>x.State==WindowsState.Excluded)+" esclusi, "+
    rows.Count(x=>x.State==WindowsState.NotRun)+" non eseguiti, "+rows.Count(x=>x.State==WindowsState.Uncertain)+" da verificare";
  }
  result.Errors=events.Count(e=>e.Level=="ERRORE");
  result.Warnings=events.Count(e=>e.Level=="AVVISO");
  if(state=="Completata"||state=="Con avvisi"||state=="Con errori"){
   bool pending=plan.Live.Uncertain>0||plan.Live.NotRun>0||plan.Live.Waiting||plan.Live.Start!=0&&(!plan.Live.Checked||!closing&&plan.Live.End==0);
   if(pending)notes.Add("Verifiche finali o riavvio ancora da confermare.");
   if(!confirmed||!reliable)result.State=Incomplete;
   else if(result.Errors>0||plan.Live.Failed>0)result.State="Con errori";
   else if(pending)result.State=Incomplete;
   else if(result.Warnings>0||plan.Need||plan.Live.Excluded>0)result.State="Con avvisi";
   else result.State="Completata";
  }
  if(state==Incomplete)notes.Add("Alla chiusura mancavano evidenze sufficienti per confermare l’esito.");
  result.Severity=result.Errors>0||state.EndsWith("fallita",StringComparison.OrdinalIgnoreCase)?Severity.Error:
    result.State!="Completata"||notes.Count!=0?Severity.Warning:Severity.Normal;
  return result;
 }
}

public static partial class PM {
 public static string CompletionState(Plan j,Log l,string state){
  return ReadOutcome(j,l.Dir,state,true).State;
 }
 public static Outcome ReadOutcome(Plan j){
  return ReadOutcome(j,Folder(j.Id),j.State,false);
 }
 internal static Outcome ReadOutcome(Plan j,string directory,string state,bool closing){
  var events=new List<Entry>();
  var notes=new List<string>();
  bool reliable=true,missing=false;
  int row=0,invalid=0;
  try{
   Plain(directory);
   string path=Path.Combine(directory,"Eventi.jsonl");
   Plain(path);
   foreach(string line in File.ReadLines(path)){
    row++;
    try{
     var entry=Parse<Entry>(line);
     if(entry==null||entry.Message==null||String.IsNullOrWhiteSpace(entry.Area)||String.IsNullOrWhiteSpace(entry.Time))
      throw new FormatException("Evento incompleto.");
     if(entry.Level!="OK"&&entry.Level!="INFO"&&entry.Level!="ERRORE"&&entry.Level!="AVVISO")
      throw new FormatException("Livello assente o sconosciuto.");
     events.Add(entry);
    }catch(Exception e){
     if(++invalid<=5)notes.Add("Eventi.jsonl, riga "+row+". "+Err(e));
     reliable=false;
    }
   }
   if(row==0){notes.Add("Eventi.jsonl vuoto.");reliable=false;}
   if(invalid>5)notes.Add("Righe non valide in totale: "+invalid+".");
  }catch(Exception e){
   reliable=false;
   missing=e is FileNotFoundException;
   notes.Add("Eventi.jsonl non disponibile. "+Err(e));
  }
  ReadText(directory,missing,events,notes);
  bool confirmed=closing;
  if(!closing&&(state=="Completata"||state=="Con avvisi"||state=="Con errori")){
   string marker=Path.Combine(directory,"finita");
   try{
    Plain(directory);
    Plain(marker);
    confirmed=File.ReadAllText(marker).Trim()==state;
    if(!confirmed)notes.Add("Conferma di chiusura (finita) diversa dal piano salvato.");
   }catch(Exception e){notes.Add("Conferma di chiusura (finita) non disponibile. "+Err(e));}
  }
  return Outcome.Decide(j,state,closing,confirmed,reliable&&events.Count>0,events,notes);
 }

 static readonly Regex historicalLine=new Regex(
  @"\A(?<time>\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)  \[(?<level>OK|INFO|ERRORE|AVVISO)\]  (?<area>.+?)  (?<message>.*)\z",
  RegexOptions.CultureInvariant);

 static void ReadText(string directory,bool historical,List<Entry> events,List<string> notes){
  try{
   Plain(directory);
   string path=Path.Combine(directory,"Sessione.txt");
   Plain(path);
   if(!historical){
    if(!File.ReadLines(path).SequenceEqual(events.Select(FormatEntry)))
     notes.Add("Sessione.txt discordante. Livelli e dettagli provengono da Eventi.jsonl.");
    return;
   }
   notes.Add("Fonte parziale: solo testo storico. Lo stato salvato rimane invariato.");
   int skipped=0;
   foreach(string line in File.ReadLines(path)){
    var m=historicalLine.Match(line);
    if(!m.Success){skipped++;continue;}
    events.Add(new Entry{Time=m.Groups["time"].Value,Area=m.Groups["area"].Value,
     Level=m.Groups["level"].Value,Message=m.Groups["message"].Value});
   }
   if(skipped!=0)notes.Add("Righe di testo non riconosciute: "+skipped+".");
  }catch(Exception e){notes.Add("Sessione.txt non disponibile. "+Err(e));}
 }
 public static string FormatEntry(Entry entry){
  return String.Format("{0}  [{1}]  {2}  {3}",entry.Time,entry.Level,entry.Area,entry.Message);
 }
}
}
