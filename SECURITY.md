# Sicurezza delle alpha

Eseguibile x64 senza firma. Verificare provenienza e impronta tramite un canale fidato. Non procedere con dati di clienti o in produzione. Usare un utente ordinario e una VM ripristinabile con una cartella privata per ciascuna build.

Solo i percorsi di laboratorio indicati in [TESTING.md](TESTING.md) sono destinati alle prove sintetiche. L’avvio ordinario e le attività pianificate possono modificare il sistema. Evitare versioni simultanee. Non eliminare file di coordinamento né alterare le ACL per aggirare un blocco.

Per segnalare un problema di sicurezza contattare privatamente il responsabile del progetto con versione, riproduzione sintetica e impatto. Non pubblicare log, percorsi reali, nomi server, token o piani. Esaminare anche gli archivi diagnostici prima di condividerli.

## Alpha.4 · Piano e installer

Il consenso e la sua impronta separata sono nella sessione protetta. Rilevano modifiche accidentali e dati incompleti. Un amministratore che possa riscrivere entrambi resta nel perimetro di fiducia. Non trasferire vecchie attività a un nuovo eseguibile.

Sulle tre build legacy RPM avvia l’installer sospeso e lo rilascia solo dopo l’associazione verificata a un job Windows. Non richiede l’uscita dal job del chiamante. Un timeout durante l’esecuzione richiede controllo manuale. Un servizio esterno come Windows Installer può operare fuori dal gruppo. Restano necessari i controlli di versione, attività e riavvio. Per 7-Zip resta la sola eccezione preesistente per firma assente con SHA-256 verificato. Una firma non valida blocca l’operazione.
