# Architettura · base 0.5

La cartella Sorgenti contiene il programma C# WinForms e Build.ps1. PM e Dashboard sono classi parziali distribuite rispettivamente in 16 e 18 file alla revisione 9fb48ed. Interface.cs e Guide03.cs gestiscono la presentazione. Windows.cs raccoglie informazioni del server. Catalog.cs e Packages.cs consultano WinGet. Portable.cs gestisce l'archivio. Jobs.cs coordina esecuzione e chiusura.

## Prima tappa 0.6

Outcome.cs separa lettura e decisione. Il piano descrive l’intervento, finita conferma la chiusura e letto la presa visione. La gravità dei singoli eventi non dipende dal loro messaggio. Jobs.cs e Closure.cs coordinano la chiusura. I file prodotti da Log.Report sono derivati. Vedi [ADR 0002](docs/adr/0002-esito-sessione.md).

Build.ps1 resta l’unica lista dei sorgenti e riferimenti per i due target. Verify.ps1 crea una copia di lavoro temporanea e separa gli artefatti dal repository. La classe Release in Core.cs fornisce versioni per metadati, finestra, diagnostica e User-Agent. Non cambia la radice dati RAMDAC-PM-03.

## Direzione 0.6

Refactoring progressivo con conservazione delle funzioni della 0.5. Prima di cambiare la logica coprire con test gli esiti di sessione, la richiesta di riavvio incerta, lo spazio per volume, la verifica offline e i ruoli concomitanti. L'ordine tecnico è proposto. Il prototipo separato descritto in docs/adr/0001-prototipo-separato.md ha portato alla scelta della vista adattiva. L’integrazione nativa è prevista nella seconda tappa.

## Seconda tappa 0.6

- Inventory06.cs separa acquisizione locale, interpretazione, presentazione e confronto con HostInfo. Windows.cs conserva i controlli operativi.
- GuideState.cs contiene bozza e preferenze. GuideView.cs dispone i controlli e gestisce navigazione e ridimensionamento. GuideFlow.cs collega fasi, selezioni, riepilogo e sessione. Le schede operative restano accessibili dalla stessa Dashboard. Commands06.cs contiene gli identificativi e Layout06.cs adatta finestre e griglie.
- Planner.cs mantiene la sequenza di consensi e verifiche. La modalità sintetica non crea le schede operative e non avvia il caricamento Windows. [ADR 0003](docs/adr/0003-guida-nativa.md) e [mappa comandi](docs/reports/COMANDI-02.md).

## Terza tappa 0.6 · Ramdac Patch Manager (RPM)

La [decisione 0004](docs/adr/0004-integrazione-selettiva.md) mantiene WinForms x64, formati locali e distribuzione ZIP. Nessuna dipendenza runtime aggiunta.

- `Plan.Updates` è la selezione approvata. `WindowsBatch.cs` conserva separatamente posizione, identità, revisione, tentativo e motivo in `Windows06`. Le raccolte COM e le etichette delle callback seguono lo stesso ordine. `IWindowsAgent` isola WUA, orologio e verifiche macchina. I piani storici senza questa sezione restano leggibili. Dopo un'interruzione `Recovery03.cs` verifica le identità senza installare.
- `Acronis.cs` salva il risultato e i limiti UTC della lettura opzionale, senza credenziali. Il primo limite raggiunto blocca nuovi effetti. La sola consultazione di risultati non richiede una nuova lettura. `Jobs.cs` separa l’esecuzione applicativa dalla fase Windows e conclude i controlli soltanto in assenza di riavvio pendente ed elementi irrisolti.
- `Network04.cs` gestisce quota, età e origine. `CatalogPolicy.cs` distingue compatibilità e autorizzazione. `PortableTransfer.cs` trasferisce i file verificati. `Portable.cs` mantiene l'impronta fuori dall'archivio e accetta temporaneamente entrambe le impronte durante lo scambio dell'indice. I nomi incorporano un prefisso dell'hash, verificato per intero sui byte. Lo staging privilegiato resta separato.
- `GuideHome.cs` dispone le attività. `GuideSections.cs` ospita nove pannelli nella guida, salva il chiamante e distingue consultazione e modifiche. `/anteprima` costruisce pagine dimostrative separate. [Mappa dei comandi](docs/reports/COMANDI-03.md).

## Alpha.4 · Regole e adattatori

- Planner e GuideFlow mostrano la bozza. PlanPolicy convalida finestre e consenso, Acronis controlla la scadenza, Jobs serializza l’avvio. Il minuto effettivo del riavvio resta distinto dal limite autorizzato.
- Windows e Inventory06 leggono il sistema. HostPolicy e Hyper05 confrontano evidenze di ruoli, servizio e provider. Jobs verifica nuovamente VM, sessioni e condivisioni prima del riavvio.
- WindowsAgent isola COM e il provider delle firme. OfferReader raccoglie i dati per OfferPolicy. WindowsBatch conserva gli indici e ricontrolla i vincoli. Defender campiona con attesa limitata. WindowsOutcome classifica i riscontri, WindowsRun calcola i conteggi letti da Progress05 e Outcome. Recovery03 non avvia installer.
- Packages usa InstallerPolicy per i minimi dichiarati e la lista ammessa per variante legacy. InstallerProcess contiene l’interazione con i processi. L’indice d’archivio e il piano conservano campi aggiuntivi opzionali. Lo storico non concede nuovi permessi.
