param([string]$RuntimePath = '')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
if(-not $RuntimePath){$RuntimePath=Join-Path $repo 'build\stage7\RearrangedS060.dll'}
$project=Join-Path $repo 'Meyer\UnityProject'
$output=Join-Path $repo ('build\fairlie-0.4\model-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $output -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FairlieNativeAudit.cs') -Destination (Join-Path $project 'Assets\Editor') -Force
$env:FAIRLIE_OUTPUT=$output
$env:FAIRLIE_RUNTIME=(Resolve-Path -LiteralPath $RuntimePath).Path
$env:S060_NATIVE_PREVIEW=Join-Path $repo 'build\qa\native-preview.json'
$env:FAIRLIE_NATIVE_DETAILS=Join-Path $repo 'build\qa\fairlie-native-details.json'
if(-not(Test-Path -LiteralPath $env:FAIRLIE_NATIVE_DETAILS)){
    & $config.Python -B (Join-Path $PSScriptRoot 'Prepare.VisualFixtures.py') --game $config.GamePath --output $env:FAIRLIE_NATIVE_DETAILS
    if($LASTEXITCODE -ne 0){throw 'Native Fairlie door fixture extraction failed.'}
}
$p=Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod','FairlieNativeAudit.Run','-logFile',('"'+(Join-Path $output 'unity.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "Fairlie offline model audit PID $($p.Id); $output"
while(-not $p.WaitForExit(1000)){}
$report=Join-Path $output 'fairlie-model-validation.json'
if(-not(Test-Path -LiteralPath $report)){throw "Fairlie method did not finish; inspect $output\unity.log (exit $($p.ExitCode))."}
Get-Content -LiteralPath $report
if($p.ExitCode -ne 0){throw "Fairlie model audit failed; inspect $output"}
