param([string]$Version = '', [switch]$StagedOnly)
$ErrorActionPreference = 'Stop'
$repo = $PSScriptRoot
if (-not $Version) { $Version = (Get-Content (Join-Path $repo 'Info.json') -Raw | ConvertFrom-Json).Version }
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid version.' }
if (-not (Get-Content (Join-Path $repo 'docs\nexus\CORE_README.txt') -Raw).Contains(" $Version ")) { throw 'Release documents must match the package version.' }
$tested = Join-Path $repo "build\articulated-$Version"
$receiptPath = Join-Path $tested 'package-receipt.json'
$receipt = Get-Content $receiptPath -Raw | ConvertFrom-Json
$native = Get-Content $receipt.runtimeReceipt -Raw | ConvertFrom-Json
if ($native.runtimeVersion -ne $Version -or -not $native.nativeRuntimeChecks.passed) { throw 'Missing tested runtime receipt.' }
foreach ($file in $receipt.files) {
    if ((Get-FileHash -LiteralPath $file.Path).Hash -ne $file.Hash) { throw "Tested package changed: $($file.Path)" }
}
foreach ($report in $native.nativeRuntimeChecks.reports) {
    if ((Get-FileHash -LiteralPath $report.path).Hash -ne $report.hash) { throw 'Native evidence changed.' }
}
$runtimeEntry = @($receipt.files | Where-Object { [IO.Path]::GetFileName($_.Path) -eq 'RearrangedS060.dll' })
if ($runtimeEntry.Count -ne 1 -or $runtimeEntry[0].Hash -ne $native.nativeRuntimeChecks.runtimeSha256) { throw 'Runtime/native evidence mismatch.' }
$out = Join-Path $repo "build\nexus-$Version-single"
$package = Join-Path $out 'package'
$stage = Join-Path $package 'RearrangedS060'
New-Item -ItemType Directory -Path $stage -Force | Out-Null
$info = Get-Content (Join-Path $repo 'Info.json') -Raw | ConvertFrom-Json
$oldInfo = Get-Content (Join-Path $tested 'package\RearrangedS060\Info.json') -Raw | ConvertFrom-Json
if ($info.Id -ne 'RearrangedS060' -or $info.Version -ne $Version -or $info.EntryMethod -ne $oldInfo.EntryMethod -or
    $info.Requirements -notcontains 'DVCustomCarLoader' -or $info.Requirements -notcontains 'LocoMeshSplitter' -or $info.Requirements -notcontains 'DVCarChanger') { throw 'Invalid combined-mod metadata.' }
