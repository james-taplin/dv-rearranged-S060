param([string]$ResumeFrom='', [switch]$Focused040)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$ShayBundle=Join-Path $repo 'build/dryope-0.4/candidate/RearrangedS060/assets/Shay/shay_running_gear'
$DocksideBundle=Join-Path $repo 'build/dryope-0.4/candidate/RearrangedS060/assets/Dockside/ccl_bundle'
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
$project=Join-Path $repo 'Meyer\UnityProject'
$runtime=Join-Path $repo 'build\stage7\RearrangedS060.dll'
$hash=(Get-FileHash $runtime).Hash
$output=Join-Path $repo ('build\integration-0.3.3\presentation-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
foreach($entry in @(
    'Meyer\Authoring\FourCoupledAirEquipmentAudit.cs',
    'Meyer\Authoring\GearedPolishNativeAudit.cs',
    'Shay\Authoring\ShayExhaustNativeAudit.cs')) {
    Copy-Item -LiteralPath (Join-Path $repo $entry) -Destination (Join-Path $project 'Assets\Editor') -Force
}
$env:S060_AUDIT_MANAGED=Join-Path $config.GamePath 'DerailValley_Data\Managed'
$env:S060_AUDIT_MODS=Join-Path $config.GamePath 'Mods'
$env:S060_EXHAUST_AUDIT_RUNTIME=$runtime
$env:S060_SHAY_EXHAUST_BUNDLE=(Resolve-Path -LiteralPath $ShayBundle).Path
$env:S060_DOCKSIDE_AUDIT_BUNDLE=(Resolve-Path -LiteralPath $DocksideBundle).Path
$env:S060_NATIVE_PREVIEW='B:\GitHub repo\rearranged-s060-032-polish-20261113\source\build\qa\native-preview.json'
$env:S060_CONVENTIONAL_NATIVE='B:\GitHub repo\rearranged-s060-032-polish-20261113\source\build\qa\conventional-native.json'
$retained040=$null
if($Focused040){
    $source='B:\GitHub repo\rearranged-s060-032-polish-20261113\source'
    foreach($name in @('S060FourCoupled.cs','S060CouplingRods.cs','S060DriverScale.cs')){
        $a=[IO.File]::ReadAllText((Join-Path $repo ('RearrangedS060/'+$name))).Replace("`r`n","`n")
        $b=[IO.File]::ReadAllText((Join-Path $source ('RearrangedS060/'+$name))).Replace("`r`n","`n")
        if($a -cne $b){throw 'Cannot reuse wheel/rod sweep after geometry source changes'}
    }
    $builders=@($repo,$source)|ForEach-Object {$t=[IO.File]::ReadAllText((Join-Path $_ 'RearrangedS060/S060MeyerBodywork.cs')).Replace("`r`n","`n");$start=$t.IndexOf('internal sealed class Builder');$t.Substring($start,$t.IndexOf('#if B99_S060_ARTICULATED',$start)-$start).Trim()}
    if($builders[0] -cne $builders[1]){throw 'Shared geometry builder changed'}
    $path=Join-Path $source 'build/integration-0.3.3/presentation-20261114-002942/040-air/validation.json'
    $prior=Get-Content $path -Raw|ConvertFrom-Json
    if(-not $prior.passed -or -not $prior.nativeWheelAndRodFit -or $prior.runtimeSha256 -ne '58021510E7E4C5529E6A3C3B4FB7762A752E5F4D8CA5FA16784F5BBC06437699'){throw 'Verified original full sweep required'}
    $retained040=@{path=$path;hash=(Get-FileHash $path).Hash;runtimeSha256=$prior.runtimeSha256;checks=$prior.checks;reason='Unchanged geometry; current DLL separately tests presentation/restoration at all three scales'}
}
$env:S060_040_PRESENTATION_ONLY=if($Focused040){'1'}else{$null}
$reports=@()
foreach($entry in @(
    @{name='shay-audio';method='ShayExhaustNativeAudit.RunBatch';env='S060_SHAY_EXHAUST_OUTPUT';report='shay-exhaust-validation.json'},
    @{name='040-air';method='FourCoupledAirEquipmentAudit.RunBatch';env='S060_CONVENTIONAL_OUTPUT';report='validation.json'},
    @{name='franklin';method='GearedPolishNativeAudit.RunBatch';env='S060_GEARED_POLISH_OUTPUT';report='geared-polish-validation.json'})) {
    if($ResumeFrom){
        $path=Join-Path $ResumeFrom ($entry.name+'/'+$entry.report)
        if(Test-Path $path){
            $report=Get-Content $path -Raw|ConvertFrom-Json
            if(-not $report.passed -or $report.runtimeSha256 -ne $hash){throw 'Cannot reuse different-runtime/failed evidence'}
            $reports+=@{name=$entry.name;path=$path;hash=(Get-FileHash $path).Hash;checks=$report.checks}
            continue
        }
    }
    $folder=Join-Path $output $entry.name
    New-Item -ItemType Directory -Path $folder -Force | Out-Null
    [Environment]::SetEnvironmentVariable($entry.env,$folder,'Process')
    $process=Start-Process $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod',$entry.method,'-logFile',('"'+(Join-Path $folder 'unity.log')+'"')) -WindowStyle Hidden -PassThru
    Write-Output "Testing $($entry.name): $folder"
    if(-not $process.WaitForExit(300000)) {$process.Kill();throw "Fixture timeout: $folder"}
    $path=Join-Path $folder $entry.report
    if($process.ExitCode -ne 0 -or -not(Test-Path $path)) {throw "Fixture failed: $folder"}
    $report=Get-Content $path -Raw|ConvertFrom-Json
    if(-not $report.passed -or $report.runtimeSha256 -ne $hash -or (Get-FileHash $runtime).Hash -ne $hash) {throw 'Failed or mismatched presentation evidence.'}
    $reports+=@{name=$entry.name;path=$path;hash=(Get-FileHash $path).Hash;checks=$report.checks}
    Write-Output "$($entry.name): $($report.checks) passed"
}
@{passed=$true;runtimeSha256=$hash;reports=$reports;retained040Geometry=$retained040;gameplayValidated=$false;audiblePlaybackValidated=$false} | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $output 'validation.json') -Encoding utf8

Copy-Item (Join-Path $output 'validation.json') (Join-Path $repo 'build/dryope-0.4/merge033-current.json') -Force

