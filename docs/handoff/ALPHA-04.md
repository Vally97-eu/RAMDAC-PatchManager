# R2 · Ramdac Patch Manager · ALPHA-04

**In attesa di autorizzazione esplicita di Andrea.** Questo documento non avvia il lavoro. Il livello di ragionamento verrà indicato alla partenza. [Piano e criteri](../specs/0.6/alpha.4.md).

Dopo il via libera leggere AGENTS.md, ADR 0004 e il piano. Verificare clone, stato, branch develop/0.6 e differenze rispetto a cc64fe6. Conservare modifiche altrui, storico e release. Prima delle modifiche strutturali applicare la revisione architetturale prevista dal progetto. Usare simulatori, dati anonimizzati e prove negative. Non recuperare il vecchio ZIP preliminare.

1. Misurare la base e riprodurre le segnalazioni. Per WU-02 e WU-04 condividere classificazione e diagnosi tra scansione e rivalidazione. WU-05 richiede diagnosi distinta dal blocco legacy. Superare O1–O7.
2. Integrare WU-03 con verifica automatica delle firme anche senza operatore. Verificare D1–D6, inclusi casi R3-01 e assenza di comandi manuali.
3. Separare le regole del piano, degli esiti e delle offerte senza riscrivere il motore. Confrontare ruoli e autorizzazioni nei percorsi immediato e pianificato. Superare P1–P3 e H1–H3. Non indebolire le protezioni.
4. Estendere il supporto operativo x64 con desktop a Server 2008 R2 SP1 (7601), 2012 (9200) e 2012 R2 (9600). Seguire la sezione compatibilità del piano e L1–L6. Verificare SKU, provider Hyper-V, prerequisiti prima dell'avvio, WUA, pianificazione e installer per build. Sostituire il test di blocco assoluto su 7601. Non limitarsi ad ampliare Eligible. Mantenere separata la diagnosi WU-05. Applicare ADR 0004 senza copiare codice di Ferri.
5. Verificare R1–R2, regressioni, schermate e build. Eseguire revisione finale. Preparare pacchetto locale solo se le prove essenziali sono superate. Nessun sistema cliente, modifica reale di Windows, tag, push, pubblicazione o sviluppo alpha.5.

Commit distinti per traguardo. In docs/reports/ALPHA-04.md lasciare punto di ripresa, prove e limiti. Per ogni ID distinguere atteso, osservato, metodo e prove mancanti. Se bloccato su un caso, proseguire le parti indipendenti. Consegnare a R1 commit immutabile, risultati dei 27 casi, matrice per build e funzione, percorso ZIP e hash per verifica R3. Supporto sperimentale fino ai collaudi su VM autorizzate separatamente.
