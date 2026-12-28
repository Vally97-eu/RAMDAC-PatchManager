using System;
using System.Collections.Generic;
using System.Linq;

namespace Ramdac {
 public static partial class Tests {
  static void OfferTests(){
   var cu=new SimOffer(31,"5143584","2026-12 Cumulative Update for Microsoft server operating system version 21H2 for x64");
   cu.Product="Microsoft Server operating system-21H2";
   var agent=new SimWindows{Offers={cu}};
   agent.Host.Build=20348;
   foreach(string title in new[]{cu.Title,"Aggiornamento cumulativo per Microsoft server operating system versione 21H2 per x64"}){
    cu.Title=title;
    var patch=PM.Scan(new Log(null),new Dictionary<string,object>(),agent).Single();
    Assert(patch.Allowed,"O1 • "+cu.Title+" • "+patch.Reason);
   }
   var net=new SimOffer(32,"5139776","Aggiornamento cumulativo per .NET Framework 3.5, 4.8 e 4.8.1 per il sistema operativo Microsoft Server versione 21H2 per x64"){Product=cu.Product};
   Func<SimOffer,Patch> scan=offer=>{
    agent.Offers.Clear();agent.Offers.Add(offer);
    return PM.Scan(new Log(null),new Dictionary<string,object>(),agent).Single();
   };
   Assert(scan(net).Allowed,"O2 • .NET Framework italiano e prodotto Server 2022");
   net.Title="Cumulative Update for .NET Framework 3.5, 4.8 and 4.8.1 for Microsoft server operating system version 21H2 for x64";
   Assert(scan(net).Allowed,"O2 • .NET Framework inglese 21H2");
   net.Title=net.Title.Replace("x64","arm64");
   Assert(!scan(net).Allowed,"O2 • .NET per altra architettura");
   net.Title="Cumulative Update for .NET Framework 4.8 for Windows Server 2019";
   Assert(!scan(net).Allowed,"O2 • .NET per altro server");
   net.Title="Cumulative Update for .NET 9 for Windows Server 2022";
   Assert(!scan(net).Allowed,"O2 • nessuna estensione a .NET moderno");
   cu.Product="Windows 10";
   Assert(!scan(cu).Allowed&&scan(cu).Reason.Contains("Prodotto"),"O3 • prodotto discordante");
   cu.Product=null;
   Assert(!scan(cu).Allowed&&scan(cu).Reason.Contains("verificare"),"O3 • prodotto non leggibile");
   agent.Host.Build=17763;
   var server=new SimOffer(33,"100","Windows Server 2019");
   Assert(scan(server).Allowed,"O3 • offerta server");
   var sql=new SimOffer(34,"100","Security Update SQL Server 2019");
   Assert(scan(sql).Group=="SQL"&&scan(sql).Allowed,"O3 • SQL separato");
   foreach(string bad in new[]{"Preview","driver","Feature update","firmware","Exchange","SharePoint","anteprima","Office","Visual C++"}){
    server.Title="Windows Server "+bad;
    Assert(!scan(server).Allowed&&scan(server).Reason.Contains(bad),"O3 • filtro "+bad);
   }
   var tool=new SimOffer(35,"890830","Windows Malicious Software Removal Tool x64 v5.148");
   tool.ClassificationId="e6cf1350-c01b-414d-a61f-263d14d133b4";
   tool.Manual=true;
   Assert(scan(tool).Reason=="Solo consultazione (+1)","O4 • facoltativo e titolo da verificare");
   tool.Manual=false;tool.Input=true;
   Assert(scan(tool).Reason.Contains("interazione"),"O4 • nessun prompt SYSTEM");
   tool.Input=false;tool.AutoSelectOnWebSites=false;
   Assert(scan(tool).Reason.Contains("Non assegnato"),"O4 • assegnazione negativa");
   tool.AutoSelectOnWebSites=true;tool.ClassificationId="28bc880e-0592-4cbf-8f95-c79b17911d5f";
   Assert(scan(tool).Reason.Contains("Classificazione non ammessa"),"O4 • categoria non ammessa");
   tool.Manual=true;tool.Input=true;tool.AutoSelectOnWebSites=false;
   var denied=scan(tool);
   var all=new[]{"Classificazione non ammessa","Solo consultazione","Richiede interazione","Non assegnato","AutoSelectOnWebSites = False","IsMandatory = False","CanRequestUserInput = True","BrowseOnly = True"};
   string journal="";
   PM.Scan(new Log(null){Echo=line=>journal+=line},new Dictionary<string,object>(),agent);
   Assert(!denied.Allowed&&all.All(denied.Details.Contains)&&all.All(journal.Contains),"O4 • cause simultanee nei dettagli e nel registro");
   server.Title="Windows Server";server.AutoSelectOnWebSites=false;server.IsMandatory=true;
   Assert(scan(server).Allowed,"O5 • IsMandatory prevale");
   server.Denied=true;
   Assert(!scan(server).Allowed&&scan(server).Details.Contains("80070005"),"O5 • lettura negata");
   server.Denied=false;server.Manual=null;
   Assert(!scan(server).Allowed&&scan(server).Details.Contains("BrowseOnly assente"),"O5 • dato assente");
   server.Manual=false;server.EulaAccepted=false;
   Assert(!scan(server).Allowed,"O5 • EULA mancante");
   server.EulaText="Testo da confermare";
   Assert(scan(server).Allowed&&scan(server).License==PM.Digest(server.EulaText)&&!server.EulaAccepted,"O5 • consenso da raccogliere");
  }
 }
}
