# Ramdac Patch Manager (RPM) · Piano di lavoro 0.6

**[Opzione C approvata](docs/adr/0004-integrazione-selettiva.md).** Alpha.3 pubblicata come pre-release sul commit cc64fe6 dopo la chiusura di R3-01 e R3-02. [Consegna e prove di R2](docs/reports/ALPHA-03.md). Restano i collaudi reali su VM. [Piano alpha.4](docs/specs/0.6/alpha.4.md) e [incarico R2](docs/handoff/ALPHA-04.md) predisposti. Sviluppo non autorizzato.

1. **UI-01 completato** — Andrea ha provato la [seconda iterazione](docs/reports/UI-01.md) e ha espresso un giudizio positivo. Scelta la [vista adattiva](docs/specs/0.6/interfaccia.md).
2. **Integrazione** — guida nativa e inventario nella seconda alpha locale. Vedi [rapporto](docs/reports/ALPHA-02.md). Restano da verificare DPI Windows, RDP e Supremo in laboratorio.

## Tappe proposte dopo la alpha.2

| Versione | Obiettivo | Prova per avanzare |
| --- | --- | --- |
| [Alpha.3](docs/specs/0.6/alpha.3.md) | [Incarico R2](docs/handoff/ALPHA-03.md). Offerte, archivio, protezioni e simulatori, poi catalogo e guida adattiva. | Matrice tecnica, confronto visivo e revisione indipendente R3. |
| Alpha.4 | Aggiornamenti, pianificazione e ruoli. Estensione operativa approvata a Server 2008 R2 SP1, 2012 e 2012 R2 x64 con desktop. | Piano modificato da riautorizzare. Distinguere DC virtualizzato, host senza VM, chiave residua e WMI negato. Matrice separata per build e funzione. |
| Alpha.5 | Persistenza, recupero, riavvii, diagnostica e report. Provare prima i meccanismi esistenti, prevedere migrazione reversibile se cambia il formato. | Interruzioni simulate senza doppia esecuzione, perdita dell'esito o rilascio di blocchi altrui. |
| Beta | Laboratorio automatizzato su VM ripristinabili autorizzate. Iniziare dagli installer comuni e verificare versione finale, cronologia e ripristino. | Collaudo integrato con DPI, RDP e Supremo. Verifiche separate per Windows Update e riavvio reale. |
| RC e stabile | Chiudere le regressioni, ripetere il collaudo sullo ZIP candidato e documentare compatibilità e limiti. | R3 riesamina i rilievi. Andrea decide il rilascio sulla base delle prove. |

**Evoluzione trasversale dalla alpha.4.** Separare regole, integrazione Windows, interfaccia e avvio a piccoli passi con test di parità. Dopo le regole del piano, isolare archivio e catalogo, poi persistenza e presentazione. Nessun obbligo di quattro progetti compilati separatamente. Dopo il primo laboratorio valutare profili estendibili per prodotto con fonte, variante, firma, parametri e verifica finale. Rinviare plugin generici e supporto x86 del sistema operativo finché manca una necessità concreta.

Preservare installazione offline, profili, backup Acronis, stato Hyper-V e dominio, monitoraggio CBS, report e storico. Mantenere l'indipendenza da Chocolatey.

## Da fare · Windows Update e pianificazione

- [ ] **CLIENT-01 · Compatibilità operativa dei PC Windows.** Attività futura separata dalla alpha.4. Coprire Windows 10 Home, Pro e Business e Windows 11 Home, Pro e Business. Verificare per ogni configurazione edizione effettiva, build, architettura e funzionalità disponibili, distinguendo l'eventuale denominazione Business associata alla licenza. Non dedurre il tipo di sistema dalla sola build. Provare inventario, Windows Update, Defender, applicazioni, archivio offline, pianificazione, riavvio e recupero. Distinguere le funzioni specifiche dei server e verificare la parità sui server esistenti. Documentare separatamente simulazioni, prove su VM e disponibilità degli aggiornamenti per ogni versione.

