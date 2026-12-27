# Ramdac Patch Manager (RPM) 0.6.0-alpha.3 · Piano tecnico

**[Opzione C approvata](../../adr/0004-integrazione-selettiva.md). Fase di collaudo.** La sospensione del 26/12/2026 è stata revocata. Prima [consegna R2](../../reports/ALPHA-03.md) del 27/12/2026, con verifica R3 sul candidato `6eee68c`. La riserva W7 richiede di distinguere una revisione presente al recupero da un’installazione attribuibile a RPM. Per lo stato del rilascio consultare la [roadmap](../../../ROADMAP.md).

## Priorità tecniche di R3

Prima mettere alla prova la selezione Windows, la coerenza dell'archivio e le protezioni interessate. Poi completare catalogo e interfaccia. Tutte le quattro segnalazioni restano vincolanti. Evitare ristrutturazioni generali. Riutilizzare le regole esistenti prima di estrarne di nuove.

Per i percorsi modificati, confrontare anteprima, conferma, esecuzione immediata, pianificata e recupero. Usare la stessa regola per ogni condizione applicabile e rileggere i dati volatili al momento dell'azione. Esempio: una verifica Acronis valida alla conferma ma scaduta all'avvio va rivalutata secondo la politica esistente. Filtrare offerte non deve aggirare un blocco globale. Al recupero verificare quanto già eseguito prima di autorizzare nuovi effetti.

Il tecnico deve poter preparare i pacchetti sul PC tecnico, trasferirli e verificarli offline sul server rimanendo nella guida. Un'offerta sparita non deve impedire gli altri interventi indipendenti. Conservare WinForms x64, ZIP portatile, profili e formati precedenti. Nessuna migrazione di piattaforma o nuova dipendenza obbligatoria.

## 1 · WU-01 — Piano approvato ed esecuzione effettiva

Windows.cs InstallWindows interrompe il ciclo alla prima offerta non corrispondente. Download, installazione e Progress05.cs usano gli indici di j.Updates. Jobs.cs ricontrolla tutte le selezioni anche dopo il riavvio. Rimuovere il solo controllo non risolve il problema.

1. Conservare intatta la selezione approvata. Dopo una scansione riuscita, costruire la lista ordinata delle voci eseguibili e una corrispondenza esplicita con identità, revisione e posizione originali. Distinguere scansione parziale o fallita da elenco vuoto. Non abbinare per sola KB o titolo.
2. Verificare identità, revisione, titolo, licenza, autorizzazioni SQL, ammissibilità, esclusività e dipendenze prima di accettare licenze. Non adottare automaticamente nuove offerte, revisioni o condizioni contrattuali.
3. «Già installato» richiede evidenza locale positiva. «Superato» richiede relazione dimostrabile. Altrimenti distinguere «non più offerto», «offerta modificata» e «da verificare». Conservare motivo e codice tecnico. Non inferire dal caso Defender che l'aggiornamento fosse già installato.
4. Procedere solo con elementi autorizzati, applicabili e indipendenti. Sospendere la catena con prerequisiti incerti. Preservare i blocchi globali. Se la lista Windows è vuota, evitare download e installazione senza interrompere attività applicative indipendenti. Se non resta lavoro, concludere con motivazione. Nessun riavvio causato dalla sola esclusione. Preservare verifiche e autorizzazioni per esigenze di riavvio reali, comprese quelle delle applicazioni.
5. Usare la corrispondenza effettiva in callback, errori, percentuali e verifiche dopo il riavvio. Persistenza per identità separata dall'approvazione. Riaprire sessioni precedenti senza riscriverle. Nessun doppio conteggio al recupero.
6. Riepilogo, cronologia, log e HTML distinguono installati ora, falliti, esclusi con motivo, non eseguiti e incerti. Ogni selezione appartiene a un solo gruppo. Una voce saltata non rimane «senza esito». Non mostrare successo completo con verifiche pendenti.

## 2 · UI-03 e UI-02 — Una sola navigazione

