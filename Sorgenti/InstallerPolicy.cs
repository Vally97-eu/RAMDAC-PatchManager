using System;
using System.Linq;
using System.Collections.Generic;
namespace Ramdac {
public static partial class PM {
 // Profili con riscontro del fornitore. Il requisito dichiarato nel singolo manifest può solo restringere.
 static readonly string[] SevenZipLegacy={"24.09","25.00","25.01","26.00","26.01","26.02","26.03","26.04","26.05"};
 internal static void RequirePlatform(int build,Package p){
  if(HostPolicy.Legacy(build)){
   Validate(p);
   Check(p.Id=="7zip.7zip"&&SevenZipLegacy.Contains(p.Version)&&(p.Type=="exe"||p.Type=="msi")&&
    (p.Arch=="x86"||p.Arch=="x64"),p.Id+" "+p.Version+" "+p.Arch+" "+p.Type+
    " • compatibilità non confermata sulla build "+build+". Verificare la variante presso il produttore.");
  }
  if(String.IsNullOrEmpty(p.MinimumOS))return;
  var os=build==7601?new Version(6,1,7601,0):build==9200?new Version(6,2,9200,0):
   build==9600?new Version(6,3,9600,0):new Version(10,0,build,0);
  Version min;
  Check(Version.TryParse(p.MinimumOS,out min)&&os>=min,"Build "+build+" • requisito Windows non soddisfatto o non leggibile: "+p.MinimumOS);
 }
 internal static App InstalledVersion(IEnumerable<App> inventory,Package p){
  App after=inventory.SingleOrDefault(x=>x.Code==p.Code&&Ver(x.Version)==Ver(p.Version));
  Check(after!=null,"Nuova versione non confermata nel registro: "+p.Id);return after;
 }
}}
