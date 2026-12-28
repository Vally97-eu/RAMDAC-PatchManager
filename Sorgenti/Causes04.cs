using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
namespace Ramdac {
public static partial class PM{
 public static string Meaning(int code){
  switch(unchecked((uint)code)){
   case 0x8024001E:return "Windows Update è stato interrotto durante l’arresto del servizio o del sistema. Verifica gli eventi e ripeti la ricerca se necessario.";
   case 0x80240016:return "Installazione già in corso o riavvio richiesto. Verifica lo stato in Server prima di riprovare.";
   case 0x80070070:return "Spazio insufficiente. Controlla il volume di sistema e la destinazione.";
   case 0x80070005:return "Accesso negato. Controlla account e autorizzazioni della risorsa.";
   case 0x80072EE7:return "Impossibile risolvere un nome. Controlla DNS e proxy.";
   case 0x80072EE2:return "Timeout di rete. Verifica raggiungibilità della sorgente e proxy.";
   case 0x80070643:return "Errore generico di installazione. Verifica il log del pacchetto e gli eventi MsiInstaller.";
   case 0x80240022:return "Operazione fallita per tutti gli aggiornamenti. Consulta gli esiti delle singole patch.";
   case 0x80070652:return "Un’altra installazione è in corso. Attendi che termini.";
   case 0x800B0101:return "Certificato fuori validità. Controlla data, ora e certificato.";
   case 0x800B0109:return "Catena del certificato non attendibile. Verifica sorgente e certificati.";
   default:return "";
  }
 }
 public static string DetailError(Exception e){
  if(e is WuaSearchException)return e.Message;
  string reason=Meaning(e.HResult);
  var match=Regex.Match(e.Message,@"0x([A-Fa-f0-9]{8})");
  if(match.Success)reason=Meaning(unchecked((int)Convert.ToUInt32(match.Groups[1].Value,16)));
  var web=e as WebException;
  if(web!=null){
   var http=web.Response as HttpWebResponse;
   if(http!=null)reason=HttpHint((int)http.StatusCode);
   else if(web.Status==WebExceptionStatus.NameResolutionFailure)reason="Risoluzione del nome fallita. Controlla DNS e proxy.";
   else if(web.Status==WebExceptionStatus.Timeout)reason="Tempo di risposta superato. Controlla connettività e proxy.";
   else if(web.Status==WebExceptionStatus.SecureChannelFailure)reason="Canale TLS non disponibile. Verifica TLS 1.2 e la sorgente. Puoi consultare l’archivio locale.";
   else if(web.Status==WebExceptionStatus.TrustFailure)reason="Certificato della sorgente non attendibile. Verifica data, radici e revoca.";
   else reason="Verifica rete, certificati e proxy. Stato "+web.Status;
  }
  return e.Message+" (0x"+e.HResult.ToString("X8")+")"+(reason==""?"":" • "+reason);
 }
 public static string InstallerHint(string type,int exit){
  if(type=="msi")switch(exit){
   case 1603:return "Errore generico. Verifica eventi MsiInstaller e log del prodotto.";
   case 1618:return "Altra installazione in corso. Attendi il termine.";
   case 1619:return "Impossibile aprire il pacchetto. Verifica disponibilità e accesso.";
   case 1638:return "Altra versione già presente. Verifica edizione e canale.";
  }
  return "Causa da verificare nei log del produttore.";
 }
 public static string Later(WEvent w,IEnumerable<WEvent> list){
  var later=list.Where(x=>x.When>w.When&&x.Op==w.Op&&x.Result==2&&!String.IsNullOrEmpty(w.Key)&&String.Equals(x.Key,w.Key,StringComparison.OrdinalIgnoreCase)).OrderByDescending(x=>x.When).FirstOrDefault();
  return later==null?"Nessun successo successivo per lo stesso ID e la stessa operazione nelle righe lette. Controlla le offerte attuali.":"Operazione riuscita in seguito per lo stesso ID il "+later.When+". Verifica lo stato attuale.";
 }
 static string WindowEvents(DateTime when,bool acronis){
  try{
   var start=when.AddMinutes(-5).ToUniversalTime().ToString("o",CultureInfo.InvariantCulture);
   var end=when.AddMinutes(5).ToUniversalTime().ToString("o",CultureInfo.InvariantCulture);
   string filter=acronis?"(Level=1 or Level=2 or Level=3)":"(EventID=41 or EventID=1074 or EventID=6006 or EventID=6008 or EventID=7036 or EventID=7031 or EventID=7034)";
   string expression="*[System["+filter+" and TimeCreated[@SystemTime >= '"+start+"' and @SystemTime <= '"+end+"']]]";
   var q=new EventLogQuery(acronis?"Application":"System",PathType.LogName,expression);
   var rows=new List<string>();
   using(var reader=new EventLogReader(q))for(int n=0;n<500&&rows.Count<8;n++){
    using(var ev=reader.ReadEvent()){
     if(ev==null)break;
     string source=ev.ProviderName??"";
     if(acronis&&!Regex.IsMatch(source,"(?i)acronis"))continue;
     string description="";
     try{description=ev.FormatDescription()??"";}catch{}
     if(!acronis){
      if(ev.Id>=7000&&!Regex.IsMatch(description,"(?i)wuauserv|Windows Update"))continue;
      if(ev.Id==41&&source!="Microsoft-Windows-Kernel-Power")continue;
      if(ev.Id==1074&&!source.Equals("User32",StringComparison.OrdinalIgnoreCase))continue;
     }
     description=Regex.Replace(description,@"\s+"," ");
     rows.Add(ev.TimeCreated+" • "+source+" • "+ev.Id+"   "+description.Substring(0,Math.Min(360,description.Length)));
    }
   }
   return rows.Count==0?"Nessun indizio pertinente trovato nei registri consultati.":"Possibile correlazione temporale. Verifica i dettagli prima di attribuire la causa.\r\n"+String.Join("\r\n",rows);
  }catch(Exception e){return "Registro non consultabile • "+Err(e);}
 }
 public static string WindowsDetail(WEvent w,List<WEvent> list){
  string info=w.When+"   •   "+w.Title+"\r\n"+w.Client+"   •   "+w.Action+"   •   "+w.Status+"   •   0x"+w.Hr.ToString("X8");
  if(w.Result==2)return info+"\r\n\r\nOperazione registrata come riuscita.";
  var reason=Meaning(w.Hr);
  info+="\r\n\r\n"+(reason==""?"Causa non determinata dal codice. Controlla WindowsUpdateClient e il log CBS.":"Significato del codice\r\n"+reason);
  return info+"\r\n\r\nVerifica successiva\r\n"+Later(w,list)+"\r\n\r\nEventi di sistema entro cinque minuti dall’orario indicato\r\n"+WindowEvents(w.When,false);
 }
 public static string BackupEvents(DateTime utc){return utc==DateTime.MinValue?"Orario non disponibile.":WindowEvents(utc.ToLocalTime(),true);}
}
}