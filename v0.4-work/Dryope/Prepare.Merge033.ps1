param()
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$source='B:\GitHub repo\rearranged-s060-032-polish-20261113\source'
$old=Join-Path $repo 'build/nexus-0.4.4-032-merge-single'
$oldReceipt=Get-Content (Join-Path $old 'nexus-package-receipt.json') -Raw|ConvertFrom-Json
$release=Join-Path $source 'build/nexus-0.3.3-single'
$releaseReceipt=Get-Content (Join-Path $release 'nexus-package-receipt.json') -Raw|ConvertFrom-Json
if($releaseReceipt.runtimeSha256 -ne '58021510E7E4C5529E6A3C3B4FB7762A752E5F4D8CA5FA16784F5BBC06437699'){throw 'Unexpected 0.3.3 release source'}
$stage=Join-Path $repo 'build/dryope-0.4/candidate/RearrangedS060'
foreach($file in $oldReceipt.files){if((Get-FileHash $file.Path).Hash -ne $file.Hash){throw 'Preserved 0.4.4 package changed'}}
Copy-Item (Join-Path $old 'package/RearrangedS060/*') $stage -Recurse -Force
$assets=@()
foreach($item in $releaseReceipt.payload|Where-Object relative -like 'assets*'){
    $path=Join-Path $release ('package/RearrangedS060/'+$item.relative)
    if((Get-FileHash $path).Hash -ne $item.hash){throw '0.3.3 asset differs from verified release'}
    Copy-Item $path (Join-Path $stage $item.relative) -Force
    $assets+=@{relative=$item.relative;hash=$item.hash;source=$path;provenance='Verified 0.3.3 release'}
}
foreach($file in Get-ChildItem (Join-Path $stage 'assets') -Recurse -File|Where-Object Extension -eq ''){
    $rel=$file.FullName.Substring($stage.Length+1)
    if($rel -notin @($assets.relative)){$assets+=@{relative=$rel;hash=(Get-FileHash $file.FullName).Hash;source=(Join-Path $old ('package/RearrangedS060/'+$rel));provenance='Preserved 0.4.4 DVCC/Dryope export'}}
}
$sourceProof=Get-Content (Join-Path $repo 'build/merge-0.3.3/pre-merge/unchanged-asset-sources.json') -Raw|ConvertFrom-Json
foreach($property in $sourceProof.PSObject.Properties){if((Get-FileHash (Join-Path $repo $property.Name)).Hash -ne $property.Value){throw 'Original DVCC/Dryope authoring source changed during merge'}}
foreach($kind in @('Meyer','Dockside')){Copy-Item (Join-Path $PSScriptRoot ($kind+'.README.md')) (Join-Path $stage ('assets/'+$kind+'/README.md')) -Force}
Copy-Item (Join-Path $repo 'build/stage7/RearrangedS060.dll') $stage -Force
Copy-Item (Join-Path $repo 'Info.json') $stage -Force
$author=Join-Path $repo 'build/dryope-0.4/authoring-20261113-222846/authoring-validation.json'
Copy-Item $author (Join-Path $repo 'build/dryope-0.4/authoring-current.json') -Force
(Split-Path -Parent $author)|Set-Content (Join-Path $repo 'build/dryope-0.4/authoring-path.txt')
@{passed=$true;runtimeSha256=(Get-FileHash (Join-Path $stage 'RearrangedS060.dll')).Hash;assets=$assets;originalAuthoring=$author;originalAuthoringHash=(Get-FileHash $author).Hash;unchangedSources=$sourceProof;sourceReleaseReceipt=(Join-Path $release 'nexus-package-receipt.json');sourceReleaseReceiptHash=(Get-FileHash (Join-Path $release 'nexus-package-receipt.json')).Hash;rebuiltAssets=$false}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $repo 'build/dryope-0.4/asset-reuse-current.json')
Write-Output 'Prepared verified 0.3.3 Shay/Dockside bundles and preserved 0.4.4 DVCC/Dryope assets.'
