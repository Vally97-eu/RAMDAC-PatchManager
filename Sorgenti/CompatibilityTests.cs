using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Ramdac {
 public static partial class Tests {
  static Patch ScanPlatform(SimWindows machine,string title){
   machine.Offers.Single().Title=title;
   return PM.Scan(new Log(null),new Dictionary<string,object>(),machine).Single();
  }
  static void CompatibilityTests(){
   var choices=new Dictionary<Patch,bool>();
   foreach(bool allowed in new[]{true,false}){
    var titles=allowed?new[]{
     "Cumulative Update for Windows Server 2022 (OS Build 20348.2402)",
     "2026-03-10 .NET Framework 4.8.1 per Windows Server 2022 x64","Windows Server 2022 (KB2019123)"
    }:new[]{"Windows Server 2022 (build 17763)","Windows Server 2022 – 24 H2","Windows Server 2019 R2",
     "Windows Server 2022 + Windows Server 2019","Windows Server 2022 (OS Builds 20348.1 and 17763.2402)"};
    foreach(string title in titles){
     for(int stage=0;stage<3;stage++){
      var offer=new SimOffer(910+choices.Count,"5143584",""){Product="Microsoft Server operating system-21H2"};
      var agent=new SimWindows{Offers={offer}};agent.Host.Build=20348;
      var p=ScanPlatform(agent,stage==0?title:"Windows Server 2022");
      var plan=WindowsPlan();plan.Updates.Add(p);
      if(stage==0)choices.Add(p,allowed);
      Assert(p.Allowed==(stage!=0||allowed)&&(PM.WindowsPlanNote(plan)=="")==p.Allowed,"04-02c • anteprima "+p.Name+" "+p.Reason);
      if(stage==1)offer.Title=title;
      if(stage==2)agent.AfterDownload=()=>offer.Title=title;
      PM.InstallWindows(plan,new Log(null),agent);
      bool run=stage==0&&allowed;
      Assert(agent.Installs==(run?1:0)&&agent.Downloads==(run||stage==2?1:0)&&plan.Live.Excluded==(run?0:1),
       "04-02c • fase "+stage+" "+title);
     }
    }
   }
   using(var window=new Dashboard())window.CheckPlatformChoices(choices,Assert);
   int[] builds={7601,9200,9600,14393,17763,20348,26100};
   string[] releases={"2008 R2","2012","2012 R2","2016","2019","2022","2025"};
   string[] versions={"6.1","6.2","6.3","10.0","10.0","10.0","10.0"};
   string[] labels={"2008 R2","2012","2012 R2","1607","1809","21H2","24H2"};
   for(int i=0;i<builds.Length;i++){
    string name="Windows Server "+releases[i];
    var offer=new SimOffer(980+i,"2019123",name){Product=name};
    var machine=new SimWindows{Offers={offer}};machine.Host.Build=builds[i];
    Action<string,bool> check=(title,expected)=>{
     var p=ScanPlatform(machine,title);
     Assert(p.Allowed==expected&&(expected||p.Details.Contains(p.Reason.Split('(')[0].Trim())),
      "04-02c • "+builds[i]+" "+title+" → "+p.Reason);
    };
    foreach(string suffix in new[]{"",".1",".2019",".2402",".99999"}){
     check(name+" (OS Build "+builds[i]+suffix+")",true);
     check(name+" (Build del sistema operativo "+builds[i]+suffix+")",true);
     check("Build SO: "+versions[i]+"."+builds[i]+suffix+" per "+name,true);
    }
    foreach(string language in new[]{"Microsoft server operating system version ","Sistema operativo Microsoft Server versione "}){
     check(language+labels[i]+" per sistemi basati su x64",true);
     check(language+labels[(i+1)%builds.Length],false);
    }
    foreach(string prefix in new[]{"2026-12","03/2026","10/03/2026","December 2026","Dicembre 2026",
     ".NET Framework 3.5, 4.8.2019.1 e 4.8.1","KB 2019123","Pacchetto 12345","SSU 10.0.17763.2019"})
     check(prefix+" "+name+" AMD64",true);
    check(name+" x86_64",true);
    check(name+" (Build "+builds[i]+", revisione 2019)",true);
    check(name+" (OS Build "+builds[i]+" (UBR 2402))",true);
    check(name+" (OS Build "+builds[i]+", revision 2019) / "+releases[(i+1)%builds.Length],false);
    check(name.Replace(" R2"," (R2)"),true);
    check(name+" / 99999",false);
    check(name+" (build "+builds[i]+" – 99999)",false);
    check(name+" (OS Build "+builds[i]+".2402) KB2019 / ARM64",false);
    check(name+" (OS Build "+builds[i]+".2402) versione sconosciuta",false);
    check(name+" (OS Build "+builds[i]+".2402) "+releases[(i+1)%builds.Length],false);
    check(".NET Framework 4.8 (version 4.8.2019.1) per "+name,true);
    check(name+" (version "+versions[i]+")",true);
    check(name+" (.NET Framework versione 4.8.2019.1)",true);
    check(name+" (Build "+builds[i]+" / "+labels[i]+")",true);
    check(name+" (Build "+builds[i]+" / "+labels[(i+1)%builds.Length]+")",false);
    check("Pacchetto 17763 "+name,true);
    check("12-2026 "+name+" (KB-2019)",true);
    foreach(string arch in new[]{"x86","ARM64","IA-64","32-bit","arm64-based","AArch64","x64 / x86"})
     check(name+" "+arch,false);
    foreach(string qualifier in new[]{"build sconosciuta","build 123","Build 99999","Build "+builds[i]+".xyz",
     "versione non nota","version 23H2","Build "+builds[i]+"/99999","Build "+builds[i]+" e 99999.1"})
     check(name+" ("+qualifier+")",false);
    for(int k=0;k<builds.Length;k++){
     check(name+" / Windows Server "+releases[k],i==k);
     check(name+" (build "+builds[k]+".2022)",i==k);
     check(name+" ("+builds[k]+")",i==k);
     check(name+" (build "+builds[i]+".1 | build "+builds[k]+".2)",i==k);
     check(name+" (Build "+builds[i]+" / "+builds[k]+")",i==k);
     check(name+" (OS builds "+builds[i]+".1, "+builds[k]+".2)",i==k);
     check(name+" versione "+versions[k]+"."+builds[k]+".2019",i==k);
     offer.Product="Windows Server "+releases[k];check(name,i==k);offer.Product=name;
    }
    var evidence=ScanPlatform(machine,name+" (OS Build "+builds[i]+".2402)");
    Assert(evidence.Details.Contains("Build nel titolo • "+builds[i]+" • revisione 2402")&&evidence.Key.EndsWith("/1"),
     "04-02c • revisione OS e revisione WUA distinte "+builds[i]);
    machine.Host.X64=false;check(name,false);machine.Host.X64=true;
    machine.Host.Server=false;check(name,false);machine.Host.Server=true;
    offer.Revision="0";check(name,false);offer.Revision="1";
    offer.Product=null;check(name,false);
   }
  }
 }
 public partial class Dashboard {
  internal void CheckPlatformChoices(Dictionary<Patch,bool> choices,Action<bool,string> check){
   PM.Check(PM.Testing,"Solo simulazione");testWindow06=true;Opacity=0;ShowInTaskbar=false;Show();OpenSection06("windows");
   foreach(var pair in choices){
    var p=pair.Key;var item=Row(patches,p,p.Name,p.KB,p.Reason);item.Checked=true;
    check(item.Checked==pair.Value,"04-02c • singola "+p.Name);item.Checked=false;
   }
   Inside(this).OfType<Button>().Single(b=>b.Text=="Seleziona patch Windows").PerformClick();
   foreach(ListViewItem item in patches.Items)check(item.Checked==choices[(Patch)item.Tag],"04-02c • massiva "+item.Text);
  }
 }
}
