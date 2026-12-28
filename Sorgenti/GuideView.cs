using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace Ramdac {
public partial class Dashboard {
 readonly GuideDraft draft06=new GuideDraft();
 readonly Panel guide06=new Panel{Dock=DockStyle.Fill,BackColor=Color.White};
 readonly Panel content06=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(8)};
 readonly FlowLayoutPanel rail06=new FlowLayoutPanel{Dock=DockStyle.Left,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=Color.FromArgb(230,239,244)};
 readonly Label phase06=new Label{Dock=DockStyle.Top,BackColor=Navy,ForeColor=Color.White,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(10,0,0,0)};
 readonly ComboBox view06=Select06("Vista",View06.Names);
 readonly FlowLayoutPanel top06=Bar(),foot06=Bar();
 readonly string[] stages06={"Attività","Inventario","Ricerca","Selezione","Orario","Verifiche","Riepilogo","Esecuzione","Esito"};
 View06 preference06;
 bool demo06,section06;
 internal bool testWindow06;
 ComboBox sections06;
 static ComboBox Select06(string name,string[] values){
  var box=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=name,Width=132};
  box.Items.AddRange(values);box.SelectedIndex=0;
  return box;
 }
 void InitGuide06(bool demo,string path){
  demo06=demo;
  Action sync=()=>{
   draft06.Start=MinuteTime(start);draft06.Restart=MinuteTime(reboot);draft06.End=MinuteTime(end);
   draft06.Reboot=restart.Checked;draft06.Backup=backup.Checked;draft06.Invalidate();
  };
  sync();
  foreach(var time in new[]{start,reboot,end})time.ValueChanged+=(s,e)=>sync();
  foreach(var flag in new[]{backup,restart,good,hvAllow,dcAllow,early05,rdp,offline})flag.CheckedChanged+=(s,e)=>sync();
  preference06=new View06(path);
  Text="Ramdac Patch Manager "+Release.Name+"   /   "+Machine06;
  view06.SelectedIndex=preference06.Index;
  top06.Padding=new Padding(3);top06.TabIndex=0;guide06.TabIndex=1;tabs.TabIndex=2;
  ButtonFor(top06,"&Attività",()=>Navigate06(0)).Name="home";
  ButtonFor(top06,"&Guida",()=>{if(section06)ReturnGuide06();else guide06.SelectNextControl(null,true,true,true,true);}).Name="guide";
  InitSections06();
  top06.Controls.Add(FieldCaption("&Vista"));top06.Controls.Add(view06);
  top06.Controls.Add(FieldCaption(demo?"SIMULAZIONE":"Ctrl+D · dettagli"));
  view06.SelectedIndexChanged+=(s,e)=>{
   string note=preference06.Set(view06.SelectedIndex);
   Arrange06();
   if(note!="")Info(note);
  };
  foot06.Dock=DockStyle.Bottom;foot06.Padding=new Padding(3);
  content06.TabIndex=0;foot06.TabIndex=1;
  guide06.Controls.Add(content06);guide06.Controls.Add(foot06);
  guide06.Controls.Add(rail06);guide06.Controls.Add(phase06);
  Controls.Add(guide06);Controls.SetChildIndex(guide06,0);
  Controls.Add(top06);
  Resize+=(s,e)=>Arrange06();
  Shown+=(s,e)=>Arrange06();
  content06.Resize+=(s,e)=>FitContent06();
  FormClosed+=(s,e)=>{reading06++;};
  Navigate06(0);
 }
 string Machine06 {get{return demo06||PM.Testing?"SIMULAZIONE · DEMO-01":Environment.MachineName;}}
 void Arrange06(){
  if(preference06==null||WindowState==FormWindowState.Minimized)return;
  float dpi;
  using(var g=CreateGraphics())dpi=g.DpiX;
  bool standard=preference06.Standard(ClientSize.Width,ClientSize.Height,dpi);
  standardHome06=standard;scale06=dpi/96f;
  int unit=Font.Height;
  bool side=standard&&ClientSize.Width>=unit*40&&ClientSize.Height>=unit*20;
  rail06.Visible=side;rail06.Width=unit*9;
  phase06.Height=unit+16;
  phase06.Text=Machine06+"   /   "+(section06?sectionNames06[current06]:draft06.Step==0?"Attività":draft06.Step+" di 8 · "+stages06[draft06.Step])+"   /   "+(standard?"Standard":"Compatta");
  FitContent06();
 }
 protected override void WndProc(ref Message message){
  base.WndProc(ref message);
  const int displayChange=0x007e,settingsChange=0x001a,dpiChange=0x02e0;
  if((message.Msg==displayChange||message.Msg==settingsChange||message.Msg==dpiChange)&&Visible&&WindowState==FormWindowState.Normal){
   var area=Screen.FromControl(this).WorkingArea;
   if(!area.Contains(Bounds))Layout06.Fit(this,area);
   Arrange06();
  }
 }
 bool fitting06;
 void FitContent06(){
  if(fitting06||content06.ClientSize.Width<80)return;
  fitting06=true;
  try{
   int width=content06.ClientSize.Width-24-SystemInformation.VerticalScrollBarWidth;
   if(draft06.Step==0)FitHome06();
   else foreach(Control c in content06.Controls){
    if(c is CheckBox){
     int textWidth=Math.Max(1,width-c.Padding.Horizontal-2*c.Font.Height);
     c.Height=TextRenderer.MeasureText(c.Text,c.Font,new Size(textWidth,Int32.MaxValue),
      TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl).Height+c.Padding.Vertical+4;
    }else if(c is Label)c.MaximumSize=new Size(width,0);
    else if(c is Button)c.Width=width;
   }
   if(content06.ContainsFocus){
    var focused=content06.Controls.Cast<Control>().FirstOrDefault(c=>c.ContainsFocus);
    if(focused!=null)content06.ScrollControlIntoView(focused);
   }
  }finally{fitting06=false;}
 }
 static void Clear06(Control parent){
  while(parent.Controls.Count!=0)parent.Controls[0].Dispose();
 }
 void Navigate06(int step){
  if(Blocked06())return;
  if(section06)CloseSection06();
  if(step!=6)draft06.Invalidate();
  section06=false;tabs.Visible=false;guide06.Visible=true;
  if(sections06!=null)sections06.SelectedIndex=0;
  draft06.Step=step;
  guide06.SuspendLayout();content06.SuspendLayout();
  try{
   Clear06(content06);Clear06(foot06);Clear06(rail06);
   content06.AutoScrollPosition=Point.Empty;
   for(int i=0;i<stages06.Length;i++)rail06.Controls.Add(new Label{
    Text=(i==step?"▶ ":"  ")+i+"  "+stages06[i],ForeColor=i==step?Teal:Navy,
    AutoSize=true,Margin=new Padding(5,6,0,5)});
   Pages06(step);
   foreach(Control c in content06.Controls.Cast<Control>().Concat(foot06.Controls.Cast<Control>()))
    c.Enter+=(sender,args)=>lastFocus06=(Control)sender;
   // DockStyle.Top usa l’ordine inverso dello z-order.
   for(int i=0;i<content06.Controls.Count;i++)content06.Controls[i].TabIndex=i;
   var rows=content06.Controls.Cast<Control>().ToArray();
   foreach(Control c in rows)c.BringToFront();
   Arrange06();
  }finally{content06.ResumeLayout(true);guide06.ResumeLayout(true);}
  FitContent06();
  content06.AutoScrollPosition=Point.Empty;
  if(Visible)guide06.SelectNextControl(null,true,true,true,true);
 }
 Label Note06(string text){
  var label=new Label{AutoSize=true,Dock=DockStyle.Top,Padding=new Padding(6,5,4,6),UseMnemonic=false,ForeColor=Navy,Text=text};
  content06.Controls.Add(label);
  return label;
 }
 Button Action06(string name,string label,Action action,bool footer=false){
  var button=ButtonFor(footer?(Control)foot06:content06,label,action);
  button.Name=name;button.AccessibleDescription=label;
  if(!footer){button.Dock=DockStyle.Top;button.Height=Font.Height+22;button.AutoSize=false;
   button.BackColor=Color.FromArgb(235,244,249);button.ForeColor=Navy;button.TextAlign=ContentAlignment.MiddleLeft;
   button.FlatAppearance.BorderSize=1;button.FlatAppearance.BorderColor=Color.White;}
  return button;
 }
 CheckBox Option06(string text,bool value,Action<bool> changed){
  var box=new CheckBox{Text=text,Checked=value,AutoSize=false,Dock=DockStyle.Top,Padding=new Padding(5),UseMnemonic=false};
  box.CheckedChanged+=(s,e)=>{draft06.Invalidate();changed(box.Checked);};
  content06.Controls.Add(box);return box;
 }
}
}
