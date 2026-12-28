using System;
using System.Linq;

namespace Ramdac {
// Misure indipendenti. Il numero di VM è disponibile solo dopo la verifica del record host.
internal sealed class HyperEvidence {
 internal readonly bool? Installed,ServiceRunning;
 internal readonly int? Count;
 internal readonly bool ServicePresent;
 internal HyperEvidence(bool? installed,bool present,bool? running,int? count){
  Installed=installed;ServicePresent=present;ServiceRunning=running;Count=count;
 }
 internal bool? Host {get{return Count.HasValue?(bool?)true:Installed;}}
 internal string Issue {
  get{
   if(!Installed.HasValue)return "Verificare il ruolo Hyper-V in Win32_ServerFeature (ID 20).";
   if(!Installed.Value){
    if(ServicePresent||Count.HasValue)return "Ruolo Hyper-V assente ma vmms o provider presente. Verificare Win32_ServerFeature e servizi.";
    return "";
   }
   if(!ServicePresent)return "Servizio vmms assente o non rilevato. Verificare Gestione servizi.";
   if(ServiceRunning!=true)return "Servizio vmms fermo o stato non confermato. Verificare Gestione servizi.";
   if(!Count.HasValue)return "Inventario VM non verificato. Controllare accesso al provider Msvm_ComputerSystem.";
   return "";
  }
 }
}

public static partial class PM {
 // Escludere etichette localizzate, ordine di enumerazione e dati volatili estranei ai ruoli.
 internal static void CheckDraftHost(HostInfo h,int reserve){
  Check(h.Eligible,h.BlockReason);
  Check(InstallSpace(h.GB,reserve),"Spazio sul sistema insufficiente. Liberi "+h.GB+" GB interi, richiesti "+reserve+" GB.");
  Check(!h.Reboot,"Riavvio già richiesto. Apri Server → Verifica riavvio e verifica le KB.");
 }
 public static string HostSnapshot(HostInfo h){
  Check(h.Eligible,h.BlockReason);
  var e=h.Evidence;
  Check(e!=null&&h.Role>=2&&h.Role<=5&&e.Host==h.Hyper&&e.Issue==""&&
   (!h.Hyper||h.Guests!=null&&h.Guests.Count==e.Count),"Ruoli o inventario VM incompleti. Ripetere l’analisi.");
  var guests=h.Hyper?h.Guests.OrderBy(g=>g.Id,StringComparer.Ordinal).Select(g=>g.Key).ToArray():null;
  return Digest(Json(new object[]{h.Build,h.Sku,h.X64,h.Role,h.IsGuest,h.Hyper,e.Installed,e.ServicePresent,e.ServiceRunning,guests}));
 }
 public static void CheckSnapshot(Plan j,HostInfo h){
  Check(!String.IsNullOrEmpty(j.HostEvidence),"Piano privo di verifica dei ruoli. Preparare una nuova anteprima e confermare.");
  Check(h.Eligible,h.BlockReason);
  Check(j.Build==h.Build&&j.Role==h.Role&&j.PermitHost==h.Hyper&&j.HostEvidence==HostSnapshot(h),
   "Sistema, ruoli o VM variati. Ripetere l’analisi del server e confermare un nuovo piano.");
 }
}

internal static class HostPolicy {
 internal static bool Legacy(int build){return build==7601||build==9200||build==9600;}

 // PRODUCT_* documentati per GetProductInfo. Dal 2012 la SKU da sola non distingue Core.
 static readonly int[] Desktop2008={7,8,10,17,20,21,22,23,33,36,37,38};
 static readonly int[] Core2008={12,13,14,29,39,40,41,42,43,44,45,46,63};
 static readonly int[] Server2012={7,8,21,22,33,50,79,80,95,96};

 internal static string BlockReason(HostInfo h){
  if(!h.Server)return "Richiesto Windows Server. Client o tipo di prodotto non verificato.";
  if(h.Build==7600)return "Windows Server 2008 R2 richiede SP1 (build 7601).";
  if(!Legacy(h.Build)&&h.Build!=14393&&h.Build!=17763&&h.Build!=20348&&h.Build!=26100)
   return "Build "+h.Build+" fuori dal profilo operativo.";
  if(!h.X64)return "Richiesto Windows Server x64.";
  if(h.Cluster)return "Cluster o servizio ClusSvc rilevato. Usare la procedura di manutenzione del cluster.";
  if(Legacy(h.Build)){
   if(h.Role<2||h.Role>5)return "Verificare DomainRole del server.";
   if(Core2008.Contains(h.Sku))return "SKU Server Core. È richiesto il desktop.";
   if(!(h.Build==7601?Desktop2008:Server2012).Contains(h.Sku))
    return "SKU "+h.Sku+" non riconosciuta per la build. Verificare Win32_OperatingSystem.";
   if(h.Build!=7601&&!h.GuiShell){
    if(h.GuiManagement)return "Interfaccia minima. È richiesta la shell grafica ServerGuiShell.";
    return h.Core?"Server Core. È richiesto il desktop.":"Desktop non confermato. Verificare ServerLevels e ServerGuiShell.";
   }
  }
  if(h.Core)return "Server Core. È richiesto il desktop.";
  if(h.RoleIssue!="")return h.RoleIssue;
  return h.WindowsIssue;
 }
}
}
