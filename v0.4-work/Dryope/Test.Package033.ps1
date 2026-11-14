param([Parameter(Mandatory)][string]$PackageRoot)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
$out=[IO.Path]::GetFullPath($PackageRoot)
$proof=Get-ChildItem $out -Directory -Filter 'umm-proof-*'|Where-Object {Test-Path (Join-Path $_.FullName 'native-umm-validation.json')}|Sort-Object Name -Descending|Select-Object -First 1
$native=Get-Content (Join-Path $proof.FullName 'native-umm-validation.json') -Raw|ConvertFrom-Json
if(-not $native.passed -or $native.packageReceiptSha256 -ne (Get-FileHash (Join-Path $out 'nexus-package-receipt.json')).Hash){throw 'Exact UMM-extracted package required'}
$project=Join-Path $repo 'Meyer/UnityProject'
Copy-Item (Join-Path $repo 'Meyer/Authoring/CombinedPackageAudit.cs') (Join-Path $project 'Assets/Editor') -Force
$env:S060_COMBINED_PACKAGE=$native.installedFixture
$env:S060_COMBINED_REPORT=Join-Path $out 'combined-bundle-validation.json'
$p=Start-Process $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod','CombinedPackageAudit.RunBatch','-logFile',('"'+(Join-Path $out 'bundle-import.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "Reopening actual UMM-extracted bundles, PID $($p.Id)"
$deadline=[DateTime]::UtcNow.AddMinutes(5)
while(-not $p.WaitForExit(1000)){if([DateTime]::UtcNow -gt $deadline){$p.Kill();throw 'Package fixture timeout'}}
if($p.ExitCode -ne 0 -or -not(Test-Path $env:S060_COMBINED_REPORT)){throw 'Extracted bundle check failed'}
$report=Get-Content $env:S060_COMBINED_REPORT -Raw|ConvertFrom-Json
if(-not $report.passed){throw 'Extracted bundle check failed'}
Write-Output "$($report.checks) extracted-bundle checks passed"
