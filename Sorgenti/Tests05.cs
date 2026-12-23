using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows.Forms;
namespace Ramdac {
 // Local doubles only. No actual WUA installation, domain access, Hyper-V calls, tasks or reboots.
 public class SimJob05 {
  public bool NoProgress,Clean,Install,Ended;
  public int Times;public Action OnPoll;
  public bool IsCompleted {get{if(++Times==1)return false;OnPoll();return true;}}
  public object BeginInstall(object a,object b,object c){Install=true;return this;}
  public object BeginDownload(object a,object b,object c){Install=false;return this;}
  public object EndInstall(object o){Ended=Install;return this;}
  public object EndDownload(object o){Ended=!Install;return this;}
  public object GetProgress(){if(NoProgress)throw new NotSupportedException();return new {PercentComplete=63,CurrentUpdateIndex=0};}
  public void CleanUp(){Clean=true;}
 }
 public static partial class Tests {
  static void V5(){
   Assert(PM.Testing&&PM.Root.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase),"0.5 • prove isolate in una cartella temporanea");
   Assert(Dashboard.Count05(0,0)==""&&Dashboard.Count05(1,4).StartsWith("25%")&&Dashboard.Count05(4,4).StartsWith("100%"),"Contatori di preparazione, ricerca app e archivio");
   long t=PM.Now/PM.Minute*PM.Minute;
   var slot=new Plan{Deferred=true,Reboot=t+10*PM.Minute,End=t+20*PM.Minute};
   Assert(PM.Slot05(slot,t)==slot.Reboot,"Nessun anticipo senza consenso");
   slot.Latest05=slot.Reboot;
   Assert(PM.Slot05(slot,t+1)==t+2*PM.Minute,"Anticipo esplicito solo dopo 60 secondi e al minuto intero");
   Assert(PM.Slot05(slot,slot.Latest05-PM.Minute)==slot.Latest05,"Ultimo minuto utile");
   Reject(()=>PM.Slot05(slot,slot.Latest05-PM.Minute+1),"Riavvio saltato se non c’è tempo per il preavviso");
   slot.Deferred=false;Reject(()=>PM.Slot05(slot,t),"Nessun riavvio anticipato in modalità immediata");
   var h=new HostInfo{Hyper=true,Role=3,Build=17763,Server=true};
   var j=new Plan{Role=3,PermitHost=true,Host="SIMULATO",Id=PM.NewId()};
   var off=new Guest05{Id="1",Name="Spenta",State=3,Health=5,Status=2};
   var run=new Guest05{Id="2",Name="Accesa",State=2,Health=5,Status=2};
   var bad=new Guest05{Id="3",Name="VM di prova",State=6,Health=25,Status=3,Reason="Archivio non raggiungibile"};
   Assert(off.Safe&&!bad.Safe&&!run.Safe,"Stato Hyper-V distinto per VM, salute e operatività");
   Assert(bad.Label.Contains("Archivio")&&bad.Label.Contains("WMI 6"),"VM con memoria salvata e archivio non accessibile spiegata");
   PM.CheckGuests05(j,new[]{off},false);
   Reject(()=>PM.CheckGuests05(j,new[]{bad},false),"VM critica senza deroga");
   j.Guests05.Add(bad.Key);PM.CheckGuests05(j,new[]{bad,off},false);
   Assert(!PM.CanReboot(j,h),"Manutenzione autorizzata senza riavvio con VM critica");
   Reject(()=>PM.CheckGuests05(j,new[]{bad,run},false),"Nuova VM accesa non autorizzata");
   j.Guests05.Add(run.Key);PM.CheckGuests05(j,new[]{bad,run},false);
   run.State=6;Reject(()=>PM.CheckGuests05(j,new[]{run},false),"Cambio di stato dopo conferma");
   j.PermitHVRestart=true;j.Reboot=PM.Now;
   Assert(!PM.CanReboot(j,h),"Nessun riavvio con deroga sulle VM");
   j.Guests05.Clear();PM.CheckGuests05(j,new[]{off},true);
   Assert(PM.CanReboot(j,h),"Riavvio Hyper-V con consenso dedicato e VM spente");
   Reject(()=>PM.CheckGuests05(j,new[]{run},true),"VM riattivata blocca anche al controllo finale");
   off.Health=25;Reject(()=>PM.CheckGuests05(j,new[]{off},true),"VM spenta critica non accettata al riavvio");
   j.IgnoreDisconnected=true;Assert(!PM.CanReboot(j,h),"Nessuna deroga RDP per Hyper-V");
   j.IgnoreDisconnected=false;h.Cluster=true;Assert(!PM.CanReboot(j,h),"Nessuna eccezione sul cluster");
   j=new Plan{Id=PM.NewId(),Role=4,PermitDC=true,SingleDC=true,Host="DC-A",Domain05="test.invalid",Pdc05="dc-a.test.invalid"};
   PM.CheckTopology05(j,1,j.Domain05,j.Pdc05,new string[0]);
   Reject(()=>PM.CheckTopology05(j,0,j.Domain05,j.Pdc05,new string[0]),"Inventario DC vuoto");
   Reject(()=>PM.CheckTopology05(j,2,j.Domain05,j.Pdc05,new string[0]),"Unico DC diventato multiplo");
   j.SingleDC=false;j.Partner05="dc-b.test.invalid";
   PM.CheckTopology05(j,2,j.Domain05,j.Pdc05,new[]{j.Partner05});
   Reject(()=>PM.CheckTopology05(j,1,j.Domain05,j.Pdc05,new string[0]),"Nessuna conversione silenziosa in DC unico");
   Reject(()=>PM.CheckTopology05(j,2,j.Domain05,j.Pdc05,new[]{"dc-c.test.invalid"}),"DC di appoggio cambiato");
   Reject(()=>PM.CheckTopology05(j,2,j.Domain05,j.Partner05,new[]{j.Partner05}),"PDC cambiato");
   var now=DateTime.UtcNow;
   Assert(PM.Replica05(0,now.AddMinutes(-60),now)&&!PM.Replica05(1,now,now)&&!PM.Replica05(0,now.AddDays(-2),now),"Replica recente, errore e scadenza");
   Reject(()=>PM.Share05(j),"Nessun coordinamento SMB implicito");
   j.Coordinate05=true;Assert(PM.Share05(j)==@"\\dc-a.test.invalid\RAMDAC-PM$\Riavvio-DC.lock","Blocco comune sul PDC verificato");
   string file=Path.Combine(PM.Root,"test05.lock");PM.Acquire05(file,PM.Owner05(j));
   Reject(()=>PM.Acquire05(file,"altra sessione"),"Nessuna sovrascrittura di un blocco DC");
   Reject(()=>PM.Release05(file,"altra sessione"),"Non rimuove il blocco di altri DC");
   PM.Release05(file,PM.Owner05(j));Assert(!File.Exists(file),"Rilascio del blocco proprietario");
   j=new Plan{Id=PM.NewId(),Host="TEST",Start=PM.Now,State="In esecuzione"};
   Directory.CreateDirectory(PM.Folder(j.Id));var log=new Log(PM.Folder(j.Id));log.Info("Sessione","Test di avanzamento");
   j.Updates.Add(new Patch{Name="Aggiornamento sintetico"});j.Apps.Add(new Choice());
   PM.Start05(j);var p=j.Live;
   Assert(p.Total==2&&p.Overall==0&&p.Percent==-1,"Piano iniziale e percentuale di fase ignota");
   foreach(bool install in new[]{false,true}){
    var test=new SimJob05{NoProgress=install};
    test.OnPoll=()=>{var pulse=PM.Read<Pulse05>(PM.StateFile(j,"Avanzamento.json"));
     Assert(pulse.Percent==(install?-1:63)&&pulse.Phase.Contains(install?"Installazione":"Download"),"Fase WUA simulata • "+(install?"nessuna percentuale inventata":"63% in lettura"));};
    PM.WindowsJob05(j,test,install);
    Assert(test.Ended&&test.Clean&&test.Install==install,"Fine e rilascio del processo simulato "+(install?"installazione":"download"));
   }
   p.Ok=1;Assert(p.Overall==33&&p.Remaining==1,"Un esito e verifiche ancora da fare");
   p.Ok=2;Assert(p.Overall==66&&p.Remaining==0,"Nessun 100 prima della verifica finale");
   p.Checked=true;Assert(p.Overall==100,"100 solo dopo tutte le verifiche");
   p.Ok=1;p.Failed=1;p.Checked=false;Assert(p.Overall<100&&p.Remaining==0&&p.Failed==1,"Errore distinto da elemento non elaborato");
   p.Failed=0;p.Ok=2;p.Checked=true;
   PM.Reason05(j,log,"Prova senza riavvio",false);PM.Stop05(j,log,"Completata");PM.Save(j);
   var stored=PM.Read<Plan>(PM.Record(j.Id));
   Assert(stored.Live.Overall==100&&stored.Live.End>=stored.Live.Start&&stored.Live.Restart=="Prova senza riavvio","Esito e durata persistenti alla riapertura");
   Assert(PM.Parse<Plan>("{\"Id\":\"v04\"}").Live.Start==0,"Cronologia 0.4 senza avanzamento");
   string raw="2026-03-10 10:11:59, Info CBS prima\r\n2026-03-10 10:12:00, Info CBS inizio\r\n2026-03-10 10:12:03, Error CBS guasto\r\n2026-03-10 10:12:04, Info CBS dopo";
   long start=new DateTime(2026,3,10,10,12,0,DateTimeKind.Local).ToUniversalTime().Ticks;
   string filtered=Watch05.Lines05(raw,true,start,start+30000000,false);
   Assert(filtered.Contains("inizio")&&filtered.Contains("guasto")&&!filtered.Contains("prima")&&!filtered.Contains("dopo"),"CBS limitato all’intervallo della sessione");
   Assert(Watch05.Lines05(raw,true,start,start+30000000,true).EndsWith("guasto")&&!Watch05.Lines05(raw,true,start,start+30000000,true).Contains("inizio"),"Filtro errori CBS");
   Assert(Watch05.Lines05(raw,true,0,0,false)=="","Nessun CBS senza intervallo");
   Assert(Watch05.Lines05("[INFO] a\n[AVVISO] b\n[ERRORE] c",false,0,0,true)=="[AVVISO] b\r\n[ERRORE] c","Filtro del registro RAMDAC");
   string tail=Path.Combine(PM.Root,"coda.txt");File.WriteAllText(tail,new string('X',8192)+"\r\nultima riga");
   using(var stream=new FileStream(tail,FileMode.Open,FileAccess.Write,FileShare.ReadWrite)){
    Assert(Watch05.ReadTail(tail,100)=="ultima riga","Lettura limitata mentre il registro è aperto in scrittura");
   }
   Assert(Watch05.Lines05(String.Join("\n",Enumerable.Range(1,800)),false,0,0,false).StartsWith("201\r\n"),"Limite delle 600 righe visibili");
   Assert(System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString()==Release.Numeric,"Metadati versione Windows "+Release.Name);
   Assert(PM.Status05(stored).Contains("Prova senza riavvio")&&PM.Status05(stored).Contains("2 riusciti"),"Riepilogo con motivo ed esiti");
   using(var form=new Watch05(j)){
    Assert(form.Controls.OfType<ProgressBar>().Count()==2&&form.Controls.OfType<TextBox>().Single().ReadOnly,"Monitor in sola lettura con due indicatori");
   }
  }
 }
}