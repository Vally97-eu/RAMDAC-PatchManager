# Ramdac Patch Manager (RPM) · Comandi alpha.3

Aggiornamento del [censimento alpha.2](COMANDI-02.md). Il menu Sezioni è sempre nella guida. **Guida** indica Torna alla guida, il pulsante Guida o Alt+G. Si riprende la pagina chiamante, con focus e scorrimento. Una modifica sostanziale al piano richiede una nuova verifica. Attività riapre la home. Dopo un invio si segue la sessione.

La prova P di Check03 controlla presenza univoca, nome, descrizione e tabulazione di ciascun comando. N1 in GuideTests verifica l’ingresso e il ritorno per la sezione che lo contiene. Non aziona i comandi operativi. N2 verifica rinuncia, cambiamenti e blocco durante il lavoro. In anteprima sono presenti soltanto esempi.

Da Prepara archivio portatile si accede ad Archivio e Catalogo. Installa offline apre Archivio e ritorna alla ricerca locale. Pianificazione apre Server per un intervento già programmato. Per crearne uno usare Aggiornamento locale e Orario. Cronologia collega Registro e Storico WU. Inventario conduce a Server, profili e Acronis. Selezione e Orario collegano rispettivamente Applicazioni e Piano.

| ID in Button.Name | Comando conservato | Destinazione | Ritorno | Prova |
| --- | --- | --- | --- | --- |
| `server.info` | Server → Informazioni server | Sezioni → Server | Guida | P, N1 |
| `server.refresh` | Server → Aggiorna dati | Sezioni → Server | Guida | P, N1 |
| `server.reboot` | Server → Verifica riavvio | Sezioni → Server | Guida | P, N1 |
| `server.report` | Server → Genera report | Sezioni → Server | Guida | P, N1 |
| `server.acronis` | Server → Controlla backup Acronis | Sezioni → Server | Guida | P, N1 |
| `server.import` | Server → Importa configurazione | Sezioni → Server | Guida | P, N1 |
| `server.export` | Server → Esporta configurazione | Sezioni → Server | Guida | P, N1 |
| `server.cancel` | Server → Annulla intervento | Sezioni → Server | Guida | P, N1 |
| `windows.search` | Windows → Cerca aggiornamenti | Sezioni → Windows | Guida | P, N1 |
| `windows.select` | Windows → Seleziona patch Windows | Sezioni → Windows | Guida | P, N1 |
| `windows.clear` | Windows → Deseleziona | Sezioni → Windows | Guida | P, N1 |
| `apps.online` | Applicazioni → Cerca online | Sezioni → Applicazioni | Guida | P, N1 |
| `apps.local` | Applicazioni → Cerca in archivio | Sezioni → Applicazioni | Guida | P, N1 |
| `apps.select` | Applicazioni → Seleziona automatici | Sezioni → Applicazioni | Guida | P, N1 |
| `apps.clear` | Applicazioni → Deseleziona | Sezioni → Applicazioni | Guida | P, N1 |
| `apps.manage` | Applicazioni → Gestisci applicazione | Sezioni → Applicazioni | Guida | P, N1 |
| `apps.details` | Applicazioni → Dettagli tecnici | Sezioni → Applicazioni | Guida | P, N1 |
| `apps.holds` | Applicazioni → Gestisci sospensioni | Sezioni → Applicazioni | Guida | P, N1 |
| `plan.preview` | Piano → Anteprima piano | Sezioni → Piano | Guida | P, N1 |
| `plan.now` | Piano → Installa ora senza riavvio | Sezioni → Piano | Guida | P, N1 |
| `plan.schedule` | Piano → Programma intervento | Sezioni → Piano | Guida | P, N1 |
| `archive.select` | Archivio → Seleziona compatibili | Sezioni → Archivio | Guida | P, N1 |
| `archive.download` | Archivio → Scarica selezionati | Sezioni → Archivio | Guida | P, N1 |
| `archive.update` | Archivio → Aggiorna archivio | Sezioni → Archivio | Guida | P, N1 |
| `archive.details` | Archivio → Dettagli tecnici | Sezioni → Archivio | Guida | P, N1 |
| `archive.export` | Archivio → Esporta archivio | Sezioni → Archivio | Guida | P, N1 |
| `archive.import` | Archivio → Importa archivio | Sezioni → Archivio | Guida | P, N1 |
| `archive.verify` | Archivio → Verifica integrità | Sezioni → Archivio | Guida | P, N1 |
| `archive.space` | Archivio → Gestisci spazio | Sezioni → Archivio | Guida | P, N1 |
| `archive.open` | Archivio → Apri archivio | Sezioni → Archivio | Guida | P, N1 |
| `archive.disk` | Archivio → Scegli disco | Sezioni → Archivio | Guida | P, N1 |
| `history.refresh` | Cronologia → Aggiorna | Sezioni → Cronologia | Guida | P, N1 |
| `history.summary` | Cronologia → Riepilogo | Sezioni → Cronologia | Guida | P, N1 |
| `history.open` | Cronologia → Apri cartella | Sezioni → Cronologia | Guida | P, N1 |
| `history.diagnostics` | Cronologia → Diagnostica ZIP | Sezioni → Cronologia | Guida | P, N1 |
| `history.review` | Cronologia → Conferma / segnala problemi | Sezioni → Cronologia | Guida | P, N1 |
| `log.clear` | Registro → Pulisci vista | Sezioni → Registro | Guida | P, N1 |
| `wu.history` | Storico WU → Leggi cronologia | Sezioni → Storico WU | Guida | P, N1 |
| `wu.reboot` | Storico WU → Motivo riavvio | Sezioni → Storico WU | Guida | P, N1 |
| `wu.latest` | Storico WU → Ultimo cumulativo | Sezioni → Storico WU | Guida | P, N1 |
| `catalog.add` | Catalogo → Aggiungi all’archivio | Sezioni → Catalogo | Guida | P, N1 |
| `catalog.identify` | Catalogo → Identifica software | Sezioni → Catalogo | Guida | P, N1 |
| `catalog.update` | Catalogo → Aggiorna indice | Sezioni → Catalogo | Guida | P, N1 |
| `catalog.link` | Catalogo → Cerca e associa | Sezioni → Catalogo | Guida | P, N1 |
| `catalog.unlink` | Catalogo → Rimuovi associazione | Sezioni → Catalogo | Guida | P, N1 |
| `catalog.check` | Catalogo → Controlla associati | Sezioni → Catalogo | Guida | P, N1 |
| `catalog.github` | Catalogo → Apri scheda su GitHub | Sezioni → Catalogo | Guida | P, N1 |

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
| `archive.download` | Scelta delle varianti e Scarica senza installare | Archive04 |
| Archivio | Selezione individuale, catalogo completo, solo archivio locale, dettagli anche con doppio clic sulla riga | Archive04 |
| `archive.export`, `archive.import` | Destinazione e copie della cache, indice e impronta ricevuta separatamente, Verifica e importa | Archive04 |
| `archive.space`, `archive.disk` | Elimina le copie elencate con conferma, cartella portatile o disco della cache protetta | Archive04, Storage |
| Cronologia e stato della sessione attiva | Doppio clic sulla sessione o sulla barra di stato per il monitor. Fonte, avvisi ed errori, scorrimento, pausa, copia del testo e chiusura | Archive, Interface, Monitor05 |
| `history.summary`, esito a fine intervento | Solo anomalie, Tutto, Report HTML quando disponibile, Conferma lettura | Interface, Archive, Outcome |
| `history.diagnostics` | Destinazione del file ZIP | Archive |
| Storico WU | Nascondi Defender, ricerca per KB o titolo, doppio clic per causa, eventi e tentativi successivi | Diagnostics |
| Catalogo, `catalog.link` | Ricerca per prodotto o ID, software da identificare, ID scritto o selezionato, doppio clic sul risultato e conferma | Catalog |
| Tabelle, barre dei comandi | Ordinamento dalle intestazioni, descrizioni delle azioni e loro visualizzazione compatta nelle sezioni che la prevedono | Sort03, Guide03 |
| Avvio senza argomenti e opzioni 0.5 | Dashboard, `/test`, `/audit`, `/run`, `/boot`, `/show`. Provati solo ingressi isolati. L’esempio sintetico `/esempio` è stato aggiunto in alpha.1 | Interface |
