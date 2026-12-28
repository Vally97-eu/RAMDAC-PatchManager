# Verifica locale delle alpha 0.6

Usare un clone Git di provenienza verificata, su Windows x64 con desktop interattivo, Windows PowerShell 5.1 a 64 bit, Git e il compilatore .NET Framework in `%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319`. Usare un account ordinario e una console senza elevazione. Non sono necessari SDK .NET, download o modifiche ai criteri di esecuzione.

## Compilazione e regressione

Dalla radice del clone usare la versione della revisione da provare. Per le alpha precedenti tornare ai relativi sorgenti in una copia separata.

```powershell
$versione = '0.6.0-alpha.4'
powershell.exe -NoProfile -File .\Verify.ps1 -Version $versione
if ($LASTEXITCODE -ne 0) { throw 'Verifica non superata' }
```

La alpha.4 esegue anche `Prerequisiti.ps1 -Simulazione` su tre scenari fittizi, senza interrogare il sistema. La verifica usa una copia nuova dei sorgenti locali, incluse eventuali modifiche in corso. Controlla che la versione compaia nei tre documenti distribuiti. Esegue `Sorgenti\Build.ps1`, che compila entrambi i target x64 e invoca `TestRunner.exe /test`. Attende poi separatamente `RAMDAC-PatchManager.exe /test`. Controlla i codici di uscita, il totale dei casi rispetto alle righe `OK`, la parità dei conteggi, l’architettura e le versioni di prodotto, file e assembly. Verifica i campi del profilo di esempio e applica il lettore e il validatore del programma senza importarlo.

