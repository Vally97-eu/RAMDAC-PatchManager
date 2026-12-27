using System;
using System.Collections.Generic;
using System.Linq;

namespace Ramdac {
public sealed class ApplicationAssessment {
 public bool Newer,Compatible,Authorized;
 public string Reason="";
}

public static partial class PM {
 // La corrispondenza del profilo non sostituisce la verifica del file né il consenso per il piano.
 public static ApplicationAssessment AssessApplication(App app,Package target,bool consent){
  var result=new ApplicationAssessment();
  if(app==null)result.Reason="Prima installazione • solo preparazione, nessun aggiornamento automatico.";
  else if(target==null)result.Reason=LocalVendor(app.Id)?"Importa il pacchetto del produttore":"Pacchetto assente";
  else{
   result.Newer=Num(app.Version)&&Num(target.Version)&&Ver(target.Version)>Ver(app.Version);
   if(app.Arch!=target.Arch||app.Arch=="?")result.Reason="Incompatibile • architettura "+target.Arch+" per applicazione "+app.Arch;
   else if(app.Id==""||app.Key.StartsWith("HKCU|"))
    result.Reason=app.Name.StartsWith("Acronis")?"Solo Console Acronis • nessuna autorizzazione tramite RPM":"Solo verifica manuale • profilo non identificato";
   else if(app.Id!=target.Id)result.Reason="Incompatibile • prodotto o canale diverso";
   else if(app.Lang!=target.Lang||Reader(app.Id)&&!InstallerLanguage(app.Id,target.Url,"",AppLanguage(app)))
    result.Reason="Incompatibile • lingua non corrispondente o da verificare";
   else if(!Compatible(app,target))result.Reason="Incompatibile • variante o formato diverso dal profilo "+Wanted(app);
   else{
    try{Validate(target);}
    catch(Exception e){result.Reason="Incompatibile • "+Err(e);return result;}
    result.Compatible=true;
    if(!result.Newer)result.Reason="Nessuna versione più recente";
    else if(!consent)result.Reason="Compatibile • richiesto consenso"+(LocalVendor(app.Id)?" per intervento immediato dedicato":Advanced(app.Id)?" separato":" al piano");
    else{result.Authorized=true;result.Reason="Aggiornamento autorizzato nel piano";}
   }
  }
  return result;
 }
 // Una ricerca propone esclusivamente aggiornamenti. L'eventuale spunta resta estranea al consenso.
 public static Package ApplicationOffer(App app,Policy policy,IEnumerable<Package> local,CatalogSession catalog,out bool needsReview){
  needsReview=false;
  Package package;string source;
  if(local!=null){
   package=MatchLocal(app,local,"");
   if(package==null||Ver(package.Version)<=Ver(app.Version)){
    var other=local.Where(p=>Product(p.Id)==Product(app.Id)&&Ver(p.Version)>Ver(app.Version))
     .OrderByDescending(p=>Ver(p.Version)).FirstOrDefault();
    if(other!=null){
     app.Status="Archivio "+other.Version+" • "+AssessApplication(app,other,false).Reason;
     return null;
    }
    app.Status=package!=null?"Nessuna più recente in archivio":LocalVendor(app.Id)?"Importa il pacchetto del produttore":"Assente in archivio";
    return null;
   }
   source="Archivio locale";
  }else{
   var note=catalog.Find(app.Id);
   source=note.Description;
   if(!note.Usable){needsReview=true;app.Status="Da verificare • "+note.Version+" • "+source;return null;}
   if(Ver(note.Version)<=Ver(app.Version)){app.Status="Nessuna più recente • "+note.Version+" • "+source;return null;}
   try{package=Lookup(app.Id,app.Arch,AppLanguage(app),note.Version,Wanted(app));}
   catch(Exception e){needsReview=true;app.Status="Da verificare • "+note.Version+" • "+source+" • "+Err(e);return null;}
  }
  var assessment=AssessApplication(app,package,false);
  app.Status=assessment.Reason+" • "+package.Version+" • "+source;
  if(!assessment.Newer||!assessment.Compatible)return null;
  if(Blocked(policy,package.Version)){app.Status="Sospesa o esclusa • disponibile "+package.Version+" • "+source;return null;}
  if(local!=null)VerifiedLocal(package);
  return package;
 }

 public static void RequireApplication(Choice choice,bool advancedConsent,bool scheduled,int count){
  Check(choice!=null&&choice.Target!=null,"Selezione senza pacchetto, ripeti la ricerca.");
  var assessment=AssessApplication(choice.Before,choice.Target,advancedConsent||!Advanced(choice.Target.Id));
  Check(assessment.Authorized,assessment.Reason);
  Check(!LocalVendor(choice.Target.Id)||!scheduled&&count==1,"Il pacchetto del produttore richiede un intervento immediato dedicato.");
 }
}
}
