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
  internal static bool IsSql(string title){return Regex.IsMatch(title,@"(?i)\bSQL Server\b");}
  void Product(HostInfo host){
   string name=Item.Name;
   if(String.IsNullOrWhiteSpace(name)){Unknown.Add("Titolo mancante");return;}
   name=ServerPlatform.Normalize(name);
   var exclusions=Regex.Matches(name,@"(?i)preview|anteprima|firmware|drivers?|feature update|aggiornamento delle funzionalit|service pack|insider|beta|exchange|sharepoint|office|azure|visual studio|dynamics|power bi|biztalk|system center|skype|lync|reporting services|remote desktop client|visual c\+\+|odbc|ole db|access database");
   foreach(string cause in exclusions.Cast<Match>().Select(m=>m.Value).Distinct(StringComparer.OrdinalIgnoreCase))
    blocked.Add("Escluso • "+cause);
   if(!host.Server||!host.X64)blocked.Add("Richiesto Windows Server x64");
   ServerPlatform.CheckArchitecture(name,blocked);
   if(products.Count==0)Unknown.Add("Prodotto WUA mancante");
   if(IsSql(name)){
    Item.Group="SQL";
    if(!products.All(x=>Regex.IsMatch(x,@"(?i)^(Microsoft )?SQL Server( \d{4}( R2)?)?$")))blocked.Add("Prodotto SQL discordante");
    consent.Add("Richiesto consenso SQL");return;
   }
   if(Regex.IsMatch(name,@"(?i)\b(Microsoft|Windows) Defender Antivirus\b")){
    Item.Defender=products.Count>0&&products.All(x=>Regex.IsMatch(x,@"(?i)^(Microsoft Defender Antivirus|Windows Defender( Antivirus)?)$"));
    if(!Item.Defender)blocked.Add("Prodotto Defender discordante");
    return;
   }
   if(Regex.IsMatch(name,@"(?i)\.NET\b(?!\s+Framework\b)"))blocked.Add("Prodotto .NET diverso da Framework");
   ServerPlatform.Check(host.Build,products,name,blocked,Unknown,Observations);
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
