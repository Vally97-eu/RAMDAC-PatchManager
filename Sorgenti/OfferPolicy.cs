using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ramdac {
 // Una sola decisione per scansione, anteprima e riconferma di una revisione.
 internal sealed class OfferPolicy {
  internal readonly Patch Item=new Patch{Name="",Key="",KB="",Group="Windows"};
  internal readonly List<string> Unknown=new List<string>();
  internal readonly List<string> Observations=new List<string>();
  readonly List<string> blocked=new List<string>(),consent=new List<string>();
  readonly List<string> products=new List<string>(),categories=new List<string>();
  readonly List<string> classifications=new List<string>();
  internal bool? Automatic,Mandatory,Browse,Interactive,Accepted;
  static readonly string[] permitted={
   "0fa1201d-4330-4fa8-8ae9-b877473b6441","e6cf1350-c01b-414d-a61f-263d14d133b4","e0789628-ce08-4437-be74-2495b842f43b"
  };
  internal void Category(string type,string id,string name){
   Observations.Add(type+" • "+name+" • "+id);
   Guid guid;
   if(!Guid.TryParse(id,out guid)||guid==Guid.Empty||String.IsNullOrWhiteSpace(type)||String.IsNullOrWhiteSpace(name)){
    Unknown.Add("Categoria incompleta");return;
   }
   categories.Add(type+" "+guid);
   if(type=="Product")products.Add(name.Trim());
   if(type=="UpdateClassification")classifications.Add(guid.ToString());
  }
  static int ServerBuild(string name){
   switch(name.ToLowerInvariant()){
    case "windows server 2008 r2":return 7601;
    case "windows server 2012":return 9200;
    case "windows server 2012 r2":return 9600;
    case "windows server 2016":return 14393;
    case "windows server 2019":return 17763;
    case "windows server 2022":case "microsoft server operating system-21h2":return 20348;
    case "windows server 2025":case "microsoft server operating system-24h2":return 26100;
    default:return 0;
   }
  }
  internal static bool IsSql(string title){return Regex.IsMatch(title,@"(?i)\bSQL Server\b");}
  void Product(HostInfo host){
   string name=Item.Name;
   if(String.IsNullOrWhiteSpace(name)){Unknown.Add("Titolo mancante");return;}
   var exclusions=Regex.Matches(name,@"(?i)preview|anteprima|firmware|drivers?|feature update|aggiornamento delle funzionalit|service pack|insider|beta|exchange|sharepoint|office|azure|visual studio|dynamics|power bi|biztalk|system center|skype|lync|reporting services|remote desktop client|visual c\+\+|odbc|ole db|access database");
   foreach(string cause in exclusions.Cast<Match>().Select(m=>m.Value).Distinct(StringComparer.OrdinalIgnoreCase))
    blocked.Add("Escluso • "+cause);
   if(!host.Server||!host.X64)blocked.Add("Richiesto Windows Server x64");
   if(Regex.IsMatch(name,@"(?i)\b(arm64|ia64|x86|Windows (7|8|10|11))\b"))blocked.Add("Piattaforma discordante");
   if(products.Count==0){Unknown.Add("Prodotto WUA mancante");return;}
   if(IsSql(name)){
    Item.Group="SQL";
    if(!products.All(x=>Regex.IsMatch(x,@"(?i)^(Microsoft )?SQL Server( \d{4}( R2)?)?$")))blocked.Add("Prodotto SQL discordante");
    consent.Add("Richiesto consenso SQL");return;
   }
   if(Regex.IsMatch(name,@"(?i)\b(Microsoft|Windows) Defender Antivirus\b")){
    Item.Defender=products.All(x=>Regex.IsMatch(x,@"(?i)^(Microsoft Defender Antivirus|Windows Defender( Antivirus)?)$"));
    if(!Item.Defender)blocked.Add("Prodotto Defender discordante");
    return;
   }
   if(Regex.IsMatch(name,@"(?i)\.NET\b(?!\s+Framework\b)"))blocked.Add("Prodotto .NET diverso da Framework");
   if(products.Any(x=>ServerBuild(x)==0||ServerBuild(x)!=host.Build))
    blocked.Add("Prodotto non pertinente alla build "+host.Build);
   const string family=@"\b(?:windows server|microsoft server operating system|sistema operativo server microsoft|sistema operativo microsoft server)\b";
   string title=Regex.Replace(name.Normalize(System.Text.NormalizationForm.FormKC),@"\s+"," ").ToLowerInvariant();
   if(!Regex.IsMatch(title,family))Unknown.Add("Famiglia Windows Server non confermata nel titolo");
   CheckReleases(title,host.Build);
  }
  void CheckReleases(string title,int hostBuild){
   // Isolare i numeri estranei alla release prima di eliminare i separatori.
   const string month=@"(?:jan(?:uary)?|feb(?:ruary)?|mar(?:ch)?|apr(?:il)?|may|jun(?:e)?|jul(?:y)?|aug(?:ust)?|sep(?:tember)?|oct(?:ober)?|nov(?:ember)?|dec(?:ember)?|gennaio|febbraio|marzo|aprile|maggio|giugno|luglio|agosto|settembre|ottobre|novembre|dicembre)";
   const string numericMonth=@"(?:0[1-9]|1[0-2])";
   title=Regex.Replace(title,@"\bkb\s*[-:]?\s*\d+\b|\.net framework\s+(?:versione?\s+)?\d+(?:\.\d+)+\b"," ");
   title=Regex.Replace(title,@"\b(?:\d{4}[-/]"+numericMonth+"|"+numericMonth+@"[-/]\d{4}|"+month+@"\.? \d{4})\b"," ");
   title=Regex.Replace(title,@"[^\p{L}\p{Nd}]+"," ");
   const string value=@"(?:\d{4}(?: ?r\d+)?|\d{2} ?h ?\d+)(?=\b|x64\b)";
   foreach(Match m in Regex.Matches(title,@"\bv?(?<release>"+value+")")){
    string token=m.Groups["release"].Value.Replace(" ","").Replace("r"," r");
    string product=token.Contains("h")?"Microsoft Server operating system-"+token:"Windows Server "+token;
    int build=ServerBuild(product);
    if(build==0)Unknown.Add("Versione non riconosciuta • "+token.ToUpperInvariant());
    else if(build!=hostBuild)blocked.Add("Versione discordante • "+token.ToUpperInvariant());
   }
   if(Regex.IsMatch(title,@"\bversione?\b(?! +"+value+@")"))
    Unknown.Add("Versione del server non determinabile");
  }
  internal Patch Decide(HostInfo host){
   Product(host);
   if(classifications.Count==0)Unknown.Add("Classificazione WUA mancante");
   else if(!classifications.All(x=>permitted.Contains(x)))blocked.Add("Classificazione non ammessa");
   if(Automatic==false&&Mandatory==false)blocked.Add("Non assegnato");
   if(Browse==true)blocked.Add("Solo consultazione");
   if(Interactive==true)blocked.Add("Richiede interazione");
   if(Accepted==false){
    if(Item.Terms=="")blocked.Add("Licenza da accettare manualmente");
    else{Item.License=Item.Terms;consent.Add("EULA da autorizzare");}
   }
   if(Item.DependencyIssue!="")Unknown.Add(Item.DependencyIssue);
   if(Item.Exclusive)consent.Add("Programmare da solo");
   Item.Allowed=Unknown.Count+blocked.Count==0;
   var reasons=blocked.Concat(Unknown.Select(x=>"Da verificare • "+x)).Concat(consent).Distinct().ToList();
   Item.Reason=reasons.FirstOrDefault()??Item.Group;
   if(reasons.Count>1)Item.Reason+=" (+"+(reasons.Count-1)+")";
   Item.OfferEvidence=PM.Digest(PM.Json(new object[]{host.Build,host.Source,host.X64,host.Server,
    categories.OrderBy(x=>x,StringComparer.Ordinal),products.OrderBy(x=>x,StringComparer.Ordinal),Automatic,Mandatory,Browse,Interactive}));
   Item.Details=String.Join("\r\n",new[]{Item.Name,Item.KB+" • "+Item.Key,
    Item.Allowed?"Selezionabile • "+Item.Group:blocked.Count>0?"Escluso":"Non selezionabile"}
    .Concat(reasons).Concat(new[]{Item.Allowed?"Controlla i consensi nel piano.":"Controlla i dati dell’offerta nella sorgente e ripeti la ricerca.",
    "Origine • "+host.Source+" • build "+host.Build+" • Server="+host.Server+" • x64="+host.X64,
    "Applicabilità locale • offerta dalla ricerca software WUA",
    "Termini SHA-256 • "+(Item.Terms==""?"nessun testo":Item.Terms),"Componenti • "+String.Join(", ",Item.Bundle)}).Concat(Observations));
   return Item;
  }
 }
}
