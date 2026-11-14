param()
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
$out=Join-Path $repo 'build/dryope-0.4'
$sim=Get-ChildItem (Join-Path $repo 'RearrangedS060/obj/Release/net48/PublicizedAssemblies') -Recurse -Filter DV.Simulation.dll|Select-Object -First 1 -ExpandProperty FullName
$calibration=Join-Path $repo 'build/qa/stock-s060-engine-calibration.json'
$envelope=Join-Path $out 'traction-revised.json'
$log=Join-Path $out 'engine-revised.txt'
& $config.Dotnet run --project (Join-Path $repo 'tests/Articulated/Native.csproj') -c Release "-p:PublicizedSimulation=$sim" -- $calibration $envelope > $log
if($LASTEXITCODE -ne 0){throw "Native engine checks failed: $log"}
& $config.Dotnet run --project (Join-Path $repo 'tests/Functional/Functional.csproj') -p:ArticulatedTest=true > (Join-Path $out 'functional-revised.txt')
if($LASTEXITCODE -ne 0){throw 'Selection/save checks failed'}
$data=Get-Content $envelope -Raw|ConvertFrom-Json
$point=$data.envelope|Where-Object {$_.arrangement -eq 'Dryope' -and $_.speedKmh -eq 5 -and $_.boilerBarAbs -eq 16}
if($point.meanForceN -lt 145000 -or $point.meanForceN -gt 155000){throw 'Requested effort band missed'}
$sources=@('RearrangedS060/S060DryopeEngine.cs','RearrangedS060/S060EngineBank.cs','RearrangedS060/S060SteamCalibration.cs','RearrangedS060/S060Selection.cs','tests/Articulated/NativeProbe.cs','tests/Articulated/NativeSlipKernel.cs')
[ordered]@{
    passed=$true;runtimeSha256=(Get-FileHash (Join-Path $repo 'build/stage7/RearrangedS060.dll')).Hash
    sources=@($sources|ForEach-Object {Get-FileHash (Join-Path $repo $_)}|Select-Object Path,Hash)
    evidence=@((Get-FileHash $log),(Get-FileHash $envelope))|Select-Object Path,Hash
    meanForceAtFiveKphN=$point.meanForceN
    operatingCondition='Warm, 16 bar absolute, full regulator/cutoff; native dry/sanded grip budget'
    gameplay=$false
}|ConvertTo-Json -Depth 5|Set-Content (Join-Path $out 'performance-current.json') -Encoding utf8
Get-Content $log -Tail 1
Write-Output "Dryope warm reference at 5 km/h: $($point.meanForceN) N; native dry/sanded adhesion acceptance passed."
