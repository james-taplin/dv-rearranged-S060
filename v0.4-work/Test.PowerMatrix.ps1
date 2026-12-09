# Read-only power matrix (docs/POWER-MATRIX.md; S282 merge ledger C2).
# Extracts the installed stock S060 engine, then runs every arrangement through the
# production engine bank and unmodified B99 engines. Writes build/power-matrix/.
# Builds Build.Runtime.ps1 first so the publicized DV.Simulation.dll exists.
# Never installs, launches the game or changes runtime code.
$ErrorActionPreference = 'Stop'
$repo = $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1'); $config = Get-S060BuildConfig
& (Join-Path $repo 'Build.Runtime.ps1') | Out-Null
$managed = Join-Path $config.GamePath 'DerailValley_Data\Managed'
$simDll = Get-ChildItem (Join-Path $repo 'RearrangedS060\obj\Release\net48\PublicizedAssemblies') -Recurse -Filter DV.Simulation.dll | Select-Object -First 1 -ExpandProperty FullName
if (-not $simDll) { throw 'Publicized DV.Simulation.dll not found; Build.Runtime.ps1 did not produce it.' }
$out = Join-Path $repo 'build\power-matrix'; New-Item -ItemType Directory -Force -Path $out | Out-Null
$calibration = Join-Path $out 'stock-s060-engine-calibration.json'
& $config.Python -B (Join-Path $repo 'tests\Articulated\Prepare.NativeCalibration.py') --game $config.GamePath --output $calibration
if ($LASTEXITCODE -ne 0) { throw 'Native S060 calibration extraction failed.' }
$csv = Join-Path $out 'power-matrix.csv'
$log = & $config.Dotnet run --project (Join-Path $repo 'tests\Articulated\Native.csproj') -c Release "-p:PublicizedSimulation=$simDll" "-p:ManagedPath=$managed" -- $calibration --matrix $csv $repo 2>&1
if ($LASTEXITCODE -ne 0) { $log; throw 'Power matrix failed.' }
$log | Set-Content (Join-Path $out 'power-matrix.log') -Encoding utf8
$commit = (& git -C $repo rev-parse HEAD); $dirty = [bool](& git -C $repo status --porcelain -- RearrangedS060 tests)
"commit $commit`ndirtySource $dirty`ncalibrationSha256 $((Get-FileHash $calibration).Hash)`nwritten $([DateTime]::UtcNow.ToString('o'))" | Set-Content (Join-Path $out 'provenance.txt') -Encoding utf8
$log | Select-Object -Last 32
