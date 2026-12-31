# Building Rearranged S060 0.4.0

The version comes from `Info.json`. Paths come from `Build.Config.ps1`, with an
optional ignored `Build.Local.json` (see "Configuration" below). None of these
commands installs or launches Derail Valley.

```powershell
.\Build.Runtime.ps1
```

```powershell
.\Test.Multiplayer.ps1
```

Functional suite:

```powershell
. .\Build.Config.ps1; $c=Get-S060BuildConfig; & $c.Dotnet build tests\Functional\Functional.csproj -c Release -p:ArticulatedTest=true "-p:GamePath=$($c.GamePath)"; .\tests\Functional\bin\Release\net48\Functional.exe
```

Native Unity audits (one Unity process per `Meyer/UnityProject` at a time).
`$package` is a packaged `RearrangedS060` mod folder holding the 0.4.0 `assets`:

```powershell
.\Test.Runtime.ps1 -SkipBuild -RuntimePath .\build\stage7\RearrangedS060.dll -DocksideBundle "$package\assets\Dockside\ccl_bundle" -ModPath $package
```

These audits need an existing `Meyer/UnityProject` and `build/qa`, both ignored
by Git. A new worktree has neither.

The sections below are the workflows of earlier versions, kept for reference.

---

Current: **0.4.5-indev**, adding the DVCC Saxon XV HTV sketch to the preserved 0.4.4/0.3.3 baseline. Follow [XvHtv/HANDOVER.md](../../XvHtv/HANDOVER.md): `Build.Runtime.ps1`, then `XvHtv/Test.Offline.ps1`. No new model bundle is needed; DVCC processes a per-car template of named LMS native fixtures, retained cab, both extended side tanks and schematic machinery. The offline fixture requires the installed LMS DLL and its existing native S060 OBJ cache; it reads these without regenerating or installing assets. Existing verified bundles are unchanged and must be retained in any later package. This task builds/validates/commits only and does not install or push. The workflows below are retained history.

# Building Rearranged S060

Current candidate: **0.4.4 Dryope with corrected crank/rod clearance, 1.2 m drivers and approximately 150 kN at 5 km/h**, preserving Fairlie and
the latest 0.3.2 fixes with the complete ten-mesh Meyer DVCC assembly. In this existing authoring workspace run
`Build.Runtime.ps1`, `Dryope/Test.Performance.ps1`, `Dryope/Build.Assets.ps1`, `Dryope/Test.Model.ps1`,
`Dryope/Test.Integration.ps1`, `Dryope/Test.Merge032.ps1`, then `Dryope/Stage.ps1`.
Use the configured SDK at `C:/Program Files/dotnet/dotnet.exe`.
Before the model check, run `Dryope/Prepare.WheelEvidence.py` with the configured
Python once to extract the installed near/far S060 middle-wheel QA fixtures.
These local fixtures are never included in the package. The 0.4.3 model aliases
the native wheels at runtime and includes detailed brakes and suspension.
The asset step reuses the preserved 0.4.0 package and the native preview fixture from 0.3.2. The old UV2 geometry supplies only the rear-frame datum; the exact merged 0.3.2 builder supplies the ten new meshes and clean UVs;
those local baseline inputs must be present. It produces original Dryope
machinery plus the repaired Meyer CC frame and does not rebuild the runtime.
The stage script requires matching authoring/model/integration hashes and
creates a fourteen-file single-identity package. Run the existing native UMM
fixture with Windows PowerShell, version 0.4.4 and the preserved 0.3.1 legacy
archive, passing `-PackageRoot build/nexus-0.4.4-032-merge-single`. The prior 0.4.4 package is preserved. All scripts are offline; none installs or launches DV.
See `Dryope/MERGE-0.3.2.md` and `Dryope/HANDOVER.md` for evidence and gameplay checks.

The following 0.4.0 workflow is retained history; it is not the Dryope stage path.

For the current **0.4 combined Meyer/Fairlie Car Changer development candidate**,
use `Fairlie/Import.MeyerCarChanger.ps1` to preserve the verified corrected UV2
asset, `Fairlie/Build.CarChanger.ps1`, `Fairlie/Test.MeyerCarChanger.ps1`, and
`Fairlie/Test.Model.ps1`, then `Fairlie/Stage.Combined.ps1`. Car Changer 1.5.4
and its Language Helper dependency must be installed for build references.
The first command stages the runtime plus its original-only Fairlie bodywork
bundle. The stage command produces a complete thirteen-file UMM ZIP from the
hash-verified preserved base assets. None installs files or launches DV.
See Fairlie/HANDOVER.md for source/asset provenance and validation limits.
The older release guide below is retained baseline history.

