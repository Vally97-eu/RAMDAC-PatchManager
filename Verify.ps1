#requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('0.6.0-alpha.1', '0.6.0-alpha.2', '0.6.0-alpha.3', '0.6.0-alpha.4')]
    [string]$Version,
    [switch]$Package
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($PSVersionTable.PSEdition -ne 'Desktop' -or ![Environment]::Is64BitProcess) {
    throw 'Usare powershell.exe di Windows a 64 bit.'
}
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
if ([Security.Principal.WindowsPrincipal]::new($identity).IsInRole('Administrator')) {
    throw 'Ripetere da una console senza privilegi elevati.'
}

$release = Join-Path $PSScriptRoot "Releases\$Version"
if ($Package -and (Test-Path -LiteralPath $release)) {
    throw "Consegna già presente in $release. Usare un altro clone per ripetere il confezionamento."
}
$run = Join-Path $PSScriptRoot ('Releases\test-' + [guid]::NewGuid().ToString('N').Substring(0,12))
$build = Join-Path $run 'Sorgenti'
$tests = Join-Path $run 'prove'
$temp = Join-Path $run 'tmp'
$exe = 'RAMDAC-PatchManager.exe'
$fileVersion = $Version.Replace('-alpha.', '.')
$profileName = 'Profilo-esempio.json'
$documents = @('GUIDA.html', 'COLLAUDO.txt', 'LEGGIMI.txt')
$extras = $documents + $profileName
if ($Version -eq '0.6.0-alpha.4') { $extras += 'Prerequisiti.ps1' }
$summary = Join-Path $tests 'esito.txt'

function Write-Result([string]$Message) {
    Add-Content -LiteralPath $summary -Value $Message -Encoding UTF8
    Write-Host $Message
}

