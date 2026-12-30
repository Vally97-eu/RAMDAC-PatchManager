# RPM 0.6.0-alpha.4 · rapporto R2

## Terzo candidato alpha.4 per revisione indipendente

Sorgenti `0a4e68f89ff308a024b25ef9f898911ff6934d60` su develop/0.6. I primi due candidati sono stati respinti e rimangono disponibili come evidenze storiche. Rapporto di partenza `F:\GPT\QA\RAMDAC-03-alpha.4-8bb14a1.md`.

### Correzioni e controprove

- **04-01b**. Ogni data delle firme viene confrontata con il proprio istante di osservazione. Il confronto avviene in UTC con fuso esplicito, da zero a sette decimali di secondo e nessuna tolleranza oltre la precisione dichiarata. L’uguaglianza è ammessa, un solo tick futuro (100 ns) è già incoerente. L’attribuzione richiede anche dati temporali leggibili, risultato WUA positivo e passaggio dalla versione inferiore a quella esatta. Il primo conflitto resta memorizzato prima della sostituzione dei campioni, anche fra letture finali o al recupero.
- Il test iniziale ha riprodotto il falso successo. Con la correzione, la data 2099 osservata nel 2026 produce «Verifica incompleta» al 50% anche dopo due riaperture. Un solo evento, nessun rilancio. Verificati anche data futura iniziale, rilettura intermedia, fusi equivalenti, regressione tra campioni finali, WUA fallito o interrotto, codice originario quando disponibile, HTML, cronologia e finestra.
- **04-02**. Il criterio comune esamina tutte le indicazioni di anno e semestre nel titolo Windows Server, incluse parentesi, barre, ordine inverso e separatori Unicode. Una versione sconosciuta o discordante sospende l’ammissione. Le prove positive comprendono 2022 con 21H2, date mensili numeriche e testuali IT/EN, KB e numeri di .NET Framework. Verificate spunta singola, selezione massiva, anteprima, titolo invariato e sostituzione prima e dopo il download. Su build simulata 20348 i casi «Windows Server (2019)» e «Windows Server 2022 / 2019» danno zero installazioni. Il controllo positivo 2022 rimane selezionabile.
- Ricompilati separatamente Probe.cs, UI.cs e Drift.cs originali da `QA/audit-8bb14a1`. I log sono in `Releases/fix4b/`. Probe cerca letteralmente «Data firme regressiva» anche nel caso futuro. In ProbeFuture.cs è cambiata solo l’etichetta cercata per il 2099. ProbeFuture.log conferma un evento e tre viste positive in tutte e tre le letture. Gli originali R3 sono invariati.

### Pacchetto e regressioni

- ZIP locale `Releases/0.6.0-alpha.4-0a4e68f/RAMDAC-PatchManager-0.6.0-alpha.4.zip` con MANIFEST.txt e SHA256.txt nella stessa cartella. Verificati tutti e sei i file estratti e l’impronta della copia finale.
- SHA-256 ZIP `0EE36357CAAF6BE58011A0CE13B170EC8D4B61D1B421DF8881AFCE63C4618666`.
- SHA-256 EXE `0A178B8DC6A8E36A47047B395ABF5588A398E7E38CEC7B253CB62F620957AED1`.
- Verify.ps1 -Package da revisione pulita e separata. Build, Grafico ed Estratto hanno superato ciascuno 1.482 asserzioni, codice 0 e stderr vuoto. AMD64, file 0.6.0.4. Profilo di esempio valido. Compilazione aggiuntiva contro i riferimenti .NET 4.5 riuscita. Evidenze in `Releases/revisione-04b/Releases/test-9467db63b0a6/prove/`.
- Sull’estratto superati Prerequisiti.ps1 -Simulazione per 7601, 9200 e 9600 e anteprima STA con SIMULAZIONE · DEMO-01, ritorno e focus, scorrimento a 510×360 e archivio sintetico senza area operativa. Per una verifica locale usare solo `.\RAMDAC-PatchManager.exe /anteprima` da console ordinaria.
- Restano la revisione indipendente R3 e, previa autorizzazione, le prove su VM e cataloghi reali. Il riconoscimento dei titoli è euristico. Le simulazioni non convalidano provider, orologi, WUA/WSUS, ruoli, SYSTEM, installazioni, riavvio, DPI o sessioni remote reali. Nessuna pubblicazione.

