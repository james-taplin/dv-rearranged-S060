param([Parameter(Mandatory=$true)][string]$RuntimePath,[string]$ReusePlayerFrom='')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
$runtime=(Resolve-Path -LiteralPath $RuntimePath).Path
$managed=Join-Path $config.GamePath 'DerailValley_Data/Managed'
if(!$ReusePlayerFrom){$ReusePlayerFrom=Join-Path $repo 'build/independent-slip-0.4.5-indev/native-20261114-210338-960'}
$previous=(Resolve-Path -LiteralPath $ReusePlayerFrom).Path
$shell=Join-Path $previous 'player'
if(!(Test-Path -LiteralPath (Join-Path $shell 'IndependentSlipFixture.exe'))){throw 'Proven private player shell missing'}
$run=Join-Path $repo ('build/xvhtv/motion-player-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Force -Path $run | Out-Null
Copy-Item -LiteralPath $shell -Destination $run -Recurse
[IO.File]::WriteAllText((Join-Path $run 'managed-path.txt'),$managed)
$sources=Join-Path $PSScriptRoot 'MotionPlayer'
& $config.Dotnet build (Join-Path $sources 'Bootstrap.csproj') -c Release "-p:ManagedPath=$managed" "-p:BaseIntermediateOutputPath=$run/bootstrap-obj/" -o (Join-Path $run 'bootstrap-bin') --nologo *> (Join-Path $run 'bootstrap-build.log')
if($LASTEXITCODE -ne 0){throw "Motion bootstrap compile failed: $run"}
& $config.Dotnet build (Join-Path $sources 'NativeProbe.csproj') -c Release "-p:ManagedPath=$managed" "-p:BaseIntermediateOutputPath=$run/probe-obj/" -o (Join-Path $run 'probe-bin') --nologo *> (Join-Path $run 'probe-build.log')
if($LASTEXITCODE -ne 0){throw "Motion native probe compile failed: $run"}
Copy-Item -LiteralPath (Join-Path $run 'bootstrap-bin/S060.IndependentSlipBootstrap.dll') -Destination (Join-Path $run 'player/IndependentSlipFixture_Data/Managed/S060.IndependentSlipBootstrap.dll') -Force
$env:XVHTV_RUNTIME=$runtime
$process=Start-Process -FilePath (Join-Path $run 'player/IndependentSlipFixture.exe') -ArgumentList @('-batchmode','-nographics','-logFile',('"'+(Join-Path $run 'player.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "Private automatic-motion player PID $($process.Id): $run"
$deadline=[DateTime]::UtcNow.AddSeconds(60)
while(-not $process.WaitForExit(1000)){if([DateTime]::UtcNow -gt $deadline){throw "Motion player timed out: $run"}}
$path=Join-Path $run 'result.json'
if(!(Test-Path -LiteralPath $path)){throw "Motion player did not report: $run"}
$report=Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
if($process.ExitCode -ne 0 -or !$report.passed -or $report.runtimeSha256 -ne (Get-FileHash -LiteralPath $runtime).Hash){throw (Get-Content -LiteralPath $path -Raw)}
$receipt=[ordered]@{passed=$true;runtimeSha256=$report.runtimeSha256;checks=$report.checks;nativeMonoBehaviourFrames=$report.nativeMonoBehaviourFrames;sourceBasePlayer=$previous;result=$path;resultSha256=(Get-FileHash -LiteralPath $path).Hash;sources=@(Get-ChildItem -LiteralPath $sources -File | Get-FileHash | Select-Object Path,Hash);realGameLaunched=$false;installed=$false}
$receipt | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $run 'receipt.json') -Encoding utf8
Write-Output "Automatic XV HTV motion: $($report.checks) checks / $($report.nativeMonoBehaviourFrames) Unity LateUpdate frames. $path"
