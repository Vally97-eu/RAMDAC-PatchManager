using System;
using System.Collections.Generic;
using System.Linq;

namespace Ramdac {
 sealed partial class SimWindows {
  public List<long> ReadTimes=new List<long>();
  public DefenderSample ReadSignatures(int milliseconds){
   ReadTimes.Add(Utc);
   string text=Signatures.Dequeue();
   if(text=="negato")throw new UnauthorizedAccessException("Accesso negato");
   if(text=="lento"){WaitSignatures(milliseconds);throw new TimeoutException("Timeout del provider simulato");}
   return new DefenderSample{Version=text,Updated="2026-12-27T08:13:33+01:00"};
  }
  public void WaitSignatures(int milliseconds){Utc+=milliseconds*TimeSpan.TicksPerMillisecond;}
  public Queue<string> Signatures=new Queue<string>();
 }
 public static partial class Tests {
  const string Goal="1.467.199.0";
  static SimOffer SignatureOffer(string version){
   return new SimOffer(710,"2267602","Security Intelligence Update for Microsoft Defender Antivirus - KB2267602 (Version "+version+")");
  }
  public static void DefenderTests(){
   foreach(string before in new[]{Goal,"1.467.200.0"}){
    var offer=SignatureOffer(Goal);
    var j=WindowsPlan(offer);
    var machine=new SimWindows{Offers={offer},Utc=PM.Now};
    machine.Signatures.Enqueue(before);
    PM.InstallWindows(j,new Log(PM.Folder(j.Id)),machine);
    Assert(machine.Installs==0&&j.Live.Excluded==1&&j.Live.Ok==0&&!PM.RestartRequested(j,true),"D1 • firme già presenti o superate prima dell’avvio");
   }
  }
 }
}
