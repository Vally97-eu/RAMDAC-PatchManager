using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Ramdac {
public partial class Dashboard {
 static readonly Dictionary<string,string> sectionNames06=new Dictionary<string,string>{
  {"server","Server"},{"windows","Windows"},{"apps","Applicazioni"},{"plan","Piano"},
  {"archive","Archivio"},{"history","Cronologia"},{"log","Registro"},{"wu","Storico WU"},{"catalog","Catalogo"}
 };
 readonly Dictionary<string,Panel> sectionBody06=new Dictionary<string,Panel>();
 readonly FlowLayoutPanel return06=Bar();
 string current06="",before06="";
 Control lastFocus06,callerFocus06;
 Point scroll06;
 internal bool HasSection06(string id){return sectionBody06.ContainsKey(id);}
 Panel SectionPanel06(string id){
  var pg=new Panel{Name=id,Text=sectionNames06[id],AccessibleName=sectionNames06[id],
   Visible=false,Dock=DockStyle.Fill,BackColor=Color.White};
  sectionBody06.Add(id,pg);tabs.Controls.Add(pg);return pg;
 }
 void InitSections06(){
  if(demo06)DemoSections06();
  sections06=Select06("Sezioni della guida",new[]{"Torna alla guida"}.Concat(sectionNames06.Values).ToArray());
  sections06.Width=Font.Height*9;
  sections06.SelectionChangeCommitted+=(s,e)=>CommitSection06();
  top06.Controls.Add(FieldCaption("&Sezioni"));top06.Controls.Add(sections06);
  return06.Dock=DockStyle.Bottom;return06.Visible=false;return06.Padding=new Padding(3);
  ButtonFor(return06,"&Torna alla guida",ReturnGuide06).Name="resume";
  ButtonFor(return06,"&Catalogo",()=>OpenSection06("catalog")).Name="catalog";
  ButtonFor(return06,"&Archivio",()=>OpenSection06("archive")).Name="archive";
  ButtonFor(return06,"&Registro",()=>OpenSection06("log")).Name="log";
  ButtonFor(return06,"Storico &WU",()=>OpenSection06("wu")).Name="wu";
  guide06.Controls.Add(tabs);guide06.Controls.Add(return06);
 }
 void CommitSection06(){
  if(sections06.SelectedIndex<=0)ReturnGuide06();
  else OpenSection06(sectionNames06.Single(x=>x.Value==(string)sections06.SelectedItem).Key);
 }
 bool Blocked06(){
  if(!busy)return false;
  sections06.SelectedItem=section06?sectionNames06[current06]:sections06.Items[0];
  status.Text="Attendi la fine dell’operazione in corso prima di cambiare pagina.";
  return true;
 }
 void OpenSection06(string id){
  if(Blocked06())return;
  var page=sectionBody06[id];
  if(!section06){
   callerFocus06=lastFocus06;before06=Context06();
   scroll06=content06.AutoScrollPosition;
   content06.Visible=foot06.Visible=false;
  }else sectionBody06[current06].Visible=false;
  current06=id;section06=true;
  sections06.SelectedItem=sectionNames06[id];
  return06.Controls["catalog"].Visible=id=="archive";
  return06.Controls["archive"].Visible=id=="catalog"||id=="apps";
  return06.Controls["log"].Visible=id=="history"||id=="server";
  return06.Controls["wu"].Visible=id=="windows"||id=="history";
  return06.Visible=tabs.Visible=page.Visible=true;
  Arrange06();
  if(!page.SelectNextControl(null,true,true,true,true))return06.Controls["resume"].Focus();
 }
 void CloseSection06(){
  sectionBody06[current06].Visible=false;
  section06=tabs.Visible=return06.Visible=false;
  content06.Visible=foot06.Visible=true;sections06.SelectedIndex=0;
 }
 string Context06(){
  // I filtri e la sola consultazione non modificano il piano.
  return PM.Json(new object[]{Signature06(),backupResult,preferences,draft06.Windows,draft06.Apps,
   patches.Items.Cast<ListViewItem>().Select(i=>new {i.Checked,i.Tag}),offers,inventory});
 }
 void ReturnGuide06(){
  if(Blocked06()||!section06)return;
  bool changed=before06!=Context06();
  CloseSection06();
  if(changed){
   draft06.Invalidate();
   status.Text="Dati modificati. Controlla la selezione e ripeti la verifica del piano.";
   Navigate06(draft06.Step>=3&&draft06.Step<=6?3:draft06.Step);
   return;
  }
  Arrange06();
  if(callerFocus06==null||callerFocus06.IsDisposed||!callerFocus06.Focus())guide06.SelectNextControl(null,true,true,true,true);
  content06.AutoScrollPosition=new Point(-scroll06.X,-scroll06.Y);
 }
 bool AllowReset06(bool windows,bool software){
  if(!(windows&&(patches.CheckedItems.Count>0||draft06.Updates.Count>0)||software&&picked.Count>0))return true;
  return Ask("Questa operazione azzera le selezioni "+(windows&&software?"Windows e applicazioni":windows?"Windows":"delle applicazioni")+". Continuare?");
 }
 void DemoSections06(){
  var examples=new Dictionary<string,string>{
   {"server","DEMO-01 · Profilo di prova · Acronis, copia recente. Intervento alle 22."},
   {"windows","Aggiornamento cumulativo · disponibile. SQL escluso."},
   {"apps","Editor di prova · installata 1.0, disponibile 1.1 x64."},
   {"plan","Piano dimostrativo · finestra 22–01. Nessun riavvio autorizzato."},
   {"archive","D · 200 GB liberi. Editor di prova 1.1 · copia verificata."},
   {"history","Sessione di prova · completata. Un aggiornamento applicato."},
   {"log","22:00 · Avvio simulato\r\n22:12 · Verifica completata."},
   {"wu","Aggiornamento cumulativo · installato nella sessione di prova."},
   {"catalog","Editor di prova 1.1 x64 · profilo compatibile."}
  };
  foreach(var entry in examples){
   var panel=SectionPanel06(entry.Key);
   var sample=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,
    BackColor=Color.White,Text="SIMULAZIONE · "+sectionNames06[entry.Key]+"\r\n\r\n"+entry.Value};
   panel.Controls.Add(sample);
   if(entry.Key=="catalog")ButtonFor(panel,"Simula aggiunta all’archivio",()=>OpenSection06("archive")).Dock=DockStyle.Bottom;
   if(entry.Key=="archive")ButtonFor(panel,"Simula verifica della copia",()=>sample.Text+="\r\nIntegrità verificata · dati fittizi.").Dock=DockStyle.Bottom;
   if(entry.Key=="server")ButtonFor(panel,"Simula annullamento intervento",()=>sample.Text="DEMO-01 · Intervento annullato nella simulazione.").Dock=DockStyle.Bottom;
  }
 }
}
}
