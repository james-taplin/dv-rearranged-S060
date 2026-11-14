param([string]$RuntimePath='')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
if(-not $RuntimePath){$RuntimePath=Join-Path $repo 'build/stage7/RearrangedS060.dll'}
$project=Join-Path $repo 'Meyer/UnityProject'
Copy-Item (Join-Path $PSScriptRoot 'DryopeAuthoring.cs') (Join-Path $project 'Assets/Editor') -Force
Copy-Item (Join-Path $repo 'Meyer/Authoring/CarChangerBodyworkAuthoring.cs') (Join-Path $project 'Assets/Editor') -Force
$out=Join-Path $repo ('build/dryope-0.4/authoring-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -Force | Out-Null
$env:DRYOPE_OUTPUT=$out
$env:DRYOPE_RUNTIME=$RuntimePath
$env:S060_NATIVE_PREVIEW='B:\GitHub repo\rearranged-s060-032-polish-20261113\source\build\qa\native-preview.json'
$env:MEYER_GEOMETRY=Join-Path $repo 'build/fairlie-0.4/meyer-integration/authored-geometry.json'
$p=Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod','DryopeAuthoring.Run','-logFile',('"'+(Join-Path $out 'unity.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "Dryope original machinery and Meyer repair export PID $($p.Id): $out"
while(-not $p.WaitForExit(1000)){}
$report=Join-Path $out 'authoring-validation.json'
if(-not(Test-Path $report)){throw "Authoring did not complete: $out"}
$r=Get-Content $report -Raw|ConvertFrom-Json
if(-not $r.passed -or $p.ExitCode -ne 0){throw (Get-Content $report -Raw)}
$stage=Join-Path $repo 'build/dryope-0.4/candidate/RearrangedS060'
$base=Join-Path $repo 'build/nexus-0.4.0-single/package/RearrangedS060'
New-Item -ItemType Directory -Path $stage -Force|Out-Null
Copy-Item (Join-Path $base '*') $stage -Recurse -Force
foreach($kind in @('Meyer','Dockside')){Copy-Item (Join-Path $PSScriptRoot ($kind+'.README.md')) (Join-Path $stage ('assets/'+$kind+'/README.md')) -Force}
foreach($pair in @(@('Dryope','dryope_machinery'),@('MeyerBodywork','meyer_bodywork'))){$target=Join-Path $stage ('assets/'+$pair[0]);New-Item -ItemType Directory -Path $target -Force|Out-Null;Copy-Item (Join-Path $out $pair[1]) $target -Force}
Copy-Item $RuntimePath $stage -Force
Copy-Item (Join-Path $repo 'Info.json') $stage -Force
Copy-Item $report (Join-Path $repo 'build/dryope-0.4/authoring-current.json') -Force
$out|Set-Content (Join-Path $repo 'build/dryope-0.4/authoring-path.txt')
Write-Output "Assets staged: $stage"
