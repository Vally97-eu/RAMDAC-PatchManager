using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.IO.Compression;
using System.Net;
using System.Text;
using Microsoft.Win32;

namespace Ramdac {
public partial class Dashboard {
 void SchedulePage(){
  var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(10)};
  var b=Page("Piano",panel,"Sono incluse anche le spunte nascoste dai filtri. Orari locali del server. Le app si scaricano alla preparazione, le patch durante l’intervento.");
  ButtonFor(b,"Anteprima piano",()=>Preview(false,false));ButtonFor(b,"Installa ora senza riavvio",()=>Preview(true,false));ButtonFor(b,"Programma intervento",()=>Preview(true,true));
  foreach(var item in new[]{new{Title="Inizio",Picker=start},new{Title="Riavvio",Picker=reboot},new{Title="Fine finestra",Picker=end}}){
   var row=new FlowLayoutPanel{Height=36,Width=415};row.Controls.Add(new Label{Width=175,Text=item.Title,Padding=new Padding(2,5,0,0)});row.Controls.Add(item.Picker);panel.Controls.Add(row);
  }
  reboot.Enabled=false;rdp.Enabled=false;dcAllow.Enabled=false;
  restart.CheckedChanged+=(s,e)=>{reboot.Enabled=rdp.Enabled=dcAllow.Enabled=early05.Enabled=restart.Checked;if(!restart.Checked){early05.Checked=false;rdp.Checked=false;dcAllow.Checked=false;}};
  panel.Resize+=(s,e)=>{foreach(Control item in panel.Controls)if(item is CheckBox||item is Label){item.MaximumSize=new Size(Math.Max(280,panel.ClientSize.Width-45),0);item.AutoSize=true;}};
  panel.Controls.Add(restart);panel.Controls.Add(early05);panel.Controls.Add(rdp);panel.Controls.Add(dcAllow);panel.Controls.Add(hvAllow);panel.Controls.Add(good);panel.Controls.Add(backup);
  panel.Controls.Add(new Label{Width=730,Height=112,Padding=new Padding(0,8,0,0),ForeColor=Navy,Text="La modalità immediata non avvia riavvii e usa una finestra di 3 ore. Lascia aperta la finestra.\r\n\r\nCon anticipo autorizzato, il programma attende il primo minuto intero dopo 60 secondi di attesa. Esci dall’account. Sessioni utente e file SMB aperti bloccano il riavvio. Nessun recupero fuori orario. I criteri di Windows e gli agenti esterni possono operare autonomamente."});
 }
 Plan Draft(bool scheduled){
  Require();PM.Check(!archiveGuide06||(patches.CheckedItems.Count==0&&localOnly),"Nel percorso archivio seleziona solo applicazioni locali.");PM.Check(host!=null,"Scegli Server → Aggiorna dati.");
  var j=new Plan{Id=PM.NewId(),User=PM.Sid,Host=Environment.MachineName,Boot=host.Boot,Source=host.Source,OS=host.Name,Zone=TimeZoneInfo.Local.Id};
  PM.Free();PM.CheckDraftHost(host,preferences.ReserveGB);
  j.Build=host.Build;j.HostEvidence=PM.HostSnapshot(host);j.Deferred=scheduled;
  j.BackupConfirmed=backup.Checked;j.MarkGood=good.Checked;j.LocalOnly=localOnly;
  j.Reserve=preferences.ReserveGB;j.Grace=preferences.StartToleranceMinutes;j.Role=host.Role;j.Cache=PM.Repo;
  j.PermitHost=host.Hyper&&hvAllow.Checked;j.IgnoreDisconnected=scheduled&&restart.Checked&&rdp.Checked&&host.Role==3&&!host.Hyper;
  j.PermitDC=scheduled&&restart.Checked&&host.Role>=4&&dcAllow.Checked;
  if(backupResult!=null)backupResult.Attach(j);
  j.Updates=patches.CheckedItems.Cast<ListViewItem>().Select(x=>(Patch)x.Tag).ToList();
  foreach(App a in inventory.Where(x=>picked.Contains(x))){j.Apps.Add(new Choice{Before=a,Target=offers[a.Code]});}
  j.Start=scheduled?PM.Stamp(MinuteTime(start)):PM.Now;j.Reboot=scheduled&&restart.Checked?PM.Stamp(MinuteTime(reboot)):0;
  if(early05.Checked)j.Latest05=j.Reboot;
  j.End=scheduled?PM.Stamp(MinuteTime(end)):j.Start+180*PM.Minute;
  PM.Check(j.Apps.Count==picked.Count,"La selezione è cambiata. Ripeti la ricerca delle app.");
  PM.Check(j.Apps.Count+j.Updates.Count>0,"Seleziona almeno un aggiornamento.");
  PM.PlanWindow(j,PM.Now);
  return PM.Parse<Plan>(PM.Json(j));
 }
 string Summary(Plan j){
  string notes=PM.WindowsPlanNote(j);
  return (notes==""?"":notes+"\r\n")+(j.BackupCheckedUtc>0?"Lettura Acronis valida fino a "+PM.Local(j.BackupExpiresUtc)+" (limite escluso)\r\n":"")+j.Host+"   |   "+j.OS+"\r\n"+host.RoleDetails+"\r\n"+"App selezionate  "+j.Apps.Count+"   •   Patch Windows  "+j.Updates.Count+PickNote()+"\r\nArchivio: "+j.Cache+" • Riserva sistema: "+j.Reserve+" GB\r\n"+(j.IgnoreDisconnected?"RDP disconnesse autorizzate\r\n":"")+(j.State=="Anteprima"&&(host.Hyper||host.Role>=4)?"Consensi speciali verificati alla preparazione.\r\n":PM.Permissions05(j))+(j.GuestText05==""?"":j.GuestText05+"\r\n")+"\r\n"+j.Source+"\r\nInizio: "+PM.Local(j.Start)+"   •   Fine: "+PM.Local(j.End)+"\r\nTolleranza avvio pianificato: "+j.Grace+" min\r\nRiavvio: "+(j.Reboot>0?(j.Latest05>0?"dopo gli aggiornamenti, al più tardi nel minuto delle ":"nel minuto delle ")+PM.Local(j.Reboot).ToString():"escluso dal tool")+"\r\n\r\n"+String.Join("\r\n",j.Apps.Select(x=>x.Before.Name+"   "+x.Before.Version+" → "+x.Target.Version+"   "+x.Target.Arch+" "+x.Target.Type+"  "+(PM.LocalVendor(x.Target.Id)?"Pacchetto locale":new Uri(x.Target.Url).Host)+" • SHA-256 "+x.Target.Hash+(x.Before.Id=="7zip.7zip"?" • ammesso senza firma con SHA-256":"")))+"\r\n"+String.Join("\r\n",j.Updates.Select(x=>x.Group+"   "+x.Name+" • "+x.KB+" • "+x.Key+(x.License==""?"":" • EULA "+x.License)));
 }
 bool Confirm(string title,string text,string label){
  using(var f=Layout06.Confirmation(Font,title,text,label))return f.ShowDialog(this)==DialogResult.OK;
 }
 void Preview(bool execute,bool scheduled,Plan reviewed=null){
  if(busy||demo06)return;
  if(execute)CheckRoles06(host);
  Plan j=Draft(execute?scheduled:true);
  if(reviewed!=null){
   j.Id=reviewed.Id;
   if(!scheduled){j.Start=reviewed.Start;j.End=reviewed.End;}
   PM.Check(PM.ConsentKey(j)==PM.ConsentKey(reviewed),"Dati del piano cambiati. Ripeti la verifica.");
   PM.PlanWindow(j,PM.Now);
  }
  if(!execute){j.State="Anteprima";if(host.Hyper)j.GuestText05=String.Join("\r\n",host.Guests.Select(x=>x.Label));Confirm("Anteprima pianificazione",Summary(j),"");return;}
  PM.Check(backup.Checked,"Verifica il backup e le condizioni del server prima di procedere.");
  PM.Check(scheduled||!restart.Checked,"Deseleziona il riavvio oppure scegli Programma intervento.");
  if(j.Reboot>0&&host.Role>=4){
   PM.Check(j.PermitDC,"Seleziona l’autorizzazione per il riavvio del DC.");
   RunJob(()=>{PM.DirectoryCheck05(j,host,true,null);},()=>BeginInvoke(new Action(()=>Prepare05(j,scheduled))));return;
  }
  Prepare05(j,scheduled);
 }
 void Prepare05(Plan j,bool scheduled){
  if(!Permissions(j,scheduled))return;
  PM.PlanWindow(j,PM.Now);
  if(j.Updates.Any(x=>x.Group=="SQL")){if(!Ask("Autorizzi gli aggiornamenti SQL selezionati? Possono arrestare istanze e interrompere i gestionali."))return;j.AllowSql=true;}
  foreach(var license in j.Updates.Where(x=>x.License!="").Select(x=>x.License).Distinct()){
   if(!Confirm("Condizioni Microsoft • approvazione necessaria",terms[license],"Accetto per le patch selezionate"))return;
  }
  if(!Confirm("Verifica selezione",Summary(j)+"\r\n\r\nLa preparazione scarica e verifica i pacchetti. Seguirà una conferma finale.","Prepara e verifica"))return;
  bool mark=j.MarkGood;
  Directory.CreateDirectory(PM.Folder(j.Id));var log=Live(PM.Folder(j.Id));
  RunJob(()=>{
   try{
    using(PM.Lock()){
     PM.PlanWindow(j,PM.Now);PM.Free();PM.BeginSearch();var current=PM.Inspect();CheckRoles06(current);PM.CheckHost(j,current);log.Info("Sessione","Preparazione per "+j.Host);
     foreach(var c in Track05(j.Apps,x=>"Preparazione • "+x.Before.Name)){
      PM.CheckBackupAt(j,PM.Now);
      PM.RequireApplication(c,j.Advanced,scheduled,j.Apps.Count+j.Updates.Count);
      var a=c.Before;var old=PM.FindLocal(a,a.Version);
      if(old==null&&j.LocalOnly){
       try{
        old=PM.MatchLocal(a,PM.ReadPortableOrWarn(s=>log.Warn("Software",s)),a.Version);
        if(old!=null)PM.StageLocal(old,log);
       }catch(Exception e){old=null;log.Warn("Software",a.Name+" • copia precedente non utilizzabile. "+PM.Err(e));}
      }
      if(old==null&&!j.LocalOnly&&!PM.LocalVendor(a.Id))try{
       old=PM.Lookup(a.Id,a.Arch,PM.AppLanguage(a),a.Version,PM.Wanted(a));
       var previousFile=PM.Prepare(old,log,null);
       try{PM.AddCopy(old,PM.PortableList(),previousFile,log);}catch(Exception copyError){log.Warn("Software","Copia precedente conservata solo nella cache. "+PM.Err(copyError));}
      }catch(Exception x){old=null;log.Warn("Software",a.Name+": copia precedente non recuperata. "+PM.Err(x));}
      if(old==null){c.AllowMissing=true;log.Warn("Software",a.Name+": manca installer precedente.");}else PM.VerifyFile(old,PM.Cached(old));
      PM.CheckBackupAt(j,PM.Now);
      if(j.LocalOnly)PM.StageLocal(c.Target,log);else{
       var cached=PM.Prepare(c.Target,log,null);
       if(!PM.LocalVendor(c.Target.Id))try{PM.AddCopy(c.Target,PM.PortableList(),cached,log);}
       catch(Exception copyError){log.Warn("Software","Copia portatile non salvata. "+PM.Err(copyError));}
      }
     }
    }
   }catch(Exception e){log.Error("Sessione",e);j.State="Preparazione fallita";PM.Save(j);log.Report(j);throw;}
  },()=>BeginInvoke(new Action(()=>Authorize(j,scheduled,mark,log))));
 }
 void Authorize(Plan j,bool scheduled,bool mark,Log log){
  PM.CheckAuthorization(j,scheduled,PM.Now,log);
  PM.PlanWindow(j,PM.Now);string reviewed=PM.ConsentKey(j);
  string notes=String.Join("\r\n",j.Apps.Select(c=>c.Before.Name+(c.AllowMissing?" • ATTENZIONE, manca la versione precedente":" • installer precedente disponibile")));
  if(!Confirm("Autorizzazione finale",Summary(j)+"\r\n\r\n"+notes+"\r\nLa copia dell’installer non garantisce il downgrade. "+(j.Reboot>0?"Il riavvio interrompe RDP e Supremo.":"Nessun riavvio automatico.")+"\r\n"+(mark?"Versioni iniziali confermate come funzionanti.":"Nessuna conferma di funzionamento.")+"\r\nSei nella versione pilota. Usa una VM di prova.",scheduled?"Programma intervento":"Installa senza riavvio")){
   j.State="Non autorizzata";PM.Save(j);log.Info("Sessione",j.State);log.Report(j);RefreshHistory();return;
  }
  CheckRoles06(host);
  PM.CheckAuthorization(j,scheduled,PM.Now,log);
  PM.PlanWindow(j,PM.Now);PM.Approve(j,reviewed);
  backup.Checked=false;good.Checked=false;restart.Checked=false;rdp.Checked=false;dcAllow.Checked=false;hvAllow.Checked=false;
  session06="Intervento "+j.Id+" · "+(scheduled?"registrazione in corso":"avvio in corso");
  Navigate06(7);
  if(!scheduled)Link05(j);
  RunJob(()=>{
   PM.CheckAuthorization(j,scheduled,PM.Now,log);
   PM.CheckHost(j,PM.Inspect());PM.PlanWindow(j,PM.Now);PM.PinApproval(j);
   if(mark)using(PM.Lock()){PM.Free();PM.CheckPin(j);PM.PlanWindow(j,PM.Now);var r=PM.Rules();foreach(var c in j.Apps)PM.Mark(PM.Rule(r,c.Before.Code),c.Before.Version,false);PM.Put(PM.Policies,PM.Json(r));}
   if(scheduled)PM.Queue(j,log);else PM.Run(j,log);
  },()=>{
   ShowSession06(j);
   if(scheduled){last=j.Id;Info("Piano "+j.Id+" registrato. Avvio: "+PM.Local(j.Start)+". Doppio clic sulla sessione in Cronologia per seguirla."+(j.Reboot>0?" Esci dall’account prima del riavvio. Chiudere RDP può lasciare la sessione disconnessa.":" Puoi chiudere il programma."));}
   else PM.Results(j);
   BeginInvoke(new Action(RefreshHost));
  },e=>{session06="Esito da verificare. "+PM.Err(e);BeginInvoke(new Action(()=>Navigate06(8)));});
 }
}}