- [ ] **WU-05 · Diagnosi della ricerca fallita con 0x80070002.** Distinguere il blocco della build 7601 nella alpha.3 dall'errore di ricerca. Individuare automaticamente la fase interessata, senza presumere quale file manchi. Vedi prove O7 e L1–L6 del piano alpha.4.

- [ ] **WU-04 · Alpha.4 — Spiegare automaticamente ogni motivo di esclusione.** KB890830 v5.148 mostra «Non assegnato, non di sicurezza o interattivo». Il messaggio aggregato non identifica la causa effettiva. Durante la scansione valutare separatamente categoria ammessa, AutoSelectOnWebSites o IsMandatory, BrowseOnly e CanRequestUserInput. Mostrare una motivazione breve in tabella, tutte le condizioni rilevate e i valori WUA nei dettagli e nel registro. Distinguere dati non disponibili e condizioni negative. Verificare cause singole e simultanee senza allentare le regole o richiedere comandi manuali.

- [ ] **WU-03 · Defender, distinguere successo WUA e conferma locale.** Nella alpha.3 su Server 2022 WUA ha restituito 2 e HRESULT 0 per KB2267602 versione 1.467.199.0. Dopo 13 secondi Recovery03.cs non ha trovato la stessa identità e revisione fra gli installati. Il motivo della mancata corrispondenza resta ignoto.

  Riscontro del 27/12/2026. Get-MpComputerStatus mostra la versione richiesta 1.467.199.0 e AntivirusSignatureLastUpdated alle 08:13:33. RPM registra il successo WUA alle 16:03:57. Verificare che sia lo stesso host e che gli orari siano confrontabili. Acquisire versione e data prima e dopo l'intervento. Provare anche il caso in cui la versione sia già presente prima dell'avvio. La sola corrispondenza successiva non dimostra chi l'abbia installata.

  **Requisito obbligatorio per alpha.4 — verifica automatica di RPM.** Coprire interventi immediati e pianificati, senza console visibile, comandi manuali o operatore collegato.

  - Prima dell'esecuzione effettiva e al termine, interrogare Defender localmente sul server interessato tramite Get-MpComputerStatus o interfaccia equivalente. Salvare AntivirusSignatureVersion, AntivirusSignatureLastUpdated, fonte e istante della lettura con riferimento all'intervento. Al recupero riusare i dati iniziali disponibili e ripetere la lettura finale.
  - Confrontare numericamente la versione richiesta con quella rilevata. Se la stessa versione o una superiore era già presente, segnalarlo separatamente. Se viene confermata solo dopo, mostrare la copertura raggiunta senza dedurre l'autore dalla sola presenza. Conservare separatamente esito WUA e HRESULT, anche in caso di errore.
  - Se la conferma tarda, ripetere soltanto la lettura con tentativi limitati entro la finestra disponibile. Se la versione resta inferiore, il dato è illeggibile o la fonte è inaccessibile, indicare il motivo preciso e cosa resta da verificare. Nessuna reinstallazione automatica.
  - Provare versione uguale, superiore, inferiore, dato ritardato, fonte negata, riapertura senza lettura iniziale e attività senza sessione interattiva. Verificare che il caso osservato sia diagnosticato senza PowerShell manuale. Preservare R3-01 e la coerenza di finestra, log, contatori, cronologia e HTML.

- [ ] **WU-02 · Cumulativo Windows Server classificato come «Prodotto da verificare» nella alpha.3.** KB5143584 compare con titolo parziale «2026-12 Cumulative Update for Microsoft server operating system version 21H2 for x64…». In Windows.cs, Classification riconosce «Windows Server» ma non questa denominazione. Scan rende la voce non selezionabile. Il problema precede la pianificazione.

  Verificare identità e metadati di prodotto WUA insieme al titolo, mantenendo i controlli di ammissibilità. Evitare eccezioni per singola KB. Provare il titolo inglese osservato, il titolo Windows Server già riconosciuto, Defender, anteprime e prodotti ambigui. Per un cumulativo confermato e ammissibile consentire la selezione. Se le evidenze non bastano mostrare il motivo preciso. Ripetere la verifica prima dell'esecuzione.

  Ulteriore riscontro WU-02 in italiano su alpha.3. KB5143584 e KB5139776 (.NET Framework 3.5, 4.8 e 4.8.1) mostrano entrambi «Prodotto da verificare». Estendere le prove alle due famiglie in italiano e inglese. Acquisire automaticamente titolo completo e categorie WUA, anche con testo troncato nella griglia. Verificare la pertinenza al sistema operativo prima di ammettere un cumulativo .NET.