function Invoke-Suite([string]$Label, [string]$Directory, [string]$Program, [string]$Arguments) {
    $out = Join-Path $tests "$Label.txt"
    $err = Join-Path $tests "$Label.err"
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $process = Start-Process -FilePath $Program -ArgumentList $Arguments -WorkingDirectory $Directory `
        -RedirectStandardOutput $out -RedirectStandardError $err -NoNewWindow -PassThru -Wait
    Write-Result "$Label - codice $($process.ExitCode), $($timer.ElapsedMilliseconds) ms"
    if ($process.ExitCode -ne 0) {
        Get-Content -LiteralPath $out, $err -Tail 10
        throw "$Label fallito. Consultare $out e $err."
    }
    $encoding = if ($Arguments -eq '/test') { 'Default' } else { 'UTF8' }
    $lines = Get-Content -LiteralPath $out -Encoding $encoding
    $count = @($lines -cmatch '^OK ').Count
    if (!$count -or $lines[-1] -cne "SUPERATI: $count") {
        throw "$Label senza riepilogo coerente in $out."
    }
    Write-Result "$Label - $count prove superate"
    return $count
}

function Assert-Metadata([string]$Path) {
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($Path)
    $assembly = [Reflection.AssemblyName]::GetAssemblyName($Path)
    Write-Result "$($assembly.Name) - $($info.ProductVersion), file $($info.FileVersion), assembly $($assembly.Version), $($assembly.ProcessorArchitecture)"
    if ($Version -in '0.6.0-alpha.3','0.6.0-alpha.4' -and ($info.ProductName -cne 'Ramdac Patch Manager' -or
        $info.FileDescription -cne 'Ramdac Patch Manager' -or $info.CompanyName -cne 'Ramdac')) {
        throw "Nome prodotto o società non conforme in $Path."
    }
    if ($info.ProductVersion -cne $Version -or $info.FileVersion -ne $fileVersion -or
        $assembly.Version.ToString() -ne $fileVersion -or $assembly.ProcessorArchitecture -ne 'Amd64') {
        throw "Metadati non conformi per $Path. Attesi $Version, $fileVersion e x64."
    }
}

function Assert-Sample([string]$Path) {
    # Stessi parser e validatore di ImportProfile, senza inizializzare il programma.
    $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($binary))
    $type = $assembly.GetType('Ramdac.Settings', $true)
    $read = $assembly.GetType('Ramdac.PM', $true).GetMethod('Read').MakeGenericMethod($type)
    $sample = $read.Invoke($null, @($Path))
    $sample.Validate()
    $fields = (Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json).PSObject.Properties.Name
    if (Compare-Object -ReferenceObject $type.GetFields().Name -DifferenceObject $fields -CaseSensitive) {
        throw "$profileName contiene campi mancanti o inattesi."
    }
    Write-Result "$profileName verificato con PM.Read e Settings.Validate"
}

function New-Delivery {
    $payload = Join-Path $run 'contenuto'
    $stage = Join-Path $run 'consegna'
    $unpacked = Join-Path $run 'Prova unità locale'
    $archive = Join-Path $stage "RAMDAC-PatchManager-$Version.zip"
    New-Item -ItemType Directory -Path $payload, $stage | Out-Null
    Copy-Item -LiteralPath $binary -Destination $payload
    foreach ($name in $extras) { Copy-Item -LiteralPath (Join-Path $run $name) -Destination $payload }
    [IO.Compression.ZipFile]::CreateFromDirectory($payload, $archive)
    $digest = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
    $checksum = Join-Path $stage 'SHA256.txt'
    "$digest  $([IO.Path]::GetFileName($archive))" | Set-Content -LiteralPath $checksum -Encoding ASCII

    [IO.Compression.ZipFile]::ExtractToDirectory($archive, $unpacked)
    $files = $extras + $exe
    if (Compare-Object $files (Get-ChildItem -LiteralPath $unpacked -Force).Name -CaseSensitive) {
        throw 'Elenco dei file estratti diverso da quello previsto.'
    }
    $manifest = Join-Path $stage 'MANIFEST.txt'
    "Ramdac Patch Manager (RPM) $Version", "Git $commit", '', 'SHA-256  File' | Set-Content -LiteralPath $manifest -Encoding ASCII
    foreach ($name in $files) {
        $hash = (Get-FileHash -LiteralPath (Join-Path $payload $name) -Algorithm SHA256).Hash
        if ((Get-FileHash -LiteralPath (Join-Path $unpacked $name) -Algorithm SHA256).Hash -ne $hash) {
            throw "Contenuto alterato dopo estrazione di $name."
        }
        "$hash  $name" | Add-Content -LiteralPath $manifest -Encoding ASCII
    }
    $extracted = Join-Path $unpacked $exe
    Assert-Metadata $extracted
    $result = Invoke-Suite 'Estratto' $unpacked $extracted '/test'
    if ($result -ne $count) { throw 'Numero di prove diverso dopo estrazione.' }
    $verified = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
    if ((Get-Content -LiteralPath $checksum -Raw).Trim() -cne "$verified  $([IO.Path]::GetFileName($archive))") {
        throw 'SHA-256 dello ZIP discordante.'
    }
    Write-Result "T10 - estrazione verificata in $unpacked, SHA-256 $verified"
    # Spostamento sullo stesso volume, fallisce anche se un altro processo ha appena consegnato.
    [IO.Directory]::Move($stage, $release)
    Write-Result "Consegna locale in $release"
}

New-Item -ItemType Directory -Path $tests, $temp | Out-Null
$previousTemp, $previousTmp = $env:TEMP, $env:TMP
try {
    $env:TEMP = $env:TMP = $temp
    $commit = git -C $PSScriptRoot rev-parse --verify HEAD
    if ($LASTEXITCODE -ne 0) { throw 'Revisione Git non disponibile.' }
    $compiler = Get-Item -LiteralPath "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    Write-Result "Verifica $Version - $run"
    Write-Result "HEAD $commit - Windows $([Environment]::OSVersion.Version), PowerShell $($PSVersionTable.PSVersion), csc $($compiler.VersionInfo.FileVersion)"

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    if ($Package) {
        $inputs = @('Sorgenti', 'Verify.ps1') + $extras
        $changes = git -C $PSScriptRoot status --porcelain -- @inputs
        if ($LASTEXITCODE -ne 0 -or $changes) { throw "Verificare lo stato Git e salvare le modifiche prima di confezionare. $changes" }
        $snapshot = Join-Path $run 'sorgenti.zip'
        git -C $PSScriptRoot archive --format=zip -o $snapshot $commit -- @inputs
        if ($LASTEXITCODE -ne 0) { throw "Esportazione Git di $commit fallita." }
        [IO.Compression.ZipFile]::ExtractToDirectory($snapshot, $run)
        Write-Result 'Verifica dei file tracciati nel commit.'
    } else {
        New-Item -ItemType Directory -Path $build | Out-Null
        Write-Result 'Verifica della copia di lavoro, comprese eventuali modifiche locali.'
        Copy-Item -Path "$PSScriptRoot\Sorgenti\*.cs", "$PSScriptRoot\Sorgenti\Build.ps1" -Destination $build
        foreach ($name in $extras) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $run }
    }
    if ($Version -eq '0.6.0-alpha.4') {
        & (Join-Path $run 'Prerequisiti.ps1') -Simulazione | ForEach-Object { Write-Result $_ }
    }
    foreach ($name in $documents) {
        if (!(Get-Content -LiteralPath (Join-Path $run $name) -Encoding UTF8 -Raw).Contains($Version)) {
            throw "$name non riporta la versione attesa $Version."
        }
    }

    $command = '-NoProfile -NonInteractive -Command "[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false); & .\Build.ps1"'
    $count = Invoke-Suite 'Build' $build "$PSHOME\powershell.exe" $command
    $binary = Join-Path $build $exe
    Assert-Metadata $binary
    Assert-Metadata (Join-Path $build 'TestRunner.exe')
    $guiCount = Invoke-Suite 'Grafico' $build $binary '/test'
    if ($guiCount -ne $count) { throw 'Il numero di prove dei due target non coincide.' }
    Assert-Sample (Join-Path $run $profileName)
    if ($Package) { New-Delivery }
} catch {
    Write-Result "ERRORE - $($_.Exception.Message)"
    throw
} finally {
    $env:TEMP, $env:TMP = $previousTemp, $previousTmp
}
