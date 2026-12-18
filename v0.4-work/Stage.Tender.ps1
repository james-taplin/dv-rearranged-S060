param([Parameter(Mandatory)][string]$ModRoot)
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'build/Tender'
$info = Get-Content (Join-Path $source 'Info.json') -Raw | ConvertFrom-Json
if ($info.Id -ne 'RearrangedS060_ShortTender' -or $info.Version -ne '1.0.0') {
    throw 'Expected the S060 Tender 1.0.0 export.'
}
$bundle = Join-Path $source 'ccl_bundle'
$hash = (Get-FileHash -LiteralPath $bundle).Hash
$relative = 'assets\Tender\ccl_bundle'
$target = Join-Path $ModRoot $relative
New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
Copy-Item -LiteralPath $bundle -Destination $target -Force
if ((Get-FileHash -LiteralPath $target).Hash -ne $hash) { throw 'Tender staging failed.' }
[ordered]@{relative=$relative;hash=$hash;kind=$info.Id}