- In GuideView.cs sostituire l'indice zero inerte di sections06 con «Torna alla guida». «Attività» riporta alla home. Se il passaggio è impedito, ripristinare il valore effettivo del menu e spiegare il motivo.
- In Section06 sostituire il passaggio globale da guide06 a tabs con un'area contenuti interna alla guida. Mappare destinazioni per identificativo stabile. Riutilizzare i controlli esistenti senza esporre la vecchia barra di schede. Evitare gestori duplicati o perdita di controlli tornando indietro.
- In GuideFlow.cs collegare preparazione, archivio, pianificazione, cronologia, registro, storico Windows, catalogo, server, profili, Acronis e opzioni applicazioni/piano alla funzione pertinente. Per gli avanzati preferire dettagli richiudibili nella fase corrente.
- Salvare pagina chiamante, fase, focus, scorrimento e selezioni. La sola consultazione non invalida il piano. Cambi sostanziali richiedono nuova anteprima e conferma. Non cancellare selezioni incompatibili senza scelta esplicita. Annullando si conserva la bozza.
- Aggiornare la mappa dei comandi alpha.2 con destinazione, ritorno e prove. Conservare limitazioni di /anteprima e sola lettura. Fornire dati simulati anche per le attività secondarie.

## 3 · UI-04 — Riprodurre la Compatta A

Riferimento [UI-01](../../../prototypes/UI-01/index.html), in particolare home() in guide.js e regole grid, primary e standard in style.css. Le immagini alpha.2 documentano il difetto.

Compatta con azione principale ben distinta a tutta larghezza, quattro attività in griglia 2 × 2, titolo e spiegazione su livelli distinti e progressione sopra il contenuto. A 800 px logici deve apparire la griglia. Una colonna quando la larghezza utile non basta, partendo dal riferimento di 680 px. Standard con elenco e percorso laterale dove possibile. Mantenere preferenza manuale, soglie automatiche e fascia di stabilità UI-01. Ridimensionare senza ricreare lo stato né rilanciare ricerche.

Produrre confronti affiancati prototipo e WinForms con dati fittizi, stessa area utile e modalità forzata. Valutare geometria, gerarchia, leggibilità, focus e azione successiva. Motivare gli scostamenti. La sola visibilità della barra laterale non dimostra conformità.

## 4 · Catalogo e archivio portatile

Distinguere prodotto rilevato, variante identificata, aggiornamento disponibile, compatibilità, autorizzazione e percorso manuale. Registrare la motivazione di ogni esclusione. Una versione più recente non dimostra compatibilità o consenso.

Separare pacchetto scaricato, verificato e utilizzabile. Preparare file e indice senza sovrascrivere l'insieme attivo. Pubblicare il nuovo indice locale solo dopo la verifica di tutti i file referenziati. In caso di interruzione fra sostituzione dei file e attivazione dell'indice, alla riapertura deve risultare leggibile un insieme completo vecchio o nuovo. Non eliminare la copia precedente prima di avere confermato il nuovo insieme. Un errore di un pacchetto non invalida gli altri integri se l'indice resta attendibile.

- Ripartire da Catalog.cs, Network04.cs, Packages.cs e Profiles.cs. Conservare il catalogo WinGet senza Chocolatey. Riutilizzare cache e quota, deduplicare richieste identiche e mostrare data e origine. Su rete assente, 403 o 429 consentire consultazione dell'ultima copia valida senza dichiararla aggiornata. Non sovrascriverla con risultati parziali.
- Selezionare per prodotto, architettura dell'applicazione, lingua e variante. Preferire MSI o EXE secondo profilo e distinguere aggiornamento, prima installazione, intervento manuale e console dedicata. In caso ambiguo spiegare la scelta senza installare automaticamente. Verificare Java, Reader, VMware Tools, Acronis e Visual C++ senza promettere nuove fonti non validate.
- Integrare Portable.cs, Archive04.cs e Storage.cs nella guida. Consentire download senza installazione, riuso pacchetti verificati, scelta percorso, esportazione, copia della cartella e importazione offline. Percorso predefinito accanto all'eseguibile. Separare archivio trasportabile e area operativa privilegiata. Non modificare le ACL dell'utente.
- Verificare manifest, provenienza, hash e firma secondo i profili prima del riuso e dello staging. Non fidarsi di un indice alterabile insieme ai file. Isolare i pacchetti difettosi, salvo indice globalmente non affidabile. Scrivere su file temporanei, validare e sostituire solo al termine. Dopo interruzione mantenere l'ultima copia integra.
- Indicare spazio sul volume realmente usato, quota e occupazione. Non applicare al solo download su D la riserva d'installazione su C. Non cambiare ora le soglie operative di Windows Update. Conservare versione corrente e precedente per variante, proteggere i pacchetti dei piani attivi e mostrare anteprima prima della pulizia autorizzata.

## 5 · Prove di accettazione

Eseguire prove ripetibili con macchina simulata, orologio controllabile e stato persistente temporaneo riaperto in una nuova istanza. Per i casi di riavvio del programma registrare anche il numero di invocazioni dell'installer. Riutilizzare i simulatori disponibili. Separare i risultati dalle prove su server.

