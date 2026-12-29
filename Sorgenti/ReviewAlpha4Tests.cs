using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Ramdac {
sealed partial class SimWindows { public Queue<string> Dates=new Queue<string>(); }
public static partial class Tests {
 static void R3Alpha4(){
  DefenderDates();
  TitleChecks();
  foreach(int build in new[]{7601,9200,9600}){
   var host=LegacyHost(build);
   foreach(int sku in new[]{0,7,8,10,13,17,20,21,22,23,29,33,36,37,38,50,79,80,95,96,999}){
    host.Sku=sku;
    bool supported=sku==7||sku==8||build==7601&&sku==10;
    Assert(host.Eligible==supported&&(supported||host.BlockReason!=""),"04-04 • build "+build+" SKU "+sku);
   }
  }
  Assert(WindowsOutcome.CheckDates(new DefenderSample{Updated="2026-12-27T07:13:33.0000000Z"},
   new DefenderSample{Updated="2026-12-27T08:13:33+01:00"})==WindowsOutcome.DateStatus.Ordered,"04-01 • precisione WMI e fusi equivalenti");
  Reject(()=>PM.Inspect(),"04 isolamento • ispezione reale vietata");
  Reject(()=>WindowsInventory06.Local("Win32_OperatingSystem"),"04 isolamento • WMI diretto vietato");
 }
 static void DefenderDates(){
  const string initial="2026-12-27T08:13:33+01:00",older="2026-12-26T08:13:33+01:00";
  foreach(string date in new[]{older,"2026-12-27T09:00:00+02:00","2026-12-27T07:13:33Z","2026-12-27T08:13:34+01:00","", "errore","2026-12-27T09:00:00"}){
   var offer=SignatureOffer(Goal);var plan=WindowsPlan(offer);
   var agent=SignatureMachine(offer,"1.467.198.0",Goal);agent.Dates.Enqueue(initial);agent.Dates.Enqueue(date);
   var log=new Log(PM.Folder(plan.Id));
   PM.ApplyApproved(plan,log,agent,(p,l)=>{});agent.Offers.Clear();PM.VerifyWindows(plan,log,agent,false);PM.CompleteChecks(plan);
   bool valid=date=="2026-12-27T07:13:33Z"||date=="2026-12-27T08:13:34+01:00";
   Assert(plan.Live.Ok==(valid?1:0)&&plan.Live.Checked==valid&&(plan.Live.Overall==100)==valid,"04-01 • attribuzione e progresso "+date);
   if(valid||date==""||date=="errore"||!date.Contains("+"))continue;
   for(int i=0;i<3;i++){
    if(i>0){
     plan=PM.Read<Plan>(PM.Record(plan.Id));agent.Signatures.Enqueue(Goal);
     if(i==2)plan.Windows06.Items[0].SignatureConflict=""; // piano precedente con le sole date originali
     agent.Dates.Enqueue(i==1?date:"2026-12-28T07:00:00Z");
     PM.VerifyWindows(plan,log,agent,true);PM.CompleteChecks(plan);
    }
    PM.Save(plan);
    const string reason="Data firme regressiva";
    var result=PM.ReadOutcome(plan);
    Assert(plan.Live.Uncertain==1&&!plan.Live.Checked&&plan.Live.Overall<100&&plan.Live.Ok==0&&
     PM.CompletionState(plan,log,"Completata")==Outcome.Incomplete&&agent.Installs==1,"04-01 • esito incompleto "+i);
    string summary=PM.Status05(plan);
    Assert(summary.Contains(reason)&&summary.Contains(date)&&summary.Contains(Goal)&&summary.Contains("WUA 2")&&summary.Contains("0x00000000")&&
     result.Events.Count(x=>x.Message.Contains(reason))==1&&Log.ReportHtml(plan,result).Contains(reason),"04-01 • evidenze e HTML "+i);
    using(var list=new ListView())
     Assert(Dashboard.AddHistoryRow(list,plan).SubItems[2].Text.Contains(reason),"04-01 • cronologia "+i);
    using(var dialog=PM.ResultDialog(plan))
     Assert(dialog.Controls.OfType<TextBox>().Single().Text.Contains(reason),"04-01 • finestra "+i);
    Reject(()=>PM.InstallWindows(plan,log,agent),"04-01 • rilancio vietato "+i);
   }
  }
 }
 static void TitleChecks(){
  var offer=new SimOffer(901,"5143584",""){Product="Microsoft Server operating system-21H2"};
  var m=new SimWindows{Offers={offer}};m.Host.Build=20348;
  string journal="";
  Func<string,Patch> scan=title=>{
   offer.Title=title;journal="";
   return PM.Scan(new Log(null){Echo=line=>journal+=line},new Dictionary<string,object>(),m).Single();
  };
  const string ok="Cumulative Update for Windows Server version 2022 x64";
  var good=scan(ok);
  Assert(good.Allowed&&scan("Sistema operativo server Microsoft versione 21H2 x64").Allowed,"04-02 • coerenza IT EN");
  var blocked=new List<Patch>();
  foreach(string title in new[]{"Cumulative Update for Windows Server version 2019 x64","Aggiornamento per Windows Server versione 2019 x64",
   "Microsoft server operating system version 2019","Sistema operativo Microsoft Server versione 2019",
   "Windows Server versione sconosciuta","Windows Server version 21H3","Windows Server 2022 version 2019"}){
   var p=scan(title);blocked.Add(p);
   Assert(!p.Allowed&&p.Reason.Contains("Versione"),"04-02 • esclusione "+title);
   foreach(bool late in new[]{false,true}){
    offer.Title=late?ok:title;
    var plan=WindowsPlan();plan.Updates.Add(good);
    m.AfterDownload=()=>offer.Title=title;
    PM.InstallWindows(plan,new Log(null),m);
    Assert(m.Installs==0&&plan.Live.Excluded==1,"04-02 • rivalidazione dopo download="+late+" "+title);
   }
  }
  using(var window=new Dashboard())window.CheckBlockedTitles(good,blocked,Assert);
  var multi=scan("Preview driver firmware PREVIEW Driver Windows Server 2022 x64");
  Assert(!multi.Allowed&&multi.Reason=="Escluso • Preview (+2)"&&new[]{"Preview","driver","firmware"}.All(x=>
   multi.Details.Contains("Escluso • "+x)&&journal.Contains("Escluso • "+x)),"04-03 • tre motivi distinti in dettaglio e registro");
 }
}
public partial class Dashboard {
 internal void CheckBlockedTitles(Patch good,List<Patch> blocked,Action<bool,string> check){
  PM.Check(PM.Testing,"Solo simulazione");testWindow06=true;Opacity=0;ShowInTaskbar=false;Show();OpenSection06("windows");
  foreach(var p in blocked){
   var item=Row(patches,p,p.Name,p.KB,p.Reason);item.Checked=true;
   check(!item.Checked,"04-02 • spunta singola "+p.Name);
  }
  Row(patches,good,good.Name,good.KB,good.Reason);
  Inside(this).OfType<Button>().Single(b=>b.Text=="Seleziona patch Windows").PerformClick();
  check(patches.CheckedItems.Count==1&&patches.CheckedItems[0].Tag==good,"04-02 • selezione massiva");
 }
}
}
