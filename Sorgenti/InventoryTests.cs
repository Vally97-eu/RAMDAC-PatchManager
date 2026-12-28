using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Ramdac {
public static partial class Tests {
 static Inventory06 ReadFixture(Dictionary<string,InventoryRow06[]> sources,string archive=@"C:\Pacchetti"){
  return Inventory06.ReadAsync("SIMULAZIONE","C:",archive,
   name=>Task.FromResult(sources.ContainsKey(name)?sources[name]:new InventoryRow06[0]),1000)
   .GetAwaiter().GetResult();
 }

 public static void InventoryTests(){
  HostTests();
  var data=new Dictionary<string,InventoryRow06[]>();
  foreach(int role in new[]{4,5}){
   data["Win32_ComputerSystem"]=new[]{new InventoryRow06{
    {"DomainRole",role.ToString()},{"PartOfDomain","True"},{"Domain","esempio.invalid"},
    {"Manufacturer","Microsoft Corporation"},{"Model","Virtual Machine"}}};
   var dc=ReadFixture(data);
   Assert(dc.Summary.Contains("DC sì")&&dc.Summary.Contains("VM sì")&&dc.Summary.Contains("esempio.invalid"),
    "U01 • DC "+role+" in VM e dominio distinti");
  }

  data["Win32_ServerFeature"]=new[]{new InventoryRow06{{"ID","20"}}};
  data["Msvm_ComputerSystem"]=new[]{new InventoryRow06{{"Guests","0"}}};
  var nested=ReadFixture(data);
  Assert(nested.Summary.Contains("Host Hyper-V sì")&&nested.Summary.Contains("VM sì")&&nested.Details.Contains("VM enumerate 0"),
   "U01 • host annidato, nessuna VM configurata");
  var control=new HostInfo{Role=5,Hyper=true};
  Assert(nested.Conflict(control)==""&&nested.Conflict(new HostInfo{Role=5}).Contains("Hyper-V")
   &&nested.Conflict(new HostInfo{Role=3,Hyper=true}).Contains("DomainRole")&&control.Role==5&&control.Hyper,
   "U01 • la divergenza certa richiede verifica senza modificare il controllo operativo");
  data.Remove("Msvm_ComputerSystem");
  data.Remove("Win32_ServerFeature");
  data["Registro vmms"]=new[]{new InventoryRow06{{"vmms","True"}}};
  var residual=ReadFixture(data);
  Assert(residual.Summary.Contains("Host Hyper-V Non determinato")&&residual.Details.Contains("chiave vmms presente")
   &&residual.Conflict(control)=="","U01 • la sola chiave vmms non conferma il ruolo");

  data["Win32_ServerFeature"]=new[]{new InventoryRow06{{"ID","20"}}};
  data["Win32_Service"]=new[]{new InventoryRow06{{"Name","vmms"},{"State","Stopped"}}};
  var stopped=ReadFixture(data);
  Assert(stopped.Details.Contains("vmms fermo")&&stopped.Details.Contains("Piano sospeso"),"H2 • servizio fermo segnalato per il piano");
  data.Remove("Win32_Service");
  data.Remove("Win32_ServerFeature");
  var blocked=new TaskCompletionSource<InventoryRow06[]>();
  var partial=Inventory06.ReadAsync("SIMULAZIONE","C:",@"C:\Pacchetti",name=>{
   if(name=="Win32_ComputerSystem")throw new UnauthorizedAccessException("accesso negato");
   if(name=="Msvm_ComputerSystem")return blocked.Task;
   if(name=="Win32_ServerFeature")return Task.FromResult(new[]{new InventoryRow06{{"ID","20"}}});
   return Task.FromResult(new InventoryRow06[0]);
  },25);
  Assert(partial.Wait(3000)&&partial.Result.Summary.Contains("Host Hyper-V sì")&&partial.Result.Summary.Contains("DC Non determinato")
   &&partial.Result.Details.Contains("accesso negato")&&partial.Result.Details.Contains("tempo scaduto")
   &&partial.Result.Conflict(control)=="","U01–02 • WMI negato e provider scaduto, resta visibile il ruolo installato");
  blocked.SetResult(new[]{new InventoryRow06{{"Guests","5"}}});
  Assert(!partial.Result.Details.Contains("VM enumerate 5"),"U02 • nessuna modifica dal provider tardivo");

  data["Win32_OperatingSystem"]=new[]{new InventoryRow06{{"BuildNumber","20348"},{"OSArchitecture","64 bit"}}};
  data["Registro"]=new[]{new InventoryRow06{{"ProductName","Prova registro"}}};
  data["Win32_ServerFeature"]=new[]{new InventoryRow06{{"ID","13"}},new InventoryRow06{{"ID","450"}}};
  data["Win32_Service"]=new[]{
   new InventoryRow06{{"Name","DNS"},{"State","Stopped"}},
   new InventoryRow06{{"Name","LanmanServer"},{"State","Running"}}};
  var incomplete=ReadFixture(data);
  Assert(incomplete.Summary.Contains("Prova registro (Registro)")&&incomplete.Details.Contains("Caption assente")
   &&incomplete.Details.Contains("build 20348")&&incomplete.Details.Contains("64 bit"),"U02 • edizione ripresa dal registro senza inferirla dalla build");
  Assert(incomplete.Details.Contains("DNS • installato sì • servizio fermo")
   &&incomplete.Details.Contains("File Server • installato no • servizio attivo")
   &&incomplete.Conflict(control).Contains("Hyper-V"),"U02 • servizi distinti dai ruoli e strumenti diversi da Hyper-V");
  data["Win32_OperatingSystem"][0]["Caption"]="Windows SIMULATO";
  Assert(ReadFixture(data).Summary.Contains("Windows SIMULATO"),"U02 • Caption ha precedenza sul registro");

  data["Win32_Volume"]=new[]{
   new InventoryRow06{{"Name",@"C:\"},{"FreeSpace","7516192768"}},
   new InventoryRow06{{"Name",@"D:\"},{"FreeSpace",""}},
   new InventoryRow06{{"Name",@"C:\Dati\"},{"FreeSpace","0"}}};
  var volumes=ReadFixture(data);
  Assert(volumes.Details.Contains(@"C:\ • 7 GiB liberi • sistema • archivio")&&volumes.Details.Contains(@"D:\ • spazio non disponibile"),
   "U02 • volume inaccessibile isolato e destinazioni coincidenti");
  Assert(ReadFixture(data,@"C:\Dati\Pacchetti").Details.Contains(@"C:\Dati\ • 0 GiB liberi • archivio")
   &&ReadFixture(data,@"\\esempio.invalid\Archivio").Details.Contains("archivio non interrogato"),
   "U02 • volume montato e archivio remoto senza interrogazione");
  Reject(()=>Inventory06.ReadAsync(@"C:\Simulazione").GetAwaiter().GetResult(),
   "U02 • raccolta reale vietata in simulazione");

  data["Win32_ComputerSystem"]=new[]{new InventoryRow06{
   {"DomainRole","3"},{"Manufacturer","VMware, Inc."},{"PartOfDomain","True"}}};
  data.Remove("Win32_ServerFeature");
  data["Msvm_ComputerSystem"]=new[]{new InventoryRow06{{"Guests","0"}}};
  var providerOnly=ReadFixture(data);
  Assert(providerOnly.Summary.Contains("VM sì")&&providerOnly.Summary.Contains("Host Hyper-V sì")
   &&providerOnly.Summary.Contains("DC no"),"U01 • provider locale confermato senza funzionalità leggibili, produttore VM e server membro");
  data["Win32_ComputerSystem"]=new[]{new InventoryRow06{{"Model","Sconosciuto"}}};
  data.Remove("Msvm_ComputerSystem");
  var unknown=ReadFixture(data);
  Assert(unknown.Summary.Contains("VM Non determinato")&&unknown.Summary.Contains("DC Non determinato")
   &&unknown.Conflict(new HostInfo{Role=2,Hyper=false})=="","U01 • nessuna divergenza certa in assenza di prove");

 }
}
}