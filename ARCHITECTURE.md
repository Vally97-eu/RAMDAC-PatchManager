# Architettura · base 0.5

La cartella Sorgenti contiene il programma C# WinForms e Build.ps1. PM e Dashboard sono classi parziali distribuite rispettivamente in 16 e 18 file alla revisione 9fb48ed. Interface.cs e Guide03.cs gestiscono la presentazione. Windows.cs raccoglie informazioni del server. Catalog.cs e Packages.cs consultano WinGet. Portable.cs gestisce l'archivio. Jobs.cs coordina esecuzione e chiusura.

## Direzione 0.6

Refactoring progressivo con conservazione delle funzioni della 0.5. Prima di cambiare la logica coprire con test gli esiti di sessione, la richiesta di riavvio incerta, lo spazio per volume, la verifica offline e i ruoli concomitanti. L'ordine tecnico è proposto. Il prototipo separato descritto in docs/adr/0001-prototipo-separato.md ha portato alla scelta della vista adattiva. L'integrazione resta da progettare.
