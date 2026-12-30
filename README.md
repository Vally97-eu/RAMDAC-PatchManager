# Ramdac Patch Manager (RPM)

Ramdac sviluppa RPM per gestire gli aggiornamenti di Windows Server e delle applicazioni. Le versioni già distribuite conservano i nomi originali dei file.

**Windows Server x64 · 0.6.0-alpha.4 di laboratorio**

La alpha.4 ricontrolla le offerte Windows, distingue la copertura Defender dalle installazioni attribuibili a RPM e lega il consenso al piano. Su Server 2008 R2 SP1, 2012 e 2012 R2 il supporto è sperimentale, con desktop x64 fuori cluster. Sono ammesse le SKU Standard e Datacenter su queste tre build ed Enterprise solo su 7601. I primi due ZIP alpha.4 sono stati respinti. Usare il candidato del commit 0a4e68f per la revisione. Prima dell’EXE consultare [i prerequisiti](GUIDA.html) e la [matrice per build](docs/reports/ALPHA-04.md). Nessuna convalida su VM server.

Per provare la guida estrarre lo ZIP locale e avviare da PowerShell senza elevazione con `.\RAMDAC-PatchManager.exe /anteprima`. Verificare SIMULAZIONE. Il doppio clic apre il programma operativo. [Esiti e limiti](docs/reports/ALPHA-04.md) · [Confronti visivi alpha.3](docs/reports/UI-04) · [Comandi e ritorno alla guida](docs/reports/COMANDI-04.md).

[Verifica locale](TESTING.md) · [Esiti del motore](docs/reports/ALPHA-01.md). La versione pubblica e le istruzioni di download sotto si riferiscono alla 0.5. Per le alpha usare solo le prove isolate documentate.

RPM riunisce in un’unica interfaccia gli aggiornamenti di Windows e delle applicazioni. Puoi preparare i pacchetti su un PC tecnico, pianificare l’intervento sul server e seguirne l’avanzamento dai registri in tempo reale.

[Scarica v0.5 (ZIP)](https://github.com/Vally97-eu/RAMDAC-PatchManager/releases/download/v0.5/RAMDAC-PatchManager-0.5.zip) · [SHA-256](https://github.com/Vally97-eu/RAMDAC-PatchManager/releases/download/v0.5/SHA256.txt) · [Tutte le versioni](https://github.com/Vally97-eu/RAMDAC-PatchManager/releases) · [Novità](CHANGELOG.md)

> [!WARNING]
> L’eseguibile è privo di firma digitale e può installare software e pianificare riavvii reali. Esegui la prima prova su una VM isolata e ripristinabile. Prima dell’uso in produzione completa il [protocollo di collaudo](COLLAUDO.txt) e la revisione prevista dalle procedure IT.

## Dall’inventario al riavvio

| Fase | Cosa puoi fare |
| --- | --- |
| Inventario | Consulta le applicazioni installate, gli aggiornamenti disponibili e lo storico di Windows Update. |
| Preparazione | Seleziona i prodotti dal catalogo, scarica i pacchetti sul PC tecnico ed esporta l’archivio per il server. |
| Pianificazione | Scegli tra installazione immediata e intervento programmato. Imposta la finestra di manutenzione e autorizza separatamente il riavvio. |
| Monitoraggio | Segui le singole fasi, consulta i registri CBS e riapri le sessioni dalla cronologia. |

## Prima prova in laboratorio

1. Scarica lo ZIP e il file `SHA256.txt` dai link sopra. Salvali nella stessa cartella e apri PowerShell in quella cartella.
2. Verifica l’integrità dello ZIP con il comando seguente. Se il controllo fallisce, interrompi la procedura.

   ```powershell
   $zip = '.\RAMDAC-PatchManager-0.5.zip'
   $expected = ((Get-Content .\SHA256.txt -Raw).Trim() -split '\s+')[0]
   if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $expected) {
       throw 'SHA-256 non corrispondente. Non estrarre il pacchetto.'
   }
   'SHA-256 verificato'
   ```

3. Estrai lo ZIP in una nuova cartella privata e scrivibile su disco locale NTFS. Leggi [LEGGIMI.txt](LEGGIMI.txt) e apri `GUIDA.html` dal pacchetto.
4. Avvia `RAMDAC-PatchManager.exe` sulla VM e comincia dall’inventario. Prima di installare, verifica la selezione degli aggiornamenti e la finestra di manutenzione.

**Se aggiorni dalla v0.4**, concludi o annulla i piani in attesa con la versione che li ha creati. Chiudi la v0.4 e mantieni separate le due cartelle.

## Compilazione e test

Da una copia verificata dei sorgenti, apri PowerShell nella radice del progetto su Windows x64, senza privilegi elevati.

```powershell
.\Sorgenti\Build.ps1
```

Lo [script di compilazione](Sorgenti/Build.ps1) usa il compilatore C# di .NET Framework a 64 bit, genera `RAMDAC-PatchManager.exe` e `TestRunner.exe` in `Sorgenti` ed esegue i test automatici.

[TEST.txt](TEST.txt) documenta **318 prove superate** su Windows client con dati sintetici. Restano da verificare in laboratorio le installazioni reali, i servizi di dominio e i riavvii.

## Versioni e integrità

Ogni release include lo ZIP, il checksum dell’archivio e le note della versione. Il file [SHA256.txt](SHA256.txt) nella radice del progetto si riferisce ai singoli file estratti dal pacchetto originale.

La cronologia da `v0.1` a `v0.5` è stata ricostruita dagli ZIP originali. I tag identificano le versioni e le date dei relativi commit indicano quando sono state importate.
