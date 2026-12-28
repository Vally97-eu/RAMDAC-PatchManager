# Ramdac Patch Manager (RPM) 0.6.0-alpha.4 · Piano tecnico

**Proposta in Light. Sviluppo non autorizzato.** [Incarico R2](../../handoff/ALPHA-04.md) · [Roadmap](../../../ROADMAP.md) · [Decisione C](../../adr/0004-integrazione-selettiva.md).

Base di confronto v0.6.0-alpha.3, sorgenti cc64fe6. Alla preparazione HEAD 7928b52 ha gli stessi sorgenti. Il pacchetto pubblicato e verificato da R3 ha SHA-256 9D8D43CECB8778ABB7820050EBC55738F37ED86601E8EC35C66383005DD31D1D. Non usare come riferimento lo ZIP preliminare 6eee68c. Le 798 asserzioni storiche vanno rimisurate.

## Risultato per il tecnico

RPM identifica i cumulativi Windows Server e .NET supportati, spiega ogni esclusione e verifica in autonomia le firme Defender. Prima di confermare mostra server, ruoli, origine degli aggiornamenti, selezione, orari, conseguenze sulla connessione, autorizzazioni e impedimenti. Un piano modificato non parte con un consenso precedente. Le operazioni indipendenti restano utilizzabili.

## A · Offerte Windows e motivazioni (WU-02, WU-04)

In Windows.cs Scan legge le categorie, ma Classification filtra il prodotto tramite titolo e restituisce una frase unica per quattro condizioni. Scan passa true al parametro accepted e tratta poi la licenza separatamente. Verificare l'intero percorso con IWindowsAgent, oltre ai test diretti della funzione.

1. Acquisire una volta per scansione identità e revisione, titolo completo, KB, sorgente, categorie prodotto e classificazione con tipo, ID e nome, indicatori di assegnazione e interattività, termini e vincoli. Tenere separati dati mancanti, false ed errore di lettura. Non conservare oggetti COM nella GUI o nei dati persistenti.
2. Incrociare prodotto WUA, applicabilità dell'offerta locale, famiglia del server, build e architettura disponibili. Documentare la provenienza delle associazioni supportate con metadati verificati o campioni anonimizzati. Nessun ID inventato, eccezione per KB o autorizzazione basata sul solo titolo. Gestire titoli italiani e inglesi anche «Microsoft server operating system». Per .NET Framework verificare la pertinenza al sistema servito. Se le evidenze mancano o sono discordanti indicare quali. Non estendere implicitamente l'ammissione ad altri prodotti.
3. Produrre per ogni voce una decisione con motivi distinti e stabili. Valutare categoria ammessa, AutoSelectOnWebSites oppure IsMandatory secondo la politica attuale, BrowseOnly e CanRequestUserInput. Conservare esclusioni esplicite, trattamento SQL, EULA, prerequisiti, dipendenze ed esclusività. Separare esclusione, dato incerto e consenso ancora richiesto. Indicare il motivo principale e il numero degli altri. Nei dettagli accessibili da tastiera e nel registro mostrare tutti i motivi, i valori osservati e l'azione possibile. Non dire «nessun aggiornamento» quando la scansione è fallita o tutte le voci sono escluse.
4. Usare la stessa decisione in guida, selezione massiva, anteprima e rivalidazione in WindowsBatch.cs. Le nuove regole non aggiungono voci a un piano già approvato. Preservare WU-01, le corrispondenze tra offerte e risultati e i controlli prima delle licenze e dopo il download. Un errore globale di scansione non è un'offerta scomparsa.

## B · Firme Defender (WU-03)

Riscontro alpha.3: WUA 2, HRESULT 0, ma identità e revisione assenti alla verifica. Get-MpComputerStatus mostrava 1.467.199.0, aggiornamento alle 08:13:33 e log WUA alle 16:03:57. La sola osservazione finale non stabilisce l'autore. Usare il caso anonimizzato come regressione.

- Integrare una lettura locale sostituibile nei test, tramite Get-MpComputerStatus o equivalente. Nessuna finestra, richiesta manuale, rete aggiuntiva o modifica delle policy. Funzionamento immediato e pianificato senza utente collegato. Limitare la regola alle firme antivirus Defender riconosciute, escludendo motore, piattaforma e altre KB.
- Ricavare la versione obiettivo da dati affidabili dell'offerta identificata. Se ambigua, conservare l'esito WUA e dichiarare il limite. Confrontare componenti numeriche, mai stringhe. Prima della chiamata effettiva, alla fine e al recupero leggere AntivirusSignatureVersion e AntivirusSignatureLastUpdated. Salvare per host e voce versione, fonte, istante con fuso, fase e possibili errori. Conservare il campione iniziale originale alla riapertura. Non usare il solo orario per dedurre l'autore.
- Proposta per il ritardo di aggiornamento dell'inventario: lettura iniziale di verifica e al massimo due riletture dopo 5 e 15 secondi dall'inizio della verifica. Imporre timeout al provider e rispettare cancellazione e margine residuo. Evitare attese sul thread grafico, tentativi inutili in caso di accesso negato e qualsiasi reinstallazione automatica.
- Recovery03.VerifyWindows oggi considera le sole voci tentate e non fallite. Conservare anche le evidenze delle voci già coperte o fallite. Integrare WindowsBatch.cs, Outcome.cs, Progress05.cs, cronologia, log e HTML senza duplicare i contatori. Eventuali nuovi campi devono essere opzionali per lo storico.

