using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using System.Text.RegularExpressions;
namespace Ramdac {
 public sealed class Watch05:Layout06 {
  readonly Plan plan;
  readonly Timer timer=new Timer{Interval=1500};
  readonly ComboBox source=new ComboBox{Width=175,DropDownStyle=ComboBoxStyle.DropDownList};
  readonly CheckBox errors=new CheckBox{AutoSize=true,Text="Avvisi ed errori"},follow=new CheckBox{AutoSize=true,Text="Scorri",Checked=true},pause=new CheckBox{AutoSize=true,Text="Pausa lettura"};
  readonly TextBox view=new TextBox{AccessibleName="Registro",ReadOnly=true,Multiline=true,WordWrap=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,BackColor=Color.White,Font=new Font("Consolas",10)};
  // Gli errori e le descrizioni delle fasi possono superare le righe disponibili.
  static RichTextBox StatusPane(string name,DockStyle dock,Color background,Color foreground){
   return new RichTextBox{AccessibleName=name,ReadOnly=true,DetectUrls=false,WordWrap=true,
    ScrollBars=RichTextBoxScrollBars.Vertical,BorderStyle=BorderStyle.None,Dock=dock,BackColor=background,ForeColor=foreground};
  }
  readonly RichTextBox notes=StatusPane("Note",DockStyle.Bottom,Color.FromArgb(229,240,244),Color.Black);
  readonly RichTextBox header=StatusPane("Piano",DockStyle.Top,Color.FromArgb(19,46,65),Color.White);
  readonly RichTextBox phase=StatusPane("Fase",DockStyle.Top,SystemColors.Control,SystemColors.ControlText);
  readonly ProgressBar total=new ProgressBar{Dock=DockStyle.Top,Height=11},current=new ProgressBar{Dock=DockStyle.Top,Height=11,MarqueeAnimationSpeed=32};
  static readonly string[] files={"Sessione.txt","Windows.log","Software.log","Riavvio.log","Controlli.log","Servizi.log","CBS.log"};
  public Watch05(Plan j){
   plan=j;Text="Ramdac Patch Manager   /   "+j.Host+"   •   "+j.Id+"   /   Avanzamento e registri";
   StartPosition=FormStartPosition.CenterParent;Font=new Font("Segoe UI",10);Size=new Size(1020,640);
   var tools=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(7,6,5,4)};
   source.Items.AddRange(new[]{"Sessione completa","Windows Update","Applicazioni","Riavvio","Verifiche","Servizi","CBS di Windows"});source.SelectedIndex=0;
   var copy=new Button{Text="Copia testo",AutoSize=true};var close=new Button{Text="Chiudi",AutoSize=true};
   foreach(var box in new[]{errors,follow,pause})box.Margin=new Padding(8,7,5,3);
   tools.Controls.AddRange(new Control[]{source,errors,follow,pause,copy,close});
   Controls.AddRange(new Control[]{view,notes,tools,current,phase,total,header});
   source.AccessibleName="Registro da visualizzare";
   EventHandler resize=(s,e)=>{
    int available=ClientSize.Height-tools.Height-total.Height-current.Height-view.Font.Height*3;
    header.Height=phase.Height=notes.Height=Math.Max(Font.Height+3,Math.Min(Font.Height*3+4,available/3));
   };
   ClientSizeChanged+=resize;tools.SizeChanged+=resize;resize(this,EventArgs.Empty);
   CancelButton=close;
   close.Click+=(s,e)=>Close();
   copy.Click+=(s,e)=>{try{if(view.TextLength>0)Clipboard.SetText(view.SelectionLength>0?view.SelectedText:view.Text);}catch(Exception x){notes.Text=PM.Err(x);}};
   source.SelectedIndexChanged+=(s,e)=>{pause.Checked=false;Update05();};
   errors.CheckedChanged+=(s,e)=>{pause.Checked=false;Update05();};
   pause.CheckedChanged+=(s,e)=>Update05();follow.CheckedChanged+=(s,e)=>{if(follow.Checked){view.SelectionStart=view.TextLength;view.ScrollToCaret();}};
   timer.Tick+=(s,e)=>Update05();Shown+=(s,e)=>{Update05();timer.Start();};
   FormClosed+=(s,e)=>timer.Stop();Disposed+=(s,e)=>timer.Dispose();
  }
  public static string ReadTail(string path,int bytes){
   using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    long skip=Math.Max(0,f.Length-bytes);f.Position=skip;
    using(var reader=new StreamReader(f,Encoding.UTF8,true)){
     if(skip>0)reader.ReadLine();
     char[] data=new char[bytes];int n=reader.ReadBlock(data,0,bytes);return new string(data,0,n);
    }
   }
  }
  public static string Lines05(string raw,bool cbs,long start,long end,bool only){
   DateTime since=start>0?PM.Local(start).AddTicks(-(start%TimeSpan.TicksPerSecond)):DateTime.MaxValue;
   DateTime until=end>0?PM.Local(end):DateTime.Now;
   var lines=raw.Split('\n').Select(x=>x.TrimEnd('\r')).Where(x=>x.Length>0);
   if(cbs)lines=lines.Where(x=>{DateTime t;return x.Length>=19&&DateTime.TryParseExact(x.Substring(0,19),"yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture,DateTimeStyles.None,out t)&&t>=since&&t<=until;});
   if(only)lines=lines.Where(x=>cbs?Regex.IsMatch(x,@"\b(Error|Warning|Failed|Failure|Fatal|Errore|Avviso)\b",RegexOptions.IgnoreCase):Regex.IsMatch(x,@"\A(?:\d{4}-\d\d-\d\d \d\d:\d\d:\d\d  )?\[(AVVISO|ERRORE)\](?: |$)"));
   return String.Join("\r\n",lines.Reverse().Take(600).Reverse());
  }
  static string Duration(long ticks){
   var d=TimeSpan.FromTicks(Math.Max(0,ticks));return ((int)d.TotalHours).ToString("00")+d.ToString(@"\:mm\:ss");
  }
  void Update05(){
   try{
    string file=PM.StateFile(plan,"Avanzamento.json");
    Pulse05 p=File.Exists(file)?PM.Parse<Pulse05>(ReadTail(file,65536)):new Pulse05();
    bool run=p.Start>0&&p.End==0;
    string status=p.Phase;
    if(p.Start==0){
     string record=PM.Record(plan.Id);
     status=File.Exists(record)?PM.Read<Plan>(record).State:"Preparazione";
    }
    total.Value=p.Overall;total.Visible=p.Start!=0;
    header.Text=p.Start==0?status+"   •   "+plan.Host+"\r\nNessun dato di avanzamento per questa sessione.":
      "Piano   "+p.Overall+"%    /    "+status+"    •    Tempo "+Duration((run?PM.Now:p.End)-p.Start)+"    •    Ultima variazione "+PM.Local(p.At).ToString("G")+
      "\r\n"+p.Counts();
    current.Visible=run&&!p.Waiting;
    current.Style=run&&p.Percent<0?ProgressBarStyle.Marquee:ProgressBarStyle.Continuous;
    current.Value=Math.Max(0,Math.Min(100,p.Percent));
    phase.Text=(run&&!p.Waiting?(p.Percent<0?"Percentuale di fase non disponibile":"Fase "+p.Percent+"%")+"   •   ":"")+p.Detail+"\r\n"+p.Restart;
    if(pause.Checked){notes.Text="Lettura in pausa. L’intervento prosegue. Copia testo usa la selezione o tutto il testo visibile.";return;}
    bool cbs=source.SelectedIndex==6;
    string path=cbs?PM.Cbs05:PM.StateFile(plan,files[source.SelectedIndex]);
    notes.Text=(cbs?"CBS è un registro di sistema. Le righe nell’orario della sessione possono riguardare altre attività.":"Il piano conta un passo per aggiornamento e uno per le verifiche. La chiusura del monitor non ferma il lavoro.")+
     "\r\nUltime 600 righe entro 256 KiB. Copia testo usa la selezione o il testo mostrato. Verifica prima di condividere.";
    string raw=!cbs||p.Start!=0?File.Exists(path)?ReadTail(path,262144):"":"";
    string content=Lines05(raw,cbs,p.Start,p.End,errors.Checked);
    if(content=="")content=cbs&&p.Start==0?"Nessun intervallo di esecuzione disponibile.":"Nessuna riga disponibile per questa vista.";
    if(view.Text!=content){
     int old=view.SelectionStart;view.Text=content;
     view.SelectionStart=follow.Checked?view.TextLength:Math.Min(old,view.TextLength);view.ScrollToCaret();
    }
   }catch(Exception e){notes.Text="Lettura temporaneamente non disponibile. Riprovo automaticamente. "+PM.Err(e);}
  }
 }
 public partial class Dashboard {
  Plan watching05;
  Watch05 monitor05;
  void Show05(Plan j){
   if(monitor05!=null&&!monitor05.IsDisposed&&monitor05.Tag as string==j.Id){monitor05.WindowState=FormWindowState.Normal;monitor05.Activate();return;}
   monitor05=new Watch05(j){Tag=j.Id};monitor05.Show(this);
  }
  void Link05(Plan j){
   watching05=j;status.Cursor=j==null?Cursors.Default:Cursors.Hand;
   if(j!=null){status.Text="Intervento in corso • fai doppio clic qui per vedere l’avanzamento";Show05(j);}
   else status.Text="Consulta la sessione in Cronologia.";
  }
 }
}
