using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ramdac {
public static partial class Tests {
 sealed class SimProcess : IInstallerProcess {
  public bool Refuse,Started,Disposed;
  public int ActiveReads;
  public void Attach(){if(Refuse)throw new IOException("Job • errore 5");}
  public void Resume(){Started=true;}
  public bool Active(){return ++ActiveReads<3;}
  public int Exit(){return 3010;}
  public void Dispose(){Disposed=true;}
 }
 static void LegacyTests(){
  Assert(PM.DetailError(new System.Net.WebException("Prova",System.Net.WebExceptionStatus.SecureChannelFailure)).Contains("TLS 1.2"),"L4 TLS senza accesso di rete");
  Assert(PM.DetailError(new System.Net.WebException("Prova",System.Net.WebExceptionStatus.TrustFailure)).Contains("Certificato"),"L4 attendibilità separata da TLS");
  Assert(PM.Meaning(unchecked((int)0x800B0109)).Contains("Catena"),"L4 firma e catena");
  foreach(int build in new[]{7601,9200,9600}){
   foreach(string type in new[]{"exe","msi"})foreach(string arch in new[]{"x64","x86"}){
    string yaml="PackageIdentifier: 7zip.7zip\nPackageVersion: 24.09\nMinimumOSVersion: 10.0.14393.0\nInstallers:\n- Architecture: "+arch+
     "\n  InstallerType: "+type+"\n  InstallerUrl: https://7-zip.org/a/7z2409"+(arch=="x64"?"-x64":"")+"."+type+"\n  InstallerSha256: "+new string('A',64);
    var p=PM.FromYaml(yaml,"7zip.7zip",arch,"24.09",type);
    Reject(()=>PM.RequirePlatform(build,p),"L5 minimo globale "+build);
    p=PM.FromYaml(yaml+"\n  MinimumOSVersion: 6.1.7601.0",p.Id,arch,p.Version,type);
    PM.RequirePlatform(build,p);
    var saved=PM.Parse<Package>(PM.Json(p));PM.RequirePlatform(build,saved);
    Assert(saved.MinimumOS=="6.1.7601.0","L5 variante online e archivio "+build+" "+arch+" "+type);
    saved.MinimumOS="???";Reject(()=>PM.RequirePlatform(build,saved),"L5 minimo illeggibile");
    saved.MinimumOS="";saved.Version="99.01";saved.Url=p.Url.Replace("2409","9901");
    Reject(()=>PM.RequirePlatform(build,saved),"L5 versione senza evidenza");
    var after=new App{Id=p.Id,Version=p.Version,Arch=arch,Kind=type};
    Assert(PM.InstalledVersion(new[]{after},p)==after,"L5 registro coerente "+build);
    after.Version="24.08";Reject(()=>PM.InstalledVersion(new[]{after},p),"L5 versione precedente");
   }
   var proc=new SimProcess{Refuse=true};
   Reject(()=>InstallerProcess.Track(proc,()=>{}),"L5 gruppo non assegnabile "+build);
   Assert(!proc.Started&&proc.Disposed,"L5 nessun rilascio del processo "+build);
   proc=new SimProcess();
   Assert(InstallerProcess.Track(proc,()=>{})==3010&&proc.ActiveReads==3&&proc.Disposed,"L5 attesa dei figli e codice 3010 "+build);
   foreach(string source in new[]{"Windows Update","WSUS"})foreach(bool planned in new[]{false,true})
    LegacyFlow(build,source,planned);
  }
 }
 static void LegacyFlow(int build,string source,bool planned){
  var h=LegacyHost(build);h.Source=source;
  string product=build==7601?"Windows Server 2008 R2":build==9200?"Windows Server 2012":"Windows Server 2012 R2";
  var offer=new SimOffer(build,"100",(build==9600?"Aggiornamento .NET Framework per ":"Security Update for ")+product+" x64"){Product=product};
  var t=PM.Now;
  var agent=new SimWindows{Host=h,Offers={offer},Utc=t,RebootRequired=true};
  var j=WindowsPlan();var log=new Log(PM.Folder(j.Id));
  j.Source=source;j.Role=h.Role;j.Build=build;j.HostEvidence=PM.HostSnapshot(h);
  j.Updates=PM.Scan(log,new Dictionary<string,object>(),agent);j.State="Pianificata";j.Start=t;
  j.User="operatore";j.Deferred=planned;j.End=t+180*PM.Minute;j.BackupConfirmed=true;
  if(planned)j.Reboot=t+40*PM.Minute;
  PM.PlanWindow(j,planned?t-PM.Minute:t);PM.Approve(j,PM.ConsentKey(j));PM.PinApproval(j);PM.Save(j);
  string label="L6 "+build+" "+source+(planned?" SYSTEM":" immediato");
  if(planned){
   Assert(PM.TaskUser(j,"run")=="S-1-5-18"&&PM.TaskUser(j,"boot")=="S-1-5-18"&&PM.TaskUser(j,"show")==j.User,label+" identità attività");
   j=PM.Read<Plan>(PM.Record(j.Id));
   Reject(()=>PM.CheckStart(j,t+5*PM.Minute,false),label+" scaduto");
  }
  PM.CheckStart(j,t,false);j.State="In esecuzione";
  agent.BeforeEffect=()=>{PM.CheckPin(j);PM.CheckSnapshot(j,h);};
  PM.Start05(j);PM.InstallWindows(j,log,agent);
  Assert(agent.Installs==1&&PM.RestartRequested(j,true)&&j.Need&&j.Live.Ok==1,label+" esecuzione unica");
  Assert(planned?PM.CanReboot(j,h)&&PM.OnTime(PM.Slot05(j,t),j.Reboot):j.Reboot==0,label+" autorizzazione riavvio");
  agent.Offers.Clear();offer.IsInstalled=true;agent.Installed.Add(offer);
  for(int n=0;n<2;n++){
   j=PM.Read<Plan>(PM.Record(j.Id));PM.CheckPin(j);
   PM.VerifyWindows(j,log,agent,true);PM.Save(j);
   Assert(j.Live.Ok==1&&agent.Installs==1&&!PM.CanDispatch(j.State,false),label+" recupero "+(n+1));
  }
 }
}}
