# 0.6.0-alpha.1 · Motore e recupero

Mandato ALPHA-01-02 autorizzato. Base 1d94b11, sorgenti 0.5. Windows client 10.0.26200, Framework64 csc 4.8.9221.0, utente non elevato. Nessuna prova di installazione.

## Ripresa 1A

- Esportazione con `git archive --format=zip -o Releases/base/base.zip HEAD Sorgenti` ed estrazione sotto Releases/base. In Sorgenti estratta, primo tentativo senza parametro di processo fermato da AuthorizationManager prima della compilazione. Nessuna modifica persistente ai criteri.
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1` sullo script locale ispezionato. Due target x64 e console /test in 4,97 s, codice 0, 318 prove, nessun errore. Nomi in Releases/base/console.txt ignorato da Git. Eseguibile grafico separato con /test e attesa di uscita in 3,86 s, codice 0. TEST.txt originale conservato.
- Punti di prova approvati T01–T10. Confrontare lo stesso caso tra Finish, Results, cronologia e report. Simulare guasti nei file sotto una radice temporanea, escludere Run, scheduler, riavvio e blocchi di dominio. Verificare a parte gli artefatti estratti.
