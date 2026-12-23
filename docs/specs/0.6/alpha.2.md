# RAMDAC 0.6.0-alpha.2 · Interfaccia e inventario nativi

Seconda fase dell'[incarico unico](../../handoff/ALPHA-01-02.md). Proposta per approvazione. Dipende da un commit alpha.1 verificato. L'obiettivo è provare la guida sul programma WinForms x64, mantenendo le operazioni reali della 0.5 e l'esito affidabile della alpha.1.

## Riferimenti e limiti

Leggere [specifica UI-01](interfaccia.md), [prove del prototipo](../../reports/UI-01.md), [decisione 0001](../../adr/0001-prototipo-separato.md) e [prototipo](../../../prototypes/UI-01/index.html). Conservare il prototipo come riferimento. Nessun browser incorporato, runtime aggiuntivo o riscrittura del motore. Realizzare controlli nativi con il compilatore Framework64 già verificato. Conservare argomenti di avvio, attività pianificate, percorsi, profili e formati 0.5. Le modifiche alle politiche disco, ACL, catalogo, backup, autorizzazioni e riavvio restano fuori ambito.

## A2.1 · Inventario in sola lettura

- Separare raccolta Windows, interpretazione dei dati e presentazione. Isolare i guasti delle singole fonti. Riutilizzare i dati di Windows.cs quando disponibili. Non fare dipendere l'intera home dal successo di Inspect. Iniziare con nome macchina, stato della lettura e indicazione di eventuali privilegi mancanti.
- Mostrare il nome commerciale dell'edizione da Caption, con build e architettura nei dettagli. Se la fonte manca riportare il dato disponibile e la sua provenienza. Non dedurre l'edizione da una sola versione numerica.
- Interpretare DomainRole 4 o 5 come controller di dominio. Tenere distinti appartenenza al dominio, ruolo DC, macchina virtuale e host Hyper-V. Consentire più ruoli, compresa la virtualizzazione annidata. Non confondere indicazioni di hypervisor, strumenti di gestione o residui di vmms con conferma del ruolo. Cercare conferma locale nelle funzionalità installate e nel provider di gestione Hyper-V. Distinguere ruolo installato, stato della gestione e VM enumerate. Zero VM non esclude un host.
- Per macchina virtuale usare evidenze disponibili come produttore e modello. Se mancano elementi sufficienti mostrare «Non determinato». Per DNS, DHCP e File Server distinguere ruolo installato da servizio attivo. Un servizio di condivisione da solo non prova il ruolo. Elencare volumi locali disponibili, spazio libero e destinazioni sistema e archivio, anche se coincidono. Nessuna scansione remota implicita.
- Per ogni dato incerto rendere consultabili fonte, motivo e ora dell'ultima lettura. Caricare fuori dal thread grafico con attese limitate, aggiornamento esplicito, esclusione delle risposte obsolete e annullamento della visualizzazione alla chiusura. Non elevare automaticamente i privilegi.
- Vincolo critico — Windows.cs usa h.Role e h.Hyper in fase di verifica del piano. In questa fase la nuova lettura alimenta la presentazione. Prima dell'esecuzione ripetere i controlli operativi esistenti. Se i dati divergono, mostrare il conflitto, spiegare il controllo applicato e richiedere nuova verifica del piano interessato. Mai tradurre un dato sconosciuto in un permesso. Non bloccare consultazione, report o preparazione indipendente.

## A2.2 · Guida e funzioni esistenti

Prima di cambiare Dashboard censire i comandi effettivi in Interface.cs, Guide03.cs e pagine collegate. Registrare nel rapporto per ciascuna azione vecchia collocazione, nuovo accesso e prova. Usare identificativi stabili. Check03.cs verifica nove schede e 47 pulsanti. Sostituire solo i vincoli di disposizione superati con test di copertura dei comandi, descrizioni accessibili, autorizzazioni e navigazione. Conservare i test funzionali e motivare ogni sostituzione.

| Attività iniziale | Percorso nativo richiesto |
| --- | --- |
| Aggiorna questo server | Inventario, ricerca Windows e applicazioni, selezione, orario, verifiche, riepilogo, esecuzione, risultato. |
| Prepara aggiornamenti | Catalogo, scelta pacchetti, scaricamento ed esportazione tramite funzioni esistenti. |
| Installa da archivio | Scelta o importazione, verifica integrità, selezione e accesso allo stesso piano. |
| Interventi programmati | Consultazione, annullamento e recupero secondo le regole esistenti. |
| Cronologia e report | Risultato alpha.1, registri, anomalie, esportazione diagnostica. |

Completare il primo percorso nella guida. Per gli altri quattro riusare i pannelli esistenti adattati alla finestra, con ritorno alle attività. Nessun pulsante dimostrativo nel prodotto. Conservare accesso diretto a informazioni server, profili, catalogo, Acronis, dettagli tecnici, monitor e registro.

- Conservare lo stato della bozza fuori dai controlli grafici. Passare fra fasi o disposizioni non ripete la ricerca. Separare le due ricerche, mostrare stato ed errori per fonte, mantenere risultati validi e distinguere «nessun aggiornamento» da «ricerca fallita». Rispettare esclusioni e selezioni esplicite della 0.5.
- Riutilizzare Planner.cs e il percorso Preview, Prepare05, Authorize fino a Queue o Run. Il pulsante di navigazione non esegue operazioni. Qualsiasi variazione rilevante invalida l'anteprima approvata. Prevenire doppi invii. Mantenere l'installazione immediata senza riavvio e i vincoli esistenti per quella programmata. Mostrare server, pacchetti, orario, esito controlli e conseguenze per la connessione prima della conferma.
- Durante l'esecuzione mostrare fase, progresso reale se noto, registri su richiesta. Alla riapertura leggere sessione e indicatori persistenti. Mostrare attività in corso, verifica pendente o esito alpha.1 senza rilanciare il piano. Non promettere continuità dopo disconnessione o logout finché non provata. Una bozza mai autorizzata non va riavviata automaticamente.

