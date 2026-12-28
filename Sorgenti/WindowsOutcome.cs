using System;
using System.Text.RegularExpressions;

namespace Ramdac {
 internal sealed class WindowsOutcome {
  internal readonly WindowsState State;
  internal readonly string Reason;
  WindowsOutcome(WindowsState state,string reason){State=state;Reason=reason;}

  internal static WindowsOutcome Inventory(WindowsItem row,bool installed,bool offered,string error){
   bool verified=error==""&&!offered&&installed;
   string reason=error!=""?error:offered?"Ancora offerto dopo l’installazione":
    !verified?"Identità e revisione non confermate localmente":"Identità e revisione confermate localmente";
   bool attributed=!String.IsNullOrWhiteSpace(row.InstallerCode);
   if(attributed)reason+=" • "+row.InstallerCode;
   else if(verified)reason+=" • risultato WUA interrotto, autore dell’installazione non accertato";
   return new WindowsOutcome(!verified?WindowsState.Uncertain:attributed?WindowsState.Installed:WindowsState.PresentAtRecovery,reason);
  }

  internal static WindowsOutcome Signature(WindowsItem row,Version target,bool recovery){
   var before=row.BeforeSignatures;
   var after=row.AfterSignatures;
   string status=target==null?"Versione obiettivo ambigua o assente":after.Error!=""?after.Error:
    !Covered(target,after)?"Firme inferiori alla versione richiesta "+target:"";
   string current=after.Version==""?"":" • versione finale "+after.Version;
   string initial=before==null?" • Campione iniziale assente":"";
   string code=String.IsNullOrEmpty(row.DownloadError)?row.InstallerCode:row.DownloadError;
   bool missing=String.IsNullOrWhiteSpace(code);
   if(missing)code=row.Attempted?"Esito WUA assente":"Installazione non eseguita";
   string detail=code+initial+current;
   string coverage=status==""?"Copertura confermata":"Copertura non confermata • "+status;
   if(row.State==WindowsState.Failed)return new WindowsOutcome(WindowsState.Failed,coverage+" • "+detail);
   if(status!="")return new WindowsOutcome(WindowsState.Uncertain,coverage+" • "+detail);
   if(!row.Attempted&&Covered(target,before))return new WindowsOutcome(WindowsState.Excluded,"Firme già presenti o superate • "+detail);
   if(missing)return new WindowsOutcome(recovery?WindowsState.PresentAtRecovery:WindowsState.Uncertain,
    coverage+" • autore dell’installazione non accertato • "+detail);
   if(before!=null&&before.Error==""&&String.IsNullOrEmpty(before.Warning)&&String.IsNullOrEmpty(after.Warning)&&Numeric(before.Version)!=null&&Numeric(before.Version)<target&&Numeric(after.Version)==target)
    return new WindowsOutcome(WindowsState.Installed,"Operazione WUA riuscita e firme confermate • "+detail);
   return new WindowsOutcome(WindowsState.Covered,"Copertura confermata senza attribuzione a RPM • "+detail);
  }

  static readonly Regex Number=new Regex(@"(?<![\w.])\d+\.\d+\.\d+\.\d+(?![\w.])",RegexOptions.CultureInvariant);
  // Per le firme antivirus servono insieme prodotto confermato, KB e tipo di aggiornamento.
  internal static bool IsSignature(Patch p){
   string name=p.Name??"";
   return p.Defender&&p.KB=="KB2267602"&&
    Regex.IsMatch(name,@"(?i)\b(?:security intelligence|intelligence (?:di|sulla|per la|per la protezione della) sicurezza|definizioni|definition update|informazioni (?:di|sulla) sicurezza|firme)\b")&&
    !Regex.IsMatch(name,@"(?i)\b(?:engine|motore|platform|piattaforma)\b");
  }
  internal static Version Numeric(string text){
   Version value;
   return Version.TryParse(text,out value)&&value.Revision>=0&&value.Major>0?value:null;
  }
  internal static Version Target(Patch patch){
   var matches=Number.Matches(patch.Name);
   if(matches.Count!=1||!Regex.IsMatch(patch.Name.Substring(0,matches[0].Index),@"(?i)\bversione?\s*:?\s*$"))return null;
   return Numeric(matches[0].Value);
  }
  internal static bool Covered(Version target,DefenderSample sample){
   return target!=null&&sample!=null&&sample.Error==""&&Numeric(sample.Version)>=target;
  }
 }
}