| Evidenza | Esito da presentare |
| --- | --- |
| Versione già uguale o superiore prima dell'avvio | Già presente o superata. Evitare la reinstallazione delle firme coperte, conservare le altre attività e i vincoli del piano. |
| Versione iniziale inferiore, WUA riuscito, versione finale richiesta | Operazione WUA riuscita e firme confermate. Contare una sola volta. |
| Versione finale superiore o campione iniziale assente | Copertura confermata, riportare versione e risultato WUA separati. Nessuna attribuzione dalla sola presenza. |
| WUA fallito ma versione raggiunta | Conservare il fallimento dell'operazione e indicare separatamente lo stato attuale. |
| Versione inferiore, fonte indisponibile o dati contraddittori | Indicare il dato non confermato e la causa. Conservare codice WUA e HRESULT, senza promuovere la sessione a successo completo. |
| Recupero senza esito dell'installer | Preservare R3-01. Presenza al recupero distinta da installazione effettuata da RPM. Nessun rilancio. |

## C · Pianificazione e ruoli

- Ricostruire il percorso Planner.cs → Jobs.cs → WindowsBatch.cs e le regole in Core.Window, Advanced.cs, Windows.CheckHost e Ready05. Separare il contenuto autorizzato da progressi e registri. Riutilizzare le protezioni esistenti, verificandone la copertura. Vincolare server, sorgente, aggiornamenti e revisioni, pacchetti, termini, orari, riavvio e deroghe. Una modifica rilevante richiede nuova anteprima e conferma. Se rilevata durante l'esecuzione pianificata, interrompere prima dell'effetto interessato e registrare il motivo, senza finestre interattive. Escludere una voce secondo WU-01 non modifica il consenso originale.
- Verificare la stessa politica all'anteprima, conferma, avvio immediato o pianificato e prima delle azioni sensibili. Rileggere condizioni volatili, backup Acronis, ruolo, VM, sessioni e tempo residuo. Verificare orari locali e UTC, tolleranza, margini, sovrapposizioni e annullamento. Nessuno spostamento automatico della finestra. Preservare le regole di riavvio e di coordinamento DC. Un piano storico privo di prove necessarie resta consultabile e va riconfermato prima di nuovi effetti.
- Condividere le evidenze fra Inventory06.cs e Windows.cs. Confrontare ruolo installato, presenza e stato vmms, accessibilità del provider e numero di VM. La chiave residua da sola non conferma un host. Zero VM è diverso da inventario impossibile. Rappresentare distintamente DC, macchina virtuale e host, anche combinati. Se un dato è ignoto bloccare solo le operazioni che ne richiedono la conferma, senza concedere deroghe automatiche. Mostrare fonte e azione necessaria.

## D · Modularità progressiva

Estrarre in ordine validazione del piano, classificazione degli esiti e ammissibilità delle offerte. Tenere le regole verificabili senza WinForms, COM o timer reali. Confinare le letture di sistema negli adattatori esistenti o in quelli necessari per le prove. Il livello grafico presenta le decisioni. L'avvio collega le dipendenze. Eliminare logica duplicata solo dopo prove di parità. Documentare dove correggere ciascuna regola e i percorsi riesaminati. Niente migrazione SDK o divisione obbligatoria in progetti. Integrazione selettiva secondo ADR 0004. Nessuna riscrittura di archivio, persistenza o riavvio in questa fase.

## Compatibilità Windows Server x64 · Estensione approvata, sviluppo da autorizzare

Obiettivo operativo per ciascuna build con desktop, fuori cluster, a parità di consensi e protezioni delle versioni recenti. Includere inventario, ricerca Windows Update o WSUS, installazione immediata e pianificata, applicazioni compatibili online e offline, verifica, recupero e riavvio controllato. Mantenere i percorsi esistenti sulle build successive.