## A2.3 · Dimensioni e accessibilità

- Sostituire il minimo fisso 905 × 590 di Interface.cs e verificare anche dialoghi, risultati, dettagli, conferme e selettori. Limitare la finestra all'area di lavoro del monitor corrente. Progettare per 800 × 600 con barra visibile e 1024 × 768. Misurare l'area interna reale dopo cornici e DPI. Non sottrarre i 140 pixel simulati nel browser.
- Selettore Vista sempre accessibile. Automatica predefinita, Compatta A con progressione superiore, Standard B con percorso laterale. Partire dalle soglie UI-01 in unità logiche a 96 DPI, evitando doppia scalatura. Entrare in B da 940 × 560 inclusi, tornare ad A sotto 880 di larghezza o 510 di altezza. Nella fascia intermedia mantenere lo stato automatico precedente, inizialmente A. Ricalcolare anche durante la scelta manuale. Adattare soglie solo documentando le misure native.
- La preferenza manuale prevale. Se il percorso laterale impedisce l'uso, ricollocarlo sopra la guida senza cambiare la preferenza. Salvare solo la vista per utente in LocalAppData, separata dai piani privilegiati. Valore corrotto o assente → Automatica. Scrittura negata → mantenere la sessione e avvisare senza bloccare.
- Conservare fase, selezioni, testo digitato, focus, dettagli e avanzamento. Evitare di ricreare la finestra a ogni resize. Comandi principali visibili, centro scorrevole, contenuti secondari accessibili nei dettagli, nessuno scorrimento orizzontale obbligatorio. Italianizzare etichette e conseguenze, supportare tastiera e focus visibile, usare testo oltre al colore. Nessun affidamento su hover o animazioni.

## A2.4 · Accettazione e collaudo

Usare dati sintetici e il percorso /test per le prove automatiche. Separare prove del modello, controlli WinForms effettivamente creati e osservazioni umane. Per la prova di Andrea fornire una modalità di anteprima locale chiaramente identificata, con scenari sintetici e nessuna azione reale. Riutilizzare la stessa guida con operazioni simulate, escludendo inizializzazione privilegiata, rete, installazioni, pianificazione e riavvio. Documentare il comando e provarne l'isolamento. Se non è garantito, omettere il comando e dichiarare la prova bloccata.

| ID | Scenario | Criterio |
| --- | --- | --- |
| U01 | Ruolo 4 e 5 in VM, host con zero VM, macchina sia VM sia host, sola chiave vmms, WMI negato | Ruoli indipendenti, incertezza esplicita, nessuna autorizzazione aggiunta. |
| U02 | Caption mancante, DNS installato ma fermo, volume inaccessibile, inventario lento o scaduto | Restano visibili dati validi, provenienza e azioni indipendenti. |
| U03 | Tutte le attività da tastiera, accessi diretti e ritorno | Mappa completa delle funzioni 0.5, nessun accesso perso. |
| U04 | 800 × 600 e 1024 × 768, aree interne simulate 800 × 460 e 1024 × 628, dialoghi inclusi | Pulsanti raggiungibili, focus visibile e testi essenziali leggibili. Riportare misure e limiti. |
| U05 | 940 × 560, 910 × 540 dai due lati, 879 × 540, 1024 × 509, passaggio A/B durante ricerca | Nessuna oscillazione, perdita di dati o seconda richiesta. |
| U06 | Preferenze manuali, riapertura, impostazione corrotta, scrittura negata | Ripristino o avviso coerente. Nessun dato del piano nelle preferenze. |
| U07 | Errore di una fonte, selezione vuota, SQL escluso, archivio offline | Risultati parziali espliciti, nessuna inclusione o connessione indebita. |
| U08 | Indietro, cambio orario, doppio clic, annullamento, conflitto inventario | Nuovo riepilogo se necessario, zero invii senza consenso, al massimo uno autorizzato nel simulatore. |
| U09 | Monitor, riconnessione simulata, registro assente e stato pendente | Nessun nuovo avvio. Esiti coerenti con T01–T09. |
| U10 | Build pulita, ZIP estratto, avvio di prova, precedente profilo sintetico | Versione corretta e fixture isolate, test precedenti rieseguiti. |

Collaudo umano successivo su VM ripristinabile con DPI 100%, 125% e 150%, barra visibile, RDP e Supremo. Verificare navigazione di un collega inesperto, riconnessione, cambio risoluzione e leggibilità. Distinguere limite dell'area disponibile e difetto del layout. Non certificare questi casi con i soli test simulati.

## Consegna

Versione informativa 0.6.0-alpha.2 e file 0.6.0.2. Ripetere confezionamento e controllo T10 della fase 1 con i nuovi nomi, preservando il primo ZIP. Aggiornare documentazione condivisa, guida, matrice comandi, esiti U01–U10, confronto architetturale e limiti in docs/reports/ALPHA-02.md. Se disponibili allegare schermate delle due disposizioni con soli dati sintetici. Nessuna distribuzione pubblica.
