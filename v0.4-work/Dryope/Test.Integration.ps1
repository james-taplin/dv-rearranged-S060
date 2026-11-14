param([string]$ResumeFrom='')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
$project=Join-Path $repo 'Meyer/UnityProject'
$stage=Join-Path $repo 'build/dryope-0.4/candidate/RearrangedS060'
$runtime=Join-Path $repo 'build/stage7/RearrangedS060.dll'
$author=(Get-Content (Join-Path $repo 'build/dryope-0.4/authoring-path.txt') -Raw).Trim()
$out=Join-Path $repo ('build/dryope-0.4/integration-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -Force|Out-Null
foreach($name in @('CarChangerBodyworkNativeAudit.cs','MeyerRearCouplingNativeAudit.cs','MeyerSmoothSteamAudit.cs','MeyerRearUnderframeAudit.cs','SteamMeshContact.cs','SteamNativePreview.cs')){Copy-Item (Join-Path $repo ('Meyer/Authoring/'+$name)) (Join-Path $project 'Assets/Editor') -Force}
foreach($helper in @('S060MeyerExhaustPipe.cs','S060MeyerGearMounts.cs')){Copy-Item (Join-Path $repo ('RearrangedS060/'+$helper)) (Join-Path $project 'Assets/Editor') -Force}
Copy-Item (Join-Path $repo 'Fairlie/FairlieNativeAudit.cs') (Join-Path $project 'Assets/Editor') -Force
Copy-Item (Join-Path $repo 'Fairlie/FairlieCarChangerAudit.cs') (Join-Path $project 'Assets/Editor') -Force
$env:S060_CC_AUDIT_RUNTIME=$runtime
$env:S060_CC_AUDIT_MOD_PATH=$stage
$env:S060_CC_BASELINE_GEOMETRY=Join-Path $author 'source-geometry.json'
$env:S060_CC_GEOMETRY_RUNTIME_SHA=(Get-Content (Join-Path $author 'source-geometry.json') -Raw|ConvertFrom-Json).runtimeSha256
$env:S060_CC_AUTHORED_GEOMETRY=Join-Path $author 'authored-geometry.json'
$env:S060_AUDIT_MANAGED=Join-Path $config.GamePath 'DerailValley_Data/Managed'
$env:S060_AUDIT_MODS=Join-Path $config.GamePath 'Mods'
$env:S060_CC_MOD_DIRECTORY=Join-Path $config.GamePath 'Mods/DVCarChanger'
$env:S060_NATIVE_PREVIEW='B:\GitHub repo\rearranged-s060-032-polish-20261113\source\build\qa\native-preview.json'
$env:S060_EXHAUST_AUDIT_RUNTIME=$runtime
$env:S060_COUPLING_FIXTURE=Join-Path $repo 'build/qa/meyer-rear-coupling-native.json'
$env:S060_DETAIL_NATIVE=Join-Path $repo 'build/qa/meyer-running-gear-native.json'
$env:S060_COUPLING_BASELINE='0'
$env:S060_MEYER_AUDIT_BUNDLE=Join-Path $stage 'assets/Meyer/ccl_bundle'
$env:S060_DOCKSIDE_AUDIT_BUNDLE=Join-Path $stage 'assets/Dockside/ccl_bundle'
$env:FAIRLIE_RUNTIME=$runtime
$env:FAIRLIE_STAGE=$stage
$env:FAIRLIE_NATIVE_DETAILS=Join-Path $repo 'build/qa/fairlie-native-details.json'
$env:S060_PIPE_FITTING_SOURCE=$null
$reports=@()
foreach($entry in @(
    @{name='meyer-cc';method='CarChangerBodyworkNativeAudit.RunBatch';env='S060_CC_AUDIT_OUTPUT';report='car-changer-bodywork-validation.json'},
    @{name='meyer-chain';method='MeyerRearCouplingNativeAudit.RunBatch';env='S060_COUPLING_OUTPUT';report='rear-coupling-validation.json'},
    @{name='meyer-pipe-frame';method='MeyerSmoothSteamAudit.RunBatch';env='S060_SMOOTH_STEAM_OUTPUT';report='smooth-steam-validation.json'},
    @{name='fairlie';method='FairlieNativeAudit.Run';env='FAIRLIE_OUTPUT';report='fairlie-model-validation.json'}
)){
    if($ResumeFrom -and $entry.name -in @('meyer-cc','meyer-chain')){
        $path=Join-Path $ResumeFrom ($entry.name+'/'+$entry.report)
        $r=Get-Content $path -Raw|ConvertFrom-Json
        if(-not $r.passed -or $r.runtimeSha256 -ne (Get-FileHash $runtime).Hash){throw 'Cannot reuse a failed or different-runtime result'}
        $reports+=@{name=$entry.name;path=$path;sha256=(Get-FileHash $path).Hash;checks=$r.checks}
        continue
    }
    $folder=Join-Path $out $entry.name;New-Item -ItemType Directory -Path $folder -Force|Out-Null
    [Environment]::SetEnvironmentVariable($entry.env,$folder,'Process')
    $p=Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod',$entry.method,'-logFile',('"'+(Join-Path $folder 'unity.log')+'"')) -WindowStyle Hidden -PassThru
    Write-Output "Checking $($entry.name), PID $($p.Id): $folder"
    $minutes=if($entry.name -eq 'meyer-pipe-frame'){10}else{5}
    $deadline=[DateTime]::UtcNow.AddMinutes($minutes)
    while(-not $p.WaitForExit(1000)){if([DateTime]::UtcNow -gt $deadline){$p.Kill();throw "Offline fixture exceeded $minutes-minute bound: $folder"}}
    $path=Join-Path $folder $entry.report
    if(-not(Test-Path $path)){throw "Fixture did not complete: $folder"}
    $r=Get-Content $path -Raw|ConvertFrom-Json
    if(-not $r.passed -or $p.ExitCode -ne 0){throw "Fixture failed: $folder"}
    if($r.runtimeSha256 -and $r.runtimeSha256 -ne (Get-FileHash $runtime).Hash){throw 'Fixture/runtime mismatch'}
    $reports+=@{name=$entry.name;path=$path;sha256=(Get-FileHash $path).Hash;checks=$r.checks}
    Write-Output "$($entry.name): $($r.checks) passed"
}
@{passed=$true;runtimeSha256=(Get-FileHash $runtime).Hash;reports=$reports}|ConvertTo-Json -Depth 5|Set-Content (Join-Path $out 'integration-validation.json') -Encoding utf8
Copy-Item (Join-Path $out 'integration-validation.json') (Join-Path $repo 'build/dryope-0.4/integration-current.json') -Force
