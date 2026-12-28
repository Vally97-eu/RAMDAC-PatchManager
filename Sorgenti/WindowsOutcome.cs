using System;
using System.Text.RegularExpressions;

namespace Ramdac {
 // Regola solo per le firme antivirus. KB e classificazione di prodotto sono entrambe necessarie.
 internal static class WindowsOutcome {
  static readonly Regex Number=new Regex(@"(?<![\w.])\d+\.\d+\.\d+\.\d+(?![\w.])",RegexOptions.CultureInvariant);
  internal static bool IsSignature(Patch p){
   string name=p.Name??"";
   return p.Defender&&p.KB=="KB2267602"&&
    Regex.IsMatch(name,@"(?i)\b(?:security intelligence|intelligence (?:di|per la|per la protezione della) sicurezza|definizioni|definition update|informazioni (?:di|sulla) sicurezza|firme)\b")&&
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