The supported product is **Stage 7**, candidate **0.23.2**. The project compiles
only the current product and rejects a historical stage. Use `Build.Runtime.ps1`
to build and stage its DLL directly, or `Build.Release.ps1`
to regenerate fixtures, export both packs, run checks and stage the complete
package. Neither command installs files into the game.

## Local dependencies

- Windows PowerShell with access to an installed Derail Valley B99 build2702.
- An x64 .NET SDK capable of building net48 and net8.0 projects; development uses
  .NET SDK 10.0.401 and the .NET Framework 4.8 targeting assemblies.
- Installed Unity Mod Manager and Loco Mesh Splitter assemblies for references.
- Unity Editor **2019.4.40f1**, usable with the local Unity licence.
- A reference Unity project containing the CCL CarCreator SDK under
  `Assets/CarCreator`, plus its package manifest and ProjectVersion file.
- Python with **UnityPy** and its image dependencies for local native fixtures.
- The original custom Franklin source bundle at
  `<GamePath>/Mods/RearrangedS282/assets/s282_drivetrain` when exporting Dockside.
  This is an authoring dependency; the installed S060 runtime does not depend
  on the S282 DLL or bundle.

The C# project restores Krafs.Publicizer 2.2.1. Publicized game assemblies are
build-local copies; installed game DLLs are not changed. Inherited animation
source and custom pipe authoring data must also be present in this checkout.

## Configuration

`Build.Config.ps1` supplies paths and reads the candidate version from root
`Info.json`. Its optional override file is **`Build.Local.json`**, ignored by Git.
Create it in the repository root when local paths differ:

```json
{
  "GamePath": "D:\\SteamLibrary\\steamapps\\common\\Derail Valley",
  "Dotnet": "C:\\Program Files\\dotnet\\dotnet.exe",
  "Unity": "D:\\Unity\\2019.4.40f1\\Editor\\Unity.exe",
  "Python": "D:\\Tools\\dv-python\\Scripts\\python.exe",
  "ReferenceProject": "D:\\UnityProjects\\CarCreatorReference"
}
```

The settings are `GamePath`, `Dotnet`, `Unity`, `Python` and `ReferenceProject`.
Generated QA data goes to `build/qa`. Runtime assembly version in the project
must agree with `Info.json`; packaging checks the built assembly's version.

## Supported workflow

Run commands from the repository root. Do not run two Unity authoring/audit
processes against `Meyer/UnityProject` concurrently.

```powershell
# Current runtime only; stages build/stage7/RearrangedS060.dll.
.\Build.Runtime.ps1

# Complete preparation, sequential exports, native audits and packaging.
.\Build.Release.ps1
```

The complete command prepares `build/qa`, creates the ignored authoring project
from `ReferenceProject` if it is absent, exports Meyer then Dockside, validates
their evidence, runs native runtime audits and stages the runtime and complete
package. It does not launch the game. The hidden Unity Editor processes are
authoring/test processes.

For investigation, the constituent commands are:

```powershell
.\Prepare.QA.ps1                  # Reuses fixtures only when hashes still match.
.\Prepare.QA.ps1 -Force           # Regenerates them from the installed game.
.\Meyer\Setup.Authoring.ps1 -ReferenceProject 'D:\UnityProjects\CarCreatorReference'
.\Meyer\Run.Authoring.ps1 -UpdateDraft -ExportPrototype
.\Dockside\Run.Authoring.ps1
.\Test.Runtime.ps1
```

Run `Setup.Authoring.ps1` only when the authoring project does not exist; it
refuses to overwrite an existing project. Direct authoring commands accept
`-Unity`; Dockside also accepts `-FranklinBundle`. `Build.Release.ps1` passes
configured paths to them. Direct commands otherwise retain their own defaults.

To reuse completed, hash-bound asset exports while retesting the runtime:

```powershell
.\Build.Release.ps1 -SkipAuthoring `
  -MeyerEvidence 'D:\Source\rearranged-s060\build\meyer\authoring-TIMESTAMP' `
  -DocksideEvidence 'D:\Source\rearranged-s060\build\dockside\authoring-TIMESTAMP'
```

This still prepares/verifies native fixtures and reruns runtime tests. Both
evidence paths are required. Historical unbound reports cannot substitute.

## What the evidence establishes

`Prepare.QA.ps1` records input/script hashes and output hashes in
`build/qa/fixture-receipt.json`. Native body/wheels, oil cups, lamps and atlas
images are local-only inputs. Do not add these to a distributable asset bundle.

