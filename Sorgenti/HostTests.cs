using System;
namespace Ramdac {
public static partial class Tests {
 internal static HostInfo LegacyHost(int build){
  var h=new HostInfo{Build=build,GB=40,Server=true,Role=3,Sku=7,X64=true,GuiShell=build!=7601};
  PM.ReadHyper(h,false,false,false,false,null);
  return h;
 }
 static void HostTests(){
  var check=LegacyHost(7601);check.WindowsIssue="Origine non verificata";check.Reboot=true;
  Assert(check.Summary().Contains("Riavvio pendente"),"O7 • stato del riavvio indipendente dall’origine");
  check.Reboot=false;check.RestartIssue="Stato del riavvio non verificato";
  Assert(check.Summary().Contains(check.RestartIssue)&&!check.Summary().Contains("Nessun riavvio"),"O7 • riavvio ignoto");
  foreach(var build in new[]{7601,9200,9600}){
   var h=LegacyHost(build);
   PM.CheckDraftHost(h,10);
   Reject(()=>PM.CheckDraftHost(h,41),"P3 • spazio mancante in anteprima "+build);
   h.Reboot=true;Reject(()=>PM.CheckDraftHost(h,10),"P3 • riavvio pendente "+build);h.Reboot=false;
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
  foreach(var build in new[]{7601,9200,9600,20348}){
   var h=LegacyHost(build);
   foreach(bool deferred in new[]{true,false}){
    var j=new Plan{Role=3,Build=build,Deferred=deferred,HostEvidence=PM.HostSnapshot(h)};
    PM.CheckSnapshot(j,h);
    Assert(h.Write,"L1 • autorizzabile "+build+" pianificato "+deferred);
    h.Role=4;
    Reject(()=>PM.CheckSnapshot(j,h),"H3 • ruolo variato "+build);
    h.Role=3;
    h.IsGuest=true;
    Reject(()=>PM.CheckSnapshot(j,h),"H3 • virtualizzazione variata "+build);
    h.IsGuest=null;
    j.HostEvidence=null;
    Reject(()=>PM.CheckSnapshot(j,h),"H3 • storico senza ruoli "+build);
   }
   var list=new System.Collections.Generic.List<Guest05>{
    new Guest05{Id="1",Name="VM1",State=3,Health=5,Status=2},
    new Guest05{Id="2",Name="VM2",State=3,Health=5,Status=2}};
   PM.ReadHyper(h,true,true,true,true,ns=>list);
   var plan=new Plan{Build=build,Role=3,PermitHost=true,HostEvidence=PM.HostSnapshot(h)};
   list.Reverse();
   PM.CheckSnapshot(plan,h);
   list[0].State=2;
   Reject(()=>PM.CheckSnapshot(plan,h),"H3 • accensione "+build);
   list[0].State=3;list[0].Id="3";
   Reject(()=>PM.CheckSnapshot(plan,h),"H3 • sostituzione a parità di numero e stato "+build);
   list.RemoveAt(0);
   Reject(()=>PM.CheckSnapshot(plan,h),"H3 • rimozione VM spenta "+build);
  }
  var webCore=LegacyHost(7601);webCore.Sku=29;
  Assert(!webCore.Eligible&&webCore.BlockReason.Contains("Core"),"L2 • SKU Web Server Core 0x1D");
  Assert(LegacyHost(7600).BlockReason.Contains("SP1"),"L2 • RTM non ammessa");
 }
}
}
