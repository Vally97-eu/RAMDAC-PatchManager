# Compilare solo da una copia dei sorgenti verificata, senza privilegi elevati.
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$files=@('Core.cs','Windows.cs','Packages.cs','Jobs.cs','Interface.cs','Archive.cs','Tests.cs','Storage.cs','Diagnostics.cs','Acronis.cs','Profiles.cs','Planner.cs','Advanced.cs','Catalog.cs','Validation.cs','Recovery03.cs','Guide03.cs','Apps03.cs','Sort03.cs','Check03.cs')
$refs=@('/r:System.Management.dll','/r:System.Web.Extensions.dll','/r:System.ServiceProcess.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll')
& $compiler /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /warnaserror+ /out:RAMDAC-PatchManager.exe @refs @files
if($LASTEXITCODE -ne 0){throw 'Compilazione fallita'}
& $compiler /nologo /codepage:65001 /target:exe /platform:x64 /optimize+ /warnaserror+ /out:TestRunner.exe @refs @files
if($LASTEXITCODE -ne 0){throw 'Compilazione test fallita'}
& .\TestRunner.exe /test
if($LASTEXITCODE -ne 0){throw 'Controlli falliti'}
