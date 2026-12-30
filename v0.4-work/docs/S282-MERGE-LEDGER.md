# S282 → S060 merge ledger

Opened 8 December 2026. Target line: `development-0.4/v0.4-work`, branch
`0.4.0-release`. Section A was ported on 9 December 2026 (see the port log);
the other rows record a decision to make or a port to do.

## Basis

- S060 forked from S282 1.10.1, commit `65c8e8a` (19 October 2026).
- S282 compared at `3.2.x-indev` `ef333760` (3.2.0-rc6, 8 December 2026),
  read from the shared database at `B:\GitHub repo\rearranged-s282-b99` and
  the `rearranged-s282-multiplayer` worktree. That is 552 non-merge commits and
  about 31k changed lines since the fork.
- No Git merge is possible in practice. Only `B99PhysicsState.cs`,
  `ConventionalPhysics.cs` and `Patches/BogieAxlesPatch.cs` are still shared,
  and S060 already carries the parts of them it needs. Every port below is a
  hand-adapted change to S060's own code, citing the S282 commit it follows.
- Review was by reading source only: nothing was built, run or tested in game.

## Status key

`todo` agreed, not started · `decide` needs James's call · `check` in-game
verification only · `ported` done (record S060 commit) · `skip` not applicable

## A. Fixes to port

| # | S282 commit | Problem in S060 | S060 sites | Port | Status |
|---|---|---|---|---|---|
| A1 | `435f73af` (+ `91f82ed6`, `9ef7b7bd`, `6dfbd155`) | 0-6-0 Tender spawns `RearrangedS282_ShortenedTender`. Packs before 1.0.2 lacked `CarLightsOptimizerProxy`, so native `TrainCar.Awake` stopped part-way with a NullReferenceException; `AttachTender` then uses `tender.frontCoupler` without a check. | `S060TenderConversion.AttachTender` | Add S282's `FinishedSetup` check (rb, both couplers, SimController, bogie bodies); delete the unfinished car and log. State the Shortened Tender 1.0.5 minimum in README and `docs/S060-TENDER.md` (1.0.5 also restores the stock hatch and load displays, controls and buffers). | ported |
| A2 | `59db7c23` | `ExternalInteractableLoaded` handlers rethrow inside DV's event, skipping later subscribers and failing `LoadExternalInteractables` each time the player comes near. | `S060FairlieCab.ApplyExternal`, `S060XvHtvBunker.ApplyExternal`; audit `S060XvHtvPresentation`, `S060ConventionalStretch`, `S060TenderConversion`, `S060OilCups` | Subscribe through wrappers that log once per car and return; keep the direct setup call throwing so a failed setup still rolls back. | ported |
| A3 | `bf0fee2b` (`NativeChainReset`) | S060 moves the rear chain and updates `ChainCouplerInteraction.originalLocalPosition`, but not `ChainCouplerFixPositionBug.initialLocalPosition`, which DV writes back on every `OnEnable`. `ChainCouplerVisibilityOptimizer` disables chains out of view beyond 50 m, so the moved chain probably snaps to its stock place. | `S060ConventionalStretch`, `S060TenderConversion.ShiftRearCoupling`, `S060FairlieSupport.MoveCouplingVisuals`, `S060MeyerSupport`, `S060XvHtvSupport.MoveRearFittings`, and each restore/rollback | Add `S060ChainReset.Follow(mount)` on chain and hose mounts after every move, restore and rollback. Untested in S060: in game, drive more than 50 m away and return. | ported |
| A4 | `253396bd` (`JointAnchorRestoration.TurnToRest`) | `Reanchor` reassigns Dynamo and BrakeCompressor hinge anchors at their current angle. S282 traced the same pattern to the "ghost dynamo": with the switch ON, the rest frame is re-captured at 90° and the spring drives it to 180°, where it reads off and flickers. | `S060XvHtvPresentation.Reanchor` (apply and restore) | Wrap each hinge write in a rest-pose turn and return. Untested in S060: in game, convert to XV HTV with the dynamo ON, then convert back. | ported |

## B. Smaller fixes to decide

| # | S282 commit | Issue | Status |
|---|---|---|---|
| B1 | `d9e5ba45` | `S060MultiplayerSync.IsClient` includes the bridge-startup `Blocked` role, and `DeferAutomatic` uses it. With DV Multiplayer enabled but S060's bridge failing, saved arrangements are not restored in plain single player. S282 split out `IsConfirmedClient` for load decisions. | ported |
| B2 | `68622b73` | `S060Lifecycle.SavingState` can throw (`RecordWheelStates`: "Invalid S060 wheel condition") and abort the whole world save. Catch per car, log, and drop only that car's wheel record. | ported |

## C. Features James wants

### C1. Compound cab gauges: HP on CHEST, plus an LP receiver dial

