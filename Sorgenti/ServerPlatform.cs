using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ramdac {
 // Il prodotto è un requisito positivo. Il titolo può confermare o contraddire
 // la piattaforma, mai sostituire prodotto, ricerca locale o chiave WUA.
 internal sealed class ServerPlatform {
  readonly int build;
  readonly string release,kernel,alias;
  ServerPlatform(int build,string release,string kernel,string alias=""){
   this.build=build;this.release=release;this.kernel=kernel;this.alias=alias;
  }
  static readonly ServerPlatform[] profiles={
   new ServerPlatform(7601,"2008 r2","6.1"),new ServerPlatform(9200,"2012","6.2"),
   new ServerPlatform(9600,"2012 r2","6.3"),new ServerPlatform(14393,"2016","10.0","1607"),
   new ServerPlatform(17763,"2019","10.0","1809"),new ServerPlatform(20348,"2022","10.0","21h2"),
   new ServerPlatform(26100,"2025","10.0","24h2")
  };
  internal static string Normalize(string name){
   return Regex.Replace(name.Normalize(NormalizationForm.FormKC),@"\s+"," ").Trim();
  }
  bool ProductMatches(string product){
   string name=product.ToLowerInvariant();
   return name=="windows server "+release||
    (alias.Contains("h")&&name=="microsoft server operating system-"+alias);
  }
  internal static void CheckArchitecture(string name,List<string> blocked){
   string title=Regex.Replace(name.ToLowerInvariant(),@"\bx86[-_]64\b","x64").Replace('_',' ');
   foreach(Match m in Regex.Matches(title,@"\b(?:arm(?:[ -]?(?:32|64)(?:ec)?)?|aarch64|ia[ -]?64|x[ -]?86|i[3-6]86|x32|32[ -]?bit|windows (?:7|8|10|11))\b"))
    blocked.Add("Piattaforma discordante • "+m.Value);
  }
  const string family=@"\b(?:windows server|microsoft server operating system|sistema operativo server microsoft|sistema operativo microsoft server)\b";
  internal static void Check(int build,List<string> products,string name,List<string> blocked,List<string> unknown,List<string> observations){
   var platform=profiles.SingleOrDefault(x=>x.build==build);
   if(platform==null){unknown.Add("Build del server non riconosciuta • "+build);return;}
   foreach(string product in products)
    if(!platform.ProductMatches(product))blocked.Add("Prodotto non pertinente alla build "+build+" • "+product);
   string title=name.ToLowerInvariant().Replace('_',' ');
   if(!Regex.IsMatch(title,family))
    unknown.Add("Famiglia Windows Server non confermata nel titolo");
   string qualifiers=PlatformFields(title);
   string releases=platform.ReadBuilds(qualifiers,blocked,unknown,observations);
   platform.CheckReleases(releases,blocked,unknown);
  }

  // I separatori hanno significato. Riconoscere prima i contesti numerici che
  // non descrivono Windows, senza saldare i due lati di un campo consumato.
  const string month=@"(?:jan(?:uary)?|feb(?:ruary)?|mar(?:ch)?|apr(?:il)?|may|jun(?:e)?|jul(?:y)?|aug(?:ust)?|sep(?:tember)?|oct(?:ober)?|nov(?:ember)?|dec(?:ember)?|gennaio|febbraio|marzo|aprile|maggio|giugno|luglio|agosto|settembre|ottobre|novembre|dicembre)";
  const string mm=@"(?:0[1-9]|1[0-2])",day=@"(?:0[1-9]|[12]\d|3[01])";
  const string date=@"\b(?:\d{4}[-/]"+mm+"(?:[-/]"+day+@")?|(?:"+day+@"[-/])?"+mm+@"[-/]\d{4}|"+month+@"\.? (?:\d{1,2},? )?\d{4})\b(?!\.\d)";
  const string component=@"(?:\.net framework|\bssu|\bservicing stack|\bstack di manutenzione|\bpackage|\bpacchetto|\bclient|\bagent|\bagente)";
  const string componentVersion=@"\s*(?:(?:versione?|build|v)[: ]*)?\d{1,3}(?:\.\d+)+\b";
  const string join=@"\s*(?:[,;/|+&\p{Pd}]|\band\b|\bor\b|\be\b|\bo\b)\s*";
  const string buildLabel=@"\b(?:builds?|compilazion[ei])(?: (?:del sistema operativo|del so|so|os))?(?!\p{L})";
  const string punctuation=@"[\s\p{Pd}:#=()\[\]]*";
  const string number=@"\d+(?:\.\d+)*(?![\p{L}\d]|\.\w)";
  const string releaseToken=@"(?:\d{4}(?:[\s\p{Pd}]*r\s*\d+)?|\d{2}[\s\p{Pd}]*h[\s\p{Pd}]*\d+)(?=\b|x64\b)";
  const string versionLabel=@"\bversione?\b"+punctuation;
  // I valori interi di quattro cifre restano al confronto comune
  // tra release, codici di versione e build legacy.
  const string nextBuild=@"(?=\d{5,}|\d+\.)"+number;
  // Una lista eredita il contesto build. La revisione è parte del valore,
  // non è né una release né la revisione dell’identità dell’offerta.
  static readonly Regex builds=new Regex(buildLabel+punctuation+@"(?<value>"+number+@")(?:"+join+@"(?<value>"+nextBuild+@"))*");
  static string PlatformFields(string title){
   title=Regex.Replace(title,@"\bkb\s*[-:]?\s*\d+\b|"+date," # ");
   title=Regex.Replace(title,component+componentVersion+"(?:"+join+componentVersion+@")*(?: \((?:versione?|build) "+componentVersion+@"\))?"," # ");
   title=Regex.Replace(title,@"(?<=\d) \(\s*r\s*(\d+)\s*\)"," r$1");
   // Ricondurre anche le revisioni dichiarate separatamente alla forma base.revisione.
   return Regex.Replace(title,@"(?<base>"+buildLabel+punctuation+@"(?:\d+\.\d+\.)?\d{4,5})[ ,;(]+(?:revision[e]?|ubr)[: ]+(?<rev>\d+)\b",
    m=>m.Groups["base"].Value+"."+m.Groups["rev"].Value);
  }
  string ReadBuilds(string title,List<string> blocked,List<string> unknown,List<string> observations){
   title=builds.Replace(title,m=>{
    foreach(Capture part in m.Groups["value"].Captures)CheckBuild(part.Value,blocked,unknown,observations);
    return " # ";
   });
   if(Regex.IsMatch(title,buildLabel))unknown.Add("Build del server non determinabile");
   // Una versione NT completa identifica anche la build. Un numero isolato
   // di cinque cifre senza contesto non costituisce da solo una piattaforma.
   title=Regex.Replace(title,@"(?:"+versionLabel+@"|\bv?)(?<os>(?:\d{1,2}\.\d\.)?\d{4,5}\.\d+(?:\.\d+)?|\d{1,2}\.\d\.\d{4,5})\b",m=>{
    CheckBuild(m.Groups["os"].Value,blocked,unknown,observations);
    return " # ";
   });
   title=Regex.Replace(title,versionLabel+@"(?<nt>\d{1,2}\.\d)\b",m=>{
    if(m.Groups["nt"].Value!=kernel)blocked.Add("Versione NT discordante • "+m.Value);
    return " # ";
   });
   // Solo un qualificatore o la prossimità alla famiglia dà contesto
   // a un numero intero di cinque cifre (es. Server 2022 (20348)).
   string context=@"(?:"+family+@"|\bv?"+releaseToken+@"|\bversione?\b)"+punctuation+@"(?:"+join+@")?";
   foreach(Match m in Regex.Matches(title,context+@"(?<build>\d{5})\b"))
    CheckBuild(m.Groups["build"].Value,blocked,unknown,observations);
   return title;
  }
  void CheckReleases(string title,List<string> blocked,List<string> unknown){
   if(Regex.IsMatch(title,@"\bversione?\b(?!"+punctuation+@"(?:"+releaseToken+@"|\d{5}\b))"))
    unknown.Add("Versione del server non determinabile");
   foreach(Match m in Regex.Matches(title,@"\bv?(?<value>"+releaseToken+")")){
    string token=Regex.Replace(m.Groups["value"].Value,@"[\s\p{Pd}]","").Replace("r"," r");
    if(token==release||token==alias||token==build.ToString())continue;
    bool known=profiles.Any(x=>token==x.release||token==x.alias||token==x.build.ToString());
    if(known)blocked.Add("Versione discordante • "+token.ToUpperInvariant());
    else unknown.Add("Versione non riconosciuta • "+token.ToUpperInvariant());
   }
  }
  void CheckBuild(string value,List<string> blocked,List<string> unknown,List<string> observations){
   var parts=value.Split('.');
   int index=parts.Length>=3?2:0;
   int target,revision;
   if(parts.Length>4||!Int32.TryParse(parts[index],out target)||target<1000||target>99999||
    (parts.Length==index+2&&!Int32.TryParse(parts[index+1],out revision))){
    unknown.Add("Build non riconosciuta • "+value);return;
   }
   observations.Add("Build nel titolo • "+target+(parts.Length==index+2?" • revisione "+parts[index+1]:""));
   if(target!=build||index==2&&parts[0]+"."+parts[1]!=kernel)
    blocked.Add("Build discordante • "+value+" • richiesta "+build);
  }
 }
}