L’output resta nella cartella ignorata `Releases\test-<id>\` indicata a video. Consultare `prove\esito.txt` per revisione di partenza, ambiente, durate e risultati, `prove\Build.txt` per i nomi dei casi console, `prove\Grafico.txt` per quelli grafici e i corrispondenti `.err` in caso di errore. La compilazione è in `Sorgenti\`, i dati sintetici in `tmp\`. Il documento storico `TEST.txt` resta intatto.

## T10 e confezionamento locale

Dopo le verifiche di fase e il commit, eseguire dalla stessa console il comando seguente. I sorgenti, lo script, il profilo e i documenti da consegnare devono corrispondere a `HEAD`.

```powershell
powershell.exe -NoProfile -File .\Verify.ps1 -Version $versione -Package
if ($LASTEXITCODE -ne 0) { throw 'Confezionamento non superato' }
```

La procedura ripete la compilazione e le prove da un’esportazione Git del commit. Lo ZIP contiene esclusivamente l’EXE grafico, `GUIDA.html`, `Profilo-esempio.json`, `COLLAUDO.txt`, `LEGGIMI.txt` e, dalla alpha.4, `Prerequisiti.ps1`. Il controllo estrae in `Prova unità locale\`, confronta l’elenco e l’impronta di ciascun file con la copia di partenza, verifica nuovamente i metadati, esegue `/test` sull’EXE estratto e ricontrolla lo SHA-256 dello ZIP. Le prove aggiuntive sono in `prove\Estratto.txt`.

Solo dopo questi passaggi la consegna compare in `Releases\<versione>\` con `SHA256.txt` e `MANIFEST.txt` accanto allo ZIP. Il manifest associa il commit agli hash dei file estratti. Una consegna esistente blocca una seconda scrittura. Per ricostruire la stessa versione, usare un altro clone sul commit indicato. Data di compilazione e metadati ZIP possono produrre hash diversi fra compilazioni.

## Verifica autonoma del pacchetto

Da PowerShell, nella cartella che contiene lo ZIP e il suo `SHA256.txt`, usare una nuova destinazione di estrazione. Confrontare anche il valore SHA-256 con quello del rapporto di fase prima di eseguire il file. Un hash conservato soltanto accanto allo ZIP non ne dimostra la provenienza.

```powershell
$versione = '0.6.0-alpha.4'  # usare .2 per la seconda alpha
$zip = "RAMDAC-PatchManager-$versione.zip"
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
if ((Get-Content .\SHA256.txt -Raw).Trim() -cne "$hash  $zip") { throw 'Hash ZIP discordante' }
$hash
```

Dopo aver controllato l’impronta nel rapporto, proseguire nella stessa console.

```powershell
$dest = Join-Path $env:TEMP ("Prova unità " + [guid]::NewGuid())
Expand-Archive -LiteralPath $zip -DestinationPath $dest
$exe = Join-Path $dest 'RAMDAC-PatchManager.exe'
$prova = Start-Process -FilePath $exe -ArgumentList '/test' -WorkingDirectory $dest -PassThru -Wait
if ($prova.ExitCode -ne 0) { throw "Prova fallita, codice $($prova.ExitCode)" }
```

**Sicurezza.** Usare esclusivamente `/test` per questa verifica. Un doppio clic apre il programma operativo. Le prove sintetiche non certificano manutenzione reale, continuità dopo disconnessione, leggibilità a DPI diversi, RDP o Supremo. Per i casi di fase e le prove umane residue consultare `COLLAUDO.txt` e i relativi rapporti in `docs/reports/`.

## Anteprima di Ramdac Patch Manager (RPM) 0.6.0-alpha.4

Dopo l’estrazione verificata, nella cartella dell’eseguibile usare una console ordinaria.

```powershell
.\RAMDAC-PatchManager.exe /anteprima
```

Controllare **SIMULAZIONE · DEMO-01**. Aprire Aggiornamento locale, espandere i dettagli e cambiare Vista. Cercare in archivio e simulare un errore Windows. Verificare che resti selezionabile l’app. Scegliere l’orario, provare la pianificazione con riavvio e spuntare il backup fittizio. Tornare indietro dal riepilogo prima di confermare. Simulare il rientro e verificare esplicitamente l’esito.

Solo la preferenza di vista è condivisa con la finestra ordinaria, in `%LocalAppData%\RAMDAC-PM\Vista.txt`. Tornare ad Automatica per ripristinare il comportamento iniziale. I casi dimostrativi e /test possono lasciare dati sintetici in `%TEMP%\RPM-Test-*`. Le prove automatiche dello script hanno una radice temporanea propria. Con queste versioni `/esempio` apre un esito isolato. Con Solo anomalie il messaggio INFO con la parola [ERRORE] non deve comparire.

Per le verifiche di questo incarico l’host isolato ha richiesto il parametro di processo `-ExecutionPolicy Bypass` dopo `-NoProfile` sui soli script locali ispezionati. Nessun criterio permanente modificato.

## Matrice alpha.4

Consultare [i 27 scenari](docs/reports/ALPHA-04.md) e la [specifica](docs/specs/0.6/alpha.4.md). Cercare O1–O7, D1–D6, P1–P3, H1–H3, L1–L6 e R1–R2. Le verifiche L4 sono divise fra script e test C#. R2 comprende la verifica esterna del pacchetto. Il requisito PowerShell 5.1 riguarda la compilazione. Il controllo prima dell’avvio è scritto per Windows PowerShell 2.0 o successivo, da verificare sulle VM. Non usare dati di produzione.

## Matrice alpha.3

Consultare [i 18 casi](docs/reports/ALPHA-03.md) e il [piano](docs/specs/0.6/alpha.3.md). Nei file di prova cercare i marcatori W1–W7, C1–C6 e N1–N4. R1 comprende anche l'estrazione in una cartella con spazio e accento, il controllo dei cinque elementi e l'avvio separato di `/anteprima`. Non avviare senza argomenti.

- WindowsTests usa offerte sintetiche, chiamate contate e riapertura di Piano.json. Nessuna chiamata a WUA. Il simulatore delle app in W3 registra un successo con o senza riavvio richiesto. Per W6 la data avanza tra verifica ed effetto. Sono isolate le regole del piano, della coda e del riavvio.
- PortableTests copia esclusivamente file sintetici sotto la radice temporanea, altera indice e contenuti di prova, interrompe prima e dopo lo scambio e rilegge dal disco. CatalogTests inietta orologio, manifesti e risposte simulate. Nessun aggiornamento reale.
- Con `/anteprima` provare anche le quattro attività secondarie. Controllare Alt+G, il ritorno dal menu e il passaggio a una colonna sotto 680 px logici. In Automatica provare 940 × 560, 910 × 540 e 879 × 540 nei due sensi. In Standard a 800 × 460 scorrere fino a Cronologia. Confrontare con le [coppie di viste](docs/reports/UI-04). Rimangono da eseguire le prove umane in COLLAUDO.txt.