S282 references: `dddad39e` (HP on CHEST, 0–8 bar LP dial), `ec840fea` (LP dial
housing copied from the CHEST dial's piece of the glass mesh).

Status: `built 30 Dec 2026` (`S060CompoundGauges`, audit `compound-gauge`); not yet seen in the game.

- **HP on CHEST:** `no change needed`, confirmed in code. S282 needed a reader swap because its native
  `steamEngine` is the LP stage. In S060 it is the other way round:
  `steamEngine` is the HP stage on Meyer, XV HTV and the Fairlie
  (`MeyerRuntime.HpId`, `S060EngineBank.HighPressure => Main`), and
  `MeyerNativeStage` writes the HP chest pressure to the native
  `steamChestPressureReadOut`. So the CHEST dial should already read HP.
  Confirm in game on all three. If it does not, find which reader is remapped
  (for example `S060ArticulatedPresentation.Remap`) rather than add a swap.
- **LP receiver dial:** `built`. As planned: Port the method, not the geometry: copy an
  existing cab dial face and hub plus the CHEST dial's housing piece, place it
  above CHEST, add a cloned `IndicatorGaugeLagging` reader over 1–9 bar abs
  (a 0–8 bar print) on the LP engine's `STEAM_CHEST_PRESSURE` (the
  `meyerLpEngine` / auxiliary slot), and append it to the cab's
  `IndicatorPortReadersController`. Build it a few frames after the interior
  loads; clear it on a non-compound switch, interior unload and destroy.
- **S060 survey (done, see HANDOVER):** the S060 cab's dial and glass mesh names and
  the face UVs (S282 used `s282_gauges` and `s282_glass`); whether the S060
  cab has a 0–8 bar print to copy; and the Fairlie, which has its own cab
  (`S060FairlieCab`) and needs a separate placement.
- **Multiplayer (checked in source):** the host sends every port, LP included. Originally noted: guests may see 0 on the extra dial if the LP port is not
  replicated (an S282 note too). Check this.

### C2. S060 engine power matrix

S282 references: `6b6cc83f` (read-only physics table), `919cecee`,
`cc2e4d07` and `6d143bb9` (tuning it informed). S282 runs its production
`CompoundSteamCycle` offline per layout at 5, 30 and 60 km/h against the stock
engine and grip, after cross-checking a single stage against native
`MeanForceN` (0.989).

Status: `ported` (first run, 9 Dec 2026). Results, method and findings are in
[POWER-MATRIX.md](POWER-MATRIX.md); rerun with `Test.PowerMatrix.ps1`. Its
single-stage cross-check found the compound stage gives 1.09–1.62× native pull
with identical cylinders, so retune that before choosing C3's flow figure. The
original plan follows.

- A `Validate.PowerMatrix.ps1` plus `tests/PowerMatrix`. It compiles the
  production `MeyerCompoundCycle.cs` and `S060SteamCalibration.cs` and runs
  every arrangement: 0-6-0, 0-4-0, 0-6-2, 0-8-0, 0-10-0, Tender, Meyer,
  XV HTV, Fairlie, Dockside, and the Shay and Dryope geared drives.
- Columns: start, 30 km/h and 60 km/h pull; steam kg/s; ratio to the stock
  S060; ratio to live grip; receiver bar on compounds; and, if C3 goes ahead,
  boosted columns.
- First gate: the single-stage cross-check against the native S060 engine,
  before any tuning is trusted.
- Inputs come from S060's own runtime capture or trace output
  (`S060ArticulatedTrace`, `S060TraceCaptureWindow`), with the capture hash
  recorded.
- Known gaps to state in the output: boiler pressure drop (S282 does not model
  it either), geared-drive ratios and losses, and the Fairlie's shared boiler
  across two bogies.
- Retune flows, chests and receivers only where the table shows a clear
  outlier. Each change goes in its own commit with before and after rows.

### C3. Boiler pressure option in root UMM settings

S282 reference: `PowerBoost.cs` (`ef68129b`, `6d143bb9`). S282 adds +2.8 bar to
both safety-valve pressures, scales firebox coal capacity ×1.2 (with matching
combustion rate and heat), scales regulator steam flow ×1.2, and halves the
explosion-curve climb with health. It edits the loco's own definitions and the
live components together, restores the exact originals on switch, rollback and
pool, and has the host decide in multiplayer. S282's `6d143bb9` found that
pressure alone gave little gain at speed until steam flow was also scaled.

Status: `built 9 Dec 2026` (S060PowerBoost; see HANDOVER). Point 5, the gauge range, is still open. James asked for:

- one checkbox in the root S060 UMM settings;
- about +3 bar boiler pressure;
- the explosion threshold lowered to 60% on the damage curve.

Points to settle before porting:

