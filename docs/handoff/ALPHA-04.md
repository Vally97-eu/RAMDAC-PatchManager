# R2 · Ramdac Patch Manager · ALPHA-04

**In attesa di autorizzazione esplicita di Andrea.** Questo documento non avvia il lavoro. Il livello di ragionamento verrà indicato alla partenza. [Piano e criteri](../specs/0.6/alpha.4.md).

Dopo il via libera leggere AGENTS.md, ADR 0004 e il piano. Verificare clone, stato, branch develop/0.6 e differenze rispetto a cc64fe6. Conservare modifiche altrui, storico e release. Prima delle modifiche strutturali applicare la revisione architetturale prevista dal progetto. Usare simulatori, dati anonimizzati e prove negative. Non recuperare il vecchio ZIP preliminare.

1. Misurare la base e riprodurre le segnalazioni. Per WU-02 e WU-04 condividere classificazione e diagnosi tra scansione e rivalidazione. WU-05 richiede diagnosi distinta dal blocco legacy. Superare O1–O7.
2. Integrare WU-03 con verifica automatica delle firme anche senza operatore. Verificare D1–D6, inclusi casi R3-01 e assenza di comandi manuali.
3. Separare le regole del piano, degli esiti e delle offerte senza riscrivere il motore. Confrontare ruoli e autorizzazioni nei percorsi immediato e pianificato. Superare P1–P3 e H1–H3. Non indebolire le protezioni.
4. Verificare R1–R2, regressioni, schermate e build. Eseguire revisione finale. Preparare pacchetto locale solo se le prove essenziali sono superate. Nessun sistema cliente, modifica reale di Windows, tag, push, pubblicazione o sviluppo alpha.5.

Commit distinti per traguardo. In docs/reports/ALPHA-04.md lasciare punto di ripresa, prove e limiti. Per ogni ID distinguere atteso, osservato, metodo e prove mancanti. Se bloccato su un caso, proseguire le parti indipendenti. Consegnare a R1 commit immutabile, risultati dei 21 casi, percorso ZIP e hash per verifica R3. Non dichiarare risolti su server i casi soltanto simulati.
