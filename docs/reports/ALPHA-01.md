# 0.6.0-alpha.1 · Motore e recupero

Mandato ALPHA-01-02 autorizzato. Base 1d94b11, sorgenti 0.5. Windows client 10.0.26200, Framework64 csc 4.8.9221.0, utente non elevato. Nessuna prova di installazione.

## Ripresa 1A

- Esportazione con `git archive --format=zip -o Releases/base/base.zip HEAD Sorgenti` ed estrazione sotto Releases/base. In Sorgenti estratta, primo tentativo senza parametro di processo fermato da AuthorizationManager prima della compilazione. Nessuna modifica persistente ai criteri.
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1` sullo script locale ispezionato. Due target x64 e console /test in 4,97 s, codice 0, 318 prove, nessun errore. Nomi in Releases/base/console.txt ignorato da Git. Eseguibile grafico separato con /test e attesa di uscita in 3,86 s, codice 0. TEST.txt originale conservato.
- Punti di prova approvati T01–T10. Confrontare lo stesso caso tra Finish, Results, cronologia e report. Simulare guasti nei file sotto una radice temporanea, escludere Run, scheduler, riavvio e blocchi di dominio. Verificare a parte gli artefatti estratti.

## Ripresa 1B · fd2eed9 più correzione del livello OK

Verifica in Releases/test-4579be97ba2a. Build console 11,029 s e GUI /test 23,409 s, codici 0, 385 prove per target, profilo valido. Prossimo passo T10 dal commit con la correzione. Il confronto con la base sostituisce solo il numero versione atteso nei metadati e aggiunge 67 controlli.

| Prova | Evidenza automatica con dati sintetici |
|---|---|
| T01 | In 0.5 riprodotti due volte INFO con [ERRORE] interpretato come errore e chiusura senza testo con FileNotFoundException. Ora prevale il livello. Il primo test integrato ha intercettato OK non riconosciuto, livello emesso da Packages e Windows. Corretto anche nel lettore storico. |
| T02 | Stati espliciti, attesa, controlli mancanti e finita assente o discordante. |
| T03 | Solo testo, solo JSONL, discordanza e registri assenti. Hash del testo invariato. |
| T04 | File vuoto, righe tronche, interne non valide e livello ignoto. Il vecchio report si interrompeva in deserializzazione. Ora conserva le anomalie leggibili. |
| T05 | Condivisione esclusiva per simulare accesso negato a eventi e report. Rilettura e rigenerazione dopo il rilascio. Nessun cambio ACL. |
| T06 | File occupati e destinazione non scrivibile prima del piano, prima della conferma e dopo finita. Ripresa senza doppio evento né letto. Rifiuto del riuso ID prima delle operazioni. |
| T07 | Lock conteso, ID estraneo e sostituzione durante la conclusione con callback. Non è una prova multiprocesso su server. |
| T08 | Finestra WinForms reale invisibile, filtro attivato, riga cronologia, livelli, testo Unicode e codifica HTML. |
| T09 | Piano e report 0.5 sintetici intatti. Regressione su archivio, profili e finestre di pianificazione, senza creare attività reali. |

### Revisione

Prima, tre interpretazioni tra Jobs, Interface e Core. Dopo, Outcome e un solo calcolo per chiusura, viste e report. Il monitor dal vivo filtra direttamente il campo di livello testuale per evitare riletture integrali a ogni aggiornamento. Il piano terminale guida la ripresa sotto lock. Esportazione successiva e separata. Invariati percorsi protetti e protocollo PDC. Da provare su VM le interruzioni di processo reali, i permessi di copia, il costo di rilettura di cronologie estese, i task e la riconnessione. Nessuna certificazione operativa.

Per ripetere la verifica in questa sandbox si è usato il parametro di processo -ExecutionPolicy Bypass sul solo script locale ispezionato. Per le istruzioni ordinarie vedere TESTING.md. Per la consultazione manuale usare /esempio senza elevazione. Controllare che il filtro non classifichi come errore il messaggio informativo.

