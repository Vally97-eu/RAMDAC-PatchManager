# Compilare solo da una copia dei sorgenti verificata, senza privilegi elevati.
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$files=@('Core.cs','Windows.cs','Packages.cs','Jobs.cs','Interface.cs','Archive.cs','Tests.cs','Storage.cs','Diagnostics.cs','Acronis.cs','Profiles.cs','Planner.cs','Advanced.cs','Catalog.cs','Validation.cs')
$refs=@('/r:System.Management.dll','/r:System.Web.Extensions.dll','/r:System.ServiceProcess.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll')
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /warnaserror+ /out:RAMDAC-PatchManager.exe @refs @files
if($LASTEXITCODE -ne 0){throw 'Compilazione fallita'}
& $compiler /nologo /target:exe /platform:x64 /optimize+ /warnaserror+ /out:TestRunner.exe @refs @files
if($LASTEXITCODE -ne 0){throw 'Compilazione test fallita'}
& .\TestRunner.exe /test
if($LASTEXITCODE -ne 0){throw 'Controlli falliti'}