| ID | Caso | Evidenza minima |
| --- | --- | --- |
| W1 | Defender KB2267602 assente, cumulativo KB5143582 confermato. Invertire ordine e ripetere con esclusione centrale. | Solo voci confermate nella raccolta simulata. Identità e risultati corretti in ogni vista. |
| W2 | Conferma installato, superamento provato, assenza semplice, revisione o EULA diversa | Motivi distinti, nessuna sostituzione o accettazione implicita. |
| W3 | Nessuna offerta residua, piano misto, scansione fallita o incompleta | Nessun download vuoto o riavvio spurio. Errore globale esplicito. |
| W4 | SQL non autorizzato, esclusività, dipendenza incerta, cambiamento durante download | Nessun aggiramento, errore attribuito alla voce corretta. |
| W5 | Recupero e verifica dopo riavvio simulato | Somma degli esiti uguale al totale approvato, nessun rilancio, storico alpha.2 leggibile. |
| W6 | Far scadere la verifica del backup fra conferma e avvio mentre una voce scompare | Politica riesaminata in tutti i percorsi applicabili, nessuna autorizzazione implicita. |
| W7 | Interruzione dopo l'installazione prima del salvataggio finale | Verificare identità e revisione installata. Nessun secondo avvio automatico se l'esito è incerto. |
| N1 | Ogni destinazione da menu e ritorno con mouse e tastiera | Nessuna voce inerte o scheda legacy, focus e percorso ripristinati. |
| N2 | Avanzati, annullamento offline, modifica reale e navigazione occupata | Bozza coerente, nuova conferma solo quando necessaria, nessun doppio invio. |
| N3 | Compatta e Standard a 800 × 460 e 1024 × 628 logici | Quattro coppie di immagini e valutazione visiva documentata, inclusa griglia a 800. |
| N4 | Variazioni sotto 680, fascia 880–940, preferenza e riapertura | Comandi raggiungibili, scelta stabile, contenuto conservato. |
| C1 | Cache assente, valida, vecchia, rete negata, quota e risposta parziale | Fonte e limiti leggibili, niente perdita della copia valida. |
| C2 | x86 su x64, varianti, profilo manuale e pacchetto ambiguo | Nessuna selezione incompatibile o installazione inattesa. |
| C3 | Esportazione e importazione senza rete, copia corrotta o interrotta | Riuso verificato, rifiuto motivato e recupero della copia integra. |
| C4 | C con 7 GB e D con 200 GB, quota piena e pulizia simulata | Copia valutata su D, temporanei conteggiati, versioni protette. |
| C5 | Fermare la copia prima e dopo l'attivazione dell'indice, poi riaprire offline | Indice e file coerenti per ogni interruzione. Nessun riferimento mancante o hash discordante. |
| C6 | Prodotto rilevato con versione nuova incompatibile, poi compatibile senza consenso | Motivi distinti, nessuna installazione automatica. Ripetere per i cinque profili indicati. |
| R1 | Build pulita, suite preesistente, estrazione ZIP e anteprima | Traccia delle verifiche, hash e versione corretti, nessuna azione reale. |

Rieseguire T01–T10 e U01–U10 applicabili. Le 537 verifiche storiche dell'alpha.2 sono una base di confronto. Spiegare ogni sostituzione. Usare simulatori per Windows Update, aggiornamenti software, guasti e riavvio. Separare i collaudi umani su VM, DPI, RDP e Supremo. Nessun dato cliente nei documenti, nelle immagini o nei test.

## 6 · Consegna prevista

Usare Ramdac Patch Manager come nome visibile, RPM come abbreviazione e Ramdac come società. Verificare titolo, informazioni, guida, report e metadati. Conservare nomi tecnici e percorsi compatibili con le attività esistenti.

Versione informativa 0.6.0-alpha.3, file 0.6.0.3. Usare Verify.ps1 e aggiornare le eventuali liste di versioni supportate. Solo dopo verifiche essenziali superate produrre in Releases/0.6.0-alpha.3 lo ZIP locale, MANIFEST.txt e SHA256.txt. Verificare il binario estratto in /test e l'isolamento di /anteprima. Aggiornare guida, changelog, architettura, TESTING.md, mappa comandi e docs/reports/ALPHA-03.md. Riportare commit dei sorgenti, prove effettive, limiti e collegamenti alle immagini. Chiudere solo i casi dimostrati. Sottoporre a RAMDAC 03 prima di proporre la pubblicazione.
