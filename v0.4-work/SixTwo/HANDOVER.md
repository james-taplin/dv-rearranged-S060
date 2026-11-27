# 0-6-2 longer bunker — 27 November 2026 (checkpoint, not integrated)

Branch `codex/bunker-062-20261127` (worktree `development-0.4-bunker-062`, from
`aee273c6`). Version stays 0.4.6.5-indev. Not packaged, installed, pushed or
published. James owns in-game testing.

## What changed

- `S060SixTwoBunker` (new): the 0-6-2 bunker is 1.2x the measured native
  bunker. Datum is shared with the XV HTV: cab back plate z −3.499817, native
  rear plate −4.211569. The extension is 0.14235 m, all rearward.
  - Native meshes are re-pointed to per-car fitted copies, which are restored
    exactly. This covers LMS split LOD0/LOD1 parts, whole LOD2/LOD3 shells,
    buffer stems, `[interior LOD]`, and the cab interior `s060_cab` (normal and
    exploded, following interior load/unload). Geometry ahead of the cab back
    plate is untouched. Bunker geometry stretches 1.2x. Everything behind the
    rear plate moves rigidly by the extension. Welded islands shorter than
    0.30 m (steps, rivets, lamp heads) translate instead of stretching. Short
    islands reaching behind the rear plate move with the beam. UVs and
    topology are kept.
  - LMS split parts retain the whole body's vertex array. Only drawn vertices
    are classified and fitted.
  - Rear beam equipment moves as one native datum: buffer rig with buffer
    heads, hook plate, live chain and hoses (also when reparented into the
    interior), the native chain's cached pose, and the `RearSide` lamp group.
    The rear coupler anchor, `_bounds`, `_interCouplerDistance` and logic-car
    length follow. Native buffer compression and coupled spacing stay stock
    (Meyer f35266f method).
  - Primitive colliders under `[colliders]` and `LocoLicenseBlocker` follow
    the same map. Readable mesh colliders (camera-dampening shell) are
    fitted. **Unreadable** native player/item body mesh colliders cannot be
    fitted. They are counted and logged, and keep the stock rear end. LMS may
    substitute readable copies at runtime; that is unverified.
  - Coal stages, shovel pickup and refill area are fitted through the
    generalised `S060XvHtvBunker` (native `IndicatorModelChangerHelper` and
    DVCC move markers). The native indicator's own thresholds are kept.
  - Capacity: `S060MeyerCapacity.ScaleCoal` sets coal to 1.2x the container's
    own capacity, with water unchanged. Saves keep the fraction.
  - Converting to or from the 0-6-2 now needs the rear uncoupled and the hose
    disconnected, with room behind, as for the Meyer and XV. Save restore and
    remote multiplayer application skip these checks.
- `S060SteamPipes.cs`: the `S060NativeSteel` line from aee273c6 is skipped in
  Unity-editor audit copies (`#if !UNITY_EDITOR`). The project has no game
  assemblies, so at aee273c6 every `Test.Runtime.ps1` audit failed to
  compile. The runtime build is unaffected.

## Capacity finding (please confirm)

The installed native S060 `CoalContainerDefinition` capacity is **1,200 kg**
(water 4,500 kg), read from `resources.assets`. 1.2x native is therefore
**1,440 kg**. The brief expected 2,640 kg (1.2 x 2,200, the XV plan's figure).
The code reads the container, so it gives 1,440 kg.

## Validation (core `78575522…1736`, zero warnings/errors)

- `SixTwo/Test.Bunker.ps1` (new; fixture `SixTwo/Prepare.BunkerFixture.py`):
  3,345 checks pass over 2 poses x chain reparented/not x 2 apply/restore
  cycles, with real LMS split parts. Results: bunker ratio 1.20000; rear plate
  −4.2116 → −4.3539; lamp heads track their glass within 0.005 mm; coupled
  buffer error 0.07 mm; coal 1,440 kg; refill area 0.792 m long.
  - Base core aee273c6 (`A872FC32…`) fails it: 36 distinct failures in 2,193
    checks (`-Baseline`).
- `Preview.ConventionalOilRods.ps1`: 4,794 checks, including the 062 layout.
  `Preview.ConventionalBrakes.ps1`: 300 checks.
- `Test.Runtime.ps1`, using the packaged 0.4.6.5 Dockside bundle: cleanup 145,
  quartering 115. `conventional` passes its own sub-reports, then stops at the
  known Car Changer `TypeLoadException`. The base core stops identically.

## Gaps

- Not seen in game. Things to check there:
  - texture stretch on the bunker sides (UVs are kept, so the texture
    stretches 20%);
  - rear walk/item surfaces if the native mesh colliders are unreadable at
    runtime;
  - shovelling and refilling;
  - coupling at the rear;
  - pony/bunker frame look.
- Added bunker plate steel (~60 kg) and the centre-of-mass shift are not
  modelled.
- Each conversion copies ~22 native meshes, which may cause a brief hitch.
- Lamps, steps and handholds: lamp heads move with the beam; bunker-side
  handholds stretch with the side sheet. Tell me if James wants either
  changed.
