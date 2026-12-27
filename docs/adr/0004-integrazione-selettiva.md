# 0004 · Integrazione selettiva in Ramdac Patch Manager

**Decisione approvata da Andrea · Opzione C.** La decisione riguarda la strategia. Al momento della decisione lo sviluppo era sospeso (26/12/2026, `aea481e`). La successiva autorizzazione ha riaperto la sola alpha.3. Lo stato corrente è nella [roadmap](../../ROADMAP.md).

Conservare RPM come base, inclusi guida adattiva, archivio portatile, profili, dati e build x64. Usare [Ferri, preview.2](https://github.com/LorenzoFerri/server-patch-manager/tree/1722b29e3da8dd7c4cad0051e47f1c5cf4e88069) per confrontare soluzioni a problemi specifici. Un fork richiederebbe di dimostrare nuovamente la parità e riprodurrebbe il blocco del lotto WU-01. Proseguire senza confronto perderebbe esempi utili di validazione e test.

## Riferimenti mirati per R2 e R3

| Problema | Riferimento Ferri | Decisione RPM |
| --- | --- | --- |
| Offerta assente | WindowsUpdates.cs 162–198 e 290–299 | Validare prima delle licenze e verificare la revisione. Proseguire sulle voci indipendenti. |
| Archivio interrotto | ArchiveTransfer.cs 149–169, PackageArchive.cs 140–144 | Verificare anche la coerenza fra indice e file dopo interruzione. |
| Protezioni | Safety.cs 27–31 | Riutilizzare Advanced.cs e ricontrollare le condizioni soggette a scadenza. |
| Recupero | MaintenanceTests.cs da 454 | Simulare macchina, tempo e persistenza fra esecuzioni. |

Una sola implementazione per responsabilità. Conservare i test che provano le scelte. Consultare nuovamente Ferri solo per cambiamenti pertinenti o dubbi concreti. Nessuna sincronizzazione automatica. Implementare autonomamente senza copiare codice o test. Alla revisione esaminata non risultava una licenza esplicita.

La riduzione di token è un'ipotesi. Per ogni modifica annotare moduli riesaminati, prove necessarie e rilavorazioni. Usare consumi reali solo se disponibili. Riconsiderare la strategia se i costi misurati o i requisiti cambiano.
