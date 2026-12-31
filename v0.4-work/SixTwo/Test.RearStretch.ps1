param([string]$RuntimePath = '', [switch]$ReuseFixture)
# Offline audit of the 0-6-2, 0-8-0 and 0-10-0 longer bunkers on exact installed
# S060 geometry. No game launch, installation or gameplay validation.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config = Get-S060BuildConfig
if (-not $RuntimePath) { $RuntimePath = Join-Path $repo 'build\stage7\RearrangedS060.dll' }
$runtime = (Resolve-Path -LiteralPath $RuntimePath).Path
$out = Join-Path $repo ('build\sixtwo\rear-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -Force | Out-Null
$fixture = Join-Path $repo 'build\sixtwo\bunker-native.json'
if (-not ($ReuseFixture -and (Test-Path -LiteralPath $fixture))) {
    & $config.Python -B (Join-Path $PSScriptRoot 'Prepare.BunkerFixture.py') --game $config.GamePath --output $fixture *> (Join-Path $out 'fixture-extraction.txt')
    if ($LASTEXITCODE -ne 0) { throw "Native bunker fixture extraction failed: $out" }
}
$project = Join-Path $repo 'Meyer\UnityProject'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'S060MotionReleaseAudit.cs') -Destination (Join-Path $project 'Assets\Editor') -Force
$env:S060_STRETCH_FIXTURE_OUTPUT = $out
$env:S060_STRETCH_FIXTURE = $fixture
$env:S060_EXHAUST_AUDIT_RUNTIME = $runtime
$env:S060_AUDIT_MANAGED = Join-Path $config.GamePath 'DerailValley_Data\Managed'
$env:S060_AUDIT_MODS = Join-Path $config.GamePath 'Mods'
$p = Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-nographics','-projectPath',('"'+$project+'"'),'-executeMethod','S060MotionReleaseAudit.RunBatch','-logFile',('"'+(Join-Path $out 'unity.log')+'"')) -WindowStyle Hidden -PassThru
if (-not $p.WaitForExit(540000)) { $p.Kill(); throw "Rear stretch audit timed out: $out" }
$report = Join-Path $out 'stretch-validation.json'
if ($p.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $report)) {
    $why = Join-Path $out 'error.txt'
    throw "Rear stretch audit failed: $out`n$(if (Test-Path $why) { (Get-Content $why -TotalCount 60) -join "`n" })"
}
$result = Get-Content $report -Raw | ConvertFrom-Json
if ($result.runtimeSha256 -ne (Get-FileHash $runtime).Hash) { throw 'Report/candidate mismatch.' }
Write-Output "Rear stretch: $($result.checks) checks passed. Evidence: $out"
