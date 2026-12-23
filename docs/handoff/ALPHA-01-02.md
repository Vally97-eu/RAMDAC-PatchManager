# ALPHA-01-02 · Mandato unico per RAMDAC 02

**Stato attuale — piano preparato in Light. Attendere l'autorizzazione esplicita di Andrea per avviare lo sviluppo in Alto.** Dopo l'autorizzazione all'incarico congiunto, procedere in sequenza senza chiedere una nuova conferma fra le due fasi se i controlli sono superati.

## Preparazione una sola volta

1. Lavorare nel clone RAMDAC-PatchManager, branch develop/0.6. Controllare Git, istruzioni locali, ruoli e decisioni. Base prima del piano congiunto f5b6e09. Verificare differenze e preservare lavoro altrui. Il riferimento UI-01 è d4327f1. I sorgenti alla preparazione corrispondono alla 0.5.
2. Leggere [fase 1](../specs/0.6/alpha.1.md) e [fase 2](../specs/0.6/alpha.2.md). Valgono i limiti di ogni fase nel relativo periodo. Il rinvio della GUI nella prima fase termina dopo il primo punto di controllo. Restano esclusi cambi di politica di sicurezza, motore di installazione, catalogo e vincoli di riavvio.
3. Usare una sola base di test sintetici, una procedura di build e un confezionamento parametrico. Misurare la 0.5 una volta. Concentrare le verifiche intermedie sui moduli modificati e rieseguire la suite completa a ogni passaggio di versione. Nessuna prova privilegiata o intervento reale. Niente push, tag, pubblicazioni o Issue esterne.

## Ordine e punti di ripresa

| Passo | Risultato da conservare | Condizione per avanzare |
| --- | --- | --- |
| 1A | Baseline e test di caratterizzazione | Build riproducibile, anomalie iniziali identificate. |
| 1B | Esito condiviso e recupero | T01–T09 senza regressioni inspiegate o rischi di doppia esecuzione. |
| 1C | Commit alpha.1, rapporto ALPHA-01, ZIP e SHA256 | Build e T10 riusciti, output estratto verificato. Annotare hash del commit e percorso prima di proseguire. |
| 2A | Inventario e prove U01–U02 | Identificazione separata dalle autorizzazioni. |
| 2B | Guida nativa e mappa comandi | U03–U09, nessuna perdita di funzione o modifica al piano per effetto di resize. |
| 2C | Commit alpha.2, rapporto ALPHA-02, ZIP e SHA256 | Riesecuzione T01–T10 e U01–U10, distinguendo prove native, simulate e manuali residue. |

Fare commit piccoli e coerenti. Alla fine di ogni passo lasciare nel rapporto di fase una riga di ripresa con ultima revisione verificata, test, eventuali limiti e prossima operazione. Per ogni ZIP usare una directory separata in Releases, file SHA256.txt dedicato e un elenco dei contenuti. Collegare l'archivio al commit dei sorgenti nel rapporto successivo senza alterare la cronologia.

Se il motore non supera i controlli essenziali, correggere la causa prima di collegare la GUI. Se resta un impedimento esterno, completare le attività indipendenti e registrarlo. Non dichiarare verificata una tappa incompleta. Se manca tempo per la seconda fase, mantenere disponibile la prima build verificata. Non eliminare modifiche o ripristinare il repository con comandi distruttivi. In caso di interruzione riprendere dall'ultimo passo verificato.

## Risposta finale ad Andrea

Indicare quale ZIP provare, percorsi e hash dei due punti Git, istruzioni di prova sicura, conteggi iniziali e finali, eventuali scostamenti e prove residue. Mantenere la risposta breve. Il dettaglio appartiene ai rapporti. Fermarsi prima della alpha.3.
