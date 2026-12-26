using System;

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
 public static void RequireApplication(Choice choice,bool advancedConsent,bool scheduled,int count){
  Check(choice!=null&&choice.Target!=null,"Selezione senza pacchetto, ripeti la ricerca.");
  var assessment=AssessApplication(choice.Before,choice.Target,advancedConsent||!Advanced(choice.Target.Id));
  Check(assessment.Authorized,assessment.Reason);
  Check(!LocalVendor(choice.Target.Id)||!scheduled&&count==1,"Il pacchetto del produttore richiede un intervento immediato dedicato.");
 }
}
}
