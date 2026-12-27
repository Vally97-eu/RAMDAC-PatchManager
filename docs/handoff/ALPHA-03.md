# R2 · Ramdac Patch Manager (RPM) · ALPHA-03

**Mandato eseguito.** Dopo la sospensione del 26/12/2026 Andrea ha autorizzato la alpha.3 secondo l’[opzione C](../adr/0004-integrazione-selettiva.md). La [consegna del 27/12/2026](../reports/ALPHA-03.md) è passata alla revisione indipendente. Le istruzioni seguenti documentano il mandato originale. Andrea ha poi autorizzato la correzione R3-01 e la verifica di entrambi i rilievi prima della pubblicazione. [Piano e matrice di prova](../specs/0.6/alpha.3.md) · [Stato del collaudo](../../ROADMAP.md).

Controllare git status e revisione su develop/0.6, AGENTS.md e documenti del ruolo. Proteggere modifiche altrui. Confrontare con v0.6.0-alpha.2. Usare dati fittizi e nessuna operazione reale. Non modificare i pacchetti già rilasciati.

1. Riprodurre i quattro difetti. Preparare simulazioni ripetibili di macchina, tempo e persistenza. Per WU-01 separare piano approvato, lista eseguibile ed esiti per identità. Verificare W1–W7, incluse scadenza Acronis e interruzione dopo l'installazione.
2. Proteggere insieme file e indice dell'archivio. Provare recupero offline e isolamento degli errori con C3–C5. Distinguere disponibilità, compatibilità e consenso nel catalogo con C1, C2 e C6.
3. Collegare catalogo e archivio alla guida. Unificare navigazione e ritorno UI-03/UI-02. Ripristinare griglia e gerarchia UI-04. Verificare N1–N4 e la mappa comandi. Consegnare quattro confronti visivi con il prototipo.
4. Rieseguire regressioni e R1, revisione architetturale finale, documentazione e pacchetto locale se verificato. Verificare i nomi visibili secondo il glossario, preservando gli identificatori tecnici. Nessun push, tag, release, intervento su server o alpha.4.

Consultare Ferri solo sui punti irrisolti indicati nell'ADR. Non copiare sorgenti o test, non creare fork e non avviare una migrazione architetturale. Per R3 documentare i 18 casi con atteso, osservato, evidenza e limiti. Annotare moduli riesaminati e rilavorazioni senza stimare consumi non misurati.

Commit separati per traguardo. In docs/reports/ALPHA-03.md registrare ultimo commit valido, prove e prossimo passo dopo ogni traguardo. In caso di impedimento proseguire le parti indipendenti. Lasciare distinti fallimenti, casi simulati e verifiche umane. Consegnare hash e percorsi a progettazione. RAMDAC 03 valuterà una revisione immutabile.
