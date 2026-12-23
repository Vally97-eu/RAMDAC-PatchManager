# Sicurezza delle alpha

Eseguibile x64 senza firma. Verificare provenienza e impronta tramite un canale fidato. Non procedere con dati di clienti o in produzione. Usare un utente ordinario e una VM ripristinabile con una cartella privata per ciascuna build.

Solo i percorsi di laboratorio indicati in [TESTING.md](TESTING.md) sono destinati alle prove sintetiche. L’avvio ordinario e le attività pianificate possono modificare il sistema. Evitare versioni simultanee. Non eliminare file di coordinamento né alterare le ACL per aggirare un blocco.

Per segnalare un problema di sicurezza contattare privatamente il responsabile del progetto con versione, riproduzione sintetica e impatto. Non pubblicare log, percorsi reali, nomi server, token o piani. Esaminare anche gli archivi diagnostici prima di condividerli.
