# U03 · Mappa dei comandi 0.5 nella guida nativa

Censimento prima della modifica di Dashboard, da `1d94b11` (sorgenti 0.5) a `1bdb78d` (alpha.1 verificata). Le nove sezioni conservano i 47 pulsanti principali. L’accesso diretto indicato parte dal selettore **Sezioni**, disponibile anche dalla home. Dopo la sezione scegliere il comando con il nome riportato nella seconda colonna.

**Prova P** — in `/test`, `Check03.cs` cerca nella finestra WinForms un solo pulsante per ciascun ID atteso e verifica testo, `TabStop` e `AccessibleDescription`. Tutti i 47 controlli presenti al commit `d632a00` hanno superato la prova. La proprietà `TabStop` dichiara la partecipazione all’ordine di tabulazione quando il controllo è visibile e abilitato. La prova P lascia i pulsanti inattivi. Navigazione effettiva nella guida integrata, resa grafica e simulazioni sono rendicontate a parte nel rapporto di fase.

| ID in Button.Name | Scheda 0.5 → comando | Nuovo accesso | Prova |
| --- | --- | --- | --- |
| `server.info` | Server → Informazioni server | Sezioni → Server | P |
| `server.refresh` | Server → Aggiorna dati | Sezioni → Server | P |
| `server.reboot` | Server → Verifica riavvio | Sezioni → Server | P |
| `server.report` | Server → Genera report | Sezioni → Server | P |
| `server.acronis` | Server → Controlla backup Acronis | Sezioni → Server | P |
| `server.import` | Server → Importa configurazione | Sezioni → Server | P |
| `server.export` | Server → Esporta configurazione | Sezioni → Server | P |
| `server.cancel` | Server → Annulla intervento | Sezioni → Server | P |
| `windows.search` | Windows → Cerca aggiornamenti | Sezioni → Windows | P |
| `windows.select` | Windows → Seleziona patch Windows | Sezioni → Windows | P |
| `windows.clear` | Windows → Deseleziona | Sezioni → Windows | P |
| `apps.online` | Applicazioni → Cerca online | Sezioni → Applicazioni | P |
| `apps.local` | Applicazioni → Cerca in archivio | Sezioni → Applicazioni | P |
| `apps.select` | Applicazioni → Seleziona automatici | Sezioni → Applicazioni | P |
| `apps.clear` | Applicazioni → Deseleziona | Sezioni → Applicazioni | P |
| `apps.manage` | Applicazioni → Gestisci applicazione | Sezioni → Applicazioni | P |
| `apps.details` | Applicazioni → Dettagli tecnici | Sezioni → Applicazioni | P |
| `apps.holds` | Applicazioni → Gestisci sospensioni | Sezioni → Applicazioni | P |
| `plan.preview` | Piano → Anteprima piano | Sezioni → Piano | P |
| `plan.now` | Piano → Installa ora senza riavvio | Sezioni → Piano | P |
| `plan.schedule` | Piano → Programma intervento | Sezioni → Piano | P |
| `archive.select` | Archivio → Seleziona compatibili | Sezioni → Archivio | P |
| `archive.download` | Archivio → Scarica selezionati | Sezioni → Archivio | P |
| `archive.update` | Archivio → Aggiorna archivio | Sezioni → Archivio | P |
| `archive.details` | Archivio → Dettagli tecnici | Sezioni → Archivio | P |
| `archive.export` | Archivio → Esporta archivio | Sezioni → Archivio | P |
| `archive.import` | Archivio → Importa archivio | Sezioni → Archivio | P |
| `archive.verify` | Archivio → Verifica integrità | Sezioni → Archivio | P |
| `archive.space` | Archivio → Gestisci spazio | Sezioni → Archivio | P |
| `archive.open` | Archivio → Apri archivio | Sezioni → Archivio | P |
| `archive.disk` | Archivio → Scegli disco | Sezioni → Archivio | P |
| `history.refresh` | Cronologia → Aggiorna | Sezioni → Cronologia | P |
| `history.summary` | Cronologia → Riepilogo | Sezioni → Cronologia | P |
| `history.open` | Cronologia → Apri cartella | Sezioni → Cronologia | P |
| `history.diagnostics` | Cronologia → Diagnostica ZIP | Sezioni → Cronologia | P |
| `history.review` | Cronologia → Conferma / segnala problemi | Sezioni → Cronologia | P |
| `log.clear` | Registro → Pulisci vista | Sezioni → Registro | P |
| `wu.history` | Storico WU → Leggi cronologia | Sezioni → Storico WU | P |
| `wu.reboot` | Storico WU → Motivo riavvio | Sezioni → Storico WU | P |
| `wu.latest` | Storico WU → Ultimo cumulativo | Sezioni → Storico WU | P |
| `catalog.add` | Catalogo → Aggiungi all’archivio | Sezioni → Catalogo | P |
| `catalog.identify` | Catalogo → Identifica software | Sezioni → Catalogo | P |
| `catalog.update` | Catalogo → Aggiorna indice | Sezioni → Catalogo | P |
| `catalog.link` | Catalogo → Cerca e associa | Sezioni → Catalogo | P |
| `catalog.unlink` | Catalogo → Rimuovi associazione | Sezioni → Catalogo | P |
| `catalog.check` | Catalogo → Controlla associati | Sezioni → Catalogo | P |
| `catalog.github` | Catalogo → Apri scheda su GitHub | Sezioni → Catalogo | P |

