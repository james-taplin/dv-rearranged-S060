# S060 Tender 1.0.0

Work from v0.4-work. Use the configured Python with NumPy and UnityPy.
All extracted inputs and exports stay in ignored build directories.

1. Run the following in PowerShell.

~~~powershell
. ./Build.Config.ps1
$config = Get-S060BuildConfig
$t = '../TenderVariants/S060'
$res = Join-Path $config.GamePath 'DerailValley_Data/resources.assets'
$env:S060_REFERENCE_BUNDLE = Join-Path $config.GamePath 'Mods/RearrangedS282_ShortenedTender/ccl_bundle'
$env:S060_TENDER_INPUT = "$pwd\build\input"
$env:S060_TENDER_OUTPUT = "$pwd\build\Tender"
& $config.Python "$t/prepare.py" $res build/base --shortened
& $config.Python "$t/atlas.py" $res build/base build/input
& $config.Python "$t/check_atlas.py" build/input/reference.bin
~~~

2. Start a fresh private 2019.4.40f1 built-in renderer project. Copy
   Packages, ProjectSettings and Assets/CarCreator with its meta file from
   the working S282 build/3.2.2/unity reference. Set m_ActiveColorSpace to 1
   (linear). Put S060TenderBuild.cs in Assets/Editor. Leave the generated
   asset directories absent. Never run the editor against the reference.
3. Run Unity with graphics enabled and the variables above. The wizard
   validates the pack and writes Info.json. ExportNamed uses Unity's
   StandaloneWindows64 bundle build with the validated pack as its only
   root, preserving CCL discovery while separating the internal bundle
   name and CAB. The optional reference path enables a concurrent load
   check. RenderExisting can repeat the comparison views without exporting.

~~~powershell
& $config.Unity -batchmode -quit -projectPath "$pwd\build\unity-checked" -executeMethod S060TenderBuild.Run -logFile "$pwd\build\checked.log" | Out-Null
& $config.Python "$t/verify.py" $env:S060_REFERENCE_BUNDLE build/Tender/ccl_bundle
& $config.Python "$t/check_shovel.py" $res build/Tender/ccl_bundle
~~~

Only stage build/Tender/ccl_bundle under RearrangedS060/assets/Tender
using Stage.Tender.ps1. Keep the outer mod's single UMM identity.
See docs/S060-TENDER.md for mapping and runtime acceptance.
