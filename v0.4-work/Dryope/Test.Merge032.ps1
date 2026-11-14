param()
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
$project=Join-Path $repo 'Meyer/UnityProject'
$out=Join-Path $repo ('build/dryope-0.4/merge032-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -Force|Out-Null
Copy-Item (Join-Path $repo 'Meyer/Authoring/ConventionalNativeAudit.cs') (Join-Path $project 'Assets/Editor') -Force
$stage=Join-Path $repo 'build/dryope-0.4/candidate/RearrangedS060'
$env:S060_EXHAUST_AUDIT_RUNTIME=Join-Path $stage 'RearrangedS060.dll'
$env:S060_AUDIT_MANAGED=Join-Path $config.GamePath 'DerailValley_Data/Managed'
$env:S060_AUDIT_MODS=Join-Path $config.GamePath 'Mods'
$env:S060_NATIVE_PREVIEW='B:\GitHub repo\rearranged-s060-032-polish-20261113\source\build\qa\native-preview.json'
$env:S060_CONVENTIONAL_NATIVE='B:\GitHub repo\rearranged-s060-032-polish-20261113\source\build\qa\conventional-native.json'
$env:S060_SHAY_AUDIT_BUNDLE=Join-Path $stage 'assets/Shay/shay_running_gear'
# Meyer DVCC/paint/articulation is covered by Test.Integration.ps1. This
# proven conventional fixture covers the other 0.3.2 changes only.
$env:S060_MEYER_AUDIT_BUNDLE=$null
$env:S060_ONLY_SHAY=$null
$env:S060_SHAY_PREVIEW_ONLY=$null
$env:S060_CONVENTIONAL_OUTPUT=$out
$p=Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod','ConventionalNativeAudit.RunBatch','-logFile',('"'+(Join-Path $out 'unity.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "Checking conventional/Shay geometry and fixed valve gear, PID $($p.Id): $out"
$deadline=[DateTime]::UtcNow.AddMinutes(5)
while(-not $p.WaitForExit(1000)){if([DateTime]::UtcNow -gt $deadline){$p.Kill();throw 'Bounded 0.3.2 fixture timed out'}}
$path=Join-Path $out 'conventional-validation.json'
if(-not(Test-Path $path)){throw "0.3.2 fixture did not complete: $out"}
$r=Get-Content $path -Raw|ConvertFrom-Json
if(-not $r.passed -or $p.ExitCode -ne 0 -or $r.runtimeSha256 -ne (Get-FileHash $env:S060_EXHAUST_AUDIT_RUNTIME).Hash){throw "0.3.2 fixture failed: $out"}
@{passed=$true;runtimeSha256=$r.runtimeSha256;checks=$r.checks;path=$path;sha256=(Get-FileHash $path).Hash}|ConvertTo-Json|Set-Content (Join-Path $repo 'build/dryope-0.4/merge032-current.json')
Write-Output "Conventional/Shay regression fixture: $($r.checks) checks passed"

