using System.Collections.Generic;

namespace Ramdac {
 // Adattatore per i pulsanti 0.5. Le etichette duplicate hanno significati diversi
 // in pagine diverse. L'identificativo rimane invariato anche cambiando il testo.
 internal static class Commands06 {
  static readonly Dictionary<string,string> ids=new Dictionary<string,string>{
   {"Server/Informazioni server","server.info"},
   {"Server/Aggiorna dati","server.refresh"},
   {"Server/Verifica riavvio","server.reboot"},
   {"Server/Genera report","server.report"},
   {"Server/Controlla backup Acronis","server.acronis"},
   {"Server/Importa configurazione","server.import"},
   {"Server/Esporta configurazione","server.export"},
   {"Server/Annulla intervento","server.cancel"},
   {"Windows/Cerca aggiornamenti","windows.search"},
   {"Windows/Seleziona patch Windows","windows.select"},
   {"Windows/Deseleziona","windows.clear"},
   {"Applicazioni/Cerca online","apps.online"},
   {"Applicazioni/Cerca in archivio","apps.local"},
   {"Applicazioni/Seleziona automatici","apps.select"},
   {"Applicazioni/Deseleziona","apps.clear"},
   {"Applicazioni/Gestisci applicazione","apps.manage"},
   {"Applicazioni/Dettagli tecnici","apps.details"},
   {"Applicazioni/Gestisci sospensioni","apps.holds"},
   {"Piano/Anteprima piano","plan.preview"},
   {"Piano/Installa ora senza riavvio","plan.now"},
   {"Piano/Programma intervento","plan.schedule"},
   {"Archivio/Seleziona compatibili","archive.select"},
   {"Archivio/Scarica selezionati","archive.download"},
   {"Archivio/Aggiorna archivio","archive.update"},
   {"Archivio/Dettagli tecnici","archive.details"},
   {"Archivio/Esporta archivio","archive.export"},
   {"Archivio/Importa archivio","archive.import"},
   {"Archivio/Verifica integrità","archive.verify"},
   {"Archivio/Gestisci spazio","archive.space"},
   {"Archivio/Apri archivio","archive.open"},
   {"Archivio/Scegli disco","archive.disk"},
   {"Cronologia/Aggiorna","history.refresh"},
   {"Cronologia/Riepilogo","history.summary"},
   {"Cronologia/Apri cartella","history.open"},
   {"Cronologia/Diagnostica ZIP","history.diagnostics"},
   {"Cronologia/Conferma / segnala problemi","history.review"},
   {"Registro/Pulisci vista","log.clear"},
   {"Storico WU/Leggi cronologia","wu.history"},
   {"Storico WU/Motivo riavvio","wu.reboot"},
   {"Storico WU/Ultimo cumulativo","wu.latest"},
   {"Catalogo/Aggiungi all’archivio","catalog.add"},
   {"Catalogo/Identifica software","catalog.identify"},
   {"Catalogo/Aggiorna indice","catalog.update"},
   {"Catalogo/Cerca e associa","catalog.link"},
   {"Catalogo/Rimuovi associazione","catalog.unlink"},
   {"Catalogo/Controlla associati","catalog.check"},
   {"Catalogo/Apri scheda su GitHub","catalog.github"},
  };

  public static string Id(string section,string label){
   return ids[section+"/"+label];
  }
 }
}
