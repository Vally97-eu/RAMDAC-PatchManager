using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Ramdac {
public static partial class Tests {
 static void DialogCommands(Form form){
  foreach(var size in new[]{new Size(800,460),new Size(1024,628),new Size(510,360)}){
   form.ClientSize=size;
   var bar=form.Controls.OfType<FlowLayoutPanel>().Single();
   var text=form.Controls.OfType<TextBox>().Single();
   Assert(form.ClientRectangle.Contains(bar.Bounds)&&bar.Controls.Cast<Control>().All(c=>
     c.CanSelect&&c.TabStop&&bar.ClientRectangle.Contains(c.Bounds))&&
     text.Height>=text.Font.Height*2&&text.WordWrap&&text.ScrollBars==ScrollBars.Vertical,
    "U04 Pulsanti e dettagli a capo "+form.Text+" "+size);
   foreach(Label title in form.Controls.OfType<Label>())
    Assert(title.GetPreferredSize(new Size(title.Width,0)).Height<=title.Height,"U04 Testo intero a "+size);
  }
 }
 static void LayoutTests(){
  using(var host=new Form{ShowInTaskbar=false,Opacity=0})
  using(var list=Dashboard.Grid(true,"Prodotto:244","Versione portatile:169","Copie portatili:132","Cache server:125","Per questo server:250")){
   host.Controls.Add(list);
   var row=Dashboard.Row(list,null,"Pacchetto", "10.1","3","OK","Percorso lungo "+new string('x',100));
   host.Show();row.Checked=true;row.Selected=true;list.Focus();
   foreach(int width in new[]{800,1024,500,800}){
    host.ClientSize=new Size(width,460);
    Assert(list.Columns.Cast<ColumnHeader>().Sum(c=>c.Width)<=list.ClientSize.Width&&
     row.Checked&&row.Selected&&list.Focused,"U04 Griglia senza scorrimento orizzontale, spunte e focus a "+width);
   }
   row.SubItems[4].Text="Destinazione aggiornata "+new string('y',140);
   Assert(list.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Any(item=>item.ShortcutKeys==(Keys.Control|Keys.D))&&
    Layout06.RowDetails(row).Contains("Per questo server: "+row.SubItems[4].Text),"U04 Ctrl+D e valore integrale aggiornato, anche oltre la colonna");
  }
  using(var watch=new Watch05(Sample())){
   watch.ShowInTaskbar=false;watch.Opacity=0;watch.Show();
   foreach(var area in new[]{new Rectangle(-800,0,800,560),new Rectangle(0,40,1024,728)}){
    Layout06.Fit(watch,area);
    Assert(area.Contains(watch.Bounds),"U04 Monitor entro area di lavoro "+area);
   }
   DialogCommands(watch);
  }
  using(var result=PM.ResultDialog(Sample())){
   result.ShowInTaskbar=false;result.Opacity=0;result.Show();
   DialogCommands(result);
  }
  using(var confirm=Layout06.Confirmation(SystemFonts.MessageBoxFont,"Simulazione",new string('a',500),"Programma intervento")){
   confirm.ShowInTaskbar=false;confirm.Opacity=0;confirm.Show();
   DialogCommands(confirm);
   Assert(confirm.AcceptButton==null&&confirm.CancelButton!=null,"U04 La conferma richiede una scelta esplicita");
   confirm.CancelButton.PerformClick();
   Assert(confirm.DialogResult!=DialogResult.OK,"U04 Chiudi non autorizza il piano");
  }
  using(var editor=new Layout06{ShowInTaskbar=false,Opacity=0}){
   var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,Padding=new Padding(12)};
   panel.Controls.Add(new Label{Text=String.Concat(Enumerable.Repeat("Prova del testo a capo. ",18)),Width=730,Height=85});
   var hash=Layout06.HashInput();
   for(int i=1;i<=5;i++){
    panel.Controls.Add(new Label{Text="Campo di prova "+i,AutoSize=true});
    panel.Controls.Add(new TextBox{Width=690});
   }
   panel.Controls.Add(hash);editor.Controls.Add(panel);editor.Show();
   hash.Text=new string('a',64);hash.Select(10,4);hash.Focus();
   foreach(int width in new[]{800,510,1024}){
    editor.ClientSize=new Size(width,360);
    Assert(!panel.HorizontalScroll.Visible&&panel.Controls.Cast<Control>().All(c=>c.Right<=panel.ClientSize.Width)
      &&panel.ClientRectangle.Contains(hash.Bounds)
      &&hash.Focused&&hash.SelectionLength==4&&hash.Text.Length==64,"U04 Modulo senza scorrimento laterale e impronta conservata a "+width);
   }
  }
  foreach(bool approve in new[]{false,true}){
   using(var dialog=Layout06.Confirmation(SystemFonts.MessageBoxFont,"Simulazione","Nessuna operazione reale","Accetta")){
    dialog.ShowInTaskbar=false;dialog.Opacity=0;
    dialog.Shown+=(s,e)=>{
     var bar=dialog.Controls.OfType<FlowLayoutPanel>().Single();
     bar.Controls.OfType<Button>().Single(b=>b.Text==(approve?"Accetta":"Chiudi")).PerformClick();
    };
    Assert((dialog.ShowDialog()==DialogResult.OK)==approve,"U04 Consenso simulato nella finestra modale = "+approve);
   }
  }
 }
}
}
