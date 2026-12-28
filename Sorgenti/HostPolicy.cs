using System;
using System.Linq;

namespace Ramdac {
internal static class HostPolicy {
 internal static bool Legacy(int build){return build==7601||build==9200||build==9600;}

 // PRODUCT_* documentati per GetProductInfo. Dal 2012 la SKU da sola non distingue Core.
 static readonly int[] Desktop2008={7,8,10,17,20,21,22,23,29,33,36,37,38};
 static readonly int[] Core2008={12,13,14,39,40,41,42,43,44,45,46,63};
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
  return h.WindowsIssue;
 }
}
}
