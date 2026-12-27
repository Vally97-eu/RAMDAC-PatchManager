using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace Ramdac {
public static partial class Tests {
 static void GuideTests(){
  using(var f=new Dashboard(true,true))f.TestGuide06(Assert);
  using(var f=new Dashboard())f.TestSections06(Assert);
  var path=Path.Combine(PM.Root,"Vista.txt");
  var mode=new View06(path);
  Assert(mode.Index==0&&!mode.Standard(910,540,96),"U05 fascia iniziale compatta");
  Assert(mode.Standard(940,560,96)&&mode.Standard(910,540,96),"U05 entrata e permanenza in Standard");
  Assert(!mode.Standard(879,540,96)&&!mode.Standard(910,540,96),"U05 rientro e permanenza in Compatta");
  Assert(mode.Standard(1024,628,96)&&!mode.Standard(1024,509,96),"U05 limite verticale");
  Assert(mode.Standard(1410,840,144)&&!mode.Standard(1000,575,120),"U05 unità logiche 150 e 125 per cento");
  Assert(mode.Set(2)==""&&new View06(path).Index==2&&mode.Standard(800,460,96),"U06 Standard manuale e riapertura");
  mode.Set(0);
  Assert(!mode.Standard(910,540,96),"U06 auto ricalcolata in scelta manuale");
  mode.Set(1);
  Assert(!mode.Standard(1024,628,96)&&new View06(path).Index==1,"U06 Compatta prevale");
  File.WriteAllText(path,"piano");
  Assert(new View06(path).Index==0,"U06 valore corrotto");
  var denied=new View06(PM.Root);
  Assert(denied.Set(2)!=""&&denied.Index==2,"U06 scrittura negata simulata con directory");
  var draft=new GuideDraft();
  Assert(!draft.Take("x"),"U08 nessun invio senza verifica");
  draft.Check("22");
  Assert(!draft.Take("23")&&!draft.Take("22"),"U08 orario cambiato invalida la verifica");
  draft.Check("22");
  Assert(draft.Take("22")&&!draft.Take("22"),"U08 conferma utilizzabile una sola volta");
 }
}

public partial class Dashboard {
 internal void TestSections06(Action<bool,string> check){
  PM.Check(PM.Testing&&!demo06,"Solo prova isolata");
  testWindow06=true;ShowInTaskbar=false;Opacity=0;Show();ClientSize=new System.Drawing.Size(800,460);
  check(!Inside(this).OfType<TabControl>().Any()&&guides.Count==9,"N1 area interna senza barra schede");
  var home=content06.Controls["local"];
  home.Focus();
  Action commit=()=>typeof(ComboBox).GetMethod("OnSelectionChangeCommitted",
   System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(sections06,new object[]{EventArgs.Empty});
  foreach(var g in guides){
   sections06.SelectedItem=g.Page.Text;
   commit();
   check(g.Page.Visible&&tabs.Visible&&guide06.Visible&&sections06.SelectedItem.ToString()==g.Page.Text&&top06.Visible,"U03 N1 destinazione · "+g.Page.Name);
   sections06.SelectedIndex=0;commit();
   check(!section06&&home.Focused&&content06.Controls["local"]==home,"N1 ritorno alla stessa attività · "+g.Page.Name);
   sections06.SelectedItem=g.Page.Text;commit();
   check(ProcessMnemonic('g')&&home.Focused&&!tabs.Visible,"N1 tasto di accesso Guida · "+g.Page.Name);
   OpenSection06(g.Page.Name);
   ((Button)return06.Controls["resume"]).PerformClick();
   check(home.Focused&&!tabs.Visible,"N1 ritorno esplicito · "+g.Page.Name);
  }
  OpenSection06("server");busy=true;sections06.SelectedIndex=0;commit();busy=false;
  check(section06&&sections06.SelectedItem.ToString()=="Server"&&status.Text.Contains("Attendi"),"N2 cambio bloccato spiegato e destinazione ripristinata");
  ReturnGuide06();
  foreach(string key in new[]{"local","prepare","offline","scheduled","history"}){
   var control=content06.Controls[key];
   check(control.CanSelect&&control.TabStop&&control.Focus(),"U03 focus attività · "+key);
  }
  top06.Controls["home"].Focus();
  var visited=new System.Collections.Generic.HashSet<string>();
  for(int n=0;n<32;n++){
   SelectNextControl(ActiveControl,true,true,true,true);
   foreach(Button b in content06.Controls.OfType<Button>())if(b.Focused)visited.Add(b.Name);
  }
  check(visited.Count==5,"U03 tabulazione completa sulle cinque attività");
  Navigate06(2);
  using(var gate=new System.Threading.ManualResetEventSlim()){
   int calls=0;
   RunJob(()=>{System.Threading.Interlocked.Increment(ref calls);gate.Wait(5000);},()=>SourceStatus06(true,"nessun aggiornamento"));
   ClientSize=new System.Drawing.Size(1024,628);ClientSize=new System.Drawing.Size(800,460);
   check(busy&&draft06.Step==2&&view06.CanSelect,"U05 guida ridimensionata durante una ricerca simulata sospesa");
   gate.Set();
   var wait=System.Diagnostics.Stopwatch.StartNew();
   while(busy&&wait.ElapsedMilliseconds<5000){Application.DoEvents();System.Threading.Thread.Sleep(5);}
   check(!busy&&calls==1&&windowsText06.Text.Contains("nessun aggiornamento"),"U05 singola risposta senza seconda richiesta");
  }
  Navigate06(7);
  var pending=new Plan{Id=PM.NewId(),State="Pianificata",Deferred=true};
  Directory.CreateDirectory(PM.Folder(pending.Id));
  ShowSession06(pending);Application.DoEvents();
  check(draft06.Step==7&&sessionText06.Text.Contains("Pianificata"),"U09 piano pendente senza avanzamento fittizio");
  pending.State="In esecuzione";ShowSession06(pending);
  check(sessionText06.Text.Contains("In esecuzione"),"U09 aggiornamento della fase corrente");
  pending.State="Completata";PM.Put(PM.StateFile(pending,"finita"),pending.State);
  ShowSession06(pending);Application.DoEvents();
  check(draft06.Step==8&&sessionText06.Text.Contains("Verifica incompleta"),"U09 chiusura senza registri, nessun falso successo");
  var item=Row(patches,new Patch{Allowed=true,Name="Esempio"}, "Esempio");
  item.Checked=true;
  BeginArchive06(()=>false);
  check(item.Checked&&!offline.Checked&&draft06.Step==8,"N2 annulla passaggio senza perdita delle spunte");
  BeginArchive06(()=>true);
  check(!item.Checked&&patches.Items.Count==0&&offline.Checked&&draft06.Step==2,"U07 archivio separato dalle selezioni Windows precedenti");
  offline.Checked=false;
  Navigate06(0);
  check(!section06&&guide06.Visible&&draft06.Step==0,"U03 ritorno alla guida");
 }
 internal void TestGuide06(Action<bool,string> check){
  PM.Check(PM.Testing&&demo06,"Solo anteprima sintetica.");
  testWindow06=true;ShowInTaskbar=false;Opacity=0;Show();
  check(Text.StartsWith("Ramdac Patch Manager "+Release.Name)&&Text.Contains("SIMULAZIONE"),"R1 titolo di anteprima e versione");
  Action<string> click=id=>{
   var button=(content06.Controls[id]??foot06.Controls[id]) as Button;
   PM.Check(button!=null&&button.CanSelect,"Comando mancante o disabilitato "+id);
   button.PerformClick();
  };
  Action next=()=>click("next");
  Action<int,int> size=(w,h)=>{
   ClientSize=new System.Drawing.Size(w,h);
   PerformLayout();
   check(content06.Height>60&&!content06.HorizontalScroll.Visible&&view06.CanSelect&&
    ClientRectangle.Contains(top06.Bounds)&&guide06.ClientRectangle.Contains(foot06.Bounds),
    "U04 area client "+ClientSize+" fase "+draft06.Step+" · contenuto "+content06.ClientSize);
  };
  check(guides.Count==0&&!ready&&sections06.Items.Count==10&&overview06.Summary.Contains("DEMO-01"),"U10 anteprima senza schede operative né inizializzazione privilegiata");
  foreach(var id in sectionNames06.Keys){
   OpenSection06(id);
   check(tabs.Visible&&guides.Count==0&&sectionBody06[id].Visible,"N1 anteprima sintetica · "+id);
   ReturnGuide06();
  }
  size(800,460);size(1024,628);
  view06.SelectedIndex=1;
  check(!rail06.Visible,"U06 Compatta prevale sullo spazio ampio");
  var local=content06.Controls["local"];
  var prepare=content06.Controls["prepare"];
  var offlineCard=content06.Controls["offline"];
  foreach(int w in new[]{1024,800,680,679,510,800}){
   size(w,w==1024?628:460);
   check(local==content06.Controls["local"]&&local.Bottom<=prepare.Top&&
    (w>=680?prepare.Top==offlineCard.Top&&prepare.Right<offlineCard.Left&&local.Right==offlineCard.Right:
    prepare.Left==offlineCard.Left&&prepare.Bottom<offlineCard.Top),"N3 N4 griglia e colonna a "+w);
  }
  view06.SelectedIndex=2;
  size(800,460);
  check(rail06.Visible&&prepare.Bottom<offlineCard.Top,"N3 Standard a 800 con percorso e lista");
  size(1024,628);
  check(rail06.Visible&&prepare.Bottom<offlineCard.Top,"N3 Standard a 1024 con percorso e lista");
  view06.SelectedIndex=2;
  size(510,360);
  check(!rail06.Visible&&phase06.Text.Contains("Standard")&&view06.SelectedIndex==2,"U06 percorso sopra la guida senza perdita della preferenza");
  view06.SelectedIndex=0;
  click("local");
  var details=content06.Controls.OfType<CheckBox>().Single();
  details.Checked=true;details.Focus();size(800,460);size(1024,628);
  check(details.Checked&&details.Focused&&inventoryText06.Text.Contains("200 GB"),"U05 focus e dettagli dopo due cambi");
  next();
  click("localapps");simulatedFailure06=true;click("wu");
  check(draft06.Windows.Contains("fallita")&&draft06.Apps.Contains("archivio")&&offers.Count==1,"U07 errore Windows isolato e archivio disponibile");
  simulatedFailure06=false;click("wu");
  var prior=samples06.First();
  size(800,460);size(1024,628);
  check(prior==samples06.First(),"U05 nessuna nuova ricerca");
  next();
  size(800,460);size(1024,628);
  var options=content06.Controls.OfType<CheckBox>().ToList();
  check(options.Count==2&&!options.Any(c=>c.Text.Contains("SQL")),"U07 SQL escluso senza selezione implicita");
  RejectEmpty06(check);
  foreach(var option in options)option.Checked=true;
  next();
  click("back");
  check(content06.Controls.OfType<CheckBox>().All(c=>c.Checked),"U08 selezione conservata tornando indietro");
  next();
  content06.Controls.OfType<CheckBox>().Single(c=>c.Text.StartsWith("Pianifica")).Checked=true;
  content06.Controls.OfType<CheckBox>().Single(c=>c.Text.StartsWith("Autorizzo")).Checked=true;
  content06.Controls.OfType<CheckBox>().Single(c=>c.Text==backup.Text).Checked=true;
  size(800,460);size(1024,628);
  next();size(800,460);size(1024,628);next();size(800,460);size(1024,628);
  check(checkedSummary06.Contains("RDP")&&checkedSummary06.Contains("Editor")&&submissions06==0,"U08 riepilogo prima del consenso");
  var chosen=picked.Single();
  AfterReview06(false,new System.Collections.Generic.List<App>());
  check(picked.Contains(chosen)&&offers.ContainsKey(chosen.Code),"N2 chiusura senza salvataggio conserva spunta e offerta");
  var approve=foot06.Controls["approve"];
  approve.Focus();OpenSection06("plan");ReturnGuide06();
  check(draft06.Step==6&&approve.Focused&&approve==foot06.Controls["approve"],"N2 consultazione conserva conferma e focus");
  OpenSection06("plan");start.Value=start.Value.AddMinutes(1);ReturnGuide06();
  check(draft06.Step==3&&!draft06.Take(Signature06()),"N2 modifica sostanziale obbliga a nuova verifica");
  next();next();next();
  click("back");click("back");
  check(submissions06==0,"U08 rinuncia senza invio");
  start.Value=start.Value.AddMinutes(1);
  next();next();click("back");next();click("approve");
  size(800,460);size(1024,628);
  check(submissions06==1&&draft06.Step==7&&foot06.Controls["approve"]==null,"U08 invio unico");
  click("reconnect");
  check(simulatedPending06&&submissions06==1,"U09 rientro senza rilancio");
  size(800,460);size(1024,628);click("verify");
  check(!simulatedPending06&&session06.Contains("Completata")&&submissions06==1,"U09 verifica con esito alpha.1");
 }
 void RejectEmpty06(Action<bool,string> check){
  bool rejected=false;
  try{CheckDraft06();}catch(InvalidOperationException e){rejected=e.Message.Contains("vuoto");}
  check(rejected,"U07 piano vuoto rifiutato");
 }
}
}