## Secondo candidato alpha.4 respinto da R3 · storico

**Candidato corretto** `8bb14a1a34a603bf9dce104ddcbcf323f8f556e2` su develop/0.6. Il precedente `a3dcfd7` è stato respinto da RAMDAC 03 e si conserva solo come evidenza. La versione resta 0.6.0-alpha.4 per mandato. Identificare i file con commit e impronta. Nessuna autorizzazione al laboratorio operativo.

- Nuovo pacchetto locale `Releases/0.6.0-alpha.4-8bb14a1/RAMDAC-PatchManager-0.6.0-alpha.4.zip`. Nella stessa cartella MANIFEST.txt e SHA256.txt. Il precedente ZIP conserva il proprio hash originale.
- SHA-256 ZIP `9C6F16CA059A677C5430CABC3FA9F2E270FAA2C2B2FB5A80ABD91B441CB68114`.
- SHA-256 EXE `8B13CA6F854C9127F262A1E7FEB03096919EF0315B735182CA857DA036F60C3F`.
- Verify.ps1 -Package su copia di lavoro Git pulita e separata al commit indicato. Build, Grafico ed Estratto hanno superato ciascuno 1.309 asserzioni, exit code 0 e stderr vuoto. Metadati AMD64 0.6.0.4, sei file verificati, profilo valido. Prove in `Releases/revisione-04/Releases/test-ba0740db7508/prove/`.
- Sul contenuto estratto ripetuti Prerequisiti.ps1 -Simulazione e Smoke04.ps1 che invoca Main con /anteprima in STA. Verificati SIMULAZIONE · DEMO-01, ritorno, focus, scorrimento e archivio sintetico senza area operativa. Per la verifica manuale usare solo `.\RAMDAC-PatchManager.exe /anteprima` da console ordinaria. Non avviare con doppio clic.

### Controprove e regressioni permanenti

Ripresa dal rapporto locale `F:\GPT\QA\RAMDAC-03-alpha.4-a3dcfd77.md`. Ripetuti Dates.cs con Fixture.cs e Probe.cs da `QA/audit-a3dcfd7` sui sorgenti corretti, senza modificare gli originali. Tracce in `Releases/fix4/Dates.log` e `Releases/fix4/Probe.log`. Il nuovo test di regressione ha riprodotto il falso successo prima della modifica. Gli scenari seguenti integrano e correggono la matrice storica sottostante.

| ID | Difetto osservato sul primo candidato | Correzione e prova isolata |
|---|---|---|
| 04-01 · D2, D6 | WUA 2/0 e firme 1.467.198.0 → 1.467.199.0, data dal 27 al 26 dicembre. Installato ora e 100% | DateTimeOffset confronta istanti UTC con zona esplicita. La controprova R3 restituisce zero installati, Checked falso, 50% per una voce e Verifica incompleta. Versione e codice WUA conservati. Una data regressiva resta da verificare anche con versione superiore. Due recuperi senza rilancio, incluso campione successivo coerente. Motivo verificato in stato, cronologia, log, HTML e finestra. |
| 04-02 · O3, O6 | Titolo con Windows Server version 2019 ammesso su 20348 | Titoli IT ed EN, anno interposto, versione ignota, doppia indicazione discordante. Spunte individuali e massive respinte, esclusione prima e dopo il download. Confermati i casi 2022 e 21H2 pertinenti. |
| 04-03 · O4 | La prima causa testuale nascondeva le altre | Preview, driver e firmware producono tre motivi, con riepilogo Preview (+2). Ripetizioni con maiuscole diverse non aumentano il conteggio. Dettagli e registro verificati. |
| 04-04 · L2 | SKU 50 ammessa su 9200 e 9600 | 21 SKU incrociate con tre build. Solo le combinazioni nella tabella seguente possono proseguire. SKU 50 respinta su tutte. Collaudo VM ancora necessario per la chiusura operativa. |

