param([string]$Revision="033-merge")
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$info=Get-Content (Join-Path $repo 'Info.json') -Raw|ConvertFrom-Json
$base=Join-Path $repo 'build/dryope-0.4/candidate/RearrangedS060'
$runtime=Join-Path $repo 'build/stage7/RearrangedS060.dll'
$hash=(Get-FileHash $runtime).Hash
$built=Get-Content (Join-Path $repo 'build/stage7/build-receipt.json') -Raw|ConvertFrom-Json
if($built.output.Hash -ne $hash){throw 'Runtime differs from build receipt'}
foreach($source in $built.sources){if((Get-FileHash $source.Path).Hash -ne $source.Hash){throw "Production source changed since build: $($source.Path)"}}
$author=Get-Content (Join-Path $repo 'build/dryope-0.4/authoring-current.json') -Raw|ConvertFrom-Json
$model=Get-Content (Join-Path $repo 'build/dryope-0.4/model-current.json') -Raw|ConvertFrom-Json
$integration=Get-Content (Join-Path $repo 'build/dryope-0.4/integration-current.json') -Raw|ConvertFrom-Json
$performance=Get-Content (Join-Path $repo 'build/dryope-0.4/performance-current.json') -Raw|ConvertFrom-Json
$reuse=Get-Content (Join-Path $repo 'build/dryope-0.4/asset-reuse-current.json') -Raw|ConvertFrom-Json
$presentation=Get-Content (Join-Path $repo 'build/dryope-0.4/merge033-current.json') -Raw|ConvertFrom-Json
if(-not $reuse.passed -or $reuse.runtimeSha256 -ne $hash -or (Get-FileHash $reuse.originalAuthoring).Hash -ne $reuse.originalAuthoringHash){throw 'Verified asset provenance required'}
foreach($property in $reuse.unchangedSources.PSObject.Properties){if((Get-FileHash (Join-Path $repo $property.Name)).Hash -ne $property.Value){throw 'Reused geometry source changed'}}
if(-not $presentation.passed -or $presentation.runtimeSha256 -ne $hash){throw 'Current 0.3.3 presentation checks required'}
foreach($report in $presentation.reports){if((Get-FileHash $report.path).Hash -ne $report.hash){throw 'Presentation evidence changed'}}
if($presentation.retained040Geometry -and (Get-FileHash $presentation.retained040Geometry.path).Hash -ne $presentation.retained040Geometry.hash){throw 'Retained 0-4-0 geometry evidence changed'}
$merge=Get-Content (Join-Path $repo 'build/dryope-0.4/merge032-current.json') -Raw|ConvertFrom-Json
if(-not $merge.passed -or $merge.runtimeSha256 -ne $hash -or (Get-FileHash $merge.path).Hash -ne $merge.sha256){throw 'Current 0.3.2 merge regression evidence is required'}
if(-not $performance.passed -or $performance.runtimeSha256 -ne $hash){throw 'Current performance evidence is required'}
foreach($file in @($performance.sources)+@($performance.evidence)){if((Get-FileHash $file.Path).Hash -ne $file.Hash){throw 'Performance evidence or calibration changed'}}
foreach($r in @($model,$integration)){if(-not $r.passed -or $r.runtimeSha256 -ne $hash){throw 'Current runtime must pass authoring, model and integration checks.'}}
if((Get-FileHash (Join-Path $base 'RearrangedS060.dll')).Hash -ne $hash){throw 'Candidate runtime is stale'}
foreach($r in $integration.reports){$path=if([IO.Path]::IsPathRooted($r.path)){$r.path}else{Join-Path $repo $r.path};if((Get-FileHash $path).Hash -ne $r.sha256){throw 'Integration evidence changed'}}
if((Get-FileHash (Join-Path $base 'assets/Dryope/dryope_machinery')).Hash -ne $author.dryopeBundleSha256 -or $model.bundleSha256 -ne $author.dryopeBundleSha256){throw 'Dryope asset differs from checked export'}
if((Get-FileHash (Join-Path $base 'assets/MeyerBodywork/meyer_bodywork')).Hash -ne $author.meyerBundleSha256){throw 'Repaired Meyer asset differs from checked export'}
foreach($asset in $reuse.assets){if((Get-FileHash (Join-Path $base $asset.relative)).Hash -ne $asset.hash){throw "Verified asset changed: $($asset.relative)"}}
foreach($kind in @('Meyer','Dockside')){if((Get-FileHash (Join-Path $base ('assets/'+$kind+'/README.md'))).Hash -ne (Get-FileHash (Join-Path $PSScriptRoot ($kind+'.README.md'))).Hash){throw 'Asset notes differ from source'}}
$out=Join-Path $repo "build/nexus-$($info.Version)-$Revision-single"
$stage=Join-Path $out 'package/RearrangedS060'
New-Item -ItemType Directory -Path $stage -Force|Out-Null
foreach($file in Get-ChildItem $base -Recurse -File){
    $target=Join-Path $stage $file.FullName.Substring($base.Length+1)
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force|Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $target -Force
}
foreach($name in @('Info.json','CREDITS.md','LICENSE')){Copy-Item (Join-Path $repo $name) $stage -Force}
foreach($name in @('README.md','INSTALL.txt','CHANGELOG.txt')){Copy-Item (Join-Path $PSScriptRoot ('Release033/'+$name)) $stage -Force}
$files=@(Get-ChildItem $stage -Recurse -File)
if($files.Count -ne 15 -or @($files|Where-Object {$_.Extension -eq '.dll' -and $_.Name -ne 'RearrangedS060.dll'}).Count){throw 'Unexpected package payload'}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=Join-Path $out "RearrangedS060-$($info.Version)-UMM.zip"
if(Test-Path $archive){Remove-Item -LiteralPath $archive}
$zip=[IO.Compression.ZipFile]::Open($archive,[IO.Compression.ZipArchiveMode]::Create)
try{foreach($file in $files|Sort-Object FullName){$entry='RearrangedS060/'+$file.FullName.Substring($stage.Length+1).Replace('\','/');[void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$entry,[IO.Compression.CompressionLevel]::Optimal)}}finally{$zip.Dispose()}
[ordered]@{
    utc=[DateTime]::UtcNow.ToString('o');version=$info.Version;status='Dryope and repaired Meyer/Fairlie candidate, staged only'
    runtimeSha256=$hash;dryopeBundleSha256=$author.dryopeBundleSha256;meyerBodyworkSha256=$author.meyerBundleSha256
    authoringChecks=$author.checks;dryopeModelChecks=$model.checks;integration=$integration
    performance=$performance;merge032=$merge;presentation033=$presentation;assetReuse=$reuse;payload=@($reuse.assets|ForEach-Object {@{relative=$_.relative;hash=$_.hash}})
    files=@($files|Get-FileHash|Select-Object Path,Hash);zip=Get-FileHash $archive|Select-Object Path,Hash
    installed=$false;published=$false;gameLaunched=$false
}|ConvertTo-Json -Depth 8|Set-Content (Join-Path $out 'nexus-package-receipt.json') -Encoding utf8
Write-Output "Staged only: $archive"
