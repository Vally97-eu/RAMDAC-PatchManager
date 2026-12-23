using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
namespace Ramdac {
 public class Guest05 {
  public string Id,Name,Reason;
  public int State,Health,Status;
  public bool Safe {get{return State==3&&Health==5&&Status==2;}}
  public string Key {get{return Id+"|"+State+"|"+Health+"|"+Status;}}
  public string Label {
   get{
    string state=State==2?"accesa":State==3?"spenta":State==6?"offline / possibile stato salvato":State==32768?"in pausa":State==32769?"salvata":State==4?"in arresto":State==10?"in avvio":"stato da verificare";
    return Name+" • "+state+(Health!=5||Status!=2?" • anomalia o stato incompleto":"")+" (WMI "+State+", salute "+Health+", stato "+Status+")"+(String.IsNullOrEmpty(Reason)?"":" • "+Reason);
   }
  }
 }
 public static partial class PM {
  public static List<Guest05> GuestsNow05(){
   var list=new List<Guest05>();bool host=false;
   using(var q=new ManagementObjectSearcher(@"root\virtualization\v2","SELECT Name,ElementName,EnabledState,HealthState,OperationalStatus,StatusDescriptions FROM Msvm_ComputerSystem"))
   using(var rows=q.Get()){
    foreach(ManagementObject x in rows)using(x){
     string name=Convert.ToString(x["Name"]);Guid id;
     if(!Guid.TryParse(name,out id)){
      Check(!host&&String.Equals(name,Environment.MachineName,StringComparison.OrdinalIgnoreCase),"Inventario Hyper-V incompleto. Verifica VMMS e le autorizzazioni.");
      host=true;continue;
     }
     var status=x["OperationalStatus"] as ushort[];var why=x["StatusDescriptions"] as string[];
     list.Add(new Guest05{Id=id.ToString("D"),Name=Regex.Replace(Convert.ToString(x["ElementName"]),@"\p{Cc}"," "),
      State=Convert.ToInt32(x["EnabledState"]),Health=Convert.ToInt32(x["HealthState"]),
      Status=status==null?0:status.FirstOrDefault(),Reason=why==null?"":String.Join(" • ",why)});
    }
   }
   Check(host,"Impossibile verificare l’host Hyper-V. Nessuna autorizzazione implicita.");return list;
  }
  public static void CheckGuests05(Plan j,IEnumerable<Guest05> list,bool restart){
   Check(j.PermitHost,"Autorizzazione Hyper-V assente.");
   if(restart||j.Reboot!=0)Check(j.PermitHVRestart&&j.Guests05.Count==0,"Riavvio Hyper-V non autorizzato per questo piano.");
   var blocked=list.Where(g=>!g.Safe&&(restart||j.Reboot!=0||!j.Guests05.Contains(g.Key))).ToList();
   Check(blocked.Count==0,"Stato delle VM non autorizzato. Ripeti la verifica del piano. "+String.Join(" • ",blocked.Select(x=>x.Label)));
  }
  public static string Permissions05(Plan j){
   string result="";
   if(j.PermitHost)result+=j.Guests05.Count>0?"Hyper-V • eccezione per "+j.Guests05.Count+" VM. Nessun riavvio dell’host.\r\n":
    j.PermitHVRestart?"Hyper-V • riavvio autorizzato solo con tutte le VM spente e regolari.\r\n":"Hyper-V • solo VM spente, senza riavvio.\r\n";
   if(j.PermitDC)result+="DC • "+(j.SingleDC?"unico controller, interruzione autorizzata":j.Partner05+" • "+(j.Coordinate05?"coordinamento su "+j.Pdc05:"finestre separate manualmente"))+"\r\n";
   return result;
  }
 }
 public partial class Dashboard {
  bool HostConsent05(Plan j){
   if(!host.Hyper)return true;
   PM.Check(j.PermitHost,"Seleziona l’autorizzazione per questo host Hyper-V nel piano.");
   var all=PM.GuestsNow05();var blocked=all.Where(g=>!g.Safe).ToList();
   string info="Host "+j.Host+" • "+all.Count+" VM rilevate.\r\n";
   if(blocked.Count!=0){
    info+="\r\n"+String.Join("\r\n",blocked.Select(g=>g.Label))+"\r\n\r\nLe VM elencate non risultano spente e regolari. Verifica le cause in Hyper-V. La manutenzione può interrompere rete, storage e servizi delle VM. Il programma non cambia lo stato delle VM.";
    if(j.Reboot!=0){Confirm("Riavvio dell’host non disponibile",info+"\r\n\r\nTogli la spunta al riavvio nel piano per autorizzare il solo aggiornamento.","");return false;}
    if(!Confirm("Hyper-V • conferma per questo solo intervento",info+"\r\n\r\nL’eccezione vale solo per queste VM nello stato indicato. Nessun riavvio automatico.","Procedi comunque senza riavvio"))return false;
    j.Guests05=blocked.Select(x=>x.Key).ToList();j.GuestText05=String.Join(" / ",blocked.Select(g=>g.Label));
   }else if(j.Reboot>0){
    if(!Ask(info+"Autorizzi il riavvio di "+j.Host+(j.Latest05>0?" dopo gli aggiornamenti, entro il limite scelto":" nel minuto scelto")+", solo se necessario e con tutte le VM spente e regolari?"))return false;
    j.PermitHVRestart=true;
   }
   return true;
  }
 }
}