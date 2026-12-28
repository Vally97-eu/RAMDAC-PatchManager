using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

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
   var changed=new SimOffer(50,"500","Windows Server 2019"){EulaAccepted=false,EulaText="Test"};
   var good=new SimOffer(51,"501","Windows Server 2019");
   var extra=new SimOffer(52,"502","Windows Server 2019");
   var plan=WindowsPlan(changed,good);
   agent=new SimWindows{Offers={changed,extra,good}};
   changed.Revision="2";
   PM.InstallWindows(plan,new Log(null),agent);
   Assert(agent.Executed.SequenceEqual(new[]{good.Id})&&plan.Windows06.Items[0].Reason.Contains("revisione")&&!changed.EulaAccepted,"O6 • revisione esclusa, niente aggiunte e indice conservato");
   plan=WindowsPlan(good);
   agent.AfterDownload=()=>good.Product="Windows 10";
   PM.InstallWindows(plan,new Log(null),agent);
   Assert(agent.Installs==1&&plan.Live.Excluded==1,"O6 • controllo ripetuto dopo scaricamento");
   foreach(int build in new[]{7601,20348}){
    agent=new SimWindows{Offers={new SimOffer(60,"601","Windows Server"){Product=build==7601?"Windows Server 2008 R2":"Microsoft Server operating system-21H2"}}};
    agent.Host.Build=build;
    var map=new Dictionary<string,object>();
    Assert(PM.Scan(new Log(null),map,agent).Single().Allowed,"O7 • prima ricerca riuscita "+build);
    agent.SearchFailure=new System.Runtime.InteropServices.COMException("File non trovato (0x80070002)",unchecked((int)0x80070002));
    string error="";
    try{PM.Scan(new Log(null),map,agent);}catch(Exception e){error=PM.Err(e);}
    Assert(map.Count==0&&error.Contains("ricerca")&&error.Contains("wuauserv")&&error.Contains(agent.Host.Source)&&
     error.IndexOf("0x80070002")>=0&&error.IndexOf("0x80070002")==error.LastIndexOf("0x80070002"),"O7 • dati invalidati e diagnosi singola "+build+" • "+error);
   }
   using(var window=new Dashboard())window.TestOfferDetails(Assert,new SimOffer(61,"61","Windows Server 2019 "+String.Join(" ",Enumerable.Repeat("Aggiornamento cumulativo per Windows Server 2019 x64 con dettagli sulla revisione",3))).Selection(),sql.Selection(),denied);
  }
 }
 public partial class Dashboard {
  internal void TestOfferDetails(Action<bool,string> check,Patch good,Patch sql,Patch denied){
   PM.Check(PM.Testing&&!demo06,"Solo prova isolata");
   testWindow06=true;Opacity=0;ShowInTaskbar=false;Show();
   foreach(Patch p in new[]{good,sql,denied})Row(patches,p,p.Name,p.KB,p.Reason);
   var select=Inside(this).OfType<Button>().Single(b=>b.Text=="Seleziona patch Windows");
   OpenSection06("windows");
   select.Enabled=false;
   check(select.BackColor==System.Drawing.SystemColors.Control,"R1 • colore di sistema per pulsante disabilitato");
   select.Enabled=true;
   check(select.BackColor==KindColor(select.Text)&&select.ForeColor==System.Drawing.Color.White&&head.ForeColor==System.Drawing.Color.White,
    "R1 • contrasto testo attivo su sfondo scuro");
   select.PerformClick();
   check(patches.CheckedItems.Count==1&&patches.CheckedItems[0].Tag==good,"O6 • selezione massiva esclude SQL e offerte incerte");
   check(Layout06.RowDetails(patches.Items[0]).Contains(good.Name),"R1 • titolo completo nei dettagli");
   check(Layout06.RowDetails(patches.Items[2]).Contains("CanRequestUserInput = True"),"R1 • Ctrl+D espone ogni causa");
   ReturnGuide06();
   foreach(int w in new[]{800,1024}){
    ClientSize=new System.Drawing.Size(w,w==800?460:628);
    view06.SelectedIndex=w==800?1:2;Navigate06(3);Application.DoEvents();
    var choice=content06.Controls.OfType<CheckBox>().First(c=>c.Text.Contains(good.Name));
    check(choice.Height>2*choice.Font.Height,"R1 • titolo lungo su più righe "+w);
    var details=content06.Controls["detail2"] as Button;
    check(details!=null&&details.CanSelect&&details.TabStop&&!content06.HorizontalScroll.Visible,"R1 • dettagli da tastiera "+w);
    details.Focus();
    bool readable=false;
    BeginInvoke(new Action(()=>{
     var dialog=OwnedForms.OfType<Layout06>().Single();
     var field=dialog.Controls.OfType<TextBox>().Single();
     readable=field.Text.Contains("CanRequestUserInput = True")&&field.WordWrap&&field.ReadOnly&&field.Height>80&&dialog.Width<=w&&dialog.Height<=ClientSize.Height;
     dialog.CancelButton.PerformClick();
    }));
    details.PerformClick();
    check(readable&&draft06.Updates.Single()==good&&details.Focused,"R1 • chiudi e conserva focus e bozza "+w);
   }
  }
 }
}
