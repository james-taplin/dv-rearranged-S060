param([string]$RuntimePath = '', [switch]$CarChangerOnly, [string]$StagePath = '')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'Build.Config.ps1')
$config=Get-S060BuildConfig
if(-not $RuntimePath){$RuntimePath=Join-Path $repo 'build\stage7\RearrangedS060.dll'}
$project=Join-Path $repo 'Meyer\UnityProject'
$output=Join-Path $repo ('build\fairlie-0.4\model-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $output -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FairlieNativeAudit.cs') -Destination (Join-Path $project 'Assets\Editor') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FairlieCarChangerAudit.cs') -Destination (Join-Path $project 'Assets\Editor') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FairlieRearCouplingAudit.cs') -Destination (Join-Path $project 'Assets\Editor') -Force
Copy-Item -LiteralPath (Join-Path $repo 'Meyer\Authoring\NativeCouplingPreview.cs') -Destination (Join-Path $project 'Assets\Editor') -Force
$env:S060_COUPLING_FIXTURE=Join-Path $repo 'build\qa\meyer-rear-coupling-native.json'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FairlieNativeFixture.cs') -Destination (Join-Path $project 'Assets\Editor') -Force
$env:FAIRLIE_OUTPUT=$output
$env:FAIRLIE_RUNTIME=(Resolve-Path -LiteralPath $RuntimePath).Path
$env:FAIRLIE_STAGE=if($StagePath){(Resolve-Path -LiteralPath $StagePath).Path}else{Join-Path $repo 'build/fairlie-0.4/car-changer-candidate/RearrangedS060'}
$env:S060_NATIVE_PREVIEW=Join-Path $repo 'build\qa\native-preview.json'
$env:FAIRLIE_NATIVE_DETAILS=Join-Path $repo 'build\qa\fairlie-native-details.json'
$env:FAIRLIE_NATIVE_COAL=Join-Path $repo 'build\qa\fairlie-native-coal.json'
$env:FAIRLIE_NATIVE_GEAR=Join-Path $repo 'build\qa\fairlie-native-gear.json'
if(-not $CarChangerOnly){
    & $config.Python -B (Join-Path $PSScriptRoot 'Prepare.NativeGear.py') --game $config.GamePath --output $env:FAIRLIE_NATIVE_GEAR *> (Join-Path $output 'native-gear-extraction.txt')
    if($LASTEXITCODE -ne 0){throw "Native Fairlie gear extraction failed: $output"}
}
if(-not(Test-Path -LiteralPath $env:FAIRLIE_NATIVE_DETAILS) -or -not(Test-Path -LiteralPath $env:FAIRLIE_NATIVE_COAL)){
    & $config.Python -B (Join-Path $PSScriptRoot 'Prepare.VisualFixtures.py') --game $config.GamePath --output $env:FAIRLIE_NATIVE_DETAILS --coal-output $env:FAIRLIE_NATIVE_COAL
    if($LASTEXITCODE -ne 0){throw 'Native Fairlie door fixture extraction failed.'}
}
$method=if($CarChangerOnly){'FairlieCarChangerAudit.RunOnly'}else{'FairlieNativeAudit.Run'}
$p=Start-Process -FilePath $config.Unity -ArgumentList @('-batchmode','-projectPath',('"'+$project+'"'),'-executeMethod',$method,'-logFile',('"'+(Join-Path $output 'unity.log')+'"')) -WindowStyle Hidden -PassThru
Write-Output "Fairlie offline model audit PID $($p.Id); $output"
while(-not $p.WaitForExit(1000)){}
$report=Join-Path $output $(if($CarChangerOnly){'car-changer-validation.json'}else{'fairlie-model-validation.json'})
if(-not(Test-Path -LiteralPath $report)){throw "Fairlie method did not finish; inspect $output\unity.log (exit $($p.ExitCode))."}
Get-Content -LiteralPath $report
if($p.ExitCode -ne 0){throw "Fairlie model audit failed; inspect $output"}
if(-not $CarChangerOnly){
    Copy-Item $report (Join-Path $repo 'build/fairlie-0.4/model-current.json') -Force
    Copy-Item (Join-Path $output 'car-changer-validation.json') (Join-Path $repo 'build/fairlie-0.4/car-changer-current.json') -Force
}
