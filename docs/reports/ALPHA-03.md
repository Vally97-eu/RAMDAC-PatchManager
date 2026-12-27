# Ramdac Patch Manager (RPM) 0.6.0-alpha.3 · consegna R2 a R3

## R3-01 · Nuovo candidato per la verifica indipendente

**Revisione corretta `cc64fe6cdcf6282750416aaef310b871217431eb`**, su develop/0.6 dopo il commit documentale R1 `06ee730`. Versione invariata per mandato, 0.6.0-alpha.3, file 0.6.0.3. Identificare lo ZIP mediante commit e impronta. La precedente consegna `6eee68c` e i relativi risultati sotto sono conservati come riferimento storico.

**Difetto riprodotto.** Dopo un’interruzione di EndInstall, un altro processo può completare la stessa revisione. Prima della modifica, la nuova prova WindowsExternal falliva alla prima riapertura. La presenza locale veniva conteggiata come installazione di RPM anche se il risultato WUA mancava.

**Comportamento corretto.** A identità e revisione confermate, senza risultato dell’installer, Recovery03 assegna «Presente al recupero». L’autore resta non accertato. Il nuovo valore è aggiunto in fondo all’enumerazione WindowsState, conservando i codici esistenti. WindowsBatch lo conta separatamente e registra un avviso. Progress05 lo include fra le voci contabilizzate senza incrementare i successi o raggiungere il 100%. Jobs e Outcome mantengono le verifiche incomplete. La sola presenza non abilita un riavvio. Non vengono riscritti i report conclusi con il vecchio binario.

**Prova mirata.** 54 verifiche superate in copia isolata con WindowsExternal e WindowsRecovery. Interruzione simulata, installazione esterna rappresentata da una nuova offerta installata nel modello locale e due deserializzazioni con nuovi simulatori. Per entrambe le letture, zero installazioni attribuite a RPM, una presenza al recupero, un solo avviso di presenza, nessuna duplicazione, un tentativo iniziale e zero ulteriori download o invocazioni dell’installer. Controllati i contatori del monitor, la riga di cronologia, il registro, il testo HTML e la finestra WinForms. Nel controllo positivo con esito WUA riuscito e revisione confermata resta «Installato ora». Revisione discordante o assente resta «Da verificare».

**Nuova consegna locale.** Verify.ps1 -Package da copia Git pulita e separata. 798 controlli superati in ciascuna delle tre esecuzioni (TestRunner, WinForms, ZIP estratto), codice 0. Profilo, nomi, versione x64 e cinque file estratti verificati. Prova separata di /anteprima riuscita sul binario estratto, inclusi focus, scorrimento e archivio sintetico.

- `Releases/0.6.0-alpha.3-R3-01/RAMDAC-PatchManager-0.6.0-alpha.3.zip` con MANIFEST.txt e SHA256.txt nella stessa cartella.
- SHA-256 ZIP ricalcolato sulla copia finale `9D8D43CECB8778ABB7820050EBC55738F37ED86601E8EC35C66383005DD31D1D`.
- SHA-256 EXE `9F496B1ADE99E8EAFBC300E2D8E625F937D848464699F9D9079F3B2C693F04AA`.
- Tracce in `Releases/R3-01/Releases/test-fb7bbda882ec/prove/`. R1 coordina la controprova indipendente R3. Rimangono le prove in VM autorizzata già elencate in fondo. Nessun intervento reale o pubblicazione.

---

## Consegna iniziale · storico 6eee68c

### Ripresa

Base locale `f7f9f84`, develop/0.6. Sorgenti invariati rispetto al manifest alpha.2 (`175f8ba`). Mandato ripreso su autorizzazione esplicita di Andrea dopo la sospensione. Opzione C, nessuna importazione da Ferri.

