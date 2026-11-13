param([string]$PrototypeRoot = 'B:\GitHub repo\rearranged-s060\build\car-changer-bodywork-prototype-20261113')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$receipt=Get-Content (Join-Path $PrototypeRoot 'candidate-receipt-uv2.json') -Raw | ConvertFrom-Json
$source=Join-Path $PrototypeRoot 'authoring-uv'
$report=Get-Content (Join-Path $source 'authoring-validation.json') -Raw | ConvertFrom-Json
$bundle=Join-Path $source 'meyer_bodywork'
$expected='AEE69B93B7D24B23B85306081B9E10966751F85C83AD3311D9A7DF1848EBD7D5'
if(-not $report.passed -or -not $report.nativeAssetsExcluded -or -not $report.deliberateUVsApplied -or
    $report.meshes -ne 5 -or $report.bundleSha256 -ne $expected -or $receipt.bodyworkBundleSha256 -ne $expected -or (Get-FileHash $bundle).Hash -ne $expected){throw 'Verified corrected Meyer UV2 asset required; do not import the first-pass prototype.'}
$out=Join-Path $repo 'build/fairlie-0.4/meyer-integration'
New-Item -ItemType Directory -Path $out -Force | Out-Null
foreach($name in @('meyer_bodywork','authoring-validation.json','authored-geometry.json','source-geometry.json','uv-correction-proof.json')){Copy-Item (Join-Path $source $name) $out -Force}
Copy-Item (Join-Path $PrototypeRoot 'native-audit-run6/car-changer-bodywork-validation.json') (Join-Path $out 'prior-native-validation.json') -Force
Write-Output 'Imported the unchanged corrected Meyer UV2 asset and its evidence; no runtime or installation changed.'
