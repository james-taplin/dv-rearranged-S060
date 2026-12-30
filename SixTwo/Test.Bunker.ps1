param([string]$RuntimePath = '', [switch]$Baseline, [switch]$ReuseFixture)
# Offline 0-6-2 bunker audit on exact installed S060 geometry. Unity batchmode,
# one process. No game launch, installation or gameplay validation.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config = Get-S060BuildConfig
if (-not $RuntimePath) { $RuntimePath = Join-Path $repo 'build\stage7\RearrangedS060.dll' }
$runtime = (Resolve-Path -LiteralPath $RuntimePath).Path
$out = Join-Path $repo ('build\sixtwo\bunker-' + $(if ($Baseline) { 'baseline-' } else { '' }) + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -Force | Out-Null
$fixture = Join-Path $repo 'build\sixtwo\bunker-native.json'
if (-not ($ReuseFixture -and (Test-Path -LiteralPath $fixture))) {
& $config.Python -B (Join-Path $PSScriptRoot 'Prepare.BunkerFixture.py') --game $config.GamePath --output $fixture *> (Join-Path $out 'fixture-extraction.txt')
if ($LASTEXITCODE -ne 0) { throw "Native 0-6-2 bunker fixture extraction failed: $out" }
}
$project = Join-Path $repo 'Meyer\UnityProject'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'SixTwoBunkerAudit.cs') -Destination (Join-Path $project 'Assets\Editor') -Force
Copy-Item -LiteralPath (Join-Path $repo 'XvHtv\XvHtvExternalAudit.cs') -Destination (Join-Path $project 'Assets\Editor') -Force
$env:S060_SIXTWO_OUTPUT = $out
$env:S060_SIXTWO_RUNTIME = $runtime
$env:S060_SIXTWO_FIXTURE = $fixture
$env:S060_SIXTWO_BASELINE = if ($Baseline) { '1' } else { '0' }
$env:S060_AUDIT_MANAGED = Join-Path $config.GamePath 'DerailValley_Data\Managed'
$env:S060_AUDIT_MODS = Join-Path $config.GamePath 'Mods'
$hash = (Get-FileHash $runtime).Hash
$p = Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod','SixTwoBunkerAudit.RunBatch','-logFile',('"'+(Join-Path $out 'unity.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "0-6-2 bunker audit PID $($p.Id): $out"
if (-not $p.WaitForExit(900000)) { $p.Kill(); throw "0-6-2 bunker audit timed out: $out" }
$report = Join-Path $out 'sixtwo-bunker-validation.json'
if (-not (Test-Path -LiteralPath $report)) { throw "0-6-2 bunker audit did not finish: $out" }
$result = Get-Content $report -Raw | ConvertFrom-Json
if ($result.runtimeSha256 -ne $hash) { throw 'Report/candidate mismatch.' }
if ($Baseline) {
    if ($p.ExitCode -ne 0) { throw "Baseline core did not reproduce the missing bunker: $(Get-Content $report -Raw)" }
    Write-Output "Baseline core fails as expected: $($result.failures.Count) distinct failures of $($result.checks) checks. Evidence: $out"
} else {
    if ($p.ExitCode -ne 0 -or -not $result.passed) { throw (Get-Content $report -Raw) }
    Write-Output "0-6-2 bunker: $($result.checks) checks passed. Evidence: $out"
}
