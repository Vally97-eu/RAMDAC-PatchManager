using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Ramdac {
internal sealed class InventoryRow06 : Dictionary<string,string> {
 public InventoryRow06():base(StringComparer.OrdinalIgnoreCase){}
 public string Value(string key){
  string value;
  return TryGetValue(key,out value)&&value!=null?value.Trim():"";
 }
}

public sealed class Inventory06 {
 public string Summary="",Details="";
 const string Unknown="Non determinato";
 int? domainRole;
 bool? hyper;

 public string Conflict(HostInfo host){
  if(host==null)return "";
  var issues=new List<string>();
  if(domainRole.HasValue&&domainRole.Value!=host.Role)
   issues.Add("DomainRole "+domainRole+" nell’inventario, "+host.Role+" nel piano");
  if(hyper.HasValue&&hyper.Value!=host.Hyper)
   issues.Add("Hyper-V "+Yes(hyper)+" nell’inventario, "+Yes(host.Hyper)+" dal controllo operativo di ruolo, servizio e provider");
  return issues.Count==0?"":"Dati discordanti. "+String.Join(". ",issues)+
   ". Restano validi i vincoli operativi. Aggiorna i dati e ripeti la verifica del piano.";
 }

 public static Task<Inventory06> ReadAsync(string archive){
  PM.Check(!PM.Testing,"Inventario Windows escluso dalla simulazione.");
  return ReadAsync(Environment.MachineName,System.IO.Path.GetPathRoot(Environment.SystemDirectory),
   archive,WindowsInventory06.Read,WindowsInventory06.TimeoutMs);
 }

 internal static async Task<Inventory06> ReadAsync(string machine,string system,string archive,
  Func<string,Task<InventoryRow06[]>> read,int timeout){
  var names=new[]{"Win32_ComputerSystem","Win32_ServerFeature","Registro","Registro vmms","Msvm_ComputerSystem",
   "Win32_OperatingSystem","Win32_Service","Win32_Volume"};
  var found=await Task.WhenAll(names.Select(n=>Source.Read(n,read,timeout))).ConfigureAwait(false);
  return Present(machine,system,archive,found.ToDictionary(x=>x.Name));
 }

 sealed class Source {
  public string Name,Note;
  public InventoryRow06[] Rows=new InventoryRow06[0];
  public InventoryRow06 One {get{return Rows.Length==1?Rows[0]:new InventoryRow06();}}

  static async Task<Source> Collect(string name,Func<string,Task<InventoryRow06[]>> read){
   var source=new Source{Name=name};
   try{
    source.Rows=await read(name).ConfigureAwait(false);
    source.Note=source.Rows.Length==0?"nessun dato restituito":"lettura riuscita";
   }catch(Exception e){
    source.Note=Reason(e);
   }
   return source;
  }
  public static async Task<Source> Read(string name,Func<string,Task<InventoryRow06[]>> read,int timeout){
   var work=Collect(name,read);
   var source=await Task.WhenAny(work,Task.Delay(timeout)).ConfigureAwait(false)==work
    ?await work.ConfigureAwait(false):new Source{Name=name,Note="tempo scaduto dopo "+timeout+" ms"};
   source.Note=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" • "+name+" • "+source.Note;
   return source;
  }
 }

 static Inventory06 Present(string machine,string system,string archive,Dictionary<string,Source> sources){
  var computer=sources["Win32_ComputerSystem"].One;
  var features=sources["Win32_ServerFeature"].Rows;
  var registry=sources["Registro"].One;
  string vmms=sources["Registro vmms"].One.Value("vmms");
  var provider=sources["Msvm_ComputerSystem"].One;
  var result=new Inventory06();
  int role;
  if(Int32.TryParse(computer.Value("DomainRole"),out role)&&role>=0&&role<=5)result.domainRole=role;
  bool part;
  string domain=!Boolean.TryParse(computer.Value("PartOfDomain"),out part)?Unknown:
   part?Available(computer.Value("Domain"),"sì (nome assente)"):"no";
  bool? guest=IsGuest(computer);
  bool? installed=Installed(features,"20");
  int guests;
  bool managed=Int32.TryParse(provider.Value("Guests"),out guests)&&guests>=0;
  var services=sources["Win32_Service"].Rows;
  var vmService=services.FirstOrDefault(x=>String.Equals(x.Value("Name"),"vmms",StringComparison.OrdinalIgnoreCase));
  var evidence=new HyperEvidence(installed,vmService!=null,vmService==null?(bool?)null:vmService.Value("State")=="Running",managed?(int?)guests:null);
  result.hyper=evidence.Host;
  var os=sources["Win32_OperatingSystem"].One;
  string caption=os.Value("Caption"),build=os.Value("BuildNumber");
  string edition=caption!=""?caption:registry.Value("ProductName")!=""?
   registry.Value("ProductName")+" (Registro)":build!=""?"Windows build "+build+" (WMI)":"Edizione non determinata";
  result.Summary=machine+" • "+edition+"\r\nDominio "+domain+" • DC "+Yes(result.domainRole.HasValue?(bool?)(role>=4):null)
   +" • VM "+Yes(guest)+" • Host Hyper-V "+Yes(result.hyper);
  var details=new List<string>{
   result.Summary,
   "Win32_OperatingSystem • Caption "+Available(caption,"assente")+" • build "+Available(build,"assente")+
    " • architettura "+Available(os.Value("OSArchitecture"),"assente"),
   "Win32_ComputerSystem • DomainRole "+(result.domainRole.HasValue?role.ToString():"assente o non valido")+
    " • PartOfDomain "+Available(computer.Value("PartOfDomain"),"assente"),
   "Produttore "+Available(computer.Value("Manufacturer"),"assente")+" • modello "+Available(computer.Value("Model"),"assente")+
    (guest.HasValue?"":" • elementi insufficienti per riconoscere una VM"),
   "",
   "Ruoli da Win32_ServerFeature e servizi da Win32_Service",
   "Hyper-V • installato "+Yes(installed)+" • gestione vmms "+Service(services,"vmms"),
   "Registro • chiave vmms "+(vmms=="True"?"presente":vmms=="False"?"assente":Unknown)+
    " (da sola non conferma il ruolo)",
   "Provider Msvm_ComputerSystem "+provider.Value("Namespace")+" • VM enumerate "+(managed?guests.ToString():Unknown),
   evidence.Issue==""?"":"Piano sospeso • "+evidence.Issue,
   RoleLine("DNS",features,"13",services,"DNS"),
   RoleLine("DHCP",features,"12",services,"DHCPServer"),
   RoleLine("File Server",features,"255",services,"LanmanServer")
  };
  AddVolumes(details,sources["Win32_Volume"].Rows,system,archive);
  details.Add("\r\nUltima lettura locale per fonte");
  details.Add("Per i dati mancanti verifica l’accesso alla fonte e aggiorna l’inventario.");
  details.AddRange(sources.Values.Select(s=>s.Note));
  result.Details=String.Join("\r\n",details);
  return result;
 }

 static void AddVolumes(List<string> details,InventoryRow06[] volumes,string system,string archive){
  details.Add("\r\nVolumi locali • Win32_Volume");
  // Il confronto è solo lessicale. Non apriamo né risolviamo cartelle, unità mappate o percorsi UNC.
  string systemRoot=VolumeRoot(volumes,system),archiveRoot=VolumeRoot(volumes,archive);
  foreach(var row in volumes.OrderBy(v=>v.Value("Name"))){
   string name=row.Value("Name");
   ulong bytes;
   string space=UInt64.TryParse(row.Value("FreeSpace"),out bytes)?
    (bytes/1073741824d).ToString("0.##")+" GiB liberi":"spazio non disponibile (FreeSpace assente o non valido)";
   details.Add(Available(name,"Volume senza nome")+" • "+space+
    (name==systemRoot?" • sistema":"")+(name==archiveRoot?" • archivio":"")+
    (row.Value("Error")==""?"":" • "+row.Value("Error")));
  }
  if(systemRoot==null)details.Add("Sistema "+system+" • volume locale non rilevato");
  if(archiveRoot==null)details.Add("Volume locale non rilevato • archivio non interrogato • "+archive);
 }
 static string VolumeRoot(InventoryRow06[] volumes,string path){
  if(String.IsNullOrEmpty(path)||path.Length<2||path[1]!=':')return null;
  string target=path.TrimEnd('\\')+"\\";
  return volumes.Select(v=>v.Value("Name")).Where(n=>n.Length>0&&target.StartsWith(n.TrimEnd('\\')+"\\",
   StringComparison.OrdinalIgnoreCase)).OrderByDescending(n=>n.Length).FirstOrDefault();
 }

 internal static string Reason(Exception e){
  var wmi=e as ManagementException;
  int code=wmi==null?e.HResult:(int)wmi.ErrorCode;
  string hex="0x"+code.ToString("X8");
  return e.Message.IndexOf(hex,StringComparison.OrdinalIgnoreCase)>=0?e.Message:e.Message+" ("+hex+")";
 }

 static string Available(string value,string fallback){return value!=""?value:fallback;}

 // ID indipendenti dalla lingua di Windows. La classe Win32_ServerFeature elenca solo le voci installate.
 internal static bool? Installed(InventoryRow06[] features,string id){
  if(features.Any(x=>x.Value("ID")==id))return true;
  return features.Length==0||features.Any(x=>x.Value("ID")=="")?(bool?)null:false;
 }

 static string Service(InventoryRow06[] services,string name){
  var service=services.FirstOrDefault(x=>String.Equals(x.Value("Name"),name,StringComparison.OrdinalIgnoreCase));
  if(service==null)return services.Length==0?Unknown:"assente";
  string state=service.Value("State");
  return state=="Running"?"attivo":state=="Stopped"?"fermo":state=="Paused"?"sospeso":Available(state,Unknown);
 }

 static string RoleLine(string name,InventoryRow06[] features,string id,InventoryRow06[] services,string service){
  return name+" • installato "+Yes(Installed(features,id))+" • servizio "+Service(services,service);
 }

 static string Yes(bool? value){return value.HasValue?(value.Value?"sì":"no"):Unknown;}
 internal static bool? IsGuest(InventoryRow06 computer){
  string model=computer.Value("Model").ToLowerInvariant();
  string maker=computer.Value("Manufacturer").ToLowerInvariant();
  if(maker=="vmware, inc."||maker=="qemu"||maker=="xen")return true;
  if(model=="virtual machine"||model=="virtualbox"||model=="kvm"||model.StartsWith("vmware"))return true;
  return null;
 }
}

internal static class WindowsInventory06 {
 internal const int TimeoutMs=5000;
 static readonly HashSet<string> pending=new HashSet<string>();

 public static Task<InventoryRow06[]> Read(string name){
  // L'attesa WMI può proseguire dopo il timeout. Impedire che Aggiorna accumuli altre copie.
  return Task.Factory.StartNew(()=>{
   lock(pending)if(!pending.Add(name))throw new InvalidOperationException("Lettura precedente ancora in corso.");
   try{return Local(name);}
   finally{lock(pending)pending.Remove(name);}
  },System.Threading.CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
 }
 internal static InventoryRow06[] Local(string name){
  PM.Check(!PM.Testing,"Inventario reale escluso dalla simulazione.");
  switch(name){
   case "Registro":
    string product=Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","ProductName",""));
    return new[]{new InventoryRow06{{"ProductName",product}}};
   case "Registro vmms":
    using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\vmms"))
     return new[]{new InventoryRow06{{"vmms",(key!=null).ToString()}}};
   case "Msvm_ComputerSystem":
    // La lettura esistente convalida anche il record dell'host locale prima di restituire zero VM.
    var os=Local("Win32_OperatingSystem").Single();
    string ns=PM.HyperNamespace(Int32.Parse(os.Value("BuildNumber")));
    return new[]{new InventoryRow06{{"Guests",PM.GuestsNow05(ns).Count.ToString()},{"Namespace",ns}}};
   case "Win32_ComputerSystem":return Query(name,"DomainRole,PartOfDomain,Domain,Manufacturer,Model","");
   case "Win32_OperatingSystem":return Query(name,"Caption,BuildNumber,OSArchitecture","");
   case "Win32_ServerFeature":return Query(name,"ID","");
   case "Win32_Service":return Query(name,"Name,State"," WHERE Name='vmms' OR Name='DNS' OR Name='DHCPServer' OR Name='LanmanServer'");
   case "Win32_Volume":return Query(name,"Name,FreeSpace"," WHERE DriveType=2 OR DriveType=3");
   default:throw new ArgumentException("Fonte di inventario sconosciuta");
  }
 }
 static InventoryRow06[] Query(string name,string fields,string filter){
  var rows=new List<InventoryRow06>();
  var options=new EnumerationOptions{Rewindable=false,Timeout=TimeSpan.FromMilliseconds(TimeoutMs)};
  using(var query=new ManagementObjectSearcher(@"root\cimv2","SELECT "+fields+" FROM "+name+filter,options))
  using(var results=query.Get())
   foreach(ManagementObject item in results)using(item){
    var row=new InventoryRow06();
    foreach(string field in fields.Split(',')){
     try{row[field]=Convert.ToString(item[field]);}
     catch(Exception e){
      if(name!="Win32_Volume")throw;
      row["Error"]=field+" • "+Inventory06.Reason(e);
     }
    }
    rows.Add(row);
   }
  return rows.ToArray();
 }
}
}