- Riproduzione su copia isolata della base. InstallWindows con Defender assente ha lanciato 0x80131509 prima del cumulativo in due esecuzioni simulate. A 800×460 i cinque pulsanti larghi 784 erano in colonna (Y 38, 78, 118, 158, 198). Aprendo Windows la guida spariva. Dopo l’evento di selezione dell’indice zero restavano visibili le schede.
- W6 · primo controllo isolato. Sei verifiche aggiunte alle 537 della base, 543 superate in copia con campi del piano. Prossimo passo, integrare i punti di controllo con i simulatori Windows e applicazioni.
- `1dd9974` verifica Acronis. N1–N2, prova della navigazione incorporata su build di lavoro, 575 controlli superati dopo correzione del focus e dei metadati sintetici. Prossimo passo, griglia e confronti UI-04.
- `a6c1c17` navigazione integrata. N3–N4, build della guida in copia con acquisizione, 600 verifiche superate. Rimossa una barra orizzontale residua al ridimensionamento. Prossimo passo, unione dei moduli.
- `38c7caa` griglia e immagini. Catalogo `b34c626`, 58 nuove verifiche in copia isolata (595 con la base), tre collegamenti esterni sostituiti da funzioni bloccanti mai raggiunte. Prima build integrata prevista con l’archivio.
- `07961dc` catalogo e `1166e5b` trasferimento portatile. 691 controlli integrati dopo l’unione di catalogo, guida e archivio. Prossimo passo, Windows Update e recupero.
- `ab79b58` archivio integrato. Windows `e6a73a5`, `67480fe`, `9378a3e` recuperati senza perdere le ultime modifiche. 763 verifiche superate in copia x64, incluse W1–W7. Prossimo passo, revisione interna, nomi, documentazione e R1.
- `589ef63` integrazione WUA. La revisione interna ha segnalato una perdita delle spunte, il blocco della cache indipendente e un potenziale 100% prematuro. Corretti e provati insieme a conferma Acronis, coda e riavvio simulati. Una prima verifica R1 ha rilevato uno spazio doppio nel titolo. Corretto il titolo, 782 controlli superati nella build x64 di lavoro. Prossimo passo, ricostruzione dal commit e prova del pacchetto.

## Revisione da esaminare

Candidato locale `6eee68cd5d937738c0b982862bc252870f549853` su `develop/0.6`. L’ultimo commit che modifica gli ingressi del pacchetto è `904ca5e`. La revisione del rapporto è successiva. Nessun fork, invio, tag o rilascio. Nessun intervento di manutenzione reale. R3 deve valutare il candidato prima di una proposta di pubblicazione.

**Ambito delle prove.** Controlli WinForms e file su disco locali. Offerte, clock, guasti e riavvii simulati. I test di ripresa deserializzano dal disco e usano una nuova istanza del simulatore. Non spengono una macchina. Le prove con interfaccia usano eventi dei controlli, attivazione dei pulsanti e tasti di accesso in finestre isolate. Non equivalgono a una sessione manuale in remoto.

## Matrice dei 18 casi

I nomi dei file si riferiscono a `Sorgenti/`. Cercare il codice della prova nei log. I confronti fotografici e R1 sono descritti anche sotto la tabella.