## Percorsi secondari

Rilievo sui sorgenti, separato dalla prova P. Per ciascuna riga il punto di partenza nella guida è l’ID sopra indicato o la sezione omonima nel selettore. Le verifiche manuali dei dialoghi e delle azioni contestuali con effetti esterni restano riservate al laboratorio.

| Punto di partenza | Accessi o scelte della 0.5 da conservare | Sorgenti |
| --- | --- | --- |
| `server.info` | Riga della tabella, valore completo con doppio clic, Chiudi | Guide03 |
| `server.acronis` | Verifica via API, Importa risposta JSON, Console agenti | Acronis |
| `server.import`, `server.export` | File JSON, convalida e conferma in importazione, salvataggio del profilo | Interface, Guide03 |
| `server.cancel`, `server.refresh` | Annullamento mirato al piano o al solo riavvio in attesa. Se il recupero è ammesso, Visualizza registro, Archivia e analizza con conferma, Rimanda | Guide03, Recovery03 |
| Windows e Applicazioni | Spunte individuali, esclusioni, scelta SQL esplicita, filtri per prodotto o produttore e aggiornamenti disponibili, spiegazione della riga, spunte nascoste | Interface, Apps03 |
| `apps.manage` | Istruzioni, pagina del produttore o scelta del file con versione e impronta, Valida e archivia | Apps03, Advanced |
| `apps.holds`, `history.review` | Tutte funzionanti, Salva eccezioni, Riprendi selezionata, Trova copia buona | Archive |
| Piano | Inizio, riavvio, fine finestra. Autorizzazione riavvio, anticipo, deroga RDP, DC, Hyper-V, conferma versioni funzionanti e condizioni di backup | Planner, Advanced |
| `plan.now`, `plan.schedule` | Verifiche e conferme condizionali DC, Hyper-V, SQL e licenze. Prepara e verifica, autorizzazione finale distinta, possibilità di chiudere senza procedere | Planner, Domain05, Hyper05 |
| Archivio | Selezione individuale, catalogo completo, solo archivio locale, dettagli anche con doppio clic sulla riga | Archive04 |
| `archive.export`, `archive.import` | Destinazione e copie della cache, indice e impronta ricevuta separatamente, Verifica e importa | Archive04 |
| `archive.space`, `archive.disk` | Elimina le copie elencate con conferma, selezione del volume e Usa selezione | Archive04, Storage |
| Cronologia e stato della sessione attiva | Doppio clic sulla sessione o sulla barra di stato per il monitor. Fonte, avvisi ed errori, scorrimento, pausa, copia del testo e chiusura | Archive, Interface, Monitor05 |
| `history.summary`, esito a fine intervento | Solo anomalie, Tutto, Report HTML quando disponibile, Conferma lettura | Interface, Archive, Outcome |
| `history.diagnostics` | Destinazione del file ZIP | Archive |
| Storico WU | Nascondi Defender, ricerca per KB o titolo, doppio clic per causa, eventi e tentativi successivi | Diagnostics |
| Catalogo, `catalog.link` | Ricerca per prodotto o ID, software da identificare, ID scritto o selezionato, doppio clic sul risultato e conferma | Catalog |
| Tabelle, barre dei comandi | Ordinamento dalle intestazioni, descrizioni delle azioni e loro visualizzazione compatta nelle sezioni che la prevedono | Sort03, Guide03 |
| Avvio senza argomenti e opzioni 0.5 | Dashboard, `/test`, `/audit`, `/run`, `/boot`, `/show`. Solo `/test` usato in questa verifica. L’esempio sintetico `/esempio` è stato aggiunto in alpha.1 | Interface |

## Sostituzione dei controlli di disposizione

- Il conteggio delle schede, l’ordine fisso dei pannelli e la presenza di un’etichetta adiacente potevano restare corretti anche perdendo un comando e duplicandone un altro. Il test U03 controlla gli ID attesi sui pulsanti reali, compresi i due «Deseleziona» e i due «Dettagli tecnici». `Commands06.cs` associa sezione ed etichetta originarie all’ID una volta, in `WireGuide`. Se si rinomina un comando alla creazione, aggiornare la chiave e conservare l’ID.
- L’asserzione sui consensi in `Tests.cs` filtrava i figli di un pannello in quarta posizione. Poteva riuscire su una collezione vuota. Ora verifica direttamente i sette controlli collegati alla finestra e deselezionati e controlla che anticipo, deroga RDP, consenso DC e orario di riavvio siano disabilitati all’apertura. Conservati i test sull’annullamento e sugli altri comportamenti della 0.5.
- Verifica intermedia del solo contributo U03 su alpha.1. Prima degli ID il test ha segnalato `server.info` mancante. Dopo l’assegnazione e le verifiche di consenso, 428 asserzioni superate in copia temporanea con compilatore Framework64 x64, avvisi trattati come errori e `TestRunner.exe /test`. Nessun comando operativo invocato per la prova P. La build integrata ha un conteggio indipendente.
