using System;
using System.IO;
namespace Ramdac {
public static partial class Tests {
 static void PlanTests(){
  var t=new DateTime(2026,1,1,12,0,0,DateTimeKind.Utc).Ticks;
  var j=new Plan{Id=PM.NewId(),Host="server",Build=20348,HostEvidence="server",Source="WSUS",Boot="1",
   Deferred=true,Start=t,End=t+90*PM.Minute,Reboot=t+60*PM.Minute,BackupConfirmed=true};
  j.Apps.Add(new Choice{Before=new App(),Target=new Package{Version="24.09",Hash=new string('A',64)}});
  j.Updates.Add(new Patch{Key="KB:1",License="licenza"});
  PM.PlanWindow(j,t-PM.Minute);
  string key=PM.ConsentKey(j);
  PM.Approve(j,key);
  Directory.CreateDirectory(PM.Folder(j.Id));PM.PinApproval(j);PM.CheckPin(j);
  var replacement=PM.Parse<Plan>(PM.Json(j));replacement.Grace++;
  PM.Approve(replacement,PM.ConsentKey(replacement));
  Reject(()=>PM.CheckPin(replacement),"P1 sostituzione del piano e della sua impronta");
  Reject(()=>PM.PinApproval(replacement),"P3 consenso non sovrascrivibile");
  int effects=0;
  Action<Plan> run=p=>{PM.CheckStart(p,t,false);effects++;};
  foreach(var change in new Action<Plan>[] {p=>p.Host="altro",p=>p.Build++,p=>p.HostEvidence="DC",
   p=>p.Source="WU",p=>p.Apps[0].Target.Hash=new string('B',64),p=>p.Apps[0].AllowMissing=true,
   p=>p.Updates[0].Key="KB:2",p=>p.Updates[0].License="",p=>p.Start++,p=>p.End++,p=>p.Reboot++,
   p=>p.AllowSql=true,p=>p.PermitDC=true,p=>p.IgnoreDisconnected=true,p=>p.MarkGood=true,p=>p.BackupConfirmed=false}){
   var p=PM.Parse<Plan>(PM.Json(j));change(p);
   Reject(()=>PM.Approve(p,key),"P1 cambio prima del consenso");
   Reject(()=>run(p),"P1 piano cambiato prima dell’effetto");
  }
  Assert(effects==0,"P1 nessun effetto");
  PM.Put(PM.Active,j.Id);
  try{Reject(PM.Free,"P3 • piano già attivo, nessuna sovrapposizione");}
  finally{File.Delete(PM.Active);}
  j.Live.Ok++;j.State="Pianificata";j.Running.Add("vmms");j.Windows06=new WindowsRun();
  run(PM.Parse<Plan>(PM.Json(j)));Assert(effects==1,"P2 navigazione, esiti e log indipendenti");
  Reject(()=>PM.CheckStart(j,t,true),"P2 annullamento");
  Reject(()=>PM.CheckStart(j,t+5*PM.Minute,false),"P2 tolleranza scaduta");
  Reject(()=>PM.CheckStart(j,t-1,false),"P2 avvio anticipato");
  var zone=TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");
  Reject(()=>PM.Stamp(new DateTime(2026,10,25,2,30,0),zone),"P2 ora ambigua");
  Reject(()=>PM.Stamp(new DateTime(2026,3,29,2,30,0),zone),"P2 ora inesistente");
  Assert(PM.Stamp(new DateTime(2026,1,1,13,0,0),zone)==t,"P2 conversione UTC");
  j.Approval="";Reject(()=>run(j),"P3 piano storico senza consenso");
  j.BackupCheckedUtc=t-PM.BackupLifetime;j.BackupExpiresUtc=t;
  PM.Approve(j,PM.ConsentKey(j));Reject(()=>run(j),"P3 backup scaduto");
  Assert(!PM.CanDispatch("In esecuzione",false)&&!PM.CanDispatch("Pianificata",true)&&PM.CanDispatch("Pianificata",false),"P3 nessun doppio avvio");
  j.Deferred=false;j.Reboot=0;j.End=t+180*PM.Minute;j.BackupCheckedUtc=j.BackupExpiresUtc=0;
  PM.Approve(j,PM.ConsentKey(j));PM.CheckStart(j,t+6*PM.Minute,false);
  Reject(()=>PM.CheckStart(j,j.End,false),"P2 immediato senza rinvio della finestra");
  Assert(j.Start==t&&j.End==t+180*PM.Minute,"P2 invariati gli orari approvati");
 }
}}
