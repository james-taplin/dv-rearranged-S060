param([switch]$SkipRuntimeBuild,[string]$RuntimePath='')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
if(-not $SkipRuntimeBuild){ & (Join-Path $repo 'Build.Runtime.ps1') }
$meyer=Join-Path $repo 'build/fairlie-0.4/meyer-integration/meyer_bodywork'
if(-not(Test-Path $meyer)){ & (Join-Path $PSScriptRoot 'Import.MeyerCarChanger.ps1') }
if((Get-FileHash $meyer).Hash -ne 'AEE69B93B7D24B23B85306081B9E10966751F85C83AD3311D9A7DF1848EBD7D5'){throw 'Corrected Meyer UV2 bodywork required.'}
$project=Join-Path $repo 'Meyer/UnityProject'
$deps=Join-Path $project 'Assets/FairlieDependencies'
New-Item -ItemType Directory -Path $deps -Force | Out-Null
Copy-Item (Join-Path $config.GamePath 'Mods/DVCarChanger/CarChanger.Common.dll') $deps -Force
# The existing CCL SDK already supplies DVLangHelper.Data. Do not import a
# second assembly with that identity into the authoring project.
Copy-Item (Join-Path $config.GamePath 'DerailValley_Data/Managed/Newtonsoft.Json.dll') $deps -Force
Copy-Item (Join-Path $PSScriptRoot 'FairlieCarChangerAuthoring.cs') (Join-Path $project 'Assets/Editor') -Force
$out=Join-Path $repo ('build/fairlie-0.4/car-changer-authoring-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -Force | Out-Null
$env:FAIRLIE_CC_OUTPUT=$out
$env:FAIRLIE_RUNTIME=if($RuntimePath){(Resolve-Path -LiteralPath $RuntimePath).Path}else{Join-Path $repo 'build/stage7/RearrangedS060.dll'}
$p=Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod','FairlieCarChangerAuthoring.Run','-logFile',('"'+(Join-Path $out 'unity.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "Fairlie Car Changer authoring PID $($p.Id); $out"
while(-not $p.WaitForExit(1000)){}
$report=Join-Path $out 'authoring-validation.json'
if(-not(Test-Path $report)){throw "Authoring did not finish; inspect $out"}
$r=Get-Content $report -Raw | ConvertFrom-Json
if($p.ExitCode -ne 0 -or -not $r.passed){throw (Get-Content $report -Raw)}
$stage=Join-Path $repo 'build/fairlie-0.4/car-changer-candidate/RearrangedS060'
$assets=Join-Path $stage 'assets/Fairlie'
New-Item -ItemType Directory -Path $assets -Force | Out-Null
Copy-Item -LiteralPath $env:FAIRLIE_RUNTIME -Destination $stage -Force
Copy-Item (Join-Path $repo 'Info.json') $stage -Force
Copy-Item (Join-Path $out 'fairlie_bodywork') $assets -Force
$meyerTarget=Join-Path $stage 'assets/MeyerBodywork'
New-Item -ItemType Directory -Path $meyerTarget -Force | Out-Null
Copy-Item $meyer $meyerTarget -Force
Copy-Item $report (Join-Path $repo 'build/fairlie-0.4/car-changer-authoring-validation.json') -Force
Write-Output "Uninstalled Fairlie candidate staged: $stage"
