# RAMDAC • analisi legacy, Windows PowerShell 2.0+ | nessuna installazione e nessun riavvio
# Usa console x64 se il sistema è x64. Eseguire senza switch per inventario locale.
param([switch]$CercaWindows)
$ErrorActionPreference = 'Stop'
function Write-RpmAuditLine([string]$Text) {
    Write-Output ("{0}  {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'),($Text -replace '[\r\n\t]+',' '))
}
Write-RpmAuditLine "RAMDAC | Analisi legacy | $env:COMPUTERNAME"
try {
    $os = Get-WmiObject -Class Win32_OperatingSystem
    Write-RpmAuditLine ("{0} | {1} | ultimo avvio {2}" -f $os.Caption,$os.Version,$os.ConvertToDateTime($os.LastBootUpTime))
    if ([version]$os.Version -lt [version]'10.0') { Write-RpmAuditLine 'ATTENZIONE: verificare fine supporto e piano di migrazione. Un elenco vuoto non garantisce copertura.' }
    foreach ($drive in Get-WmiObject -Class Win32_LogicalDisk -Filter 'DriveType=3') {
        Write-RpmAuditLine ("Disco {0} | liberi {1:N1} GB" -f $drive.DeviceID,($drive.FreeSpace / 1GB))
    }
} catch { Write-RpmAuditLine ("ERRORE sistema: "+$_.Exception.Message) }
if ($env:PROCESSOR_ARCHITEW6432) { Write-RpmAuditLine 'AVVISO: processo a 32 bit. Ripetere da PowerShell x64 per inventario completo.' }
foreach ($path in @('HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall','HKLM:\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall')) {
    if (Test-Path -LiteralPath $path) {
        try {
            foreach ($item in Get-ChildItem -LiteralPath $path) {
                try {
                    $name = $item.GetValue('DisplayName')
                    if ($name) { Write-RpmAuditLine ("APP | {0} | {1} | {2}" -f $name,$item.GetValue('DisplayVersion'),$item.GetValue('Publisher')) }
                } catch { Write-RpmAuditLine ("AVVISO registro: "+$_.Exception.Message) }
            }
        } catch { Write-RpmAuditLine ("ERRORE inventario: "+$_.Exception.Message) }
    }
}
try {
    foreach ($service in Get-Service) {
        if ($service.Status -eq 'Running') { Write-RpmAuditLine ("SERVIZIO avviato | "+$service.Name) }
    }
    $info = New-Object -ComObject Microsoft.Update.SystemInfo
    Write-RpmAuditLine ("Riavvio richiesto da WUA: "+$info.RebootRequired)
} catch { Write-RpmAuditLine ("ERRORE servizi/WUA: "+$_.Exception.Message) }
if ($CercaWindows) {
    try {
        $session = New-Object -ComObject Microsoft.Update.Session
        $searcher = $session.CreateUpdateSearcher()
        $result = $searcher.Search("IsInstalled=0 and IsHidden=0 and Type='Software'")
        Write-RpmAuditLine ("WUA codice {0} (2 = riuscita), offerte visibili {1}" -f $result.ResultCode,$result.Updates.Count)
        foreach ($update in $result.Updates) { Write-RpmAuditLine ("OFFERTA | "+$update.Title) }
    } catch { Write-RpmAuditLine ("ERRORE ricerca WUA: "+$_.Exception.Message) }
}
Write-RpmAuditLine 'Analisi terminata. Verificare eventuali errori sopra.'
