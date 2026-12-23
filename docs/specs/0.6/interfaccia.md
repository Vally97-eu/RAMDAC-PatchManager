# UI-01 · Prova di usabilità

## Scelta approvata per la 0.6

Una sola guida con vista Automatica predefinita. La finestra determina la disposizione iniziale e gli adattamenti successivi. La vista Compatta (A) colloca la progressione sopra il titolo. La Standard (B) affianca il percorso alla guida quando lo spazio lo consente. La variante C è esclusa.

La scelta manuale prevale e si conserva alla riapertura. Il cambio di vista mantiene fase, selezioni, dettagli, focus e avanzamento. Evitare oscillazioni vicino alle soglie. I valori CSS del [prototipo d4327f1](../../reports/UI-01.md) sono sperimentali e vanno rivalutati su Windows con DPI diversi.

## Criteri di prova

Obiettivo approvato — un collega al primo utilizzo deve capire dove si trova, cosa fare e cosa comporta ogni azione. Una sola esperienza con guida progressiva, accesso diretto e dettagli avanzati richiudibili. Tema chiaro, testo leggibile e contrasto elevato.

| ID | Prova | Risultato atteso |
| --- | --- | --- |
| A | Schermo 800 × 600 e 1024 × 768 con barra visibile | Azioni raggiungibili, contenuto leggibile, nessuno scorrimento orizzontale obbligatorio. Registrare area utile effettiva. |
| B | Dalla home scegliere aggiornamento locale | Server e fase visibili. Distinguere ricerca, selezione, orario, verifiche, conferma, esecuzione ed esito. |
| C | Tornare indietro, ridimensionare, usare solo tastiera | Selezioni conservate, focus visibile, ordine logico, messaggi comprensibili senza colore. |
| D | Simulare C con 7 GB e D con 200 GB liberi | Separare spazio per copia e requisiti di installazione, indicare motivo e conseguenze. |
| E | Simulare riavvio e riconnessione | Autorizzazione separata, avviso di disconnessione e distinzione tra attesa e completamento verificato. |
| F | Aprire dettagli e tornare alla guida | Informazioni tecniche disponibili senza perdere il punto del percorso. |

La prova su browser non certifica DPI nativi, sessioni RDP o Supremo. Annotare questi collaudi a parte. Nessun aggiornamento reale.