| Sistema | Build | Verifiche specifiche |
| --- | --- | --- |
| Server 2008 R2 SP1 | 7601 | Distinguere desktop e Core tramite SKU e dati disponibili. Per Hyper-V usare root\virtualization e verificare proprietà e stati realmente disponibili. Provare il tracciamento dei processi figli anche sotto attività pianificata. |
| Server 2012 | 9200 | Distinguere desktop, interfaccia minima e Core. Per Hyper-V usare root\virtualization\v2. Provare online, archivio e pianificazione SYSTEM. |
| Server 2012 R2 | 9600 | Stesse verifiche in VM distinta, incluse offerte .NET, ripresa e provider Hyper-V v2. |

Riferimento mirato [Ferri preview.2](https://github.com/LorenzoFerri/server-patch-manager/tree/1722b29e3da8dd7c4cad0051e47f1c5cf4e88069). ServerCapabilities.cs e CompatibilityTests.cs includono queste build ma escludono 7600. WindowsHost.cs differenzia SKU e provider. OnlineRules.cs limita i profili per build. InstallerProcess.cs considera il fallimento del tracciamento dei processi. docs/windows-lab.md righe 88–90 indica prove pendenti per tutte e tre. Le prove su Server 2008 SP2 x86 riguardano un altro sistema. Applicare ADR 0004, implementazione autonoma.

1. Centralizzare in Windows.cs e Inventory06.cs le capacità per funzione. Sostituire il blocco assoluto di Tests.cs su 7601 con prove positive e negative. Verificare anche prodotto server, architettura, desktop, cluster, ruolo e accessibilità dei provider. Build da sola insufficiente. Client, 7600 RTM, x86, Core e cluster fuori dall'estensione operativa. Indicare il requisito mancante e conservare le operazioni indipendenti.
2. Ferri offre .NET Framework 4.6.2 incluso. Per RPM conservare lo ZIP portatile. Determinare il runtime minimo dai riferimenti reali e provarne l'avvio su ciascuna VM. Fornire controllo preliminare eseguibile prima dell'EXE se il runtime manca. Distinguere prerequisiti runtime, SHA-2, attendibilità dei certificati, TLS e disponibilità della sorgente. Verificare prerequisiti Microsoft e sostituzioni per build. Nessuna installazione automatica di prerequisiti o modifica di TLS, criteri o certificati.
3. Adeguare Hyper05.cs al provider pertinente. Se mancano dati affidabili, bloccare solo le operazioni che richiedono la conferma. Non dedurre inventario vuoto da query fallita. Verificare WUA e funzionalità disponibili senza presumere PowerShell recente, Defender o cmdlet moderni. WU-03 si applica solo alle firme pertinenti. Una sorgente online indisponibile non impedisce la verifica dell'archivio locale.
4. Verificare requisiti minimi per singola versione e variante dell'installer anche da archivio. Rifiutare esecuzioni non tracciabili, senza perdere la diagnosi. Non indebolire firme, licenze, autorizzazioni o protezioni di riavvio. Distinguere compatibilità RPM e disponibilità degli aggiornamenti Microsoft. Nessuna promessa di nuove patch.
5. In docs/reports/ALPHA-04.md compilare una matrice per build e funzione con esito simulato, provato su VM, bloccato o da verificare. Collaudare su snapshot separati con autorizzazione dedicata. Prima della validazione reale descrivere il supporto come sperimentale e limitato al laboratorio.

## WU-05 · Diagnosi della ricerca indipendente dall'idoneità

Caso osservato su Windows Server 2008 R2 Standard build 7601. Nella alpha.3 HostInfo.Eligible esclude questa build e Interface.cs presenta un avviso generico separato dall'errore di SearchWU. Nella alpha.4 mostrare le capacità effettive. L'abilitazione della build non dimostra che la ricerca sia riparata.

Tracciare la fase che fallisce (inizializzazione sessione WUA, selezione sorgente, ricerca, lettura risultati o dati locali). Acquisire automaticamente in sola lettura stato dei servizi pertinenti, sorgente effettiva se rilevabile e dettaglio dell'eccezione. Mostrare 0x80070002 una volta per messaggio, percorso solo se noto, conseguenze e azione successiva. Niente diagnosi inventate, reset cache, modifiche ai servizi o cambio di sorgente. Evitare popup ripetuti. Tenere utilizzabili le attività indipendenti e impedire la selezione di risultati obsoleti. Verificare anche la leggibilità del testo su intestazione e pulsanti scuri nel tema classico.

## E · Matrice di accettazione

| ID | Prova con dati sintetici o anonimizzati | Condizione per superarla |
| --- | --- | --- |
| O1 | KB5143584 in italiano e inglese, Server 2022 build 20348 | Offerta selezionabile solo con metadati e criteri positivi. |
| O2 | KB5139776 .NET Framework e offerta per altra piattaforma | Ammessa solo quella pertinente. |
| O3 | Titolo simile con prodotto errato, dati assenti, preview, driver e SQL | Nessun nuovo falso positivo. Motivo specifico e SQL separato. |
| O4 | KB890830 con ogni criterio negativo e con più cause | Tutte le cause vere nei dettagli, nessuna causa dedotta dalla sola KB. |
| O5 | IsMandatory vero con AutoSelect falso, proprietà negata, EULA da autorizzare | Differenza tra consenso, dato assente e rifiuto. |
| O6 | Selezione massiva e piano misto con revisione cambiata | Stesse regole in tutte le viste, nessuna sostituzione, indici WU-01 corretti. |
| O7 | Ricerca riuscita e poi 0x80070002 su 7601 e 20348 | Separare idoneità e ricerca. Nessun blocco per sola build 7601, niente installazioni su risultati obsoleti, fase e codice leggibili. |
| L1 | 7601, 9200, 9600 server x64 con desktop e requisiti soddisfatti | Piano immediato e pianificato raggiungibili per tutte e tre le build. |
| L2 | 7600, client di pari build, x86, Core, cluster e SKU ignoto | Nessuna abilitazione impropria, motivo specifico. |
| L3 | Provider Hyper-V storico e v2, DC virtualizzato, query negata | Namespace corretto e nessuna autorizzazione implicita. |
| L4 | Runtime mancante, TLS non disponibile, errore firma, Defender assente | Cause distinte, nessuna modifica automatica, funzioni indipendenti preservate. |
| L5 | Installer incompatibile, processo non tracciabile, archivio offline valido | Bloccare solo i casi non sicuri e verificare esito e versione su caso compatibile. |
| L6 | Per build simulare WUA e WSUS, SYSTEM, riavvio e recupero | Conferme, scadenze ed esiti coerenti, nessun rilancio. Registrare separatamente il collaudo VM pendente. |
| D1 | Firme 1.467.199.0 presenti prima, oppure superiori | Nessun falso «installato ora» né riavvio dovuto alla sola esclusione. |
| D2 | Versione inferiore poi uguale, WUA 2/0 e revisione WUA assente | Conferma locale autonoma anche da attività simulata senza utente. |
| D3 | Versioni .9 e .10, obiettivo ambiguo, firma superiore e aggiornamento piattaforma | Confronto numerico e regola applicata solo alle firme riconosciute. |
| D4 | Fonte lenta, accesso negato, margine esaurito | Letture limitate e diagnostica esatta, nessun blocco della GUI. |
| D5 | Errore WUA con firma aggiornata da altro processo | Errore e copertura entrambi visibili. |
| D6 | Recupero due volte, campione iniziale mancante, installazione esterna | Conteggi stabili in tutte le viste, nessun secondo avvio. |
| P1 | Alterare singolarmente host, sorgente, pacchetto, orario o consenso | Zero effetti prima di nuova autorizzazione. |
| P2 | Sola navigazione, log aggiornato, ora locale ambigua, finestra scaduta, annullamento | Nessun falso cambio per dati operativi, nessun avvio indebito. |
| P3 | Backup scaduto, doppio avvio e piano precedente | Controlli ripetuti, niente duplicati o consenso implicito. |
| H1 | DC virtualizzato e host con zero VM | Ruoli simultanei preservati e inventario vuoto riconosciuto. |
| H2 | Registro residuo, servizio fermo, provider negato | Evidenze distinte, nessuna autorizzazione per deduzione. |
| H3 | Variazione dei ruoli o delle VM dopo la conferma | Rilevamento prima dell'azione, funzioni indipendenti disponibili. |
| R1 | Compatta e Standard, tastiera, titoli lunghi, dettagli e ritorno | Motivi leggibili a 800 × 460 e 1024 × 628 logici, bozza conservata. |
| R2 | Build pulita, storico, archivio, ZIP estratto e anteprima | Regressioni preservate, versione corretta e isolamento verificato. |

O1 e O2 richiedono campioni credibili delle categorie. Se mancano, riportare separatamente test sintetici e validazione sul campo pendente. Nessuna affermazione di compatibilità reale basata solo sul titolo.

## F · Consegna prevista

Versione informativa 0.6.0-alpha.4 e file 0.6.0.4. Aggiornare Verify.ps1 se necessario, documentazione, guida, mappa comandi e rapporto docs/reports/ALPHA-04.md. Conservare test alpha.3 e motivare modifiche. Solo dopo le verifiche essenziali produrre ZIP locale in Releases/0.6.0-alpha.4 con manifest, commit e SHA-256. Verificare /test sul binario estratto e /anteprima senza effetti reali. R3 riesamina il candidato immutabile. Prove reali WUA/WSUS, Defender, pianificazione SYSTEM, ruoli, DPI, RDP e Supremo solo su laboratorio ripristinabile autorizzato separatamente. Nessuna pubblicazione implicita.
