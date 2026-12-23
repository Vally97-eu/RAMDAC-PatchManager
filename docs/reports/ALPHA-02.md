# 0.6.0-alpha.2 · Interfaccia e inventario

Punto di partenza verificato bfa5dd5, [rapporto alpha.1](ALPHA-01.md). Prima consegna intatta in Releases/0.6.0-alpha.1.

## Ripresa 2A · 10919e9

15 prove sintetiche mirate /test superate sulla lettura e interpretazione, compilatore Framework64 con avvisi come errori. U01 copre ruoli 4 e 5, ospite e host insieme, host senza VM, sola traccia vmms, negazione WMI e conflitto con il controllo operativo. U02 comprende Caption assente, servizi distinti dai ruoli, volumi, fonte lenta e dati parziali. Gli ID delle funzionalità seguono [Win32_ServerFeature](https://learn.microsoft.com/en-us/windows/win32/wmisdk/win32-serverfeature). Il riconoscimento di una VM è euristico.

Otto fonti locali in parallelo con attesa di cinque secondi ciascuna. Una richiesta nativa scaduta può terminare in background. Le ulteriori letture della stessa fonte non si accumulano. Da confrontare in laboratorio con i provider reali, i privilegi limitati, i punti di montaggio e la virtualizzazione annidata. Prossimo passo 2B, collegamento alla guida e prove dei comandi.

## Ripresa 2B · 87a4c53

Verifica da Windows PowerShell 5.1 non elevata con Verify.ps1 -Version 0.6.0-alpha.2 in Releases/test-3b35eab3b0a5. Console 15,077 s e grafico /test 15,344 s, codice 0 e 537 asserzioni per target. Metadati Amd64 corretti e profilo validato. Prossimo passo 2C, verificare gli stessi ingressi dal pacchetto estratto.

| ID | Evidenza e limiti |
|---|---|
| U03 | [Mappa 0.5 → 0.6](COMANDI-02.md). Le asserzioni sulla sola posizione sono sostituite da verifiche su 47 ID distinti, descrizioni accessibili, sette consensi, focus, tabulazione WinForms su tutte e cinque le attività, passaggio alle nove sezioni e ritorno. Nessuna esecuzione dei comandi amministrativi. |
| U04 | Nove schermate dal menu all’esito in controlli WinForms reali con contenuti sintetici. Impostando ClientSize 800 × 460 l’area centrale misura 800 × 305, a 1024 × 628 misura 862 × 473. Verifiche su griglie, conferma modale, monitor, esito e campi. Aree di lavoro simulate 800 × 560 e 1024 × 728 per i due schermi con 40 px riservati. Le misure client non derivano da quelle del browser. Verificare su desktop reale cornici, testo e barra. |
| U05 | Soglie in unità logiche. Standard da 940 × 560 inclusi, Compatta sotto 880 o 510, fascia intermedia stabile nei due sensi, anche a 910 × 540. Ridimensionamento durante una ricerca sintetica sospesa con una sola risposta, focus e dettagli conservati. Verificato il calcolo a 120 e 144 DPI, non la resa visiva a quei DPI. |
| U06 | Prove su preferenza manuale, ricaricamento da file temporaneo, corruzione, scrittura negata con percorso non scrivibile e ritorno automatico. Standard a 510 × 360 conserva la fase in alto. |
| U07 | Errore di una fonte e offerte dell’altra, SQL escluso, piano vuoto. Il passaggio esplicito all’archivio chiede conferma per rimuovere eventuali spunte Windows e impedisce il loro riuso. Prove sulle selezioni e sulle funzioni locali preesistenti, nessuna connessione reale. |
| U08 | Prove di invalidazione, ritorno di uno e due passi, modifica orario, rinuncia, simulazione con invio unico e autorizzazione consumata. Prova di conflitto nell’inventario. I consensi reali e le finestre d’intervento restano nel percorso Preview → Prepare05 → Authorize. |
| U09 | Monitor WinForms, progressione pianificata → in esecuzione → esito, registro assente, disconnessione e riconnessione simulate. Nessun rilancio. Verifica effettiva di logout, riavvio e recupero dopo arresto ancora da fare. |

### Confronto delle viste

Immagini di controlli nativi con soli dati sintetici, ottenute con DrawToBitmap da una copia di prova. Il comando di acquisizione non è incluso nel prodotto.

[Compatta](ALPHA-02-compatta.png) · [Standard](ALPHA-02-standard.png)

### Revisione conclusiva

Prima la finestra dipendeva dal completamento di Inspect e i test contavano pulsanti e schede. Ora l’inventario di presentazione ha fonti indipendenti e il piano ripete i controlli precedenti. Attesa del gruppo di letture operative iniziali limitata a 12 s. Gli eventuali lavori nativi già partiti possono terminare in background. Una lettura incerta non concede permessi.

La vista usa lo stesso percorso di guida con dati simulati o reali. Lo stato della bozza è in memoria. Le schede conservano i controlli della 0.5, sincronizzati con la guida. Prima del confezionamento la revisione ha corretto il rientro dal riepilogo, le spunte residue nel percorso archivio, l’aggiornamento della sessione visibile e il recupero con lettura parziale. Apri cartella rigenera anche la copia HTML come Riepilogo. Nella alpha.1 preferire Riepilogo per evitare una vecchia copia HTML dopo un errore di esportazione.

Resta da provare su VM ripristinabile il percorso operativo con dati locali, senza autorizzare interventi reali durante la valutazione. Collaudare a 100%, 125% e 150%, con barra visibile, tastiera fisica, selettori Windows, RDP e Supremo. Verificare con un collega la comprensione di esiti, tempi di attesa ed effetti sulla connessione. Il pacchetto non è certificato per la produzione.

