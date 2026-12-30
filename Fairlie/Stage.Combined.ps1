param([string]$BasePackage = 'B:\GitHub repo\rearranged-s060\build\nexus-0.3.1-cc-prototype.1-uv2-single')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$info=Get-Content (Join-Path $repo 'Info.json') -Raw | ConvertFrom-Json
$runtime=Join-Path $repo 'build/stage7/RearrangedS060.dll'
$hash=(Get-FileHash $runtime).Hash
$model=Get-Content (Join-Path $repo 'build/fairlie-0.4/model-current.json') -Raw | ConvertFrom-Json
$meyer=Get-Content (Join-Path $repo 'build/fairlie-0.4/meyer-car-changer-current.json') -Raw | ConvertFrom-Json
$fairlie=Join-Path $repo 'build/fairlie-0.4/car-changer-candidate/RearrangedS060/assets/Fairlie/fairlie_bodywork'
$author=Get-Content (Join-Path $repo 'build/fairlie-0.4/car-changer-authoring-validation.json') -Raw | ConvertFrom-Json
$baseReceipt=Get-Content (Join-Path $BasePackage 'nexus-package-receipt.json') -Raw | ConvertFrom-Json
if(-not $model.passed -or -not $meyer.passed -or $model.runtimeSha256 -ne $hash -or $meyer.runtimeSha256 -ne $hash){throw 'Both native/model suites must pass on the exact combined runtime.'}
if(-not $author.passed -or (Get-FileHash $fairlie).Hash -ne $author.bundleSha256){throw 'Fairlie bodywork export changed.'}
foreach($file in $baseReceipt.files){if((Get-FileHash -LiteralPath $file.Path).Hash -ne $file.Hash){throw 'Frozen source package changed.'}}
$base=Join-Path $BasePackage 'package/RearrangedS060'
$sourceMeyer=Join-Path $base 'assets/MeyerBodywork/meyer_bodywork'
if((Get-FileHash $sourceMeyer).Hash -ne $meyer.bundleSha256){throw 'Meyer package is not the exact native-tested UV2 asset.'}
$out=Join-Path $repo "build/nexus-$($info.Version)-single"
$stage=Join-Path $out 'package/RearrangedS060'
New-Item -ItemType Directory -Path $stage -Force | Out-Null
foreach($source in Get-ChildItem (Join-Path $base 'assets') -Recurse -File){
    $relative=$source.FullName.Substring($base.Length+1)
    $target=Join-Path $stage $relative
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
    Copy-Item -LiteralPath $source.FullName -Destination $target -Force
}
$targetFairlie=Join-Path $stage 'assets/Fairlie'
New-Item -ItemType Directory -Path $targetFairlie -Force | Out-Null
Copy-Item -LiteralPath $fairlie -Destination $targetFairlie -Force
foreach($name in @('Info.json','LICENSE','CREDITS.md')){Copy-Item (Join-Path $repo $name) $stage -Force}
Copy-Item $runtime $stage -Force
@'
Rearranged S060 0.4.0 — combined Car Changer development candidate

Includes the corrected Meyer UV2 bodywork and Double Fairlie presentation.
Requires separately installed DV Car Changer 1.5.4 and Language Helper,
Loco Mesh Splitter and Custom Car Loader. Dependency DLLs are not included.
One existing S060 mod identity; original driving physics and saves retained.
Fairlie rear boiler/backhead/firebox are decorative and inactive.
Offline validated; live DV acceptance remains James's. STAGED ONLY.
Do not install or publish without separate authorisation.
'@ | Set-Content (Join-Path $stage 'README.md') -Encoding utf8
@'
STAGED ONLY — NOT INSTALLED
This candidate replaces the existing RearrangedS060 entry when separately
authorised. Do not add a second S060 entry. All required authored bundles
are included; the external framework dependencies remain separate installs.
'@ | Set-Content (Join-Path $stage 'INSTALL.txt') -Encoding utf8
$files=@(Get-ChildItem $stage -Recurse -File)
if($files.Count -ne 13 -or @($files|Where-Object {$_.Extension -eq '.dll' -and $_.Name -ne 'RearrangedS060.dll'}).Count){throw 'Unexpected staged payload.'}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=Join-Path $out "RearrangedS060-$($info.Version)-CarChanger-staged.zip"
if(Test-Path -LiteralPath $archive){Remove-Item -LiteralPath $archive}
$zip=[IO.Compression.ZipFile]::Open($archive,[IO.Compression.ZipArchiveMode]::Create)
try{foreach($file in $files|Sort-Object FullName){$entry='RearrangedS060/'+$file.FullName.Substring($stage.Length+1).Replace('\','/');[void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$entry,[IO.Compression.CompressionLevel]::Optimal)}}finally{$zip.Dispose()}
[ordered]@{
    utc=[DateTime]::UtcNow.ToString('o');version=$info.Version;status='Combined development candidate staged only'
    runtimeSha256=$hash;meyerBodyworkSha256=$meyer.bundleSha256;fairlieBodyworkSha256=$author.bundleSha256
    basePackage=$BasePackage;basePackageReceiptSha256=(Get-FileHash (Join-Path $BasePackage 'nexus-package-receipt.json')).Hash
    nativeMeyerChecks=$meyer.checks;nativeFairlieModelChecks=$model.checks
    files=@($files|Get-FileHash|Select-Object Path,Hash);zip=Get-FileHash $archive|Select-Object Path,Hash
    installed=$false;published=$false;gameLaunched=$false
}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $out 'nexus-package-receipt.json') -Encoding utf8
Write-Output "Combined candidate staged only: $archive"