1. **Explosion margin: decided 8 Dec 2026.** James chose S282's 40%. Port
   `HalvedMargin` as is: halve the explosion curve's climb with health while
   keeping its 0% value. A boosted boiler at working pressure then explodes
   below about 40% body health instead of about 20%. Low-water (crown sheet)
   explosions are unchanged. Confirm the 40% figure against S060's own native
   curve when porting.
2. **Firebox and flow scaling:** include them as S282 does, or pressure only?
   The C2 matrix should decide this.
3. **Scope: decided 8 Dec 2026.** James chose converted arrangements only.
   The stock S060 is never boosted, matching S282's exclusion of its native
   2-8-2. Switching back to stock restores the exact original boiler and
   firebox values. The Shay and Dryope geared drives still need their own
   check in the power matrix.
4. **Compound interaction (found 9 Dec 2026, after the HP intake fix
   `a2e655d5`):**
   - **Pressure:** the extra pressure reaches the compounds without new code.
     `MeyerNativeStage` passes the live boiler pressure to
     `MeyerCompoundCycle.Advance` every tick, and the native-law HP intake
     fills the chest up to that pressure.
   - **Flow:** a flow boost does not reach them. The cycle copies its maximum
     flow once, when it is built (`Stage.MaximumIntake` is readonly; Meyer and
     XV HTV cycles come from `S060SteamCalibration.*.CreateCycle`), so a
     PowerBoost-style write to `throttleMaxFlow` would change only the native
     readout and `BlastCapacity`. Give the cycle a settable intake scale that
     the boost sets and restores, and include it in the power matrix.
5. **Gauge and readout:** read S060's native safety-valve pressure and the
   cab gauge's maximum from the live definition, and confirm the gauge range
   covers the boosted pressure.

## Not applicable or already present

- **Already in S060:**
  - slip-schema and RPM leases (`25b5ae4f`);
  - independent-drive force fallback (`f66aa743` part);
  - the multiplayer stock-axle baseline guard (`B99PhysicsState`);
  - ZCouplers 2.4.2 handling (`64cd7b9d`);
  - mass refresh after a capacity change (`S060MeyerCapacity.RefreshMass`);
  - building oil cups after the interactable controllers start (`bad2503a`);
  - Unity-null checks on oil-cup consumers (`5c75f89c`).
- **No equivalent in S060:** body length and its save, load and seating work;
  boiler resizing (`0aafbd3c`); the OBJ loader; Model Tweaks/Delta; Loco
  Ownership; the Realistic Firing boiler replica (`92b35155`); the air-hose
  reconnect (`4fe5b627`); the LMS gadget teardown fix (`9bd610c6`).
- **S282-only:** arrangement, cosmetic and fixture work for the 2-2-2,
  turbines, three-cylinder layouts, Mallets, Franklin and Erie; release copy;
  test fixtures.

## Port log

| Date | Item | S060 commit | Validation | Game-tested |
|---|---|---|---|---|
| 9 Dec 2026 | A1 tender spawn guard; README and S060-TENDER name Shortened Tender 1.0.5 | this commit | runtime build 0 warnings/errors | no: try a pre-1.0.2 pack and 1.0.5 |
| 9 Dec 2026 | A2 `S060EventGuard` on interior/external events in ConventionalStretch, Tender, FairlieCab, XvHtvBunker, XvHtvPresentation, OilCups | this commit | Functional 258, Multiplayer 219+63+32, XV HTV offline 45,900 pass; handlers not exercised | no |
| 9 Dec 2026 | A3 `S060ChainReset.Follow` after chain moves and restores in ConventionalStretch, Tender, Fairlie, Meyer, XvHtv (front and rear) | this commit | as above; not exercised | no: drive more than 50 m away and return on each |
| 9 Dec 2026 | A4 `S060HingeRest` around XV HTV `Reanchor` (Dynamo, BrakeCompressor) | this commit | as above; not exercised | no: convert with the dynamo ON, then back |
| 9 Dec 2026 | B1 `IsConfirmedClient` / `MayRestoreSaved`: saved-car restore runs under the bridge-startup lock; random, automatic and player changes stay locked | this commit | Multiplayer core 67 (4 new), bridge 219, ports 32; Transactions 47; Functional 258 | no: enable DV Multiplayer with a broken bridge and load a single-player save |
| 9 Dec 2026 | B2 save postfix contains failures per car: bad wheel condition keeps the last recorded states, any other failure skips that car's S060 record; logged once per car | this commit | runtime build 0 warnings/errors; not exercised | no |
| 9 Dec 2026 | C2 power matrix: `Test.PowerMatrix.ps1`, `tests/Articulated/PowerMatrix.cs`, `docs/POWER-MATRIX.md` | this commit | 585,100 probe checks; stock rows equal the native envelope | not applicable (diagnostic) |