Copy-Item -LiteralPath $runtimeEntry[0].Path -Destination $stage -Force
foreach ($name in @('Info.json','LICENSE','CREDITS.md')) { Copy-Item -LiteralPath (Join-Path $repo $name) -Destination $stage -Force }
Copy-Item -LiteralPath (Join-Path $repo 'docs\nexus\CORE_README.txt') -Destination (Join-Path $stage 'README.md') -Force
foreach ($name in @('INSTALL.txt','CHANGELOG.txt')) { Copy-Item -LiteralPath (Join-Path $repo "docs\nexus\$name") -Destination $stage -Force }
$assets = @(
    @{ id='RS060_Meyer_0440'; directory='Meyer'; version='0.7.0' },
    @{ id='RS060_Franklin_Dockside_0440'; directory='Dockside'; version='0.8.1' }
)
$payload = @([ordered]@{ relative='RearrangedS060.dll'; hash=$runtimeEntry[0].Hash; kind='runtime' })
foreach ($asset in $assets) {
    $source = Join-Path $tested "package\$($asset.id)"
    $assetInfo = Get-Content (Join-Path $source 'Info.json') -Raw | ConvertFrom-Json
    if ($assetInfo.Id -ne $asset.id -or $assetInfo.Version -ne $asset.version) { throw 'Wrong asset identity/version.' }
    $target = Join-Path $stage "assets\$($asset.directory)"
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $source 'ccl_bundle') -Destination $target -Force
    $payload += [ordered]@{ relative="assets\$($asset.directory)\ccl_bundle"; hash=(Get-FileHash (Join-Path $source 'ccl_bundle')).Hash; kind=$asset.id }
}
$conventional = Get-Content ($native.nativeRuntimeChecks.reports | Where-Object name -eq 'conventional').path -Raw | ConvertFrom-Json
if (-not $conventional.shayNativeWheelReuse) { throw 'Missing native Shay geometry validation.' }
$shay = @(Get-ChildItem (Join-Path $repo 'build\shay') -Directory -Filter 'bundle-*' | Where-Object {
    $path=Join-Path $_.FullName 'shay_running_gear'
    (Test-Path (Join-Path $_.FullName 'bundle-receipt.json')) -and (Get-FileHash $path).Hash -eq $conventional.shayBundleSha256
}) | Sort-Object Name -Descending | Select-Object -First 1
if (-not $shay) { throw 'The exact native-tested Shay bundle is unavailable.' }
$shayTarget=Join-Path $stage 'assets\Shay'
New-Item -ItemType Directory -Path $shayTarget -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $shay.FullName 'shay_running_gear') -Destination $shayTarget -Force
$payload += [ordered]@{ relative='assets\Shay\shay_running_gear'; hash=$conventional.shayBundleSha256; kind='Original-only Shay models; live DV wheel aliases' }
foreach ($file in $payload) { if ((Get-FileHash (Join-Path $stage $file.relative)).Hash -ne $file.hash) { throw 'Runtime/asset payload changed.' } }
$fairlieSource=Join-Path $repo 'build\fairlie-0.4\car-changer-candidate\RearrangedS060\assets\Fairlie\fairlie_bodywork'
$fairlieAuthoring=Get-Content (Join-Path $repo 'build\fairlie-0.4\car-changer-authoring-validation.json') -Raw | ConvertFrom-Json
$fairlieModel=Get-Content (Join-Path $repo 'build\fairlie-0.4\model-current.json') -Raw | ConvertFrom-Json
if(-not $fairlieAuthoring.passed -or -not $fairlieAuthoring.nativeAssetsExcluded -or -not $fairlieModel.passed -or
    $fairlieModel.runtimeSha256 -ne $runtimeEntry[0].Hash -or (Get-FileHash $fairlieSource).Hash -ne $fairlieAuthoring.bundleSha256){throw 'Missing current Fairlie Car Changer asset/model evidence.'}
$fairlieTarget=Join-Path $stage 'assets\Fairlie'
New-Item -ItemType Directory -Path $fairlieTarget -Force | Out-Null
Copy-Item -LiteralPath $fairlieSource -Destination $fairlieTarget -Force
$payload += [ordered]@{relative='assets\Fairlie\fairlie_bodywork';hash=$fairlieAuthoring.bundleSha256;kind='Original-only Fairlie fixed bodywork; Car Changer material/explosion markers'}
# Dryope machinery and the current Meyer bodywork come from one authoring export.
# Both must be the bytes audited with this exact runtime.
$dryope=Join-Path $repo 'build\dryope-0.4'
$dryopeStage=Join-Path $dryope 'candidate\RearrangedS060\assets'
$dryopeAuthor=Get-Content (Join-Path $dryope 'authoring-current.json') -Raw | ConvertFrom-Json
$dryopeModel=Get-Content (Join-Path $dryope 'model-current.json') -Raw | ConvertFrom-Json
$dryopeSource=Join-Path $dryopeStage 'Dryope\dryope_machinery'
if(-not $dryopeAuthor.passed -or -not $dryopeModel.passed -or $dryopeModel.runtimeSha256 -ne $runtimeEntry[0].Hash -or
    $dryopeModel.bundleSha256 -ne $dryopeAuthor.dryopeBundleSha256 -or (Get-FileHash $dryopeSource).Hash -ne $dryopeAuthor.dryopeBundleSha256){throw 'Missing exact-runtime Dryope model evidence; run Dryope\Test.Model.ps1.'}
