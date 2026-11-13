param([string]$RuntimePath = '')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
if(-not $RuntimePath){$RuntimePath=Join-Path $repo 'build/stage7/RearrangedS060.dll'}
$project=Join-Path $repo 'Meyer/UnityProject'
$out=Join-Path $repo ('build/fairlie-0.4/meyer-native-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -Force | Out-Null
Copy-Item (Join-Path $repo 'Meyer/Authoring/CarChangerBodyworkNativeAudit.cs') (Join-Path $project 'Assets/Editor') -Force
$env:S060_CC_AUDIT_OUTPUT=$out
$env:S060_CC_AUDIT_RUNTIME=(Resolve-Path $RuntimePath).Path
$env:S060_CC_AUDIT_MOD_PATH=Join-Path $repo 'build/fairlie-0.4/car-changer-candidate/RearrangedS060'
$env:S060_CC_BASELINE_GEOMETRY=Join-Path $repo 'build/fairlie-0.4/meyer-integration/source-geometry.json'
$env:S060_CC_AUTHORED_GEOMETRY=Join-Path $repo 'build/fairlie-0.4/meyer-integration/authored-geometry.json'
$env:S060_AUDIT_MANAGED=Join-Path $config.GamePath 'DerailValley_Data/Managed'
$env:S060_CC_MOD_DIRECTORY=Join-Path $config.GamePath 'Mods/DVCarChanger'
$env:S060_NATIVE_PREVIEW=Join-Path $repo 'build/qa/native-preview.json'
$p=Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod','CarChangerBodyworkNativeAudit.RunBatch','-logFile',('"'+(Join-Path $out 'unity.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "Combined-runtime Meyer CC audit PID $($p.Id); $out"
while(-not $p.WaitForExit(1000)){}
$report=Join-Path $out 'car-changer-bodywork-validation.json'
if(-not(Test-Path $report)){throw "Meyer CC audit did not complete; inspect $out"}
Get-Content $report
if($p.ExitCode -ne 0){throw "Meyer CC audit failed; inspect $out"}
Copy-Item $report (Join-Path $repo 'build/fairlie-0.4/meyer-car-changer-current.json') -Force
