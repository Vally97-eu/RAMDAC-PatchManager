# RAMDAC 0.6 · Piano di lavoro

**Alpha.3 sospesa per decisione di Andrea.** Conservare il [piano](docs/specs/0.6/alpha.3.md) e il [mandato per RAMDAC 02](docs/handoff/ALPHA-03.md) senza avviare lo sviluppo. RAMDAC 03 confronta prosecuzione, fork e integrazione selettiva. La ripresa richiede una nuova decisione di Andrea. La [alpha.2](docs/reports/ALPHA-02.md) resta la pre-release di riferimento. WU-01 e UI-02–04 restano aperti.

1. **UI-01 completato** — Andrea ha provato la [seconda iterazione](docs/reports/UI-01.md) e ha espresso un giudizio positivo. Scelta la [vista adattiva](docs/specs/0.6/interfaccia.md).
2. **Integrazione** — guida nativa e inventario nella seconda alpha locale. Vedi [rapporto](docs/reports/ALPHA-02.md). Restano da verificare DPI Windows, RDP e Supremo in laboratorio.
3. **Sequenza proposta** — alpha.1 architettura e test, alpha.2 interfaccia e inventario, alpha.3 catalogo e archivio, alpha.4 aggiornamenti e pianificazione, alpha.5 riavvii, diagnostica e report.
4. **Validazione** — beta integrata e collaudo in laboratorio, poi candidata al rilascio. ZIP portatile come distribuzione principale. Nessuna dichiarazione di idoneità alla produzione senza verifiche.

Preservare installazione offline, profili, backup Acronis, stato Hyper-V e dominio, monitoraggio CBS, report e storico. Mantenere l'indipendenza da Chocolatey.

## Da fare · Windows Update e pianificazione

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
