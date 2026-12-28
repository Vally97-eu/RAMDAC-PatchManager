using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Ramdac {
public class Layout06:Form {
 internal static void Fit(Form form,Rectangle area){
  var bounds=Dashboard.FitBounds(area,form.Size);
  form.MinimumSize=new Size(Math.Min(500,bounds.Width),Math.Min(380,bounds.Height));
  form.Bounds=bounds;
 }
 protected override void OnLoad(EventArgs e){
  base.OnLoad(e);
  Fit(this,Screen.FromControl(Owner??this).WorkingArea);
  foreach(var label in Controls.OfType<Label>().Where(c=>c.Dock==DockStyle.Top)){
   label.UseMnemonic=false;
   EventHandler measure=(s,a)=>label.Height=label.GetPreferredSize(new Size(ClientSize.Width,0)).Height+4;
   label.TextChanged+=measure;ClientSizeChanged+=measure;measure(this,e);
  }
  foreach(var panel in Controls.OfType<FlowLayoutPanel>().Where(c=>c.Dock==DockStyle.Fill&&c.FlowDirection==FlowDirection.TopDown)){
   panel.AutoScroll=true;panel.WrapContents=false;
   panel.SizeChanged+=(s,a)=>FitFields(panel);
   FitFields(panel);
  }
 }
 static void FitFields(FlowLayoutPanel panel){
  panel.SuspendLayout();
  try{
   foreach(Control field in panel.Controls){
    int width=Math.Max(1,panel.ClientSize.Width-panel.Padding.Horizontal-field.Margin.Horizontal-SystemInformation.VerticalScrollBarWidth);
    if(field is Label){
     field.MaximumSize=new Size(width,0);field.AutoSize=true;
    }else if(field is TextBox){
     var text=(TextBox)field;
     text.Width=width;
     if(text.Multiline)text.Height=3*text.Font.Height+8;
    }
   }
  }finally{panel.ResumeLayout(true);}
  // FlowLayoutPanel ricalcola la barra di scorrimento solo dopo avere distribuito i campi.
  panel.PerformLayout();
 }
 internal static TextBox HashInput(){
  return new TextBox{Multiline=true,WordWrap=true,ScrollBars=ScrollBars.Vertical,AccessibleName="Impronta SHA-256"};
 }
 internal static Layout06 Confirmation(Font font,string title,string text,string label){
  var f=new Layout06{Size=new Size(820,525),StartPosition=FormStartPosition.CenterParent,Text=title,Font=font};
  var bar=Dashboard.Bar();bar.Dock=DockStyle.Bottom;
  f.CancelButton=Dashboard.ButtonFor(bar,"Chiudi",f.Close);
  if(label!="")Dashboard.ButtonFor(bar,label,()=>{f.DialogResult=DialogResult.OK;f.Close();});
  f.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,Text=text,
   ScrollBars=ScrollBars.Vertical,BackColor=Color.White,AccessibleName=title});
  f.Controls.Add(bar);
  f.Shown+=(s,e)=>f.Controls.OfType<TextBox>().Single().Select(0,0);
  return f;
 }
 protected override void WndProc(ref Message message){
  const int DisplayChange=0x007e,SettingsChange=0x001a;
  base.WndProc(ref message);
  if((message.Msg==DisplayChange||message.Msg==SettingsChange)&&Visible&&WindowState==FormWindowState.Normal){
   var area=Screen.FromControl(this).WorkingArea;
   if(!area.Contains(Bounds))Fit(this,area);
  }
 }
 internal static string RowDetails(ListViewItem row){
  var patch=row.Tag as Patch;
  if(patch!=null&&!String.IsNullOrEmpty(patch.Details))return patch.Details;
  return String.Join("\r\n\r\n",row.ListView.Columns.Cast<ColumnHeader>().Select(c=>
   RowOrder.Clean(c.Text)+": "+(c.Index<row.SubItems.Count?row.SubItems[c.Index].Text:"")));
 }
 internal static void ShowDetails(ListView grid){
  if(grid.SelectedItems.Count!=1)return;
  using(var dialog=Confirmation(grid.Font,"Dettagli della riga",RowDetails(grid.SelectedItems[0]),""))
   dialog.ShowDialog(grid.FindForm());
 }
 internal static void AdaptGrid(ListView grid){
  var weights=grid.Columns.Cast<ColumnHeader>().Select(c=>c.Width).ToArray();
  int total=weights.Sum();
  if(total==0)return;
  bool resizing=false;
  EventHandler adjust=(s,e)=>{
   if(resizing||!grid.IsHandleCreated)return;
   // Riserva la barra verticale anche prima di caricare l'inventario.
   int space=grid.Width-SystemInformation.VerticalScrollBarWidth-4;
   if(space<weights.Length)return;
   resizing=true;
   try{
    int previous=0,sum=0;
    for(int i=0;i<weights.Length;i++){
     sum+=weights[i];
     int edge=space*sum/total;
     if(grid.Columns[i].Width!=edge-previous)grid.Columns[i].Width=edge-previous;
     previous=edge;
    }
   }finally{resizing=false;}
  };
  grid.HandleCreated+=adjust;grid.Resize+=adjust;
  var menu=new ContextMenuStrip();
  menu.Items.Add(new ToolStripMenuItem("Dettagli della riga",null,(s,e)=>ShowDetails(grid),Keys.Control|Keys.D));
  grid.ContextMenuStrip=menu;
  grid.AccessibleDescription="Seleziona una riga e premi Ctrl+D per leggere tutte le colonne.";
  grid.Disposed+=(s,e)=>menu.Dispose();
 }
}
}