| Caso | Atteso | Osservato | Evidenza e limite |
| --- | --- | --- | --- |
| W1 | Saltare KB2267602 assente e applicare KB5143582 senza spostare gli esiti | Solo offerte abbinate nelle tre disposizioni. Callback 43% WUA e 33% piano con il cumulativo. Selezione immutata, motivi e conteggi in esito, cronologia, log e HTML | WindowsTests, WindowsCallbacks. WUA simulato |
| W2 | Distinguere prova positiva, superamento, assenza e cambi | Conferma da identità e revisione locale, relazione esplicita, semplice assenza, inventario incompleto, titolo, revisione e licenza distinti. Nessun consenso implicito | WindowsEvidence e WindowsCallbacks. Catalogo WUA reale da provare |
| W3 | Nessun lotto vuoto o riavvio indotto dalle esclusioni | Zero scaricamenti e installer Windows senza offerte. App simulata avviata una volta. Con richiesta di riavvio applicativa Windows è rinviato. Codici 3, 4 e avvisi bloccanti | WindowsProtection e WindowsDrift. Nessuna chiamata a Windows Installer |
| W4 | Bloccare SQL non autorizzato, esclusività e dipendenze incerte | Solo l’indipendente procede. Cambi dopo scansione o download rilevati, HRESULT 0x80240017 assegnato alla voce corretta | WindowsGuards e WindowsDrift. Dipendenze ricavate dalla composizione esposta da WUA, da validare su WSUS |
| W5 | Rileggere senza doppio conteggio | Tre selezioni, tre esiti dopo due riletture. Un avvio totale, zero al recupero. Storico sintetico alpha.2 invariato. Riavvio pendente sotto il 100% | WindowsRecovery e WindowsProtection. Nessun boot reale |
| W6 | Una lettura Acronis scaduta deve impedire nuovi effetti anche se un’offerta sparisce | Valida a 29 minuti, rifiutata a 30. Scadenza anticipata del backup e data futura respinte. Conferma negata persistita con report, regola di accodamento, avvio immediato e differito, controllo prima del riavvio. Zero licenze accettate e zero installer nel caso scaduto | Tests.BackupTests, WindowsProtection. Controlli condivisi eseguiti con clock simulato, senza API Acronis, Task Scheduler o shutdown |
| W7 | Interrompere dopo l’installer senza ritentare | Un avvio, zero alla riapertura. Identità e revisione uguali danno conferma locale. Revisione diversa o assenza lasciano l’esito incerto. L’autore dell’installazione non è deducibile | WindowsRecovery con interruzione alla restituzione del risultato, prima del salvataggio finale |
| N1 | Raggiungere nove destinazioni e tornare alla guida | Nessun TabControl. Selezione confermata, ritorno da menu, Alt+G e clic simulato, stessa attività e focus. 47 ID distinti | GuideTests, Check03 e [mappa](COMANDI-03.md). Verifica manuale mouse e tastiera ancora richiesta |
| N2 | Preservare la bozza, richiedere nuova conferma solo se cambia | Consultazione e chiusura senza salvataggio preservano la scelta. Rinuncia offline preserva le spunte. Cambi di orario impongono nuova verifica. Menu ripristinato se occupato, invio unico | GuideTests e prove U08. Dialoghi privilegiati esclusi |
| N3 | Griglia Compatta e lista Standard in entrambe le dimensioni | Quattro confronti esaminati. In Compatta entrambe le righe sono visibili a 800. Standard stretta scorre | GuideTests e immagini. Dati fittizi, 96 DPI |
| N4 | Una colonna sotto 680, stabilità e preferenza persistente | 510, 679, 680, 800 e 1024 px. Standard da 940 × 560, rientro se larghezza sotto 880 o altezza sotto 510. Fascia intermedia stabile. Preferenza manuale riaperta, file non valido gestito. Nessuna ricerca duplicata | GuideTests N4, U05 e U06. 125% e 150% simulati aritmeticamente |
| C1 | Conservare la copia valida, con fonte e data | Cache mancante, valida, vecchia, rete assente, 403, 429, quota e troncamento verificati. La seconda parte incompleta conserva l’indice precedente. Richieste identiche riusate | CatalogTests. Risposte iniettate, nessuna API remota |
| C2 | Rifiutare varianti ambigue | Manifesto con due impronte rifiutato, duplicati identici ammessi. x86 su RPM x64, tipo e lingua controllati, Reader italiano distingue MUI da en-US | CatalogTests. Manifesti sintetici, nessun fornitore interrogato |
| C3 | Trasferire offline isolando i danni | Esportazione e importazione con hash separato, cartella spostata, riuso, staging e riparazione. URL non ammesso, firma obbligatoria assente e alterazione respinti. Indice non attendibile escluso senza perdere la cache protetta | PortableTests. File di prova su disco, firma positiva e revoche reali da VM |
| C4 | Considerare volume effettivo, quota, versioni protette | 7 GiB su C insufficienti, 200 GiB su D utilizzabili per download. Quota 5 GiB e temporanei conteggiati. Piano attivo, versione protetta e anteprima superata impediscono la pulizia. Rimossa solo la copia autorizzata | PortableTests. Capacità simulate, cancellazione limitata alla copia temporanea sintetica |
| C5 | Vecchio o nuovo insieme integro dopo interruzione | Prima e dopo lo scambio, riapertura offline con uno o due pacchetti e hash corretti. Anche lock sull’impronta, indice incompleto e ripresa dell’importazione | PortableTests. Guasti iniettati su file locali, nessun blackout fisico |
| C6 | Separare versione, compatibilità e consenso | Per Java, Reader, VMware Tools e Visual C++ la variante errata è respinta e quella corrispondente non autorizza da sola. Acronis resta solo in console anche se la variante corrisponde | CatalogTests. Nessuna fonte aggiunta o installazione |
| R1 | Compilare e verificare lo ZIP estratto | Vedi prova di consegna sotto | Verify.ps1, metadati, log, hash e anteprima. Nessuna certificazione di produzione |

