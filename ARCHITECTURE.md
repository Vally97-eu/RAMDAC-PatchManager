# Architettura · base 0.5

La cartella Sorgenti contiene il programma C# WinForms e Build.ps1. PM e Dashboard sono classi parziali distribuite rispettivamente in 16 e 18 file alla revisione 9fb48ed. Interface.cs e Guide03.cs gestiscono la presentazione. Windows.cs raccoglie informazioni del server. Catalog.cs e Packages.cs consultano WinGet. Portable.cs gestisce l'archivio. Jobs.cs coordina esecuzione e chiusura.

## Prima tappa 0.6

Outcome.cs separa lettura e decisione. Il piano descrive l’intervento, finita conferma la chiusura e letto la presa visione. La gravità dei singoli eventi non dipende dal loro messaggio. Jobs.cs e Closure.cs coordinano la chiusura. I file prodotti da Log.Report sono derivati. Vedi [ADR 0002](docs/adr/0002-esito-sessione.md).

Build.ps1 resta l’unica lista dei sorgenti e riferimenti per i due target. Verify.ps1 crea una copia di lavoro temporanea e separa gli artefatti dal repository. La classe Release in Core.cs fornisce versioni per metadati, finestra, diagnostica e User-Agent. Non cambia la radice dati RAMDAC-PM-03.

## Direzione 0.6

Refactoring progressivo con conservazione delle funzioni della 0.5. Prima di cambiare la logica coprire con test gli esiti di sessione, la richiesta di riavvio incerta, lo spazio per volume, la verifica offline e i ruoli concomitanti. L'ordine tecnico è proposto. Il prototipo separato descritto in docs/adr/0001-prototipo-separato.md ha portato alla scelta della vista adattiva. L’integrazione nativa è prevista nella seconda tappa.