$integration=Get-Content (Join-Path $dryope 'integration-current.json') -Raw | ConvertFrom-Json
$meyerReport=@($integration.reports | Where-Object name -eq 'meyer-cc')
if(-not $integration.passed -or $integration.runtimeSha256 -ne $runtimeEntry[0].Hash -or $meyerReport.Count -ne 1){throw 'Missing exact-runtime Meyer bodywork evidence; run Dryope\Test.Integration.ps1.'}
$meyerReportPath=if([IO.Path]::IsPathRooted($meyerReport[0].path)){$meyerReport[0].path}else{Join-Path $repo $meyerReport[0].path}
if((Get-FileHash -LiteralPath $meyerReportPath).Hash -ne $meyerReport[0].sha256){throw 'Meyer bodywork evidence changed.'}
$meyerCC=Get-Content -LiteralPath $meyerReportPath -Raw | ConvertFrom-Json
$meyerBody=Join-Path $dryopeStage 'MeyerBodywork\meyer_bodywork'
if(-not $meyerCC.passed -or $meyerCC.runtimeSha256 -ne $runtimeEntry[0].Hash -or $meyerCC.bundleSha256 -ne $dryopeAuthor.meyerBundleSha256 -or
    (Get-FileHash $meyerBody).Hash -ne $dryopeAuthor.meyerBundleSha256){throw 'Meyer bodywork differs from its audited export.'}