Each asset export reopens its bundle in Unity. `Complete.BundleEvidence.ps1`
records the bundle, pack metadata and required validation report hashes.
`Test.BundleEvidence.ps1` requires the exact canonical report set and matches
the reopened bundle SHA256 to the exported binary. Changed bytes, missing
reports or stale reports fail packaging.

For independent powered groups, run `Test.IndependentSlip.ps1 -RuntimePath <DLL>`.
It late-loads the candidate after native TypeManager initialization in a private
Unity release player. The native ECS, engines, RPM leases, phase, effects and
traction owner are real; the final bogie-force boundary is intercepted. See
tests/IndependentDrive/README.md for scope and repeatable commands. Pass its
hash-bound `independent-slip-validation.json` to Build.Radio.ps1 using
`-IndependentEvidence`; the package gate requires it in addition to the Editor
suite. Build.Release.ps1 runs both automatically. For an unpublished test
candidate use `Package.Nexus.ps1 -StagedOnly` to retain the public listing copy.

`Test.Runtime.ps1` runs exhaust, cylinder-cock, direct-cleanup and Meyer collision
audits in the authoring Editor, plus native contact delivery and parent-deletion
cleanup in an isolated PlayMode scene. The contact runner uses a uniquely named
QA assembly to avoid shadowing the game's `Assembly-CSharp`. Its receipt binds
report hashes to the exact runtime DLL. `Build.Radio.ps1` requires those matching
native reports, including the initial-smoke-before-owner, detached-audio,
inlet-publication and collision ownership regressions. It also runs the
native oiling/engine suites, bounded diagnostic budget checks, functional checks, axle transitions, measured
geometry and the runtime IL audit. `Package.Articulated.ps1` verifies the core
file receipt and both asset receipts before producing the complete archive.

Assertion totals include repeated sweeps/iterations. They do not measure audible
balance, a full driving scene, manual oil-can interaction or long-session memory.
Use [the gameplay guide](../RADIO-ARTICULATED-TESTING.md) for acceptance.

## Outputs and installation

The supported public artifact is `build/nexus-VERSION-single/RearrangedS060-VERSION-UMM.zip`.
It contains one mod root/Info.json, the runtime, two native CCL bundles under
assets/Meyer and assets/Dockside, and original Shay models under assets/Shay.
There are no nested archives. CCL discovers its donor bundles recursively.

For a runtime/docs-only update, retain the previously verified bundle exports.
Run Test.BundleEvidence for the Meyer and Dockside exports, Build.Runtime and
Test.Runtime for the candidate, then Build.Radio with that exact native evidence,
Package.Articulated with both bundle-evidence paths, and Package.Nexus. Build.Radio
also runs the functional/save, oiling, engine, geometry and transition suites.
Build.Release is the full authoring route; do not regenerate unchanged models
merely to refresh a runtime or documentation package.

Run tests/Nexus/NativeInstaller.ps1 using Windows PowerShell to exercise actual
UMM extraction/update/uninstall and old-pack migration in isolated scratch folders.
CombinedPackageAudit.RunBatch reopens those extracted bundles in Unity using
S060_COMBINED_PACKAGE and S060_COMBINED_REPORT. These do not load Derail Valley.

Installation is separate and requires James's authorization. The current single-mod
installer is Install.Nexus.ps1, which checks the game is closed and preserves
settings without creating a backup. James performs gameplay acceptance; never
launch DV or create a game profile as an inferred validation step.

## Historical source preservation

The following archive/checkpoint notes describe the earlier 0.15.0 cleanup, not
current candidate validation or installation.

Seventy-four inactive source/resource/script files are under
`archive/legacy-runtime`, with original paths and SHA256 in `moved-files.json`.
This includes old Build.Stage1/2, Functional, Meyer/Dockside package routes and
prototype validators. They are excluded from the current project. Root
`Build.Runtime.ps1` contains the actual builder; it no longer calls an old-stage
wrapper. Old scripts are reference material, not a supported release workflow.

Local source checkpoint `2d3baf5` contains the reviewed runtime, authoring, tests
and build scripts. A clean Git export of runtime/build-helper dependencies
compiled with zero warnings/errors and matched the tested candidate's executable
IL/type/field definitions; see the handover and
`build/cleanup-0.15.0/clean-source/clean-source-validation.json`.
The complete authoring/release pipeline passed in the main checkout. It was not
repeated in a wholly fresh clone with a newly imported CarCreator project.
Documented game/tool/SDK inputs are still required; native fixtures and that
authoring project remain local/generated inputs. Nothing was pushed.