## Confronti UI-04

A sinistra UI-01 in Edge offline, a destra il client WinForms disegnato con DrawToBitmap su una copia strumentata di prova. Stessi pixel utili e modalità forzata. La cattura precede il cambio del titolo esterno alla zona client. I dati sono sintetici. Il modello storico conserva la grafia originale. Il bordo puntinato nativo mostra il focus sull’azione principale.

| Vista | Valutazione |
| --- | --- |
| [Compatta 800 × 460](UI-04/pair-800-compact.png) | Azione principale a tutta larghezza, due righe da due e testo su livelli distinti. Inventario e comando di rilettura restano visibili. |
| [Standard 800 × 460](UI-04/pair-800-standard.png) | Percorso a sinistra e lista nella zona centrale. Il pannello scorre verticalmente per le ultime voci. Il piè di pagina è separato. |
| [Compatta 1024 × 628](UI-04/pair-1024-compact.png) | La griglia resta in due colonne. La versione nativa usa più larghezza del prototipo centrato per lasciare spazio alle descrizioni. |
| [Standard 1024 × 628](UI-04/pair-1024-standard.png) | Le cinque attività sono leggibili insieme. Il percorso mostra anche Inventario, fase distinta nell’applicazione. |

La barra superiore conserva Sezioni e Guida. L’intestazione mostra fase e vista. Il colore distingue l’azione principale, i comandi secondari portano a pagine attive anche nella simulazione. DPI fisici, tecnologie assistive e finestre remote richiedono un operatore.

## R1 · Consegna verificata in locale

`powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Verify.ps1 -Version 0.6.0-alpha.3 -Package` da console non elevata, con parametro valido per il solo processo. Esportazione Git pulita del candidato. Windows 10.0.26200.0, Windows PowerShell 5.1.26100.9818, csc Framework64 4.8.9221.0, avvisi come errori. Entrambi i target Amd64 riportano Ramdac Patch Manager, società Ramdac, versione informativa 0.6.0-alpha.3, file e assembly 0.6.0.3. Identificatori tecnici e percorsi storici invariati.

| Esecuzione | Controlli superati | Codice | Tempo |
| --- | ---: | ---: | ---: |
| Compilazione e TestRunner /test | 782 | 0 | 45 419 ms |
| Eseguibile WinForms /test | 782 | 0 | 48 655 ms |
| Eseguibile estratto /test | 782 | 0 | 51 739 ms |

Si tratta della stessa suite ripetuta tre volte. Profilo letto e convalidato, elenco dei cinque file e impronte controllati dopo estrazione in `Prova unità locale`. SHA-256 ricalcolato anche dopo la consegna.

