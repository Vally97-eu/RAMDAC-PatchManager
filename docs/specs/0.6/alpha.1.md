# RAMDAC 0.6.0-alpha.1 · Piano tecnico ALPHA-01

Fase 1 del [mandato congiunto](../../handoff/ALPHA-01-02.md). I limiti sull'interfaccia riguardano il primo punto di controllo. Dopo la sua verifica si applica il [piano alpha.2](alpha.2.md).

**Stato** — proposta per Andrea. Nessuna autorizzazione implicita allo sviluppo o all'uso di Alto. Base analizzata `develop/0.6` a `b40c883`. Confrontare sempre la revisione corrente prima di iniziare.

## Cosa deve poter verificare Andrea

Aprire un caso sintetico con la versione alpha, capire se l'intervento è concluso o da verificare e ottenere la stessa risposta nella finestra, nella cronologia e nel report. Se un messaggio informativo contiene la parola «[ERRORE]», il solo testo non deve trasformare l'intervento in un fallimento. Se manca la prova del completamento nessuna vista deve mostrare un successo certo.

Consegna prevista in un incarico Alto delimitato. Un eseguibile x64 per laboratorio, uno ZIP locale verificabile, una procedura ripetibile di compilazione e prova e un rapporto con i limiti residui. La guida adattiva resta nel [prototipo approvato](interfaccia.md). In questa alpha si separa il calcolo dell'esito dalla finestra per poterlo riusare nella futura guida.

## Riscontri di partenza

- I 30 file C# di Sorgenti coincidono con l'elenco di Build.ps1. Nessuna differenza in Sorgenti tra v0.5 e la base. I due target winexe ed exe compilano con csc Framework64, x64, UTF-8 e avvisi come errori. Verifica preliminare in directory temporanea, senza esecuzione. TEST.txt documenta 318 prove storiche. Il numero effettivo va misurato di nuovo.
- Core.cs, Log.Add emette Entry in Eventi.jsonl, Sessione.txt e log di area. Log.Report rilegge gli eventi e presuppone che ci siano un primo e un ultimo evento. Archive.cs usa gli eventi per l'esportazione.
- Jobs.cs, Finish interpreta il testo prima di salvare il piano, scrivere finita e liberare Active. Interface.cs, Results interpreta di nuovo il testo per colore e filtro. Un errore di lettura può interrompere la sequenza. Verificare anche i percorsi distinti in Jobs.cs per annullamento e pianificazione fallita.
- Progress05.cs, Stop05 assegna a «Da verificare» il significato di chiusura manuale. Un log incompleto non è una chiusura manuale. Recovery03.cs e l'attesa in Jobs.cs dipendono da finita. Conservare il significato di questi segnali.
- Nessun SDK elencato da dotnet --list-sdks sull'ambiente verificato. Mantenere Framework e WinForms per questa consegna. Rinviare migrazione SDK, soluzione multiprogetto e spostamento massivo dei file. Un cambio di piattaforma introdurrebbe una seconda causa di regressione.

## Sequenza di lavoro e criteri di uscita

### 1 · Misurare la base prima di cambiarla

Partire da una copia isolata dei sorgenti tracciati. Registrare hash Git, versione del compilatore, versione di Windows e comandi. Ispezionare il percorso /test e la destinazione dei file temporanei prima di eseguirlo. Usare un utente ordinario e dati sintetici. Eseguire Build.ps1 e attendere separatamente il termine dell'EXE grafico con /test, controllando entrambi i codici di uscita. Conservare numero e nomi dei test, durata ed errori. Non sovrascrivere TEST.txt della 0.5 con dati parziali.

Se la base fallisce, riprodurre l'errore nel clone pulito e distinguere ambiente da difetto preesistente. Proseguire con le prove indipendenti. Nessuna dichiarazione di parità finché resta una differenza inspiegata.

### 2 · Rendere ripetibile la verifica

Conservare il comando storico di Build.ps1 e aggiungere un percorso di verifica isolato, invocabile dalla radice con PowerShell Windows. Un solo elenco di sorgenti e riferimenti per i due target. Fallire con codice non nullo se manca un file, un target non compila o un test fallisce. Separare output di compilazione, prove e distribuzione in una cartella ignorata da Git. Nessun download obbligatorio per compilare. Documentare il comando reale in TESTING.md.

Aggiungere test di caratterizzazione della lettura della 0.5 prima di cambiare il comportamento. Scrivere almeno una prova che riproduca il falso errore nel testo e una per il registro mancante. Dimostrare che falliscono per la causa prevista e poi passano. Conservare i test precedenti con motivazione esplicita per ogni aspettativa cambiata.

### 3 · Un solo calcolo dell'esito

Estrarre in Sorgenti un modulo C# indipendente da Form, rete, registro di Windows e processi. Separare la lettura dei file dalla decisione. Usare come ingressi stato effettivo del piano, indicatori di fine e riavvio, livelli Entry e qualità delle evidenze. Restituire stato operativo, gravità, conteggi, anomalie e avvertenze diagnostiche separati. La finestra decide solo presentazione, colori e comandi.

| Condizione | Comportamento atteso |
| --- | --- |
| In corso, interrotta, annullata, fallita o chiusa manualmente | Preservare lo stato esplicito, senza promozione a completata. |
| Completamento accertato ed eventi validi | ERRORE prevale su AVVISO. Con soli avvisi o j.Need conservare la segnalazione. Solo in assenza di anomalie mostrare completamento regolare. |
| Eventi validi e testo mancante o discordante | Usare Level degli eventi. Mostrare il limite del registro testuale e consentire la lettura dei dettagli disponibili. |
| Eventi vuoti, illeggibili, troncati o con livelli sconosciuti | Preservare le anomalie certe. Indicare verifica incompleta e causa. Vietato dedurre successo dalla sola assenza di errori leggibili. |
| Storico 0.5 con solo testo | Preservare lo stato salvato. Per i dettagli riconoscere solo il campo di livello nel formato storico. Segnalare fonte parziale, senza riscrivere lo storico. |

