using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Ramdac {
 internal interface IInstallerProcess : IDisposable {
  void Attach();
  void Resume();
  bool Active();
  int Exit();
 }
 // Prima associare il processo ancora sospeso. Non esiste un percorso alternativo senza controllo.
 internal sealed class InstallerProcess : IInstallerProcess {
  [StructLayout(LayoutKind.Sequential)] struct Startup {
   public int Size;
   public IntPtr Reserved,Desktop,Title;
   public uint X,Y,Width,Height,CharsX,CharsY,Attributes,Flags;
   public ushort Show,ReservedSize;
   public IntPtr Data,Input,Output,Error;
  }
  [StructLayout(LayoutKind.Sequential)] struct Handles {
   public IntPtr Process,Thread;
   public uint ProcessId,ThreadId;
  }
  [StructLayout(LayoutKind.Sequential)] struct Accounting {
   public long User,Kernel,PeriodUser,PeriodKernel;
   public uint Faults,Total,Running,Terminated;
  }
  [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)]
  static extern IntPtr CreateJobObject(IntPtr attributes,string name);
  [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)]
  static extern bool CreateProcess(string app,StringBuilder cmd,IntPtr process,IntPtr thread,bool inherit,uint flags,
   IntPtr env,string cwd,ref Startup startup,out Handles handles);
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool QueryInformationJobObject(IntPtr job,int kind,out Accounting info,int size,IntPtr returned);
  [DllImport("kernel32.dll",SetLastError=true)]static extern uint ResumeThread(IntPtr thread);
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetExitCodeProcess(IntPtr process,out int result);
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool TerminateProcess(IntPtr process,uint code);
  [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);

  readonly string executable,arguments;
  Handles child;
  IntPtr job;
  bool suspended;
  internal InstallerProcess(string exe,string args){executable=exe;arguments=args;}
  static void Require(bool ok,string phase){
   if(ok)return;
   int code=Marshal.GetLastWin32Error();
   throw new InvalidOperationException("Installer • "+phase+" • Win32 "+code+" • "+new Win32Exception(code).Message+
    ". Verificare vincoli dell’attività e processi prima di riprovare.");
  }
  public void Attach(){
   PM.Check(!PM.Testing,"Installer reale escluso dalla simulazione.");
   job=CreateJobObject(IntPtr.Zero,null);
   Require(job!=IntPtr.Zero,"creazione gruppo di processi");
   var startup=new Startup{Size=Marshal.SizeOf(typeof(Startup))};
   const uint Suspended=0x4,NoWindow=0x08000000;
   Require(CreateProcess(executable,new StringBuilder("\""+executable+"\" "+arguments),IntPtr.Zero,IntPtr.Zero,
    false,Suspended|NoWindow,IntPtr.Zero,PM.Repo,ref startup,out child),"creazione sospesa");
   suspended=true;
   Require(AssignProcessToJobObject(job,child.Process),"tracciamento non disponibile, avvio bloccato");
   PM.Check(Active(),"Processo non rilevato nel gruppo. Avvio bloccato.");
  }
  public void Resume(){
   uint previous=ResumeThread(child.Thread);
   Require(previous!=UInt32.MaxValue,"rilascio del processo");
   suspended=previous>1;
   PM.Check(previous==1,"Stato di sospensione inatteso. Verificare il processo.");
  }
  public bool Active(){
   Accounting data;
   Require(QueryInformationJobObject(job,1,out data,Marshal.SizeOf(typeof(Accounting)),IntPtr.Zero),"lettura processi attivi");
   return data.Running!=0;
  }
  public int Exit(){int code;Require(GetExitCodeProcess(child.Process,out code),"lettura codice finale");return code;}
  public void Dispose(){
   try{
    // Solo il processo appena creato che non ha mai eseguito istruzioni.
    if(suspended)Require(TerminateProcess(child.Process,1),"annullamento del processo sospeso "+child.ProcessId);
   }finally{
    if(child.Thread!=IntPtr.Zero)CloseHandle(child.Thread);
    if(child.Process!=IntPtr.Zero)CloseHandle(child.Process);
    if(job!=IntPtr.Zero)CloseHandle(job);
   }
  }
  internal static int Track(IInstallerProcess process,Action wait){
   using(process){
    process.Attach();process.Resume();
    while(process.Active())wait();
    return process.Exit();
   }
  }
  internal static int Execute(int build,string exe,string args){
   const int Limit=1800000;
   const string Timeout="Tempo installer superato. Processo non terminato forzatamente. Controllarlo manualmente.";
   if(!HostPolicy.Legacy(build)){
    using(var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=PM.Repo})){
     PM.Check(p.WaitForExit(Limit),Timeout);return p.ExitCode;
    }
   }
   var clock=Stopwatch.StartNew();
   return Track(new InstallerProcess(exe,args),()=>{PM.Check(clock.ElapsedMilliseconds<Limit,Timeout);Thread.Sleep(250);});
  }
 }
}
