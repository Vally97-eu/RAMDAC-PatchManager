# RPM 0.6.0-alpha.3 · consegna R2 a R3

## Ripresa

Base locale `f7f9f84`, develop/0.6. Sorgenti invariati rispetto al manifest alpha.2 (`175f8ba`). Mandato ripreso su autorizzazione esplicita di Andrea dopo la sospensione. Opzione C, nessuna importazione da Ferri.

- Riproduzione su copia isolata della base. InstallWindows con Defender assente ha lanciato 0x80131509 prima del cumulativo in due esecuzioni simulate. A 800×460 i cinque pulsanti larghi 784 erano in colonna (Y 38, 78, 118, 158, 198). Aprendo Windows la guida spariva. Dopo l’evento di selezione dell’indice zero restavano visibili le schede.
- W6 · primo controllo isolato. Sei verifiche aggiunte alle 537 della base, 543 superate in copia con campi del piano. Prossimo passo, integrare i punti di controllo con i simulatori Windows e applicazioni.
- `1dd9974` verifica Acronis. N1–N2, prova della navigazione incorporata su build di lavoro, 575 controlli superati dopo correzione del focus e dei metadati sintetici. Prossimo passo, griglia e confronti UI-04.
- `a6c1c17` navigazione integrata. N3–N4, build della guida in copia con acquisizione, 600 verifiche superate. Rimossa una barra orizzontale residua al ridimensionamento. Prossimo passo, unione dei moduli.
- `38c7caa` griglia e immagini. Catalogo `b34c626`, 58 nuove verifiche in copia isolata (595 con la base), tre collegamenti esterni sostituiti da funzioni bloccanti mai raggiunte. Prima build integrata prevista con l’archivio.
- `07961dc` catalogo e `1166e5b` trasferimento portatile. 691 controlli integrati dopo l’unione di catalogo, guida e archivio. Prossimo passo, Windows Update e recupero.
- `ab79b58` archivio integrato. Windows `e6a73a5`, `67480fe`, `9378a3e` recuperati senza perdere le ultime modifiche. 763 verifiche superate in copia x64, incluse W1–W7. Prossimo passo, revisione interna, nomi, documentazione e R1.
- `589ef63` integrazione WUA. La revisione interna ha segnalato una perdita delle spunte, il blocco della cache indipendente e un potenziale 100% prematuro. Corretti e provati insieme a conferma Acronis, coda e riavvio simulati. Una prima verifica R1 ha rilevato uno spazio doppio nel titolo. Corretto il titolo, 782 controlli superati nella build x64 di lavoro. Prossimo passo, ricostruzione dal commit e prova del pacchetto.