Usare lo stesso risultato in Finish, Results, filtro anomalie, cronologia e Log.Report. Distinguere il risultato dell'operazione dall'eventuale errore successivo di esportazione. Conservare i dati originali e l'encoding HTML. Evitare di aggiungere un nuovo formato persistente salvo decisione motivata. I dati precedenti devono restare leggibili.

### 4 · Rendere recuperabile la chiusura

Tracciare i chiamanti di Finish, Stop05, Save, Put, Report, Active e finita prima di modificare l'ordine. Verificare prima le condizioni di termine già previste. Persistenza del piano e conferma della chiusura sono essenziali. Il riepilogo HTML è rigenerabile. Una sua eccezione deve produrre diagnostica e non trasformare un intervento già chiuso in un nuovo lavoro da eseguire.

- Se il salvataggio essenziale fallisce, non creare una falsa conferma e non liberare il blocco per errore. Esporre causa e azione di recupero.
- Dopo una chiusura valida, liberare solo l'indicatore della stessa sessione sotto il coordinamento previsto. Verificare la concorrenza. Un secondo tentativo deve poter completare i passaggi mancanti senza duplicare eventi conclusivi, ripetere installazioni o riavviare.
- Distinguere finita da letto. Non registrare la presa visione finché non avviene. Non allentare i controlli sui percorsi o cancellare blocchi di dominio. Se la correttezza richiede cambiare il protocollo di coordinamento fra server, isolare quel caso e rinviarlo a progettazione.

### 5 · Prove obbligatorie con dati sintetici

| ID | Prova | Evidenza richiesta |
| --- | --- | --- |
| T01 | INFO con marcatori nel messaggio, avvisi, errori combinati, riavvio pendente | Stato, conteggi e filtro coerenti con il livello. |
| T02 | Sessione in corso, annullata, fallita e chiusura manuale | Nessuna dichiarazione di successo impropria o causa inventata. |
| T03 | Solo testo storico, solo JSONL, entrambi discordanti, entrambi assenti | Storico intatto e limiti espliciti. |
| T04 | File vuoto, ultima riga troncata, riga interna malformata, livello ignoto | Nessun arresto della finestra. Anomalie valide conservate. |
| T05 | Lettura negata e scrittura del report fallita, simulate senza cambiare ACL | Esito consultabile, errore diagnosticato, report rigenerabile. |
| T06 | Interruzione prima e dopo Save, finita e rilascio Active | Ripetizione sicura, nessun intervento rilanciato. |
| T07 | Active appartiene a un altro ID o cambia durante la chiusura | Nessun'altra sessione sbloccata. |
| T08 | Stesso campione in riepilogo, filtro, cronologia e HTML, con accenti e caratteri speciali | Confronto di stati e conteggi, testo HTML correttamente codificato. |
| T09 | Piano 0.5 sintetico e report precedente, archivio e pianificazione esistenti | Lettura senza migrazione distruttiva, suite di regressione completa. |
| T10 | Compilazione pulita, estrazione ZIP in percorso con spazi e accenti, /test grafico | Codici di uscita, versione, manifest dei file ed esito della verifica SHA-256. |

Per ciascuna prova distinguere eseguita, simulata, bloccata o da fare in laboratorio. I test di errore usano directory temporanee e guasti simulati. Vietati installazioni, azioni su WSUS, modifiche a servizi, ACL, attività reali, riavvii e accessi a sistemi di produzione. Non eseguire il normale avvio amministrativo per simulare una prova.

### 6 · Consegna locale e verifica finale

- Centralizzare la versione mostrata in Core.cs, Interface.cs e Archive.cs. Versione informativa 0.6.0-alpha.1, file numerico 0.6.0.1. Verificare le stringhe ancora presenti distinguendo riferimenti storici e identificatori di compatibilità. Non cambiare percorsi o formati per il solo cambio di versione.
- Aggiornare ARCHITECTURE.md, TESTING.md, CHANGELOG.md, README e istruzioni di collaudo per quanto cambia. Registrare decisioni effettive e revisione finale in docs/reports/ALPHA-01.md. Confrontare i punti di lettura prima e dopo, le prove e i rischi residui. Nessuna seconda riscrittura nella stessa consegna.
- Dopo le prove generare localmente RAMDAC-PatchManager-0.6.0-alpha.1.zip in Releases con eseguibile, guida, note di laboratorio e profilo di esempio verificato. SHA256.txt accanto allo ZIP. Escludere TestRunner, dati operativi, credenziali, prototipi e log. Verificare estrazione e hash. Se falliscono prove essenziali, consegnare diagnosi e risultati parziali senza presentare lo ZIP come collaudabile.
- Restituire hash dei commit, comandi verificati, conteggio base e finale, percorsi locali e una prova manuale sicura sui dati sintetici. Il pacchetto di laboratorio può eseguire operazioni reali fuori da /test. Nessun tag, push, Issue pubblica o Release in questa fase.

## Confini della decisione

Rinviati alla alpha.2 la guida adattiva nativa e il rilevamento dei ruoli. Seguono archivio, soglie disco, catalogo, pianificazione e riavvio. Non cambiare ora le politiche di installazione, il comportamento di shutdown.exe o i blocchi PDC. La revisione finale riguarda questo incremento. Nessuna promessa di certificazione su RDP, Supremo o Windows Server senza prove sul campo.
