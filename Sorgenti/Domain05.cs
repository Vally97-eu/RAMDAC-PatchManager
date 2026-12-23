using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Collections.Generic;
using System.DirectoryServices;
using System.DirectoryServices.ActiveDirectory;
using System.Windows.Forms;
namespace Ramdac {
 public static partial class PM {
  static bool Name05(string name,string domain){
   return !String.IsNullOrWhiteSpace(name)&&!String.IsNullOrWhiteSpace(domain)&&Uri.CheckHostName(name)==UriHostNameType.Dns&&
    Uri.CheckHostName(domain)==UriHostNameType.Dns&&name.EndsWith("."+domain,StringComparison.OrdinalIgnoreCase);
  }
  static string Directory05(string server,string domain,bool requireWritable){
   Check(Name05(server,domain),"Nome del controller non valido.");
   Check(Dns.GetHostAddresses(server).Length>0,"Il DNS non risolve "+server);
   var auth=AuthenticationTypes.Secure|AuthenticationTypes.Signing|AuthenticationTypes.Sealing|AuthenticationTypes.ServerBind;
   using(var root=new DirectoryEntry("LDAP://"+server+"/RootDSE",null,null,auth)){
    root.RefreshCache(new[]{"dnsHostName","defaultNamingContext","dsServiceName","isSynchronized"});
    Check(String.Equals(Convert.ToString(root.Properties["dnsHostName"].Value),server,StringComparison.OrdinalIgnoreCase),"Identità LDAP inattesa su "+server);
    Check(String.Equals(Convert.ToString(root.Properties["isSynchronized"].Value),"TRUE",StringComparison.OrdinalIgnoreCase),"Directory non sincronizzata su "+server);
    string partition=Convert.ToString(root.Properties["defaultNamingContext"].Value);
    Check(String.Equals(partition,"DC="+domain.Replace(".",",DC="),StringComparison.OrdinalIgnoreCase),"Dominio LDAP inatteso su "+server);
    if(requireWritable){
     string ntds=Convert.ToString(root.Properties["dsServiceName"].Value);
     Check(ntds.StartsWith("CN=NTDS Settings,",StringComparison.OrdinalIgnoreCase),"Identità NTDS non disponibile.");
     using(var obj=new DirectoryEntry("LDAP://"+server+"/"+ntds,null,null,auth)){
      obj.RefreshCache(new[]{"msDS-isRODC"});
      Check(String.Equals(Convert.ToString(obj.Properties["msDS-isRODC"].Value),"False",StringComparison.OrdinalIgnoreCase),"Controller alternativo in sola lettura o non verificabile.");
     }
    }
    return partition;
   }
  }
  public static bool Replica05(int result,DateTime last,DateTime now){
   return result==0&&last>now.AddHours(-24)&&last<=now.AddMinutes(5);
  }
  public static void CheckTopology05(Plan j,int count,string domain,string pdc,IEnumerable<string> other){
   Check(count>0&&j.SingleDC==(count==1),"Numero di DC cambiato o non verificabile. Riprepara il piano.");
   Check(j.Domain05==domain&&j.Pdc05==pdc&&Name05(pdc,domain),"Dominio o ruolo PDC cambiato. Riprepara il piano.");
   Check(j.SingleDC?!j.Coordinate05&&j.Partner05=="":other.Contains(j.Partner05)&&Name05(j.Partner05,domain),"Secondo controller non confermato.");
  }
  public static void DirectoryCheck05(Plan j,HostInfo h,bool prepare,Log log){
   Check(h.Role>=4&&j.PermitDC&&(prepare?DcLocal05(j,h):CanReboot(j,h)),"Ruolo, consensi, servizi AD o condivisioni SYSVOL e NETLOGON da verificare.");
   Check(!j.Running.Contains("DNS",StringComparer.OrdinalIgnoreCase)||h.Running.Contains("DNS",StringComparer.OrdinalIgnoreCase),"Servizio DNS locale non più attivo.");
   using(var domain=Domain.GetComputerDomain())
   using(var master=domain.PdcRoleOwner){
    string name=domain.Name.ToLowerInvariant(),pdc=master.Name.ToLowerInvariant();
    string local=Environment.MachineName.ToLowerInvariant()+"."+name;
    var controllers=domain.DomainControllers.Cast<DomainController>().ToList();
    try{
     var here=controllers.SingleOrDefault(x=>String.Equals(x.Name,local,StringComparison.OrdinalIgnoreCase));
     var names=controllers.Select(x=>x.Name.ToLowerInvariant()).ToList();
     Check(here!=null&&names.Contains(pdc)&&names.Distinct().Count()==names.Count,"Inventario dei controller incompleto.");
     var other=names.Where(x=>x!=local).OrderBy(x=>x).ToList();
     string partition=Directory05(local,name,false);
     if(prepare){
      j.Domain05=name;j.Pdc05=pdc;j.SingleDC=other.Count==0;
      if(!j.SingleDC){
       string last="";
       foreach(var remote in other)try{Directory05(remote,name,true);j.Partner05=remote;break;}catch(Exception ex){last=Err(ex);}
       Check(j.Partner05!="","Nessun secondo DC scrivibile raggiungibile con DNS e LDAP. "+last);
      }
     }
     CheckTopology05(j,names.Count,name,pdc,other);
     if(!prepare&&!j.SingleDC)Directory05(j.Partner05,name,true);
     int links=0;
     foreach(ReplicationNeighbor n in here.GetAllReplicationNeighbors()){
      if(!String.Equals(n.PartitionName,partition,StringComparison.OrdinalIgnoreCase))continue;
      links++;
      Check(Replica05(n.LastSyncResult,n.LastSuccessfulSync.ToUniversalTime(),DateTime.UtcNow),
       "Replica AD da verificare. Ultimo esito "+n.LastSyncResult+", ultimo successo "+n.LastSuccessfulSync+".");
     }
     Check(j.SingleDC?links==0:links>0,"Relazioni di replica incoerenti con il numero di DC.");
     Check(here.GetReplicationConnectionFailures().Count==0,"Active Directory segnala problemi nelle connessioni di replica.");
     if(log!=null)log.Info("Controlli","Verificati servizi e condivisioni AD, DNS e LDAP • "+local+" • "+(j.SingleDC?"unico DC autorizzato":"altro DC "+j.Partner05+" • collegamenti di replica del dominio "+links));
    }finally{foreach(var d in controllers)d.Dispose();}
   }
  }
  public static string Share05(Plan j){
   Check(j.PermitDC&&!j.SingleDC&&j.Coordinate05&&Name05(j.Pdc05,j.Domain05),"Coordinamento DC non autorizzato.");
   return @"\\"+j.Pdc05+@"\RAMDAC-PM$\Riavvio-DC.lock";
  }
  public static string Owner05(Plan j){return j.Host+" / "+j.Id;}
  public static void Acquire05(string file,string owner){
   using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    byte[] b=Utf.GetBytes(owner);f.Write(b,0,b.Length);f.Flush(true);
   }
  }
  public static void Release05(string file,string owner){
   Check(File.ReadAllText(file)==owner,"Non rimuovo il blocco di un altro intervento.");File.Delete(file);
  }
  public static void Release05(Plan j,Log log){
   if(!j.Coordinate05)return;
   Release05(Share05(j),Owner05(j));log.Info("Riavvio","Verifiche terminate. Rilasciato il blocco sul PDC.");
  }
 }
 public partial class Dashboard {
  bool DcConsent05(Plan j){
   PM.Check(j.PermitDC&&j.Domain05!="","Autorizza il riavvio del DC e verifica il dominio.");
   if(j.SingleDC)return Confirm("Unico controller di dominio",
    "Per "+j.Domain05+" risulta solo "+j.Host+". Durante il riavvio potrebbero mancare l’autenticazione, i criteri e il DNS. Conferma di aver verificato che sia davvero l’unico DC e che l’interruzione sia autorizzata.","Autorizzo l’interruzione");
   var answer=MessageBox.Show(this,"Secondo DC verificato • "+j.Partner05+
    "\r\n\r\nVuoi usare il blocco condiviso sul PDC?\r\n\r\nSì • richiede la condivisione privata \\\\"+j.Pdc05+@"\RAMDAC-PM$"+
    ". Se occupata o non accessibile, il riavvio sarà saltato.\r\n\r\nNo • confermo di aver separato manualmente gli interventi su tutti i DC. Non c’è un blocco comune.\r\n\r\nAnnulla • torna al piano.",
    "Coordinamento dei controller",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button3);
   if(answer==DialogResult.Cancel)return false;
   j.Coordinate05=answer==DialogResult.Yes;return true;
  }
 }
}