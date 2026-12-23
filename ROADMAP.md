# RAMDAC 0.6 · Piano di lavoro

**Due tappe locali** — [incarico unico ALPHA-01-02](docs/handoff/ALPHA-01-02.md) preparato in Light. Due tappe verificabili con ZIP separati, [motore alpha.1](docs/specs/0.6/alpha.1.md) e [guida nativa e inventario alpha.2](docs/specs/0.6/alpha.2.md). Sviluppo locale autorizzato fino alla alpha.2.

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
