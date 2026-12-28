using System;
namespace Ramdac {
public static partial class Tests {
 internal static HostInfo LegacyHost(int build){
  return new HostInfo{Build=build,Server=true,Role=3,Sku=7,X64=true,GuiShell=build!=7601};
 }
 static void HostTests(){
  foreach(var build in new[]{7601,9200,9600}){
   var h=LegacyHost(build);
   Assert(h.Eligible,"L1 • desktop x64 "+build);
   h.X64=false;Assert(!h.Eligible&&h.BlockReason.Contains("x64"),"L2 • x86 "+build);
   h.X64=true;h.Cluster=true;Assert(!h.Eligible&&h.BlockReason.Contains("Cluster"),"L2 • cluster "+build);
   h.Cluster=false;h.Server=false;Assert(!h.Eligible&&h.BlockReason.Contains("Client"),"L2 • client "+build);
   h.Server=true;h.Sku=0;Assert(!h.Eligible&&h.BlockReason.Contains("SKU"),"L2 • SKU ignota "+build);
   h.Sku=build==7601?13:7;h.Core=build!=7601;h.GuiShell=false;
   Assert(!h.Eligible&&h.BlockReason.Contains("Core"),"L2 • Core "+build);
   if(build!=7601){
    h.Core=false;h.GuiManagement=true;
    Assert(!h.Eligible&&h.BlockReason.Contains("minima"),"L2 • interfaccia minima "+build);
    h.GuiManagement=false;
    Assert(!h.Eligible&&h.BlockReason.Contains("ServerLevels"),"L2 • desktop non confermato "+build);
   }
  }
  foreach(var build in new[]{7601,9200,9600,20348}){
   var h=LegacyHost(build);
   h.Role=5;h.IsGuest=true;
   string provider="";
   PM.ReadHyper(h,true,true,true,true,ns=>{provider=ns;return new System.Collections.Generic.List<Guest05>();});
   Assert(provider==(build==7601?@"root\virtualization":@"root\virtualization\v2"),"L3 • provider "+build);
   Assert(h.Eligible&&h.Hyper&&h.IsGuest==true&&h.Role==5&&h.Guests.Count==0,"H1 • DC virtualizzato e host con zero VM "+build);
   PM.ReadHyper(h,true,true,true,true,ns=>{throw new UnauthorizedAccessException("accesso negato");});
   Assert(!h.Eligible&&h.BlockReason.Contains("accesso negato")&&h.Guests==null,"L3 H2 • provider negato "+build);
   PM.ReadHyper(h,true,true,false,true,null);
   Assert(!h.Eligible&&h.BlockReason.Contains("vmms fermo"),"H2 • servizio fermo "+build);
   PM.ReadHyper(h,false,false,false,true,null);
   Assert(!h.Hyper&&h.Eligible&&h.RoleDetails.Contains("chiave vmms presente"),"H2 • chiave residua con ruolo escluso "+build);
   PM.ReadHyper(h,null,false,false,true,null);
   Assert(!h.Hyper&&!h.Eligible,"H2 • chiave sola e ruolo ignoto "+build);
  }
  Assert(LegacyHost(7600).BlockReason.Contains("SP1"),"L2 • RTM non ammessa");
 }
}
}
