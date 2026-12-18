param()
$ErrorActionPreference='Stop'
$repo=$PSScriptRoot
$work=Join-Path $repo 'build/integration-0.4.5'
$build=Get-Content (Join-Path $work 'runtime/build-receipt.json') -Raw|ConvertFrom-Json
$validationPath=Join-Path $work 'validation.json'
$validation=Get-Content $validationPath -Raw|ConvertFrom-Json
$info=Get-Content (Join-Path $repo 'Info.json') -Raw|ConvertFrom-Json
if($info.Version -ne '0.4.5-indev' -or $build.version -ne $info.Version -or -not $validation.passed){throw 'Validated 0.4.5 build required'}
if($info.MultiplayerCompatibility -ne 'All' -or 'Multiplayer' -notin $info.LoadAfter -or 'Multiplayer' -in $info.Requirements){throw 'Optional multiplayer metadata required'}
foreach($file in @($build.binaries)+@($build.sources)+@($validation.evidence)){
    if((Get-FileHash -LiteralPath $file.Path).Hash -ne $file.Hash){throw "Validated input changed: $($file.Path)"}
}
$core=($build.binaries|Where-Object {$_.Path.EndsWith('\RearrangedS060.dll')}).Hash
if($validation.runtimeSha256 -ne $core){throw 'Runtime validation mismatch'}
$out=Join-Path $repo 'build/nexus-0.4.5-indev-single'
$stage=Join-Path $out 'package/RearrangedS060'
if(Test-Path $stage){throw 'Preserve existing package; use a fresh revision directory'}
New-Item -ItemType Directory -Path $stage -Force|Out-Null
Copy-Item (Join-Path $work 'candidate/RearrangedS060/*') $stage -Recurse
foreach($name in @('Info.json','LICENSE','CREDITS.md')){Copy-Item (Join-Path $repo $name) $stage -Force}
foreach($name in @('README.md','INSTALL.txt','CHANGELOG.txt','MULTIPLAYER_TESTING.txt')){Copy-Item (Join-Path $repo ('docs/indev-0.4.5/'+$name)) $stage -Force}
foreach($binary in $build.binaries){if((Get-FileHash (Join-Path $stage (Split-Path -Leaf $binary.Path))).Hash -ne $binary.Hash){throw 'Candidate binary mismatch'}}
foreach($asset in $validation.assets){if((Get-FileHash (Join-Path $stage $asset.relative)).Hash -ne $asset.hash){throw 'Candidate asset mismatch'}}
$tender = & (Join-Path $repo 'Stage.Tender.ps1') -ModRoot $stage
$files=@(Get-ChildItem $stage -Recurse -File)
if($files.Count -ne 18 -or @($files|Where-Object {$_.Extension -eq '.dll' -and $_.Name -notin @('RearrangedS060.dll','RearrangedS060.Multiplayer.dll')}).Count){throw 'Unexpected package contents'}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=Join-Path $out 'RearrangedS060-0.4.5-indev-UMM.zip'
$zip=[IO.Compression.ZipFile]::Open($archive,[IO.Compression.ZipArchiveMode]::Create)
try{foreach($file in $files|Sort-Object FullName){$entry='RearrangedS060/'+$file.FullName.Substring($stage.Length+1).Replace('\','/');[void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$entry,[IO.Compression.CompressionLevel]::Optimal)}}finally{$zip.Dispose()}
[ordered]@{utc=[DateTime]::UtcNow.ToString('o');version=$info.Version;runtimeSha256=$core;bridgeSha256=$validation.bridgeSha256;sourceCommit='2c1c383';validation=Get-FileHash $validationPath|Select-Object Path,Hash;payload=@($validation.assets)+@($tender);files=@($files|Get-FileHash|Select-Object Path,Hash);zip=Get-FileHash $archive|Select-Object Path,Hash;installed=$false;gameLaunched=$false}|ConvertTo-Json -Depth 7|Set-Content (Join-Path $out 'nexus-package-receipt.json') -Encoding utf8
Write-Output "Packaged: $archive"
