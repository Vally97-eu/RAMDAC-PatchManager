#requires -Version 2.0
# Solo lettura. Non avvia RPM, servizi, COM, ricerche o connessioni.
param([switch]$Simulazione)

function Get-RpmReadiness($Data) {
    if ($Data.Arch -ne 'AMD64') { 'AVVIO BLOCCATO - usare Windows e PowerShell x64 (AMD64).' }
    if ($Data.Release -lt 378389) {
        'AVVIO BLOCCATO - .NET Framework 4.5 Full o superiore non confermato. Controllare Release e il runtime x64.'
    } else { "Runtime .NET Framework Full - Release $($Data.Release)" }
    "Sistema - build $($Data.Build). RPM controlla prodotto, desktop, cluster, ruoli e spazio prima delle operazioni."
    $updates = @()
    switch ($Data.Build) {
        7601 {
            'SHA-2 per aggiornamenti Windows - verificare SSU KB4490628 o successivo e KB4474419 del 23/09/2019 o successiva. Verificare anche il riavvio.'
            $updates = @('KB4490628','KB4474419')
        }
        9200 {
            'SHA-2 nativo. Per ESU verificare diritto e SSU KB5029369 o successivo.'
            $updates = @('KB5029369')
        }
        9600 {
            'SHA-2 nativo. Verificare base KB2919355. Per ESU controllare diritto e SSU KB5029368 o successivo.'
            $updates = @('KB2919355','KB5029368')
        }
    }
    foreach ($kb in $updates) {
        if ($Data.Updates -contains $kb) { "$kb rilevata. Verificare revisione e applicabilità." }
        else { "$kb non confermata da QFE. Verificare pacchetti sostitutivi e cronologia manutenzione." }
    }
    if ($null -ne $Data.Tls -and $Data.Tls -eq 0) {
        'TLS 1.2 client disabilitato. Verificare i criteri per le connessioni online. Archivio consultabile.'
    } else { 'TLS 1.2 e raggiungibilità della sorgente da verificare sulla singola connessione.' }
    if (!$Data.Roots) { 'Certificati radice non confermati. Controllare attendibilità, data e revoca prima di usare i pacchetti.' }
    else { 'Archivio radici presente. Attendibilità, firma e revoca richiedono la verifica del singolo file.' }
    foreach ($component in 'WUA','Scheduler') {
        if (!$Data[$component]) { "$component - registrazione COM non confermata. Verificare il componente." }
        else { "$component - registrazione presente. Funzionamento da collaudare." }
    }
    'Defender facoltativo. Solo le firme riconosciute richiedono il provider locale per confermare la copertura.'
}
if ($Simulazione) {
    foreach ($build in 7601,9200,9600) {
        $fake = @{Build=$build; Arch='AMD64'; Release=0; Tls=0; Roots=$false; WUA=$false; Scheduler=$false; Updates=@()}
        $report = (Get-RpmReadiness $fake) -join ' '
        foreach ($word in 'AVVIO BLOCCATO','TLS 1.2 client disabilitato','Certificati radice','WUA - registrazione COM non','Scheduler - registrazione COM non','Defender facoltativo','non confermata da QFE') {
            if (!$report.Contains($word)) { throw "Diagnosi mancante per $build - $word" }
        }
        $fake.Release=378389
        $fake.Tls=$null
        if (((Get-RpmReadiness $fake) -join ' ') -match 'BLOCCATO|client disabilitato') { throw "Falso blocco $build" }
        "L4 OK simulazione build $build"
    }
    return
}
function Read-RpmEvidence([string]$Label,[scriptblock]$Read) {
    try { & $Read } catch { Write-Warning "$Label - $($_.Exception.Message)" }
}
$ErrorActionPreference='Stop'
$data = @{Arch=$env:PROCESSOR_ARCHITECTURE}
$data.Build = Read-RpmEvidence 'WMI' { [int](Get-WmiObject Win32_OperatingSystem).BuildNumber }
$data.Release = Read-RpmEvidence '.NET' { [Microsoft.Win32.Registry]::GetValue('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full','Release',0) }
$data.Updates = @(Read-RpmEvidence 'QFE' { Get-WmiObject Win32_QuickFixEngineering | ForEach-Object { $_.HotFixID } })
$data.Tls = Read-RpmEvidence 'TLS' { [Microsoft.Win32.Registry]::GetValue('HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\SecurityProviders\SCHANNEL\Protocols\TLS 1.2\Client','Enabled',$null) }
$data.Roots = Read-RpmEvidence 'Certificati' { @(Get-ChildItem Cert:\LocalMachine\Root).Count -gt 0 }
$data.WUA = Read-RpmEvidence 'WUA' { Test-Path 'Registry::HKEY_CLASSES_ROOT\Microsoft.Update.Session\CLSID' }
$data.Scheduler = Read-RpmEvidence 'Pianificazione' { Test-Path 'Registry::HKEY_CLASSES_ROOT\Schedule.Service\CLSID' }
Get-RpmReadiness $data