Le date uguali, anche a precisioni diverse o con fusi differenti, non dimostrano l’autore. Restano compatibili con l’attribuzione solo insieme al passaggio da una versione inferiore all’obiettivo esatto e all’esito positivo WUA. Dati assenti, non interpretabili o privi di fuso non bastano per attribuire il successo. Una regressione rilevata è conservata separatamente prima di aggiornare il campione finale.

### Profilo SKU ammesso nel simulatore

| Build x64 con desktop | OperatingSystemSKU ammessi in decimale | Motivo |
|---|---|---|
| 7601 SP1 | 7 Standard, 8 Datacenter, 10 Enterprise | Edizioni complete di Server 2008 R2. RTM e Core esclusi. |
| 9200 | 7 Standard, 8 Datacenter | Server 2012, richiesta anche ServerGuiShell. |
| 9600 | 7 Standard, 8 Datacenter | Server 2012 R2, verifica esplicita della shell anche su questa build. |

Riferimenti Microsoft per [OperatingSystemSKU](https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-operatingsystem), [codici PRODUCT e 0x32 Small Business Server 2011 Essentials](https://learn.microsoft.com/en-us/windows/win32/api/sysinfoapi/nf-sysinfoapi-getproductinfo), [edizioni distinte per versione](https://learn.microsoft.com/en-us/windows/win32/memory/memory-limits-for-windows-releases) e [livelli grafici](https://learn.microsoft.com/en-us/windows/win32/w8cookbook/server-apps-must-be-able-to-run-without-the-server-graphical-shell). È una lista prudenziale. Le altre edizioni restano in consultazione anche se potenzialmente compatibili. Restano tutti i controlli su architettura, ruolo, cluster, VM e provider.

### Isolamento e limiti

`ReviewAlpha4Tests.cs` aggiunge 38 asserzioni sulle date, 30 sui titoli, una sulle cause multiple, 63 sulle SKU e due sull’isolamento. PM.Inspect e WindowsInventory06.Local rifiutano le letture reali in simulazione prima dell’accesso a Windows. Prove negative eseguite, nessun tracciamento globale delle chiamate del sistema operativo. Compilazione aggiuntiva contro le sole reference assemblies .NET Framework 4.5 riuscita. Non equivale all’avvio sul runtime minimo.

Restano da autorizzare VM distinte per SKU e shell reali, provider Hyper-V, metadati WUA/WSUS e Defender, verifica SYSTEM, installer, riavvio e recupero, DPI e accesso remoto. La causa del caso reale 0x80070002 resta aperta. Nessuna prova operativa, pubblicazione, tag, push o alpha.5.

## Storico del primo candidato respinto da RAMDAC 03

**Commit immutabile** `a3dcfd77d841f26298a9928a31a908f1708b1214` su develop/0.6. Versione 0.6.0-alpha.4, file e assembly 0.6.0.4, AMD64. Il commit successivo contiene solo documentazione ed evidenze.

- ZIP locale `Releases/0.6.0-alpha.4/RAMDAC-PatchManager-0.6.0-alpha.4.zip`, con `MANIFEST.txt` e `SHA256.txt` nella stessa directory.
- SHA-256 dello ZIP `E40B06A9AA14F257E1275A0BAE099D2DA969B20905B636CBAB40A0E312C23924`.
- SHA-256 dell’eseguibile estratto `2D3B627E5B3D6588CD893F0BB45904D65A26F620C8FD3888B32C306C949FF37E`.
- Verifiche locali in `Releases/test-f0b2011c587c/prove/`. Consultare esito.txt, Build.txt, Grafico.txt, Estratto.txt e Anteprima.txt. Verify.ps1 ha esportato i file tracciati, ricompilato i due target, verificato profilo e metadati e confrontato i sei contenuti dopo estrazione. L4 eseguita a parte per tre build con dati fittizi su Windows PowerShell 5.1 x64.
- Il banco locale Smoke04.ps1 carica l’assembly estratto e chiama Main con `/anteprima` in STA. Verificati titolo SIMULAZIONE · DEMO-01, ritorno e focus da preparazione, pianificazione e cronologia, scorrimento a 510 × 360 e percorso offline senza creazione dell’area operativa. Esito 0. Il controllo automatico di `/test` usa il processo estratto.
- Per ripetere la prova seguire [TESTING.md](../../TESTING.md). Verificare l’impronta, estrarre in una cartella nuova e usare una console ordinaria. Avviare solo `.\RAMDAC-PatchManager.exe /anteprima` e verificare SIMULAZIONE. Il doppio clic entra nella modalità operativa. Non avviare manutenzioni o prove di laboratorio senza autorizzazione separata. Nessun push, tag, pubblicazione o sviluppo alpha.5.

## Ripresa

- Autorizzazione di Andrea per sviluppo e simulazioni, estensione legacy inclusa. Base pulita develop/0.6 dd08a02, sorgenti invariati da cc64fe6. Nessun recupero di ZIP preliminari.
- Verifica locale iniziale in Releases/test-b87e600bfc29 su Windows 10.0.26200, PowerShell 5.1, compilatore Framework 4.8.9221.0. Alpha.3 ha superato 798 asserzioni nel runner e altrettante nella GUI, incluso il controllo separato del profilo.
- Revisione iniziale in Releases/architettura-alpha.4.html. Priorità al vincolo tra conferma ed effetti, poi distinzione esiti e ammissibilità, capacità host e processi. Restano il formato storico e il motore di esecuzione esistenti.
- Passaggi locali. `be9175d` separa i tempi e il consenso. `e5e43b8` e `cbdf315` integrano ruoli e SKU. `6a8a062` verifica la copia della selezione. `afa6667` e `92da030` integrano le offerte e gli esiti Defender. `d7bfbe0` è l’aggiornamento della roadmap di R1, conservato senza estendere RPM ai client. `8443a0a` include prerequisiti, varianti e processi. `8156068` corregge i titoli lunghi. `4d7b2d2` e `d1399f5` chiudono i rilievi e uniformano la verifica del piano. `a3dcfd7` fissa i documenti dello ZIP.
- Ripresa consigliata per R3 sul commit del manifest. Nessun sistema cliente, modifica a Windows, avvio reale di WUA, servizio, attività pianificata o installer. In una prima prova parziale dell’inventario è stata avviata per errore la lettura locale prima di attivare la simulazione. Banco corretto e prove ripetute con dati fittizi. Nessun dato del computer nel pacchetto.
- La suite integrata ha raggiunto 1.012 asserzioni dopo l’integrazione WUA, 1.153 con i flussi legacy, 1.168 dopo la revisione e 1.175 dopo i controlli comuni. Si contano le asserzioni, incluse le iterazioni per variante. Per la parità alpha.3 i vecchi test diretti di Classification sono passati alla scansione simulata con metadati. Il rifiuto incondizionato di 7601 è sostituito da casi positivi e negativi. Check03 verifica una copia indipendente con hash e ruoli validi. Conservati W1–W7, R3-01, C1–C6, N1–N4, esiti, cronologia e archivio.
- Riferimenti minimi verificati con una compilazione x64 aggiuntiva `/noconfig /nostdlib` contro [Microsoft.NETFramework.ReferenceAssemblies.net45 1.0.3](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net45/1.0.3), incluso System.IO.Compression.FileSystem. Task.Run e ZipFile richiedono il livello API 4.5. Nessun runtime installato o incluso. L’avvio effettivo è da provare anche sul minimo. [Versioni e dipendenze Microsoft](https://learn.microsoft.com/dotnet/framework/install/versions-and-dependencies) e [rilevamento di Release](https://learn.microsoft.com/dotnet/framework/install/how-to-determine-which-versions-are-installed).

## Scenari di accettazione

Per ogni riga l’esito riguarda il metodo indicato. Nessuna prova sulla macchina di un cliente o su VM server. [Specifica e attesi originali](../specs/0.6/alpha.4.md) e [percorso dei comandi](COMANDI-04.md).

| ID | Atteso | Osservato e metodo | Da provare separatamente |
|---|---|---|---|
| O1 | KB5143584 selezionabile con metadati positivi su 20348 | OfferTests, scansione sintetica IT ed EN ammessa. Prodotto discordante escluso | COM reale nelle due lingue |
| O2 | KB5139776 Framework pertinente | Ammessi IT ed EN. Esclusi arm64, altro server e .NET moderno | Classificazioni restituite da WSUS |
| O3 | Nessuna ammissione dal solo titolo | Esclusi preview, driver, prodotto mancante o errato e piattaforme discordanti. SQL separato anche nel bundle | Altri prodotti e lingue |
| O4 | Spiegare tutti i criteri su KB890830 | Quattro cause singole e combinate, più famiglia non confermata nel campione. Dettagli e registro concordi | Dati reali dell’offerta |
| O5 | Distingue obbligatorietà, dato mancante e licenza | Mandatory prevale su AutoSelect falso. Assenza, accesso negato ed EULA senza testo distinti. Testo valido da confermare | Proprietà COM sui vecchi agenti |
| O6 | Selezione coerente e nessuna sostituzione | Test WinForms e WindowsBatch. Revisione e prodotto mutati scartati. Indici del residuo corretti anche dopo download | Piano misto reale |
| O7 | Errore di ricerca distinto da idoneità | Su 7601 e 20348 successo seguito da errore COM simulato. Mappa svuotata, fase, servizi e codice 0x80070002 unico anche se ripetuto dalla sorgente | Causa del caso reale, tema classico. Non è dimostrata la riparazione della ricerca |
| L1 | Tre desktop x64 idonei | HostTests e LegacyTests. Accesso a piani immediati e differiti con prove sufficienti | Riconoscimento SKU e desktop reali |
| L2 | Esclusioni specifiche | Rifiutati 7600, client, x86, cluster, Core incluso Web Server 0x1D, interfaccia minima e SKU ignoto | Installazioni e cambi shell |
| L3 | Provider e ruoli corretti | Selezione namespace per build con funzione simulata. Accesso negato distinto da elenco vuoto | Proprietà e stati Hyper-V reali |
| L4 | Dipendenze e fonti indipendenti | Script in modalità simulata, Release sotto soglia e al minimo, TLS, radici e COM. C# distingue certificato, canale e firma. Provider negato o senza dati non dà successo. Offerte ordinarie senza lettura Defender | PowerShell 2, runtime assente, Defender disinstallato, revoche e TLS reali |
| L5 | Bloccare le varianti non provate e l’avvio non tracciabile | WinGet sintetico e rilettura JSON per EXE/MSI x86/x64. Minimo incompatibile, non interpretabile e versione ignota respinti. Processo simulato non rilasciato se assegnazione fallisce. Attesa figli, 3010 e confronto registro. Archivio verificato separatamente da C5–C6 | File autentici, servizi MSI, tracciamento nativo e scadenza sotto SYSTEM |
| L6 | Stesse protezioni per ogni build | 12 combinazioni di build, WUA/WSUS e modalità. Identità SYSTEM per lavoro e verifica, operatore per visualizzazione. Scadenza, minuto di riavvio, un’installazione simulata, due riaperture con contatori stabili | Task Scheduler, disconnessione, spegnimento e avvio veri |
| D1 | Saltare le firme coperte | DefenderTests, 1.467.199.0 già presente o superata, anche senza data. Zero installazioni e nessun riavvio causato dalla voce | Provider e orario locali |
| D2 | Conferma locale senza revisione WUA | Prima 1.467.198.0, poi 1.467.199.0, WUA 2 e HRESULT 0. Un successo anche dopo salvataggio senza interazione | Account SYSTEM e ritardo WMI |
| D3 | Confronto numerico e limiti | .9 inferiore a .10. Obiettivo ambiguo non confermato, versione superiore senza attribuzione. Motore e piattaforma fuori dalla regola | Formati localizzati |
| D4 | Letture limitate | Orologio simulato, 3 secondi massimi per lettura, riletture a 5 e 15 secondi se utili. Accesso negato, timeout, annullamento e margine insufficiente conservano diagnosi | Latenza reale e carico GUI |
| D5 | Errore anche a copertura raggiunta | Fallimenti di download e installazione mantenuti con 0x80240017 e copertura separata. Zero successi | Aggiornamento contemporaneo esterno |
| D6 | Recupero stabile | Due riaperture, campione assente o parziale, niente rilancio. Verificati cronologia, log, stato, HTML e finestra. R3-01 anche su patch ordinarie | Interruzione e nuovo avvio reali |
| P1 | Nessun effetto dopo modifica | PlanTests altera 16 campi uno alla volta. Respinte sostituzione dell’impronta e seconda licenza dopo cambio simulato. Zero effetti non autorizzati | Contesto SYSTEM e ACL reali |
| P2 | Conservare orari, distinguere stato e contenuto | Consentiti progressi e registri, respinti anticipo, scadenza, annullamento e ore ambigue o inesistenti. Fuso Europa occidentale e UTC. Tre ore immediate senza slittamento | Cambio ora durante un’attività reale |
| P3 | Ripetere i controlli e impedire duplicati | Piano storico privo di consenso, sessione aperta, doppio avvio, backup scaduto, spazio e riavvio pendente bloccati. Storico ancora leggibile | Acronis, concorrenza fra processi e recupero su VM |
| H1 | Ruoli simultanei e zero VM | DC virtualizzato e host con provider accessibile e lista vuota rappresentati insieme | Rilevamento hypervisor in uso |
| H2 | Evitare deduzioni da una sola chiave | Distinti chiave residua con ruolo assente, ruolo ignoto, vmms fermo e accesso negato | WMI con permessi reali |
| H3 | Interrompere se cambiano ruolo o VM | Snapshot rifiuta cambio ruolo, virtualizzazione, sostituzione VM, accensione e rimozione. Il solo ordine è irrilevante | Variazione fra controllo e azione su snapshot |
| R1 | Motivi leggibili e ritorno alla bozza | WinForms, tabulazione, focus, testo di Ctrl+D e apertura/chiusura programmatica. Quattro immagini locali di selezione e dettagli a 800 × 460 e 1024 × 628. Corretto il titolo inizialmente troncato | Tastiera fisica, contrasto classico, DPI, RDP e Supremo |
| R2 | Compilazione pulita, storico, archivio, estrazione e anteprima | Verifica automatica del commit, due target e binario estratto. 1.175 asserzioni per esecuzione, codici 0. Profilo validato, sei file verificati. Anteprima isolata con ritorno e focus | Revisione indipendente R3, avvio nativo su VM e ambiente remoto |

**Prove visive locali.** Copia di prova di OfferTests con cattura WinForms e dati sintetici. Le immagini mostrano le due viste e la finestra dei motivi. La selezione blu nel campo di testo è il focus al momento della cattura. Il codice di cattura resta fuori dall’eseguibile.

[Compatta](alpha.4/compatta.png) · [Dettagli a 800](alpha.4/dettagli-800.png) · [Standard](alpha.4/standard.png) · [Dettagli a 1024](alpha.4/dettagli-1024.png)

## Matrice per build e funzione

S = esito positivo con simulatore o regola isolata. B = blocco verificato con dati negativi. V = prova reale mancante. Nessuna cella implica uso in produzione.

| Build x64 | SKU, desktop e inventario | Ruoli e Hyper-V | Offerte WUA e WSUS | App online e archivio | SYSTEM, riavvio e recupero | Prerequisiti e avvio VM |
|---|---|---|---|---|---|---|
| 7601 SP1 | S, B per Core | S namespace storico, B con accesso negato | S, V per 0x80070002 | S 7-Zip, B senza tracciamento | S, V per job non annidabili | S script, V runtime e provider |
| 9200 | S, B per Core e minima | S v2, B con accesso negato | S | S 7-Zip, B per minimo superiore | S, V per attività vera | S script, V runtime e provider |
| 9600 | S, B per Core e minima | S v2, B con accesso negato | S inclusa .NET Framework | S 7-Zip, B per versione ignota | S incluse due riaperture, V su VM distinta | S script, V runtime e provider |
| 14393, 17763, 20348, 26100 | Profili mantenuti, V su ciascuna build | S su 20348, V sulle altre | Regressioni su 17763 e 20348, V sulle altre | Regressioni sintetiche comuni, V installer reali | Regressioni comuni, V per build | V |
| 7600, client, x86, cluster, Core | B per interventi | Nessuna deroga | Disponibilità indipendente dalla sola build | Consultazione indipendente dove eseguibile | B per nuovi interventi | L’EXE x64 non parte su x86 |

Defender è facoltativo su tutte le build. La prova della copertura richiede il provider e una versione leggibile. Provider mancante, vecchio agente WUA privo di proprietà o dati discordanti possono impedire la conferma o l’ammissione della singola voce. Nessuna iscrizione a Microsoft Update, modifica di TLS di sistema, certificati o policy. Resta la selezione TLS 1.2 interna al processo per le richieste HTTPS. Il controllo preliminare non contatta la sorgente.

## Evidenze e limiti di compatibilità

- Il [catalogo Microsoft Update](https://www.catalog.update.microsoft.com/Search.aspx?q=2026+Cumulative+Update+for+Microsoft+server+operating+system+version+21H2+x64) identifica per KB5143584 e KB5139776 il prodotto Microsoft Server operating system-21H2 e la classificazione Security Updates. I test ricostruiscono titoli, lingua, categorie e proprietà COM. Gli identificativi sintetici casuali non sono una tabella di prodotti usata dal motore. Origine, nomi, ID e criteri osservati sono vincolati fra le letture. Le altre associazioni per famiglia devono essere confrontate con le offerte effettive.
- Per le firme il riferimento è [KB2267602](https://learn.microsoft.com/it-it/defender-endpoint/troubleshoot-security-intelligence-not-updated). La lettura usa [MSFT_MpComputerStatus](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/defender/msft-mpcomputerstatus) quando disponibile. La versione e le 08:13:33 sono riprodotte dal caso segnalato. L’ora del log non determina l’autore.
- Prodotto e SKU derivano da [Win32_OperatingSystem](https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-operatingsystem) e [GetProductInfo](https://learn.microsoft.com/en-us/windows/win32/api/sysinfoapi/nf-sysinfoapi-getproductinfo). Per 2012 e 2012 R2 si verifica anche [ServerLevels](https://learn.microsoft.com/en-us/windows/win32/w8cookbook/server-apps-must-be-able-to-run-without-the-server-graphical-shell). Per Hyper-V si confrontano [Win32_ServerFeature](https://learn.microsoft.com/en-us/windows/win32/wmisdk/win32-serverfeature), vmms e Msvm_ComputerSystem nel [provider storico](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/virtual/msvm-computersystem) o [v2](https://learn.microsoft.com/en-us/windows/win32/hyperv_v2/msvm-computersystem).
- Su 7601 verificare SSU KB4490628 o successivo e KB4474419 di settembre 2019 o successiva per [supporto SHA-2](https://support.microsoft.com/en-gb/servicing/os/windows/2020/09/2019-sha-2-code-signing-support-requirement-for-windows-and-wsus). Su 9600 verificare anche la base [KB2919355 per aggiornamenti .NET](https://support.microsoft.com/en-us/topic/security-and-quality-rollup-for-net-framework-3-5-for-windows-8-1-rt-8-1-and-windows-server-2012-r2-kb5012139-dc4a25d5-f676-4d2c-bff5-77394d1307ed). Per ESU, [KB5031043](https://support.microsoft.com/en-us/servicing/os/windows-server/2023/10/kb5031043-procedure-to-continue-receiving-security-updates-after-extended-support-has-ended-on-octob) indica KB5029369 su 9200 e KB5029368 su 9600 o SSU successivi. La mancata rilevazione in QFE richiede verifica delle sostituzioni. RPM non garantisce licenze ESU né nuovi aggiornamenti.
- La lista prudenziale delle applicazioni legacy comprende solo [7-Zip](https://www.7-zip.org/) 24.09, 25.00, 25.01 e da 26.00 a 26.05, varianti EXE/MSI x86/x64 coerenti con il profilo e il [formato del distributore](https://www.7-zip.org/download.html). È una selezione sperimentale basata sulla famiglia supportata dal produttore. Nessun singolo binario è stato installato. Il minimo WinGet della variante può restringere l’idoneità. I pacchetti storici senza minimo richiedono comunque una combinazione ammessa. Nessun aggiramento delle verifiche di firma, hash o provenienza.
- Su 7601 un processo già incluso in un [job Windows](https://learn.microsoft.com/en-us/windows/win32/procthread/job-objects) può impedire il tracciamento del nuovo gruppo. L’installer resta sospeso e viene annullato prima dell’esecuzione. Resta da provare il contesto dell’attività pianificata. Su 9200 e 9600 la possibilità di annidare job non garantisce che l’assegnazione riesca. I servizi esterni richiedono anche i controlli finali di attività e registro.

## Standards

Revisione statica da dd08a02 a 8443a0a. Tre rilievi rispetto alle regole del progetto e un giudizio di manutenzione. Il più rilevante era il possibile reinvio di firme già coperte in assenza della data. Corretti in 4d7b2d2.

- Defender.cs e WindowsOutcome.cs, AGENTS sezioni 7 e 9. La mancanza della data resta visibile come avviso. Una versione sufficiente impedisce la reinstallazione e un campione incompleto non basta per attribuire il successo.
- Windows.cs e Interface.cs, AGENTS sezioni 10 e 11. Separati errore della sorgente e riavvio non determinato.
- OfferReader, OfferPolicy e WindowsBatch, ADR 0004. Riconoscimento SQL centralizzato.
- Duplicazione rilevata in Defender.cs. Il calcolo del termine è ora condiviso.

## Spec

Cinque rilievi statici sulla stessa revisione, corretti in 4d7b2d2. Il rischio principale era l’accettazione della seconda licenza dopo un cambiamento rilevante.

- Sezione B. Conservati errore di download e copertura esterna anche al recupero.
- Sezione A. Architettura discordante esclusa anche per SQL e Defender.
- Sezione C. Controllo ripetuto prima di ogni accettazione EULA.
- Compatibilità e WU-05. Con inventario operativo indisponibile la ricerca app segnala compatibilità da verificare. Archivio consultabile. Percorso del timeout verificato per lettura del codice, da riprodurre in VM.
- WU-05. Il codice della ricerca compare una volta anche in presenza della stessa eccezione sulla sorgente.

Riesame conclusivo in Releases/architettura-alpha.4.html. Il rischio residuo è l’allineamento dei futuri campi del piano con la proiezione autorizzata. Ogni nuovo campo che abilita un’azione deve entrare anche nei test di mutazione. Revisione interna distinta dalla verifica indipendente R3.
