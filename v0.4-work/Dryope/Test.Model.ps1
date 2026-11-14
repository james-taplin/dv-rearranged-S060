param([switch]$PreviewOnly,[switch]$CrankOnly)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
$project=Join-Path $repo 'Meyer/UnityProject'
Copy-Item (Join-Path $PSScriptRoot 'DryopeNativeAudit.cs') (Join-Path $project 'Assets/Editor') -Force
Copy-Item (Join-Path $repo 'Meyer/Authoring/CarChangerBodyworkNativeAudit.cs') (Join-Path $project 'Assets/Editor') -Force
Copy-Item (Join-Path $repo 'Meyer/Authoring/SteamMeshContact.cs') (Join-Path $project 'Assets/Editor') -Force
$kind=if($CrankOnly){'crank-clearance-'}elseif($PreviewOnly){'motion-preview-'}else{'model-'}
$out=Join-Path $repo ('build/dryope-0.4/'+$kind+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -Force|Out-Null
$env:DRYOPE_OUTPUT=$out
$env:DRYOPE_RUNTIME=Join-Path $repo 'build/stage7/RearrangedS060.dll'
$env:DRYOPE_STAGE=Join-Path $repo 'build/dryope-0.4/candidate/RearrangedS060'
$env:S060_NATIVE_PREVIEW=Join-Path $repo 'build/qa/native-preview.json'
$env:DRYOPE_CRANK_ONLY=if($CrankOnly){'1'}else{'0'}
$method=if($PreviewOnly -or $CrankOnly){'DryopeNativeAudit.PreviewMotion'}else{'DryopeNativeAudit.Run'}
$p=Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod',$method,'-logFile',('"'+(Join-Path $out 'unity.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "Dryope native/model audit PID $($p.Id): $out"
while(-not $p.WaitForExit(1000)){}
if($CrankOnly){Get-Content (Join-Path $out 'crank-clearance.txt');if($p.ExitCode -ne 0){throw "Crank clearance failed: $out"};return}
if($PreviewOnly){if($p.ExitCode -ne 0 -or -not(Test-Path (Join-Path $out 'motion-preview.txt'))){throw "Motion preview failed: $out"};Write-Output $out;return}
$report=Join-Path $out 'dryope-validation.json'
if(-not(Test-Path $report)){throw "Native/model audit did not complete: $out"}
Get-Content $report
$r=Get-Content $report -Raw|ConvertFrom-Json
if(-not $r.passed -or $p.ExitCode -ne 0){throw "Native/model validation failed: $out"}
Copy-Item $report (Join-Path $repo 'build/dryope-0.4/model-current.json') -Force
