using System;
using System.Collections.Generic;

namespace Ramdac {
 internal sealed class WuaSearchException : Exception {
  internal WuaSearchException(string phase,string source,string services,Exception failure)
   :base(UniqueCodes("Ricerca Windows non riuscita • "+phase+" • "+Describe(failure)+
    "\r\nOrigine • "+source+"\r\nServizi • "+services+
    "\r\nRisultati inutilizzabili. Verifica gli eventi Windows Update e la disponibilità della sorgente, poi ripeti la ricerca."),failure){}
  static string UniqueCodes(string message){
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   return System.Text.RegularExpressions.Regex.Replace(message,@"(?i)\b0x[0-9a-f]{8}\b",
    m=>seen.Add(m.Value)?m.Value:"stesso codice");
  }
  static string Describe(Exception e){
   string code="0x"+e.HResult.ToString("X8");
   string text=e.Message;
   if(text.IndexOf(code,StringComparison.OrdinalIgnoreCase)<0&&!(e is InvalidOperationException))text+=" ("+code+")";
   var file=e as System.IO.FileNotFoundException;
   if(file!=null&&!String.IsNullOrEmpty(file.FileName)&&!text.Contains(file.FileName))text+=" • "+file.FileName;
   return text;
  }
 }
 public static partial class PM {
  static void ReadField(OfferPolicy policy,string name,Action read){
   try{read();}
   catch(Exception e){
    policy.Unknown.Add(name+" non leggibile");
    policy.Observations.Add(name+" • "+Err(e));
   }
  }
  static bool? ReadFlag(OfferPolicy policy,string name,Func<object> read){
   bool? value=null;
   ReadField(policy,name,()=>{
    value=read() as bool?;
    if(!value.HasValue)policy.Unknown.Add(name+" assente");
    policy.Observations.Add(name+" = "+(value.HasValue?value.Value.ToString():"assente"));
   });
   return value;
  }
  static Patch ReadOffer(HostInfo host,dynamic u,Dictionary<string,string> terms){
   var policy=new OfferPolicy();
   var p=policy.Item;
   ReadField(policy,"Titolo",()=>p.Name=(string)u.Title??"");
   ReadField(policy,"Identità",()=>p.Key=UpdateKey(u));
   ReadField(policy,"Categorie",()=>{
    foreach(dynamic c in u.Categories)policy.Category((string)c.Type,(string)c.CategoryID,(string)c.Name);
   });
   ReadField(policy,"KB",()=>{
    var ids=new List<string>();
    foreach(string id in u.KBArticleIDs)ids.Add("KB"+id);
    p.KB=String.Join(", ",ids);
   });
   ReadField(policy,"Sostituzioni",()=>{foreach(string id in u.SupersededUpdateIDs)p.Supersedes.Add(id);});
   policy.Automatic=ReadFlag(policy,"AutoSelectOnWebSites",()=>u.AutoSelectOnWebSites);
   policy.Mandatory=ReadFlag(policy,"IsMandatory",()=>u.IsMandatory);
   policy.Browse=ReadFlag(policy,"BrowseOnly",()=>u.BrowseOnly);
   policy.Interactive=ReadFlag(policy,"CanRequestUserInput",()=>u.InstallationBehavior.CanRequestUserInput);
   policy.Accepted=ReadFlag(policy,"EulaAccepted",()=>u.EulaAccepted);
   ReadField(policy,"EulaText",()=>{
    string text=(string)u.EulaText;
    if(!String.IsNullOrWhiteSpace(text)){
     p.Terms=Digest(text);
     if(terms!=null&&policy.Accepted==false)terms[p.Terms]=text;
    }
   });
   try{
    int impact=(int)u.InstallationBehavior.Impact;
    Check(impact>=0&&impact<=2,"Impatto non riconosciuto");
    p.Exclusive=impact==2;policy.Observations.Add("Impact = "+impact);
    if(OfferPolicy.IsSql(p.Name))p.Group="SQL";
    ReadBundle(p,u,new HashSet<string>{p.Key});
   }catch(Exception e){p.DependencyIssue="Composizione o esclusività non verificabile • "+Err(e);}
   return policy.Decide(host);
  }
 }
}
