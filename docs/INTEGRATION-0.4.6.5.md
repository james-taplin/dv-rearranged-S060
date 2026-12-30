# 0.4.6.5-indev — VR shader swap regression fix — 20 November 2026

**The installed 0.4.6.4-indev has a regression.** After a Meyer or Dockside
loads, fences turn white and other world textures break. The same bug was
reported on 0.3.7-mp and fixed in 0.3.x commit `b1e857a`. That fix is ported
here. **Staged only:** 0.4.6.4 stays installed until James authorises a
replacement.

## Cause

Meyer and Dockside donors carry CCL `MaterialGrabberRenderer`s: 273 and 55
in the 0.4 bundles. These put the game's own `LocoS060Green_Body` material,
and with it the game's Standard shader, into those prefabs.
`S060StereoShaders.Apply` treated every non-stereo `Standard` in a root as a
bundle copy. It then re-pointed every loaded material using the game's
Standard to the keyword-free stereo build. That broke cut-out (fences),
normal-map and emission materials across the world.

## Fix

Ported from `b1e857a`:
- Shaders used by the stock S060 prefab (`TrainCarType.LocoS060.ToV2().prefab`)
  are never sources.
- If those stock shaders can't be read, the swap is skipped and logged, and the
  roots are not marked as applied, so a later call retries.
- A backstop leaves unchanged any shader used by more than 200 loaded materials.

0.4 addition: the stock-shader lookup is wrapped in try/catch. Outside a
loaded game (editor fixtures), the type registry is absent, and that case is
treated as "unreadable", so the swap is skipped.

## 0.4 bundle survey (UnityPy)

| Bundle | CCL material grabbers | Car Changer markers | Own materials | With shader keywords |
| --- | --- | --- | --- | --- |
| Shay | 0 | 0 | 10 | 0 |
| Meyer | 273 | 0 | 14 | 0 |
| Dockside | 55 | 0 | 13 | 0 |
| Dryope | 0 | 26 UseDefaultMaterial / 72 SwapMaterialOnExplosion | 2 | 0 |
| Fairlie | 0 | 21 / 21 | 1 | 0 |
| Meyer bodywork | 0 | 9 / 9 | 2 | 0 |

Car Changer's `UseDefaultMaterial` assigns the game material to spawned
copies, not to the loaded prefab that `Apply` scans. Even so, the stock-shader
exclusion and the 200-material backstop also apply on those paths. All 42
bundle-owned materials are keyword-free, so the keyword-free stereo build
covers them.

## Build and validation

Zero warnings/errors. Core `1BACC65B119419B6BAA7DD25B26F0EB2E395C9D8D4404E696F607266F83266BE`,
adapter `8C6258AA959A912C59C3A054C2F89104427DEF99BE7C56C809F1AD6E28139493`.
Fresh offline results on this exact core:
- Managed multiplayer 219/61/32.
- Independent slip 323.
- Fairlie 37,593 / 24 poses. Its fixture exercises the guarded skip path.
- XV HTV 45,892 / 790 poses.
- Articulated oil cups 1,774 / 75 poses.

The other 0.4.6.4 suites are unaffected: only `S060StereoShaders.cs` and the
version changed.

Staged ZIP: `build/integration-0.4.6.5/RearrangedS060-0.4.6.5-indev-staged.zip`,
`CF63B8CB2FE8DA3084F9BA7ACCA12865509C72EAD4A1E434C1E5AA07D01F63E6`, 18 entries.
Bundles are unchanged from 0.4.6.4.

Offline fixtures cannot reproduce the world-texture symptom; that needs a loaded
game. Check in game: load a Meyer and a Dockside, then look at fences and
buildings in and out of VR. Player.log should show "S060 VR shaders: N bundle
materials…" with N around the bundles' own material count, not thousands.

## Native valve-gear finish for new meshes — 27 November 2026

James asked that new meshes use the actual model's valve-gear material,
not default shiny metal. The native S060 rods, crossheads and links all use
`LocoS060Green_Body`; a game-file read of the S060 renderers confirmed this.
`S060NativeSteel` gives new steel parts that live material. Their UVs are
placed on the native coupling rod's own side face in `LocoS060_Body_01d`, at
(0.716, 0.753): the flattest valve-gear steel patch, about RGB 41/39/37.

- **Bundle parts.** At each bundle load, before the VR shader swap, any
  renderer using an untextured metallic bundle material (metallic ≥ 0.2,
  with no metallic or normal map) is re-pointed. Mesh copies carry the rod
  UVs on the affected submeshes. This covers:
  - Shay: all nine steels and paints;
  - Meyer and Dockside: RodSteel, MachinedSteel, CastIron, Buffer,
    SpringSteel, BogieFrame, FranklinGunmetal and the pipe and frame previews;
  - Dryope: ShaySteel.

  Brass and copper (CockBrass, pipe_copper), hoses, cables, handles, plates
  and placeholders keep their own colours. CCL-grabbed game materials are
  already native and are left alone.
- **Generated parts.** Shay plumbing and Dockside boiler sleeves no longer use
  the `S060ShayFinish` gunmetal/steel copies. They take the native material
  with rod-steel UVs.
- **Outside a loaded game** (editor fixtures) the native material can't be
  read, so the previous finishes remain. The sleeve UV line is excluded from
  editor compilation.

The offline fixtures therefore confirm that nothing regressed; they can't show
the new finish. Player.log reports "S060 native steel: N bundle parts now use
the S060 valve-gear material".

**Not done: the 0-6-2 bunker.** Lengthening the 0-6-2 bunker by 20% needs a
native body stretch and moving the rear equipment back, which no conventional
layout does yet. James chose to install now. A separate builder session is
doing the bunker on `codex/bunker-062-20261127`, from `aee273c6`.

### Build, validation and installation

Core `F5229F87420C449E1DDB9F3718B76DC2B5DE14182A6E2DCE5ADB5DCB57DF920B`,
adapter `C50862C090A3BE2AD24FA1FFB5B53CEC605A250CB8B78745694578CE456AA279`,
zero warnings. Offline results on this exact core, all passing:
- managed multiplayer 219/61/32;
- independent slip 323;
- Fairlie 37,593;
- XV HTV 45,892 / 790 poses;
- articulated oil cups 1,774 / 75 poses;
- conventional oil/rods 4,794;
- native audits: Shay effects, pipes, Dockside sleeves, Meyer rear coupling,
  cleanup, exhaust and 0-4-0 brakes.

An earlier run timed out because `Test.Runtime.ps1` copies `S060SteamPipes.cs`
into the editor project, where `S060NativeSteel` was not available. The fix is
editor-only; a stale editor copy then failed four fixtures until the copy was
refreshed.

Staged ZIP `8D3B2DE6D4108360ECDB9935F3688E1200491A376DE14980AA371ADAB4263411`
(18 entries).

**Installed 27 November at James's request.** Derail Valley was closed. The
installed copy was **0.3.8-mp** (from the separate 0.3.x line), and was backed
up with verified hashes to `build/integration-0.4.6.5/installed-backup-0.3.8-mp`
(91 files, including a UMM cache, removed after the backup). All 18 payload
files are verified. Settings, diagnostics and 158 other mod manifests are
unchanged. Receipt: `build/integration-0.4.6.5/install-receipt.json`.
No game launch.
