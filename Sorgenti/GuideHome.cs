using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Ramdac {
public partial class Dashboard {
 bool standardHome06;
 float scale06=1;
 Label question06;
 static readonly string[] activities06={"local","prepare","offline","scheduled","history"};
 void Task06(string id,string title,string hint,Action run){
  var b=ButtonFor(content06,"",run);
  b.Name=id;b.AccessibleName=title;b.AccessibleDescription=hint;
  b.AutoSize=false;b.TabStop=true;b.UseVisualStyleBackColor=false;
  bool main=id=="local";
  b.BackColor=main?Teal:Color.White;b.ForeColor=main?Color.White:Navy;
  b.FlatAppearance.BorderSize=main?0:1;b.FlatAppearance.BorderColor=Color.FromArgb(119,149,174);
  b.FlatAppearance.MouseOverBackColor=main?Color.FromArgb(0,81,78):Color.FromArgb(226,243,245);
  b.FlatAppearance.MouseDownBackColor=main?Navy:Color.FromArgb(201,226,235);
  b.Paint+=(s,e)=>{
   var area=Rectangle.Inflate(b.ClientRectangle,-12,-4);
   var flags=TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak;
   using(var bold=new Font(b.Font,FontStyle.Bold)){
    int h=TextRenderer.MeasureText(e.Graphics,title,bold,area.Size,flags).Height;
    int desc=TextRenderer.MeasureText(e.Graphics,hint,b.Font,area.Size,flags).Height;
    area.Y+=Math.Max(0,(area.Height-h-desc-2)/2);
    TextRenderer.DrawText(e.Graphics,title,bold,area,b.ForeColor,flags);
    area.Y+=h+2;
    TextRenderer.DrawText(e.Graphics,hint,b.Font,area,main?Color.White:Color.FromArgb(46,83,115),flags);
   }
   if(b.Focused)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(b.ClientRectangle,-4,-4),b.ForeColor,b.BackColor);
  };
 }
 void Home06(){
  inventoryText06=Note06("");ShowInventory06();
  question06=Note06("Cosa vuoi fare?");
  question06.Font=new Font(Font.FontFamily,Font.Size+4,FontStyle.Bold);
  question06.Disposed+=(s,e)=>((Label)s).Font.Dispose();
  Task06("local","Aggiornamento locale","Cerca e installa aggiornamenti su "+(demo06?"DEMO-01":Environment.MachineName),()=>Navigate06(1));
  Task06("prepare","Prepara archivio portatile","Raccogli i pacchetti sul PC tecnico",()=>OpenSection06("archive"));
  Task06("offline","Installa offline","Usa un archivio già trasferito",()=>BeginArchive06(()=>Ask("Passare all’archivio e rimuovere le spunte Windows e applicazioni?")));
  Task06("scheduled","Pianificazione","Gestisci gli interventi futuri",()=>OpenSection06("server"));
  Task06("history","Cronologia","Consulta le sessioni precedenti",()=>OpenSection06("history"));
  sessionText06=Note06(session06);
  foreach(var label in new[]{question06,inventoryText06,sessionText06}){
   label.Dock=DockStyle.None;label.Padding=Padding.Empty;
   label.TextChanged+=(s,e)=>FitContent06();
  }
  Action06("refresh","Rileggi inventario",ReadInventory06,true);
  if(!demo06&&monitorId06!="")Action06("monitor","Ultima sessione",OpenMonitor06,true);
 }
 void FitHome06(){
  if(!content06.Controls.ContainsKey("history")||sessionText06==null||sessionText06.IsDisposed)return;
  var offset=content06.AutoScrollPosition;
  int gap=Math.Max(8,Font.Height/2),x=gap*2+offset.X,y=gap+offset.Y;
  int w=Math.Max(90,content06.Width-4*gap-SystemInformation.VerticalScrollBarWidth);
  content06.SuspendLayout();
  try{
   foreach(var label in new[]{inventoryText06,question06}){
    label.MaximumSize=new Size(w,0);label.Location=new Point(x,y);
    y+=label.PreferredSize.Height+gap;
   }
   bool grid=!standardHome06&&content06.Width>=680*scale06;
   int half=(w-gap)/2;
   using(var bold=new Font(Font,FontStyle.Bold)){
    int row=0;
    for(int i=0;i<activities06.Length;i++){
     Control b=content06.Controls[activities06[i]];
     bool pair=grid&&i>0,right=pair&&i%2==0;
     int width=pair?(right?w-half-gap:half):w;
     var size=new Size(width-24,999);
     var flags=TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix;
     int h=TextRenderer.MeasureText(b.AccessibleName,bold,size,flags).Height+
      TextRenderer.MeasureText(b.AccessibleDescription,Font,size,flags).Height+gap*2;
     row=Math.Max(row,h);
     b.SetBounds(right?x+half+gap:x,y,width,row);
     if(right)content06.Controls[activities06[i-1]].Height=row;
     if(!pair||right){y+=row+gap;row=0;}
    }
   }
   sessionText06.MaximumSize=new Size(w,0);sessionText06.Location=new Point(x,y);
   sessionText06.Visible=sessionText06.Text.Length>0;
  }finally{content06.ResumeLayout(true);}
  content06.PerformLayout();
 }
}
}
