param([string]$RuntimePath='',[switch]$SkipEngine)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
if(-not $RuntimePath){$RuntimePath=Join-Path $repo 'build/stage7/RearrangedS060.dll'}
$out=Join-Path $repo ('build/xvhtv/offline-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -Force|Out-Null
if(-not $SkipEngine){
    $sim=Get-ChildItem (Join-Path $repo 'RearrangedS060/obj/Release/net48/PublicizedAssemblies') -Recurse -Filter DV.Simulation.dll|Select-Object -First 1 -ExpandProperty FullName
    & $config.Dotnet run --project (Join-Path $repo 'tests/Articulated/Native.csproj') -c Release "-p:PublicizedSimulation=$sim" -- (Join-Path $repo 'build/qa/stock-s060-engine-calibration.json') (Join-Path $out 'engine-envelope.json') *> (Join-Path $out 'engine.txt')
    if($LASTEXITCODE -ne 0){throw "Native engine check failed: $out"}
    & $config.Dotnet run --project (Join-Path $repo 'tests/Functional/Functional.csproj') -p:ArticulatedTest=true *> (Join-Path $out 'selection.txt')
    if($LASTEXITCODE -ne 0){throw "Selection/save check failed: $out"}
}
$project=Join-Path $repo 'Meyer/UnityProject'
Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'XvHtv*Audit.cs' | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $project 'Assets/Editor') -Force }
$env:XVHTV_OUTPUT=$out
$env:XVHTV_RUNTIME=(Resolve-Path -LiteralPath $RuntimePath).Path
$env:S060_NATIVE_PREVIEW=Join-Path $repo 'build/qa/native-preview.json'
$env:XVHTV_PLANT=Join-Path $repo 'build/xvhtv/native-plant.json'
$env:XVHTV_PRESENTATION=Join-Path $repo 'build/xvhtv/native-presentation.json'
& $config.Python -B (Join-Path $PSScriptRoot 'Prepare.NativePresentation.py') --game $config.GamePath --output $env:XVHTV_PRESENTATION *> (Join-Path $out 'presentation-extraction.txt')
if($LASTEXITCODE -ne 0){throw 'Native S060 presentation fixture extraction failed'}
& $config.Python -B (Join-Path $PSScriptRoot 'Prepare.NativePlant.py') --game $config.GamePath --output $env:XVHTV_PLANT *> (Join-Path $out 'plant-extraction.txt')
if($LASTEXITCODE -ne 0){throw 'Native XV HTV boiler/firebox fixture extraction failed'}
& $config.Python -B (Join-Path $repo 'Meyer/tools/Prepare.OilCupFixtures.py') --game $config.GamePath --output (Split-Path -Parent $env:S060_NATIVE_PREVIEW) *> (Join-Path $out 'oilcup-extraction.txt')
if($LASTEXITCODE -ne 0){throw 'Native oil cup fixture extraction failed'}
$p=Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod','XvHtvNativeAudit.Run','-logFile',('"'+(Join-Path $out 'unity.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "XV HTV offline native/DVCC fixture PID $($p.Id): $out"
while(-not $p.WaitForExit(1000)){}
$report=Join-Path $out 'model-validation.json'
if(-not(Test-Path -LiteralPath $report)){throw "XV HTV Unity fixture did not finish: $out"}
$result=Get-Content $report -Raw|ConvertFrom-Json
if($p.ExitCode -ne 0 -or -not $result.passed){throw (Get-Content $report -Raw)}
Copy-Item $report (Join-Path $repo 'build/xvhtv/model-current.json') -Force
$out|Set-Content (Join-Path $repo 'build/xvhtv/offline-path.txt')
Write-Output "XV HTV model/DVCC: $($result.checks) checks, $($result.poses) poses. Evidence: $out"