- ZIP locale in `Releases/0.6.0-alpha.3/RAMDAC-PatchManager-0.6.0-alpha.3.zip`, con `MANIFEST.txt` e `SHA256.txt`.
- SHA-256 ZIP `61D3C1F6881D0DB10F6E660ECA97E0C9B0D239B3DD2C62708E353400D4DDECC0`.
- SHA-256 EXE `17FE2F6213E0137C9A2EF22349B8A4F6C106B8432F8DC8EB43B2A306E3E8119C`.
- Tracce in `Releases/test-82d2f6b1b573/prove/` con esito.txt, Build.txt, Grafico.txt, Estratto.txt e Anteprima.txt. Rapporto architetturale locale in `Releases/architettura-alpha.3.html`. I file sotto Releases restano locali.
- Sul binario estratto, ingresso `/anteprima` mediante `Releases/Smoke03.ps1` in processo STA. Confermati SIMULAZIONE, DEMO-01, radice temporanea, ritorno da preparazione, pianificazione e cronologia, focus e scorrimento identico a 510 × 360 (−130 px). La prova locale raggiunge Cerca applicazioni in archivio con ricerca Windows disabilitata, senza creare la cartella operativa. Al primo tentativo il controllo esterno cercava un pulsante tra pannelli omonimi. Corretto il selettore del controllo di prova e rieseguita l’intera sequenza senza modificare il pacchetto.

## Regressioni e revisione interna

T01–T09 coprono livelli e stati, registri discordanti o incompleti, file occupati, chiusura e recupero, concorrenza simulata, dialoghi, cronologia e compatibilità storica. T10 è l’estrazione sopra. U01–U10 coprono inventario, isolamento delle fonti, comandi, dimensioni, stabilità, preferenze, ricerche, bozza, rientro e anteprima. Le 537 verifiche storiche sono la base. Il saldo è di 245 controlli in più. In Validation e GuideTests le asserzioni su TabControl sono sostituite da controlli delle stesse destinazioni e dei ritorni. In anteprima si verifica l’assenza di pagine operative con menu sintetico. Tests04 prepara esplicitamente l’indice storico senza installer perché SavePortable oggi lo rifiuta.

### Standards

Revisione del confronto `f7f9f84..589ef63` con AGENTS.md §§4, 10 e 11. Quattro rilievi corretti in `904ca5e`. Jobs e Progress non chiudono al 100% con riavvio richiesto. Interface, Portable e Planner isolano l’indice non attendibile dalla cache. Planner e Acronis registrano il rifiuto alla conferma scaduta. La durata della lettura ha una sola definizione. Tre osservazioni di manutenzione recepite con CompleteChecks, BuildCollection e un indicatore esplicito di revisione delle offerte al posto del conteggio per prefisso testuale.

### Spec

Tre rilievi sullo stesso confronto. La chiusura senza salvataggio in Archive non azzera più le spunte. W6 verifica anche autorizzazione, limite di coda, avvio e primo controllo prima del riavvio. W3 usa la stessa sequenza applicazioni e Windows di Jobs con esecuzione applicativa simulata e contata. Il riesame riguarda anche GuideSections, GuideHome, WindowsBatch, Recovery03, Outcome, CatalogPolicy, Network04, PortableTransfer, Storage e relativi simulatori. Nessun ampliamento di ambito rilevato. Nessuna stima dei consumi di token.

Sintesi della revisione interna su 589ef63 — Standards, quattro rilievi e tre osservazioni, priorità al falso completamento. Spec, tre rilievi, priorità alla perdita delle spunte. Le correzioni sono comprese nella prova di consegna. Resta la revisione indipendente di RAMDAC 03.

## Prossimo passo e limiti

Per la prima prova estrarre il pacchetto in una nuova cartella, confrontare l’impronta e avviare solo `.\RAMDAC-PatchManager.exe /anteprima` senza elevazione. Controllare SIMULAZIONE. Evitare il doppio clic, che apre la modalità operativa. Il binario è privo di firma di distribuzione.

R3 deve esaminare la revisione indicata sopra. Restano da provare su VM autorizzate WUA e WSUS reali, installer e firme positive con revoche, trasferimento fra volumi reali, perdita di alimentazione, Acronis, pianificazione, riavvio e ripristino, DPI, RDP e Supremo. L’assenza di un’offerta non certifica l’installazione. Una scadenza Acronis può impedire il riavvio anche dopo un’installazione, da verificare manualmente. Nessuna autorizzazione alla produzione, alla pubblicazione o alla alpha.4.
