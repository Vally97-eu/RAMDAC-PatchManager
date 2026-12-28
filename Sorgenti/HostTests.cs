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
  Assert(LegacyHost(7600).BlockReason.Contains("SP1"),"L2 • RTM non ammessa");
 }
}
}