- [ ] **WU-01 · Priorità alta — Proseguire con gli aggiornamenti confermati quando cambia una singola offerta.**

  Caso osservato il 23/12/2026 su Windows Server 2019. Alla partenza del piano il cumulativo KB5143582 risultava ancora disponibile, ma l'offerta Defender KB2267602 non corrispondeva più alla selezione. Il controllo in `Sorgenti/Windows.cs` ha interrotto l'intero piano con «Offerta cambiata» (0x80131509). Due elementi senza esito. Il log non dimostra che Defender fosse già aggiornato.

  Criteri di accettazione e regressione

  - Dopo una scansione riuscita, verificare ogni voce separatamente. Saltare quelle già installate con conferma, distinguendole da quelle superate, non più offerte o da verificare. Non contare una voce saltata come installata dal programma.
  - Nel caso Defender più cumulativo, procedere con il cumulativo ancora autorizzato e applicabile se indipendente. Non sostituire automaticamente il pacchetto mancante con una nuova revisione. Conservare il piano approvato e i controlli globali.
  - Se nessuna voce resta eseguibile, chiudere con motivazione esplicita, senza installazioni o riavvii automatici inutili. Se la scansione fallisce, non dedurre che gli aggiornamenti siano già installati.
  - Verificare con dati sintetici i casi precedenti e la coerenza di riepilogo, cronologia e report, con una motivazione per ogni voce esclusa.

## Da fare · Continuità dell'interfaccia

- [ ] **UI-02 · Mantenere la guida adattiva nelle attività secondarie e nelle impostazioni avanzate.**

  Nella alpha.2 il riuso previsto dei pannelli della 0.5 comporta un cambio completo di navigazione. In GuideView.cs, Section06 nasconde la guida e mostra le vecchie schede. GuideFlow.cs usa questo percorso per preparazione e installazione da archivio, interventi programmati, cronologia e varie opzioni avanzate.

  Obiettivo proposto — mantenere la guida Compatta o Standard e aprire direttamente la funzione richiesta. Integrare le opzioni avanzate nel contesto della fase. Rendere esplicito il ritorno al punto di partenza. Conservare le scelte compatibili e richiedere nuova conferma quando cambia il piano.

  Verificare ogni percorso in entrambe le viste a 800 × 600 e 1024 × 768, anche da tastiera. Nessuna funzione persa, passaggio alle vecchie schede o cancellazione silenziosa della selezione.

- [ ] **UI-03 · Correggere la voce inerte «Sezioni».** In GuideView.cs la selezione dell'indice zero cambia il testo del menu senza cambiare pagina. Sostituirla con «Torna alla guida» e ripristinare fase, selezioni e focus. Mantenere «Attività» come accesso alla home. Se il cambio è impedito, conservare la voce effettiva e spiegarne il motivo. Provare da ogni sezione con mouse e tastiera.

- [ ] **UI-04 · Ripristinare la Compatta A approvata.** Arrange06 nasconde il percorso laterale ma Action06 impila gli stessi pulsanti in entrambe le viste. Riprendere la home di prototypes/UI-01 con azione principale a tutta larghezza e quattro schede in due colonne, titolo e spiegazione distinti. Una colonna solo se lo spazio non basta. Mantenere la fase sopra il contenuto e la Standard B con elenco e percorso laterale quando possibile. Confrontare schermate native e prototipo a parità di area utile, in particolare a 800 e 1024 px di larghezza. Verificare anche la selezione manuale, il ritorno in Automatica e la conservazione del piano.