$stereo=@(Get-ChildItem (Join-Path $repo 'build\stereo-shaders') -Directory -Filter 'bundle-*' | Where-Object { Test-Path (Join-Path $_.FullName 'bundle-receipt.json') } | Sort-Object Name -Descending | Select-Object -First 1)
if(-not $stereo){throw 'Missing the VR Standard shader bundle; run Build.StereoShaders.ps1.'}
$stereoReceipt=Get-Content (Join-Path $stereo[0].FullName 'bundle-receipt.json') -Raw | ConvertFrom-Json
$stereoSource=Join-Path $stereo[0].FullName 's060_stereo_standard'
if(-not $stereoReceipt.passed -or (Get-FileHash $stereoSource).Hash -ne $stereoReceipt.bundle.Hash){throw 'VR shader bundle differs from its checked build.'}
# The optional adapter must be built beside this exact core from current source.
$adapterRoot=Join-Path $repo "build\multiplayer-$Version"
if(-not (Test-Path (Join-Path $adapterRoot 'build-receipt.json'))){throw "Missing multiplayer adapter; run Build.Multiplayer.ps1 -OutputDirectory '$adapterRoot'."}
$adapter=Get-Content (Join-Path $adapterRoot 'build-receipt.json') -Raw | ConvertFrom-Json
$adapterCore=@($adapter.binaries | Where-Object { [IO.Path]::GetFileName($_.Path) -eq 'RearrangedS060.dll' })
$adapterEntry=@($adapter.binaries | Where-Object { [IO.Path]::GetFileName($_.Path) -eq 'RearrangedS060.Multiplayer.dll' })
$adapterSource=Join-Path $adapterRoot 'RearrangedS060.Multiplayer.dll'
if($adapter.version -ne $Version -or $adapterCore.Count -ne 1 -or $adapterEntry.Count -ne 1 -or $adapterCore[0].Hash -ne $runtimeEntry[0].Hash){throw 'Multiplayer adapter was not built beside this exact core.'}
if((Get-FileHash $adapterSource).Hash -ne $adapterEntry[0].Hash){throw 'Multiplayer adapter differs from its build receipt.'}
foreach($file in $adapter.sources){if((Get-FileHash -LiteralPath $file.Path).Hash -ne $file.Hash){throw "Multiplayer source changed since its build: $($file.Path)"}}
foreach($item in @(
    @{source=$dryopeSource;relative='assets\Dryope\dryope_machinery';hash=$dryopeAuthor.dryopeBundleSha256;kind='Original-only Dryope machinery; live DV wheel aliases'},
    @{source=$meyerBody;relative='assets\MeyerBodywork\meyer_bodywork';hash=$dryopeAuthor.meyerBundleSha256;kind='Original-only Meyer Car Changer bodywork and drawgear'},
    @{source=$stereoSource;relative='assets\Shared\s060_stereo_standard';hash=$stereoReceipt.bundle.Hash;kind='Unity Standard shader with single-pass stereo variants'},
    @{source=$adapterSource;relative='RearrangedS060.Multiplayer.dll';hash=$adapterEntry[0].Hash;kind='Optional DV Multiplayer adapter'})){
    $target=Join-Path $stage $item.relative
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
    Copy-Item -LiteralPath $item.source -Destination $target -Force
    if((Get-FileHash -LiteralPath $target).Hash -ne $item.hash){throw "Staging failed: $($item.relative)"}
    $payload += [ordered]@{relative=$item.relative;hash=$item.hash;kind=$item.kind}
}
$payload += & (Join-Path $repo 'Stage.Tender.ps1') -ModRoot $stage
$expected = @('RearrangedS060.dll','RearrangedS060.Multiplayer.dll','Info.json','LICENSE','CREDITS.md','README.md','INSTALL.txt','CHANGELOG.txt','assets\Meyer\ccl_bundle','assets\Dockside\ccl_bundle','assets\Tender\ccl_bundle','assets\Shay\shay_running_gear','assets\Fairlie\fairlie_bodywork','assets\MeyerBodywork\meyer_bodywork','assets\Dryope\dryope_machinery','assets\Shared\s060_stereo_standard')
$actual = @(Get-ChildItem -LiteralPath $stage -Recurse -File | ForEach-Object { $_.FullName.Substring($stage.Length + 1) })
if (@(Compare-Object $expected $actual).Count -or @(Get-ChildItem $package -Force).Count -ne 1) { throw 'Unexpected files in the combined package.' }
$archive = Join-Path $out "RearrangedS060-$Version-UMM.zip"
# Windows PowerShell 5.1's Compress-Archive writes '\' separators, which UMM
# and the check below reject; write '/' entry names explicitly in both hosts.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
if (Test-Path -LiteralPath $archive) { Remove-Item -LiteralPath $archive }
$zip = [IO.Compression.ZipFile]::Open($archive, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in Get-ChildItem -LiteralPath $stage -Recurse -File | Sort-Object FullName) {
        $entry = 'RearrangedS060/' + $file.FullName.Substring($stage.Length + 1).Replace('\', '/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $entry, [IO.Compression.CompressionLevel]::Optimal)
    }
} finally { $zip.Dispose() }
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    if (@($zip.Entries | Where-Object { $_.FullName -match '(?i)\.(zip|7z|rar)$' -or -not $_.FullName.StartsWith('RearrangedS060/') }).Count -or
        @($zip.Entries | Where-Object { $_.Name -eq 'Info.json' }).Count -ne 1) { throw 'Archive must have one mod root/identity and no nested archives.' }
} finally { $zip.Dispose() }
if ($StagedOnly) {
    Copy-Item -LiteralPath (Join-Path $repo 'docs\nexus\CHANGELOG.txt') -Destination (Join-Path $out 'STAGED-README.txt') -Force
} else {
    Copy-Item -LiteralPath (Join-Path $repo 'docs\nexus\NEXUS_RELEASE_COPY.txt') -Destination $out -Force
}
[ordered]@{
    utc=[DateTime]::UtcNow.ToString('o'); version=$Version; status=$(if ($StagedOnly) { 'Staged candidate; not installed or published' } else { 'Public beta package; not published' })
    testedPackageReceipt=$receiptPath; testedPackageReceiptSha256=(Get-FileHash $receiptPath).Hash
    runtimeSha256=$runtimeEntry[0].Hash; binaryPayloadUnchanged=$true; payload=$payload
    packaging='One UMM ZIP and mod identity; native CCL donors, original-only Shay, Fairlie, Meyer and Dryope bundles; optional multiplayer adapter; separately installed Car Changer dependency'
    migration='Existing three-part installs: uninstall the two old standalone asset packs in UMM before installing; keep RearrangedS060 and its settings'
    sourceDocumentHashes=@(Get-ChildItem (Join-Path $repo 'docs\nexus') -File | Get-FileHash | Select-Object Path,Hash)
    files=@(Get-ChildItem $stage -Recurse -File | Get-FileHash | Select-Object Path,Hash)
    zip=Get-FileHash -LiteralPath $archive | Select-Object Path,Hash
    installed=$false; published=$false; installerValidationCommand='Windows PowerShell: tests/Nexus/NativeInstaller.ps1'
} | ConvertTo-Json -Depth 7 | Set-Content (Join-Path $out 'nexus-package-receipt.json') -Encoding UTF8
Write-Output "Single UMM release ZIP staged: $archive"
