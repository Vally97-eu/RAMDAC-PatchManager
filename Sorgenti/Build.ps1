# Compilare solo da una copia dei sorgenti verificata, senza privilegi elevati.
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$files=@('Core.cs','Defender.cs','WindowsOutcome.cs','DefenderTests.cs','ReviewAlpha4Tests.cs','OfferPolicy.cs','ServerPlatform.cs','OfferReader.cs','OfferTests.cs','CompatibilityTests.cs','HostPolicy.cs','HostTests.cs','PlanPolicy.cs','PlanTests.cs','InstallerPolicy.cs','InstallerProcess.cs','LegacyTests.cs','Causes04.cs','Validation.cs','Tests.cs','Profiles.cs','Storage.cs','Windows.cs','WindowsBatch.cs','WindowsTests.cs','Archive.cs','Sort03.cs','Apps03.cs','Advanced.cs','Tests04.cs','Guide03.cs','Network04.cs','Diagnostics.cs','Portable.cs','PortableTransfer.cs','PortableTests.cs','Planner.cs','Catalog.cs','CatalogPolicy.cs','CatalogTests.cs','Recovery03.cs','Jobs.cs','Interface.cs','Packages.cs','Archive04.cs','Check03.cs','Acronis.cs','Progress05.cs','Monitor05.cs','Hyper05.cs','Domain05.cs','Tests05.cs','Outcome.cs','OutcomeTests.cs','Closure.cs','ClosureTests.cs','Inventory06.cs','InventoryTests.cs','GuideView.cs','GuideSections.cs','GuideHome.cs','GuideState.cs','GuideFlow.cs','GuideTests.cs','Commands06.cs','Layout06.cs','LayoutTests.cs')
$refs=@('/r:System.DirectoryServices.dll','/r:System.Management.dll','/r:System.Web.Extensions.dll','/r:System.ServiceProcess.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll')
& $compiler /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /warnaserror+ /out:RAMDAC-PatchManager.exe @refs @files
if($LASTEXITCODE -ne 0){throw 'Compilazione fallita'}
& $compiler /nologo /codepage:65001 /target:exe /platform:x64 /optimize+ /warnaserror+ /out:TestRunner.exe @refs @files
if($LASTEXITCODE -ne 0){throw 'Compilazione test fallita'}
& .\TestRunner.exe /test
if($LASTEXITCODE -ne 0){throw 'Controlli falliti'}
