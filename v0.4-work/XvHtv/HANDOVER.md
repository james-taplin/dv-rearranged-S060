Checkpoint (21 December, 0.4.0 release prep): track steering now reaches DV's tightest curve, about R33.4, with the engine frames kept rigid (James's choice). Measured from the carrier chord (-2.24/+4.16 m), R33.4 needs 179 mm and 8.09 deg at the end axles and 110 mm at the inner axles. The limits are now +/-185 mm with +/-8.5 deg at the ends and +/-115 mm at the inner axles (S060XvHtvPlan), so about R32 still tracks. Crank webs, axleboxes and the hollow-tube bore are still sized for the old clean-running envelope (37 mm / 2 deg / 26 mm, kept as Clean* constants), so tighter poses may visibly clip. Middle axles stay fixed (about 5.5 deg off the tangent at R33.4) and inner axles still slide without turning. The radio and Options names drop "sketch". Runtime builds clean; XvHtv/Test.Offline.ps1 passes 45,968 checks / 794 poses (build/xvhtv/offline-20261221-143146), including an analytic R33.4 reach check and left/right R33.4 samples. MotionPlayer probe updated but not re-run. Not installed, pushed or published; James owns in-game acceptance.

Latest installed state (27 November): [0.4.6.6-indev](../docs/INTEGRATION-0.4.6.6.md) adds the 0-6-2 bunker, 20% longer with coal 1,440 kg (1.2x native 1,200), to 0.4.6.5. Core C4262CA2; bunker audit 3,345, XV 45,892 and Fairlie 37,593 pass. Installed; James owns in-game checks.

Latest installed state (27 November): [0.4.6.5-indev](../docs/INTEGRATION-0.4.6.5.md): VR shader swap regression fix plus native valve-gear material on new steel meshes (core F5229F87). Installed over 0.3.8-mp (backed up). The 0-6-2 20% bunker is in a separate builder (codex/bunker-062-20261127). James owns in-game checks.

**Installed 0.4.6.4-indev has a regression** (fences/world textures break after a Meyer or Dockside loads). Fix staged 20 November as [0.4.6.5-indev](../docs/INTEGRATION-0.4.6.5.md) (ported 0.3.x b1e857a; core 1BACC65B; XV 45,892 and Fairlie 37,593 offline checks pass). Staged only; replace the installed 0.4.6.4 when James authorises.

Latest staged state (19 November): [0.4.6.4-indev](../docs/INTEGRATION-0.4.6.4.md) ports the missing 0.3.x fixes (VR stereo shader on all six bundles, conventional native brakes, native rods/guide oil cups, pipe sweeps, Meyer slip sparks and buffer compression/coupled spacing incl. 0.3.5 hotfix f35266f). Core 4F8676A4; XV 45,892 and Fairlie 37,593 offline checks pass with the other affected suites. Installed 19 November at James's request (payload and settings hash-verified; 0.4.6.3 backed up in build/integration-0.4.6.4). James owns VR, gameplay and live multiplayer testing.

Latest installed state (18 November): [0.4.6.3-indev](../docs/INTEGRATION-0.4.6.3.md) merges the Saxon XV HTV (e1e6a3d) and Fairlie (69035e5) in-game fixes from James's 0.4.6.2 testing. Core EB7871B0, rebuilt Fairlie bundle 7BDBF5E0. Fresh offline checks on that exact core: XV 45,892 / 790 poses, Fairlie 37,593 / 24 poses with zero contacts. Installed with payload and settings hash-verified; 0.4.6.2 is backed up in build/integration-0.4.6.3. James owns gameplay/live multiplayer testing.

Latest follow-up (18 November): collider and grab check at James's request. The native front-end walk/item surfaces (front steps and their climbing triggers, buffer-beam platform, stack, front fall safety) now move with the front shift. The XV tank walk/item boxes drop to the native 2.80 m top, beneath the hatch lids. Core `BA3270DB…` passes 45,892 checks / 790 poses; the previous core `9F34E47A…` fails the new check. Committed locally only.

Earlier follow-up (18 November): the native brake-compressor valve and its "AirPump" label now follow the stretched tank front, with the same joint re-anchor as the dynamo valve. Core `9F34E47A…` passes 45,864 checks / 790 poses; the previous repair core `0D5EC9BF…` fails the new check. Committed locally only on the same branch. James owns the in-game check.

Previous repair (18 November): in-game repairs from James's testing of installed 0.4.6.2-indev, on branch `codex/xvhtv-fix-20261117` (worktree `development-0.4-xvhtv-fix`, from `1ef590d`). Core `0D5EC9BF…` passes 45,845 checks / 790 poses plus engine and selection checks; the installed `E84DD93F…` core fails the new audit. Committed locally only: not integrated, version-bumped, packaged, installed, pushed or published. James owns gameplay acceptance.

Latest staged state (17 November): [combined 0.4.6.2-indev](../docs/INTEGRATION-0.4.6.2.md) adds XV HTV finish commit 2a0152e (level boiler, fitted pipework, native inner brakes) to the Fairlie 0.4.6 repairs; the earlier 0.4.6.1 ZIP predates it. Core E84DD93F builds cleanly; fresh offline checks on that exact core pass XV 51,046 checks / 790 poses and Fairlie 37,042 checks / 24 poses with zero contacts. Installed 17 November at James's request (payload and settings hash-verified; 0.3.7-mp backed up in build/integration-0.4.6.2). James owns gameplay/live multiplayer testing.

Latest staged state (16 November): [combined 0.4.6.1-indev](../docs/INTEGRATION-0.4.6.1.md) explicitly includes XV HTV repair a5a8762 and the validated 0.4.6 Fairlie repairs. The requested commit is already an ancestor; no cherry-pick/new merge commit was needed. Version-aligned core/adapter build cleanly; fresh XV native/DVCC validation passes 41,408 checks / 790 poses. All 121 runtime C# files and six bundles match 0.4.6, retaining its Fairlie evidence with original provenance. Complete ZIP staged only; installed metadata remains 0.3.6-mp. James owns gameplay/live multiplayer testing; installation is separately authorised.

Latest installed state (14 November): [integrated 0.4.5-indev](../docs/INTEGRATION-0.4.5.md) preserves commit 2c1c383 and adds the 0.3.5 optional multiplayer integration with guest boiler-state protection. The integrated DLL passed 19,146 model/native checks across 790 poses. Package and installation verified; James owns gameplay/live multiplayer acceptance. Earlier no-install statements below are historical.

# Saxon XV HTV sketch — 0.4 development

## Current: front colliders and hatch-lid clearance

18 November 2026, same branch, on top of `e558289`. James asked for a check of
the colliders and grab targets. It was checked against the actual native S060
colliders, read from `resources.assets` with UnityPy (read-only), and against
DV's decompiled `GrabberRaycasterDV`, `GrabHandlerHingeJoint` and
`TrainCarColliders`.

The moved dynamo and compressor valves need no change:
- Each valve's `collider`, `GrabHandlerHingeJoint`, `ValveHandSnapper` axis and
  model are children of the jointed `C_` control, so they move with it.
- The grab handler works from its own transform at each interaction, not a
  cached pose.
- The native `[collision]` body box (Train_Big_Collider) already encloses both
  valves on a stock S060, so that layer does not block grabs. The XV rigid-body
  proxies are harmless for the same reason.
- No XV walk/item box covers either valve, and both are within the grab
  limit's 1.5 m of the front deck.
- `[items]` (Train_Interior) hits are filtered out of the grab raycast.
- DV reparents `[walkable]`/`[items]`/`[camera dampening]` under the persistent
  `car.interior` holder, so the XV extensions found there do not depend on
  the cab being loaded.

Two real problems were found and fixed in `S060XvHtvSupport`:
1. **Stale native front surfaces.** Every native walk/item collider lying wholly
   ahead of the native tank front (car-space min z > 2.85 m) stayed at the
   stock front, between the XV cylinders and the front engine. These are:
   - the front step ladders (7)/(8), with their climbing triggers;
   - `front_platform_F`, the `bumper_F` set and the step treads;
   - the stack posts, standing 0.7 m above the boiler;
   - the drilling disablers and the front fall-safety trigger.

   The meshes for all of these move by the front shift, so
   `MoveFrontSurfaces` now moves the colliders too. It runs before the XV
   extensions are added, it excludes them, and it is restored by the existing
   `moved` list. The native cylinder surfaces (from 2.72 m) stay with the
   retained cylinders. Whole-car mesh colliders and the side fall-safety
   strips stay.
2. **Tank walk box over the hatch lids.** The XV walk/item tank boxes reached
   2.83 m, over the native lid collider (2.822–2.837 m), whereas the native
   tank surface is 2.80 m. They are now 2.80 m. The rigid-body proxy keeps
   2.83 m.

Checks: the measured stock surfaces are added to the fixture as inactive roots,
as in game. The checks cover:
- the move by exactly the shift;
- the surfaces that should stay;
- XV extensions left in place;
- restore to the stock pose;
- the 2.80 m and 2.83 m tops.

Candidate: `build/xvhtv/colliders-20261118/runtime/RearrangedS060.dll`, SHA256
`BA3270DB40438503FBA2B30A14845F26BCDD935EA65C6214AB9598EB4A45A96D`, with zero
warnings and zero errors. Offline run `build/xvhtv/offline-20261118-094735`
passes **45,892 checks / 790 poses**. The previous core `9F34E47A…` fails at
the front ladder collider
(`build/xvhtv/colliders-20261118/old-core-9F34E47A-model-validation.json`).

Gaps:
- `GrabberRaycasterDV.sphereCastMask` could not be read from the assets, so
  whether Train_Walkable blocks grabs is inferred, not measured.
- The whole-car camera-dampening mesh and the side fall-safety strips still
  match the stock length.
- The unlicensed-player walk/teleport blockers (±4.5 m) do not cover the
  extended front or bunker.
- Not tested in game: climbing the front steps, standing on the buffer-beam
  platform, and grabbing the hatches and valves.

## Previous: brake-compressor valve follows the stretched tank front

18 November 2026, same branch and worktree, on top of `c003bd9`. The earlier
repair found that the native `Interactables/BrakeCompressor` Rotary (stock root
near x -.84, y 2.60, z 3.11) stayed at its stock pose, inside the tank now
stretched past it, so only its keyboard binding worked. The stock valve sits
on the native air pipes just ahead of the left tank front. XV already moves
those pipes (`s060_air_pipes_1`) and the stretched tank front by the full front
shift, so `S060XvHtvPresentation` now moves the valve and its "AirPump" label
by the same shift. It then re-anchors the valve's HingeJoint with the existing
`Reanchor`, as for the dynamo. Restore and unload re-anchor both controls at
their stock poses.

Checks:
- The emitter/control check covers the compressor valve and its label.
- The active-joint fixture now runs for both valves.
- The moved valve lies 0–300 mm ahead of the stretched left tank's front face
  at its own height.
- The audit reloads the car's external set after the joint fixtures, so the
  renders show the moved controls: `repair-full-compressor-valve-L.png` and
  `-front.png` (red markers).

Candidate: `build/xvhtv/compressor-20261118/runtime/RearrangedS060.dll`, SHA256
`9F34E47A38172F4B5677F4777EBEDEA52511A0A99BE44878BE53714ED6C40A7D`, with zero
warnings and zero errors. Offline run `build/xvhtv/offline-20261118-093405`
passes **45,864 checks / 790 poses**. The previous repair core `0D5EC9BF…`
fails at "Native emitter/dynamo control follows its actual lowered fitting:
BrakeCompressor" (`build/xvhtv/compressor-20261118/old-core-0D5EC9BF-model-validation.json`).

Gaps: the joint re-anchor is verified in the editor only. Grabbing and turning
the valve by hand in game, and whether its in-game collider/hover target follows
the moved root, still need James's check. Version stays 0.4.6.2-indev. Committed
locally only: not integrated, packaged, installed, pushed or published.

## Previous: in-game repairs after James's 0.4.6.2-indev test

17–18 November 2026. James tested installed 0.4.6.2-indev and reported nine
problems (screenshots and a video). He authorised fixes with local commits
only, in a separate worktree/branch; the integrating session handles version,
packaging and installation. Version stays 0.4.6.2-indev. No DV launch.

Root causes and fixes (each has offline checks; renders reviewed):

1. **Z-fighting under the running board by the cab ladder.** The new strict
   same-facing coplanar scan (`XvHtvRepairAudit`) found authored surfaces
   sharing native planes. The running-plate edge sat between the native tank
   skirt faces (x 1.242/1.253): the plate is now ±1.23. The firebox enclosure
   duplicated the retained cab ashpan sides (x .533) and the in-cab casing
   top (y 2.88): its upper walls stop at the cab front, and the lower ashpan
   continues under the cab at x .56. The bunker floor met the bunker front/side
   and rear-beam faces, and is now inset. The native lubricator's mounting face
   lay in the deck underside, so it now hangs 20 mm lower with its gauge glass.
   Under the cab the frames stop below the retained body's 1.21 m cut. The
   template and the full preview (retained cab/interior) now pass with no
   authored deck/bunker/firebox/frame coplanar pair.
2. **"Return cranks" were the end wheels' fixed crank webs** (James confirmed
   with a render: "short hub arm"). These sat 160 mm outboard of the wheel boss,
   and in perspective the shaft stub read as a separate arm. The web now sits on
   the boss, offset 55 mm: full 37 mm sideplay plus 2° yaw at the 0.41 m web
   radius. The journal still crosses the 1.08 m rod plane. Main-driver return
   cranks are unchanged; their eccentric rods attach (checked by render).
3. **Warped front steam pipes.** The old sleeve sheared 175 mm sideways over a
   100 mm drop. It is now a straight round reducer directly under the native
   neck, using the Fairlie's working method at the measured neck radius. The
   pipe starts flush with the sleeve wall and descends vertically through a
   deck aperture. Apertures come from `S060XvHtvPipes.Holes`, used by both
   production and the deck-contact check.
4. **Water hatches not over the openings.** James's October probe report shows
   each in-game `C_WaterHatch` Lever owns a Rigidbody and HingeJoint, so a
   moved and scaled parent left the lid at its stock pose. Native-first fix:
   nothing moves the hatches now (`S060XvHtvHatches` removed). `TankZ` is the
   identity up to z 0.45 and stretches only between there and 2.40, so the
   filler opening, native lid, refill target and water indicator coincide.
5. **Stray red wheel mid-tank (left).** This is the dynamo Rotary, also jointed
   in game. After its move, `S060XvHtvPresentation.Reanchor` calls the native
   `ControlImplBase.ResetParent` and then reassigns the joint's unchanged
   anchor. Measured in Unity 2019.4: reassigning the same connected body is a
   no-op, but reassigning the anchor makes auto-configure recompute it. The
   same runs on restore. This is checked on an active fixture using the actual
   `RotaryNonVR` with a Rigidbody and HingeJoint.
6. **Artefacts where the pipes meet the cylinders.** As James suggested, these
   are now internal. The HP admission ends rising squarely into the deck above
   the HP chest, and the LP return starts there, inboard. The LP chest flange
   and the stock branch-socket ring on each native cylinder casting are no
   longer drawn.
7. **Coal below the hopper frame.** A converted full stock bunker is 2,200 of
   5,500 kg (40%), which selected native stage 5, beneath the hopper frame. XV
   stages now switch by visible hopper height ({.02,.04,.06,.26,.555,.855},
   passed through the native DVCC helper). At 40% the coal top sits at
   2.85–3.15 m.
8. **Dark squares on the first and last drivers.** These were the 20 mm
   Klien-Lindner outside-frame posts and crowns. They are removed.
9. **Void under the front.** The open chassis behind the front buffer beam is
   closed by a front frame stretcher (±.86 m, below the deck, clear of the end
   wheel flange). The main frames run forward to it; front sightline rays are
   checked.

Candidate: `build/xvhtv/repair-20261118/runtime/RearrangedS060.dll`, SHA256
`0D5EC9BF3327E69E54F252DD41709EC0893A9D21928CC8CE62B0C1AF8CD8B15C`, zero
warnings/errors. Full offline run at `build/xvhtv/offline-20261118-021130`:
**45,845 checks / 790 poses**, plus native engine envelope and selection/save.
The count is below the previous 51,046 because the scaled-hatch vertex/pose
checks and outside-frame window checks no longer apply; they were replaced by
filler-datum, joint, coplanar, sightline, crank-sweep, pipe and coal checks.
The installed `E84DD93F…` core fails the new audit (first failure: coal
stages; `build/xvhtv/repair-20261118/old-core-E84DD93F-model-validation.json`).
A worktree rebuild of the unchanged source (`792392D8…`, the path differs)
passes the old 51,046.

Notes and gaps: compiled from a separate worktree, so the DLL hash differs from
a shared-checkout build of the same source. Only `S060XvHtv*.cs` changed, and
`S060XvHtvHatches.cs` is deleted; Fairlie, Meyer and shared files are
untouched. The joint re-anchoring is verified in the editor, not in game.
Hatch lid/refill, dynamo valve use, z-fighting, coal display and all visuals
need James's in-game check. Unreported finding at the time: the brake
compressor Rotary (x -.85, y 2.6, z 3.11) sat inside the stretched tank and
could not be reached by hand. Fixed in the follow-up above.

## Previous: level boiler, finished pipework and native inner brakes

16 November 2026. James authorised fixes and a local commit only, then specified
lowering the forward boiler rather than raising the cab, and hiding the complete
frontmost/rearmost brake assemblies. Work remains on the consolidated 0.4 line,
`codex/consolidated-04-checkpoint-20261115`, based on `e7e74a9` plus the existing
staged 0.4.6.1 source. The separate Fairlie/version/integration edits are preserved
and excluded from this repair's commit. No install, push or DV launch.

- All boiler jackets and bands now retain their original native Y coordinates.
  The cab-end jacket is unchanged. The middle/front barrel and smokebox are
  lowered 450 mm from the previous sketch, removing the artificial rear-jacket
  shear. Cab, backhead and interior heights are unchanged. The hidden pressure
  shell follows the native centre at about 2.406 m. The firebox enclosure is
  narrowed to 0.54 m half-width, enclosing the measured native firebox (maximum
  half-width 0.448 m) without leaving a shelf above the lowered barrel.
  The rigid boiler collision extension is lowered to the same datum; native
  guidance and brake-force simulation remain unchanged.
- Stack, bell, smokebox door, headlamp/glass, dynamo, whistle and their existing
  particle/audio/control owners follow the lowered hardware. The two steam
  domes remain steam domes; the smaller forward fitting remains the sandbox.
  Both steam-dome upper profiles are shortened 25% above Y=3.16 m while keeping
  their native seating skirts unchanged. The safety emitter/audio position
  follows the shortened valve location. These are reference-proportioned sketch
  fittings, not a claim of measured historical dome dimensions.
- The HP pipes join measured native smokebox neck sections to the measured HP
  cylinder inlet lips. Existing `S060BodyPipes`, `S060SteamSleeve` and swept-pipe
  methods form the native-profile collars and smooth runs: 260 mm at the lower
  collar connection, gently reducing to 220 mm main outside diameter. The
  separate 170 mm LP return sits immediately inboard; its short cylinder lead
  uses a smooth cubic bend within the deck clearance. Generated surfaces use
  the bounded native dark-steel UV region. Pipe diameter is visual cladding;
  native steam/compound calibration is unchanged. Detailed historical internal
  port/valve passages are not reconstructed by these render meshes.
- The running plate has deliberate apertures at the front descents. Actual
  pipe vertices clear its remaining solid sections. Native smokebox normals
  are restored on untouched vertices after cutting the branch necks; otherwise
  the cutter's recalculation would flatten the triangle-expanded alias. Neck
  sections are measured from the complete donor before front-island selection.
- Stock shoes and calipers are fitted to the four inner axles (2..5 counted
  from the chimney). Both outer assemblies (axles 1/6) are absent as requested.
  There are four heated-shoe renderers and eight native calipers. Brake carriers
  share their axle's bounded yaw/sideplay while wheel rotation stays separate.
  This is visual fitting; native braking forces and guidance are unchanged.
  The existing native heat controller targets those four shoe renderers and
  restores its original array on conversion removal. DVCC `FromPath` obtains
  the original shoe renderer's material; the Saxon skin excludes these renderers
  so body repaint/explosion processing cannot substitute a skin derivative.

Final candidate: `build/xvhtv/finish-20261116/runtime/RearrangedS060.dll`, SHA256
`59CC186B5B517DD97026AEDA49C789D3ADBC78FEA3CBB7222B7B5ABC52C490FE`.
Compilation passed with zero warnings/errors. The exact DLL passed **51,046
checks / 790 poses** at `build/xvhtv/offline-20261116-010939`, using actual LMS,
DVCC and native types. New checks cover native boiler height/diameter, smokebox
normal preservation, complete inner brake sections/material ownership, absent
outer brakes, tapered HP geometry, fitted endpoints and deck clearances.
Fourteen renders include both whole-loco sides, front finish, boiler level,
cab junction, pipe runs and native brakes; these views were reviewed locally.

The earlier staged 0.4.6.1 DLL (`532D7366...`) fails the added unchanged-height
regression at `offline-20261116-004127`. During repair, the sleeve's generated
circle input was corrected to connected edge pairs; the LP lead was corrected
after 126 sampled deck contacts; visual review prompted native-normal retention
and the narrower firebox cover. Subsequent builds were for these concrete
corrections, James's outer-brake instruction and the stale collision datum.
No unchanged production rebuild
was made for documentation. Receipts pin the compiled inputs and evidence;
non-XV sources still match the staged 0.4.6.1 receipt. No duplicate version backup
or rollback installation is needed; the existing built ZIP remains available.

Offline brake material tests use a distinguishable emissive-capable source
material to verify ownership across paint/explosion/recovery. They do not prove
actual in-game brake temperatures or glow. James owns hot-brake, conversion,
particle/audio and gameplay acceptance. The previous automatic-player steering
evidence keeps its original DLL provenance; motion/guidance/physics sources are
unchanged by this repair. No extracted native artwork or DLLs are committed.

## Previous: repair after James's in-game screenshots

14 November 2026. Local commit on `codex/fairlie-0.4` only: no installation,
push or Derail Valley launch. This repair starts from `2c1c383` plus the existing
integrated working tree whose compiled sources match the installed B0E3482E
build receipt. The separate integration/multiplayer changes remain uncommitted
by this task. The exact tested candidate includes that baseline; the commit
contains only this Saxon repair and its fixtures/documentation.

- Motion components now belong to the active car, rather than DVCC render
  frames. The native engine crank port is required explicitly. Missing/nonfinite
  phase retains the last rotation while track steering continues. A separate
  private Unity player proves automatic `LateUpdate` delivery with inactive
  render frames, left/right curves, missing phase, moved/pitched/rolled body and
  missing track. This closes concrete ownership/phase gaps; the screenshots
  alone do not establish one exclusive cause of the earlier rigid wheels.
  Native bogie guidance and forces remain unchanged. End wheels still use the
  documented +/-2 degree yaw / +/-37 mm sideplay approximation, with fixed
  cranks/rods and separate hollow wheel-carrying axles.
- Replaced the schematic boiler/smokebox tubes with native LMS S060 jacket
  sections, bands, smokebox and dynamo residual geometry: 3,295 triangles in
  61 native smokebox/core islands. End jackets appear once; the clean middle
  jacket repeats at near-native length and texture density. A hidden lower
  closure and stepped firebox/ashpan enclosure block front/side/underside fire
  sightlines while leaving the cab firedoor view open. Cab and native fittings
  remain retained. No extracted game artwork is committed.
- Entire native left/right water-hatch assemblies are fitted to the stretched
  tank openings through DVCC transform mappings. Lid, hinge, handle, controller,
  refill target and blocker travel together. Native controllers remain owners;
  the fixture checks closed, 45-degree and 80-degree poses and restoration.
- Coal now follows the actual native `IndicatorModelChangerHelper`, its original
  reader and fuel port, with fitted copies of all seven native stages in native
  order (7..1). Empty fuel remains empty. Amount changes choose the proper
  stage; external unload restores the original stages and roots. The bunker
  remains 2.5 times stock length / 5,500 kg capacity.
- Native safety steam, dynamo steam/smoke and whistle roots follow their fitted
  hardware, together with native interior audio holders and the dynamo control
  and label. Original particle/readers/ports are retained. Existing front lamp
  glass lacked its matching body housing in the old preview: all seven native
  housings/brackets now follow DVCC in both source LODs. Position/shape evidence
  points to these exposed glass fragments for the reported floating wedges;
  actual native buffer head reparenting and asymmetric/full/zero compression
  pass. No evidence justified changing the buffer-stem extension arithmetic.
- Retained native rod profiles, separated the native crosshead casting from
  its piston shank and preserved the casting's native side-profile proportions.
  The 0.90 m guides cover the full casting throughout its stroke with about
  26 mm end margin. The earlier 0.80 m guides fail the added coverage check.
  Heusinger linkage layout remains a sketch, not a historical valve-event
  reconstruction. Native cylinders, cranks and wheels remain reused.
- Removed oil shelves/stays and fixed seats. The existing twelve oil circuits
  now use upright moving markers on the measured native big-end cap surfaces:
  two cups per driven axle. This follows James's newer 28 October source policy
  in `S060OilCups.cs` / `S060OilingTopology.cs`; the four extra guide cups described
  in the older `docs/OILING-0.13.0.md` are superseded. Circuit IDs and amounts
  remain unchanged. Native cup meshes in the preview verify 195 poses and
  thread seating; that render fixture does not exercise functional oil controls.
- Each car derives its own copies from the current native paint. Only removed
  step AO footprints and the duplicated panel numberplate AO are repaired from
  adjacent same-panel paint. The actual 3D plate is retained once. Cropped side
  textures repeat at native longitudinal texel density; normal/detail handling
  preserves the native shader maps and independent tiling-detail transforms.
  Stock source textures/materials are never edited. Repaint, explosion/revert
  and disposal are checked. Cached normal materials remain alive through an
  explosion; DVCC appearance is disposed before derivative textures are freed.
  Earlier tiny-patch UV remapping is removed. Brown patches on the rear bunker
  cheeks remain: these are native irregular rust/weathering on constant-Z faces
  (UV U .647638.. .696728 / V .195429.. .242652), outside the removed step AO.
  Those faces translate without stretching their physical texture scale.

The exact final DLL is `build/xvhtv/gameplay-repair/runtime/RearrangedS060.dll`,
SHA256 `5C03A34D173902B90F68BDA0145F37A75CE48B3FA07ECE364B3B278B8C4ED80B`.
The frozen integrated source snapshot and build receipt live in
`build/xvhtv/gameplay-repair`. Release compilation passed with zero warnings and
errors. No non-XV compiled source differs from the B0 integration source receipt.
Compound calibration, native simulation, stores and mass estimates are unchanged.

Fresh evidence:

- `build/xvhtv/offline-20261114-232521`: **41,408 checks / 790 poses**, using
  actual installed LMS/DVCC and the exact DLL. Covers native shell/hatches,
  source skin immutability, GPU texture readback, paint/explosion restoration,
  native coal indicator callbacks, particle/audio placements, real native buffer
  controller compression, twelve cup markers, linkage geometry and track sampling.
  Both whole-loco sides, motion close-ups, front equipment, bunker and steering
  cutaways were visually reviewed. Nine renders and three cleaned panel crops
  are retained there as ignored local evidence.
  The runner now explicitly regenerates the native oil-cup input; its standalone
  extraction produced byte-identical geometry after this run, with no rebuild.
- `build/xvhtv/motion-player-20261114-232521`: **138 checks / five automatic
  Unity update frames**, exact DLL. Actual native Port/Bogie/point-set types and
  production motion component; active car-transform proxy, no `TrainCar.Awake`,
  rail forces, full conversion scene or gameplay. Measured curve yaw is about
  +/-1.871 degrees with full +/-37 mm sideplay; missing track returns neutral.
- `XvHtv/VALIDATION.json` pins evidence and source hashes. The tested integrated
  native audit also contains four pre-existing guest-state checks excluded from
  this commit; fixture hashes and that distinction are explicit in the manifest.
  Unchanged engine/group/selection evidence is retained from the B0 integration
  (66,591 / 203 / 236 checks), not claimed as a fresh run of this candidate.

The initial installed B0 baseline passed 19,146 / 790. Fixture-only failures
were a C# local-name collision and an obsolete fixed-oil-seat expectation. A real
explosion/revert material-lifetime failure was corrected before the passing
39,860-check intermediate run. Visual review then found repeated plate AO and
the guide-length mismatch; the added guide check failed the old candidate before
the final repair. These are distinct from James's gameplay acceptance.

James still owns in-game steering/conversion/pooling, hatch/refill interaction,
oil service, visible fire/coal, paint changes and audible/particle acceptance.
The offline tests do not establish those gameplay results. This task did not
install or push. A separate final installed-DLL observation differed from B0
and from this candidate; it is recorded without attributing it to this task.

## Previous: wheel clearance repaired and animation updated

14 November 2026. James identified broad blocks clipping the wheels in the
offline steering cutaway. They are the schematic leaf-spring blocks. The lower
servicing stays also crossed the upper tyre area, and the bearing blocks needed
more inward clearance for the steering wheelsets. This extends `8064b53` on
`codex/fairlie-0.4`; no install, push or DV launch.

- Spring blocks move from y=1.01..1.09 to 1.50..1.58 m, above the complete native
  flange sweep and below the 1.60 m deck underside. Servicing-stay inner ends
  rise from 1.28 to 1.53 m; the shelves and their oil-seat identities stay fixed.
- Axlebox centres move inward 40 mm, from +/-0.56 to +/-0.52 m. Their dimensions
  are retained. This clears a conservative end-wheel envelope with full 37 mm
  sideplay, 2-degree yaw and a complete wheel revolution.
- These are render fittings. Native guidance, fixed cranks, rods, hollow axles,
  phase, contacts, steam/compound calibration, stores and mass are unchanged.
  No historical suspension drawing or spring-force simulation is claimed.

The added regression fails the original exact `8064b53` DLL at the spring block
(`build/xvhtv/offline-20261114-202848`). The repaired exact DLL passes **19,142
checks / 790 poses**, with zero compiler warnings/errors. The 36 new checks
derive the full-revolution envelope from the actual fitted native wheel meshes:
spring/stay vertices stay at least 15 mm above it, springs remain below the deck,
and axleboxes have at least 10 mm conservative inward clearance at full steering.
Earlier tests did not assert those hardware clearances.

Candidate: `build/xvhtv/spring-clearance/runtime/RearrangedS060.dll`; SHA256
`6F7BFCD355AE8C82A364EDF96B1BB9E91C2524C69997F2E8B144DEADF54AE1A0`.
Fresh evidence: `build/xvhtv/offline-20261114-203111`. Both end cutaways were
reviewed. The immutable `8064b53` source snapshot plus only current XV HTV sources
and its build receipt are under `build/xvhtv/spring-clearance`; concurrent
Fairlie/exhaust edits remain excluded.

The requested 12-second front/rear animation is under
`build/xvhtv/steering-animation/output-clearance`: a fixed S curve with native
point-set sampling and 170 m minimum radius, actual steering scale, three crank
revolutions slowed for inspection. Amber shows fixed-axis cranks/shafts, cyan
the steering hollow tubes and silver the rods. Native source geometry is retained;
the body is hidden and materials recoloured only in the private render fixture.
Native assets, videos, frames and private render helpers are ignored build output.
This is offline mechanism presentation; James retains gameplay acceptance.

## Previous: track-driven hollow axles and fixed end cranks

14 November 2026. James authorized track-driven axle steering with separate
fixed drive cranks and hollow wheel-carrying axles, retaining native guidance.
This extends `a8c1f72` on `codex/fairlie-0.4`, still 0.4.5-indev. Offline validation
and local commit only; no install, push or DV launch.

- Inspected the installed `Bogie`, `PointSetTraveller`, `EquiPointSet`, rail
  connections and origin implementation. Native guidance remains bogie-level.
  `S060XvHtvGuidance` samples the native kinked point set at each movable axle's
  own longitudinal plane, including reverse track orientation and connected
  sections whose point ordering reverses. It uses a private reusable traveller;
  it never advances a native traveller, switches a junction or applies forces.
  Origin offsets are combined before conversion to float coordinates. Sampling
  is bounded to four plane-intersection passes, an 8 m correction distance and
  16 connected sections; unavailable routes return neutral presentation.
- End wheelsets 1 and 6 now steer from their own sampled tangent, rather than
  their carrier bogie's yaw. Existing presentation limits remain +/-2 degrees
  yaw and +/-37 mm lateral play. Axles 3/4 sample lateral position with +/-26 mm
  play and remain parallel to the frame; middle driving axles 2/5 stay fixed.
  There are no new physical bogies, joints, contact owners or force paths.
- Reuse the native `s060_Wheels_02` disconnected islands: wheel forging on the
  swivelling carrier; crank web, journals, centre cap and inner shaft on a
  separately rotating fixed-axis drive. Each source triangle belongs to exactly
  one alias. Crank webs move 160 mm outward for steering clearance; journals
  still cross the existing 1.08 m coupling-rod plane. Main-rod plane remains
  1.20 m. Rods attach to fixed outer cranks and retain native profiles/UVs.
  Hollow tubes have a 130 mm bore radius and 150 mm outside radius, a schematic
  allowance checked against the native inner shaft over the bounded motion.
  These dimensions are sketch fits, not archival bearing measurements.
- Native guidance/adhesion, HP/LP phase, compound calibration, quartering, wheel
  radius, stroke, bunker, stores and mass are unchanged. This is a more faithful
  moving mechanism, still without hollow-shaft/Cardan force or flange-contact
  simulation. On the synthetic 170 m arc, end tangent yaw is about +/-1.871
  degrees. The native two-carrier chord asks for about 45.9 mm end displacement,
  clamped to 37 mm; inner displacement also clamps to 26 mm. Do not claim exact
  six-wheelset rail alignment or historical minimum-radius acceptance from it.

Baseline evidence is the preceding exact `a8c1f72` candidate, 14,190 checks /
774 poses at `build/xvhtv/offline-20261114-134941`. The revised candidate passes
**19,106 checks / 790 poses**, zero compiler warnings/errors; SHA256
`8B948E5C06892C0E60CDC60ABB82C999F5C2274909C45C3B93C797114FF8779D`.
Candidate: `build/xvhtv/steering-revision/runtime/RearrangedS060.dll`.
Evidence: `build/xvhtv/offline-20261114-173615`, including `track-guidance.csv`,
both end steering cutaways and whole-loco renders, visually reviewed. Cutaways
hide the body for inspection and use poses sampled from the native 170 m fixture.
The 16 native point-set poses cover straight, both curve directions, a tighter
90 m curve, an S curve, reversed point ordering, a translated/rotated origin,
and connected reversed sections. The 774 full-cycle poses retain frame/window,
wheel/stroke, source preservation, paint/explosion/restore and existing LMS/DVCC
checks, adding fixed-crank invariance, hollow-bore clearance and coupling eyes.

Fixture corrections: native WorldMover exposes an origin property, not a field;
the managed OriginShift backing value is temporarily used/restored offline.
Reflection must explicitly supply the traveller constructor's optional bool.
The main axle's 1.20 m main-rod marker is not its 1.08 m coupling-rod plane.
Corrected those fixture assumptions rather than changing production to match.
The production authoring correction moved fixed crank webs outside the steering
wheel envelope; the final exact DLL was then validated as above.

An immutable `a8c1f72` source snapshot plus current `S060XvHtv*.cs` excludes all
concurrent Fairlie/exhaust work. Source/build receipts are under
`build/xvhtv/steering-revision`; native assets/binaries remain private and ignored.
Earlier engine/group/oiling/selection evidence retains its own provenance.
James owns game acceptance after a separate install request: observe both end
axles in left/right curves and reverse, turnout transitions, origin shifts,
derail/rerail and stock restoration. Offline checks do not establish gameplay
rail dynamics or safe curve speed.

## Previous: front equipment, 2.5x bunker and step-free side panels

14 November 2026. James requested compressor/ancillary equipment in the front
gap, a bunker 2.5 times its previous length with corresponding coal geometry
and stats, and removal of the side steps and their baked dark marks. This
extends `9a5aa61` on `codex/fairlie-0.4`, still 0.4.5-indev. Build, bounded offline
validation and local commit only; no installation, push or DV launch.

- The named native air-pump casting is relocated into the gap beneath the
  smokebox. It lies horizontally at 0.70 scale so it fits above the deck, with
  an air receiver, feet/cradles, delivery, drain and steam-feed pipework. These
  are render fittings; native compressor/brake simulation remains authoritative.
  There is no duplicate compressor simulation or additional dependency.
- The bunker shell stretches rearward about z=-3.499817 m. Its measured hopper
  rear was -4.211569 m; the extension is 1.067628 m and the shell length is 2.5x.
  Small handles retain their shape. The cab datum and 11.1 m wheelbase stay fixed.
  Rear beam, buffers/stems, lamps, coupler/chain/hoses, bounds, collision and
  native logic length follow the extension. Both ends must be detached and clear
  of other vehicles. Length over buffer faces is now about 15.728 m, reflecting
  James's custom bunker rather than the historical 14.660 m.
- `S060XvHtvBunker` uses the existing Fairlie native `MoveTransformsOnChange`
  method through an actual DVCC `ChangeObject`. The finite coal indicator's
  complete level-mesh hierarchy and native supply/refill root stretch together.
  Native controllers/materials are retained, including later external loads;
  clearing restores original transforms. No coal simulation or resource owner
  is cloned. Capacity increases from this sketch's 2,200 kg to **5,500 kg**.
  Live changes preserve actual kilograms; native restores use filled fraction
  at the selected capacity, as before. The firebed remains its separate resource.
- Added bunker plate steel is estimated at **454 kg**: added length times
  floor/shoulder width 3.75 m plus two 2.64 m side walls, 6 mm plate and
  7,850 kg/m3. End plates translate and are not counted again. Dry mass is about
  **75.054 t**, reference full mass **95.954 t** (8.5 t tank water, 5.5 t coal and
  the declared 6.9 t boiler/firebed inventory). Actual mass follows native stores.
  The existing reference body centre shifts aft to about z=2.279 m; vertical
  centre remains the existing 1.65 m approximation. These are explicit sketch
  estimates, not new archival weight measurements. Steam/compound calibration,
  wheel radius, stroke, contacts, oiling and guidance approximation are unchanged.
- Measured disconnected tank/bunker footpegs and their bolts are omitted from
  the runtime aliases. Broad side faces use a clean painted patch of the same
  native atlas (UV U .815-.855, V .35-.38), removing the baked step marks without
  editing shared textures or adding a texture dependency. These panels have
  simpler weathering. Native number plates, cab entry stairs, tank-front ladders
  and required oil-seat shelves remain. Native paint/explosion handling applies.

The baseline with the original running-gear DLL passed 12,956 checks before
authoring. The revised exact DLL passes **14,190 checks / 774 poses**, zero build
warnings/errors; SHA256
`C8E7F54BBDC8D7FF62D008598E348626DFB2A1BB11894D8F2634D1F0E18D245F`.
Candidate: `build/xvhtv/bunker-revision/runtime/RearrangedS060.dll`.
Final evidence: `build/xvhtv/offline-20261114-134941`, including whole-loco,
front-equipment and bunker/coal close-ups reviewed on both sides. The fixture
uses native coal albedo for its full-load illustration. It verifies every coal
level's transformed vertices and restoration, refill scaling, native capacity
and actual mass aggregation, rear buffer geometry, extended bunker surfaces,
removed peg projection and repaired UVs, plus retained cab/gear/DVCC checks.
The first length assertion used the inset lower side panel; it was corrected
to measure the actual hopper shell, excluding grab-rail overhangs. Production
geometry was not changed to satisfy that fixture correction.

Concurrent Fairlie/exhaust edits were excluded by building an immutable private
snapshot of committed `9a5aa61` plus only the revised `S060XvHtv*.cs` files.
The snapshot and source/build receipts are under `build/xvhtv/bunker-revision`;
no native assets or compiled binaries are committed. Earlier engine/group
evidence retains its own original source/DLL provenance in `VALIDATION.json`.

James owns gameplay acceptance after a separately authorized install: check
rear coupling/hoses/lamps, clearance on curves, native coal depletion and refill
to 5.5 t, shovel access and level changes, paint, hot/coupled save reload, and
stock restoration. Selection schema remains 8; removal retains the existing
native capacity-clamp behavior. Offline fixtures do not prove those game states.

## Previous: stock S060 running gear and corrected buffer preview

14 November 2026. James requested stock wheels, cylinders, rods and cranks after
reviewing the cab/tank repair, then highlighted an apparently broken fitting in
the offline render. This work extends `a6dfc4f` on `codex/fairlie-0.4` and keeps
version 0.4.5-indev. No installation, push or DV testing.

All twelve wheel faces now use readable native `s060_Wheels_01`/`02` geometry,
including counterweights, hubs, journals and the main-axle return cranks. Gauge
is unchanged. The mesh's measured tread band is 0.70662403 m (distinct from the
stock native physics radius 0.712128); it is fitted to the XV HTV's 0.700 m
rolling radius. Flange radius is separately larger. The stock 335.35485 mm
crank throw is fitted to 315 mm, retaining the calibrated 630 mm stroke. Journal
diameters remain native; their shanks reach the existing outboard rod planes.
The outside-frame opening clears that journal sweep rather than covering it
with a solid square plate.

Four complete LMS cylinder/chest/cover castings replace the schematic tubes.
Rear HP and front LP face outward from their common centre. Their exterior
proportions differ and the upper chests fit below the deck; these are visual
casting fits, not new bore measurements or mass calculations. Main and coupling
rods use the proven `S060RodMesh.NativeMeyer` fitter, retaining native bearing
ends, bevels and UVs while changing pin distance. Native crossheads/piston rods
and eccentric-link profiles are retained and fitted to the existing travel.
The eccentric attachment follows the actual native return-crank tip. Remaining
radius/combination/spindle links are still schematic; no historical valve diagram
or valve-event reconstruction is claimed. Compound, boiler, traction and stores
calibration are unchanged.

The reported floating cylinder was identified by a triangle pick as
`s060_buffer_stems`, left at the original front position by the preview fixture.
The runtime already translated the forward vertices in `MoveFrontFittings`.
That same code is now exposed as `FitBufferStems` and exercised by the fixture,
with exact front translation/rear retention and original-mesh restoration checks.
Actual native buffer-head geometry replaces the old bounds-only triangles in
the preview. The corrected close-up contains no original-position buffer stems.
Do not "repair" the correctly attached main rod to hide a preview-owner omission.

Final exact candidate: **12,956 offline checks / 774 poses**, zero build warnings
or errors, SHA256
`4132BD69D13F504BDD709DD4B3E043E43E84084771B54D75EB7D98E8369C8166`.
Candidate: `build/xvhtv/native-gear/runtime/RearrangedS060.dll`.
Evidence and reviewed whole/HP/LP close-up views:
`build/xvhtv/offline-20261114-121534`. Checks include actual native journal throw,
tread radius, coincident rod eyes throughout motion, sampled journal-vertex
clearance through frame windows, native donor preservation, both tank surfaces,
cab front, native lamp/buffer fitting, and actual LMS/DVCC paint/explosion/restore.
This is bounded offline geometry validation, not full triangle-contact, rail
dynamics, audible or gameplay acceptance. Earlier engine/group evidence retains
its original DLL/source provenance in `VALIDATION.json`.

The checkout also contains separate exhaust/Fairlie work. The candidate was
built with only those two unrelated runtime files substituted from committed
`a6dfc4f`, using an ignored MSBuild overlay and isolated output/intermediate
folders. Their working edits and unrelated handovers were left untouched.
`build/xvhtv/native-gear/build-receipt.json` records those inputs. Only the XV HTV
files are included in this commit. Native art and compiled binaries stay private.

James-owned testing after a separately authorized install should include both
engine groups in forward/reverse, crank/rod appearance and native stock return,
in addition to the cab, tank, servicing and hot-save checks below.

## Previous: native cab, fixtures and both side tanks repaired

14 November 2026. This corrects sketch commit `356fae6` on
`codex/fairlie-0.4`, retaining version 0.4.5-indev. The earlier assertion that
the cab was retained was incomplete: the cut used the front-window plane,
discarding wall thickness, and the broad forward-renderer filter suppressed
native fittings. The original offline fixture had no LMS split hierarchy and
did not check either side tank or the complete cab face. Do not reuse that
fixture's pass as evidence for those features.

Reviewed the latest S282 3.0.3-indev handover and source (simple-mass source
`c34b3e9`, `BodyLengthMesh`, `BodyLengthLayout`, `BodyLengthDimensions` and
`BodyLengthCab`) before this repair. Its current layout keeps the front fixed
and extends rearward. Adopt its section/island method and coordinated fitting
ownership, with the XV HTV's cab fixed and extension forward. Do not copy its
coordinates or resume its unrelated unresolved body-roll investigation.

- Require the actual LMS `s060_split_body` LOD0 hierarchy. Build render-only
  per-car aliases of its named parts inside the existing DVCC `ChangeObject`
  lease, retaining native UVs/material sections/normals and handling mirrored
  OBJ winding. Never clone native controllers or simulation components.
- Preserve the full native cab wall to z=-1.240 m (measured wall reaches
  -1.250; windows sit at -1.313). Native bunker, glazing, gutters, doors, hatch,
  backhead, interior controls and their operating ownership remain native.
  Only the replaced cab shell enters the DVCC template.
- Both `s060_tank_l` and `s060_tank_r` provide full-height side tanks and their
  ladders/handrails. Extend the long bay between z=-1.10 and +2.40 m; leave its
  ends rigid. Reuse `S060MeyerClearance.Islands` to translate small disconnected
  caps/plates/fittings at their mapped centres without stretching their shape.
  Collision and native player/item/camera surfaces include both tank volumes.
  These are proportioned sketch tanks; capacity remains the calibrated 8,500 L.
- Reuse the named steam dome twice, front sandbox, stack, boiler bands, bell,
  whistles/linkage, pump, lubricator, front handle, lamp wiring, smokebox bolts
  and door, pilot and buffer beams. A specific replacement list retires obsolete
  body/boiler/gear renderers across LODs; unselected native fittings remain.
  Original renderer flags and native lamp transforms restore on removal.
- Native front lamp housings and the actual front glass/effects root move once
  by the extension, including zero-position LMS pivots. Upper lamps rise with
  the boiler; lower lamps keep buffer-beam height. Native controls/readers stay
  on their original owners. The separate lubricator glass follows its housing.
- Barrel, firebox lower cladding and duplex machinery remain schematic original
  geometry. Compound calibration, capacities, selection/schema, six powered
  contacts and documented axle-guidance approximation are unchanged.

Current exact-DLL offline validation and source/evidence hashes are recorded in
`VALIDATION.json`: **8,943 checks / 774 poses**, zero compiler warnings/errors,
runtime SHA256 `A2DE9BE4A856DF140AFF7813DDB45BFC022194F7CDC328AA5CF2AAA71C427062`.
Evidence: `build/xvhtv/offline-20261114-111908/model-validation.json` and its
three PNG views. Both sides were visually reviewed. The fixture now invokes
the installed LMS LOD0 and LOD1
splitters against their existing exported OBJ cache, read-only, then actual
DVCC. It verifies full cab-front surface area, opposite full-height tanks,
native ladders/fittings, lamp movement/restoration, renderer restoration,
material repaint/explosion/recovery, native plant, tank collision and native
player/item/camera surfaces, and 774 motion poses. The collision test measures
broad shell faces over 0.1 square metre; whole-part bounds include raised trim
and handrails which are not the solid tank volume. Earlier fixture failures
included that trim in the enclosure requirement and included an invisible
control attachment marker in the render. These were corrected in the fixture;
production collision was not expanded to make those assertions pass.
The old unchanged engine/group/oiling evidence is retained with its original
DLL/source provenance; it is not represented as a fresh run on the new DLL.

Private offline views include both sides, native doors/hatch and separate cab
parts. Preview shaders/glass and interior texture assignment are simplified;
they do not replace native game materials. Non-rendering control markers and
native zero-scale indicators are excluded from this static preview. No native
art, extracted OBJ/JSON, preview image or runtime binary is committed.

James should check both tanks, cab front, windows/doors/hatch, front lamps and
stock restoration alongside the existing acceptance sequence after a separately
authorized install. No installation, push, DV launch or gameplay test was done.

## Original implementation history (superseded where corrected above)

14 November 2026. James authorized the read-only plan, then implementation on
the existing 0.4x branch with DV Car Changer, offline validation and local
commits only. Branch: `codex/fairlie-0.4`. No installation, DV launch, push or
publication is authorized. James owns gameplay testing.

The completed pre-existing 0.4.4/Dryope/0.3.3 integration was preserved separately
as baseline commit `22e0695`. The XV HTV extends that baseline; it does not
replace or renumber existing arrangements. Installed 0.4.4-indev remains at
SHA256 `0A618425046D8EC4A039769375CE91E5A3C1AC63A44D03E8F4127B2E588C5853`.

## Implementation

- Arrangement 10, selection schema 8, fixed 1.400 m drivers. The radio and UMM
  panel expose **0-6-6-0T Saxon XV HTV sketch**. Six wheel-condition slots and
  twelve existing oil circuits retain damage, oil and servicing ownership.
- DVCC's actual `ChangeObject`, material markers and explosion handling own the
  complete visual lease. Original procedural body and machinery are built into
  an inactive per-car template; only its processed clone is visible. Native cab
  geometry is borrowed locally at runtime. No game art, new bundle, DLL or
  dependency is distributed. Existing 0.4.4 bundles remain required and unchanged.
- Native S060 cab, backhead, doors, controls and bunker are retained. Original
  low-detail geometry supplies a longer boiler, two domes, sandbox, smokebox,
  low water tank, frames, spoked wheels, central opposed cylinders, rods,
  schematic Heusinger links, springs, brakes, pipes and accessible oil shelves.
  This is a sketch using the S060 cab, not a finished Saxon exterior/interior.
- Cab/rear datum stays fixed and the body extends forward. The S282 3.0.3-indev
  investigation supplied the coordination method: actual front fittings,
  coupler, collision/surfaces, cached bounds and native logic length change
  together. The sketch authors a simple original barrel rather than importing
  S282-specific mesh cuts or its unresolved body-roll behavior.
- Historical length is measured **over buffer faces**, not shell bounds or
  coupler separation. The exact native default buffer bounds give 9.313495 m;
  runtime measures the actual active native heads, accounting for their selected
  presentation. Rear stays fixed; front gains `14.660 - native buffer length`.
  Coupler separation follows the moved native anchor, retaining its buffer offset.
- Axles at -3.000/-1.350/0.300 and 4.800/6.450/8.100 m give an 11.100 m outer span.
  Intermediate 1.650 m pitches are proportioned sketch dimensions, not verified
  works-drawing measurements. Each engine drives its middle axle. Main rods are
  2.700 m; crank throw is 315 mm and actual animated stroke is 630 mm. Positive
  native RPM gives forward rolling; left/right mechanisms remain quartered.

## Compound and boiler calibration

Engine-bank mode 5 appends its own circuit and saved slot. Rear HP cylinders
are 440 mm bore, front LP cylinders 680 mm bore, both 630 mm stroke. Existing
Meyer/Fairlie calibration is unchanged. HP alone draws boiler steam; its exhaust
enters a finite receiver and feeds LP. LP alone supplies normal chimney exhaust.
Both stages retain native condensate, damage, cocks, crank ports and servicing.
Each has its own native group slip RPM and three physical powered contacts.

(9 December 2026: resized to 225/540 litres, the stock S060 proportion, for the native admission law; see docs/POWER-MATRIX.md.) The HP/LP chest volumes are estimated at 70/160 litres, the short central
receiver at 80 litres, with HP/LP flow ceilings of 1.8/4.3 kg/s. These are explicit
DV engineering calibration, not archival measurements. The inherited compound
solver conserves mass and energy but uses ideal-vapour/constant-gamma expansion;
it is not a full steam-table or two-phase receiver model.

Native boiler implementations and ports remain. Factory-derived caches use a
1.450 m diameter, estimated 7.500 m effective length and 0.80 free-volume factor
(about 9.91 cubic metres). Valve opening/closing is 16.0/15.5 bar absolute,
representing 15 bar gauge working pressure. Injector consumption was one-to-one
(1.5 tank litres per boiler litre since 29 December 2026, with the Meyer and Fairlie);
the stock S060's 2x tank-water gameplay multiplier is restored when removed.
The native S060 firebox, firing and superheater behavior are retained. Historical
evaporation and sustained power have not been established by this implementation.

Dry mass is 74,600 kg. Tank capacities are 8,500 litres and 2,200 kg coal. At the
declared design inventory, 6,840 kg boiler contents plus the native 60 kg firebed
give 92,200 kg through actual native resource-mass aggregation. No boiler mass
is added to dry mass a second time. Actual operating mass follows actual stores
and boiler contents; 92.2 t is a reference fill, not a forced constant.

Manual changes preserve boiler pressure and fill fraction by resizing native
mass/enthalpy together, as on the S282 prototype. Absolute inventory changes
with the selected vessel volume. Excess stores clamp to stock capacity on
removal using the existing capacity owner. Saved selection restores supports,
dimensions and boiler geometry before native saved connections and vessel state.

The warm, fixed 16-bar-absolute/200 C, full-regulator/full-gear engine benchmark
gives approximately 155.6 kN at 5 km/h, 67.7 kN at 20 km/h and 44.4 kN at 30 km/h,
before per-group adhesion limits. Steam draw is about 0.688/1.376/1.508 kg/s at
those points. These are native-engine bench results, not measured historical
drawbar performance, sustained boiler output or a train-driving result. The
historical 70 km/h is a reference operating limit, not an artificial speed clamp.

## Axle-guidance approximation

Visible engine frames/cylinder blocks are rigidly fixed to one body. Two native
track-following bogies guide the car, with six driven-axle counts distributed
between the existing traction groups. This physical guidance remains an
approximation of the Klien–Lindner mechanism.
Visual end axles sample their own rail tangent/position, yaw up to two degrees
and shift at most 37 mm; inner axles can shift 26 mm, with middle driving axles
fixed laterally. End wheels/hollow tubes steer separately from fixed drive
shafts and crank webs; rods follow those fixed crank pins. No hollow-shaft
restoring-force or flange-contact solver,
wear, tyre-induced rephasing or historical maintenance simulation was added.

The period reference gives 26 mm inner play, while the supplied secondary text
says 28 mm. This sketch follows the period reference. Its historical 170 m
minimum curve does not establish safe passage through DV's tighter curves.
Native point-set curve fixtures and synthetic motion checks establish bounded
presentation only. Native braking and
wheel-slide indications remain car-wide, as in the existing powered-group system.

## Build and evidence

Run `Build.Runtime.ps1`, then `XvHtv/Test.Offline.ps1`. The latter uses actual
installed DV engines, native boiler/resources/mass types and DVCC in an inactive
Unity car. `-SkipEngine` reruns only the affected model/plant fixture and retains
the separate engine evidence. Unity needs licensed machine access; the sandboxed
attempt failed machine identification, while the same offline fixture outside
the sandbox runs successfully. No licence files were changed.

The native helper/traction regression uses `Test.IndependentSlip.ps1` with the
preserved canonical 0.3.0 DLL as `-BaselinePath` and an existing hash-verified
private player as `-ReusePlayerFrom`. Its fixture now initializes the appended
XV HTV circuit and pre-existing Dryope RPM dependency before constructing slots.
It also checks rigid visual-frame ownership with three contacts per group.

Final runtime SHA256:
`79087106367D6A9D230333C156C6E26A2776E412CB55D995FFEE880D42B889AB`.
The net48 build completed with zero warnings/errors. Exact final-DLL evidence:

- `build/xvhtv/offline-20261114-100858`: 8,817 actual native boiler/resource/mass,
  DVCC material/explosion/restoration and model checks, 774 mechanism/yaw poses.
  Includes 1.400 m tyre diameter, 630 mm stroke, forward rolling direction,
  11.100 m axle span, actual native buffer-face datum, 16 bar absolute safety
  setting, pressure/inventory preservation, 92.2 t design mass without double
  counting, resource depletion and native boiler-definition restoration.
  `xv-htv-sketch.png` is a private offline body/machinery preview. Native live cab
  fittings, buffers and actual lighting are not all present in that render.
- `build/independent-slip-0.4.5-indev/native-20261114-101310-064`: 161 checks in
  the preserved private Unity release player against this exact DLL. The XV HTV
  case uses rigid visual engine roots with three native contacts each, separate
  HP/LP RPM, HP-only boiler accounting and exact hot-state/RPM-reference release.
  Existing Dockside/Meyer and six-contact cases, once-only force routing and
  teardown also pass. Native Bogie.ApplyForce is intercepted for recording;
  this does not validate forces on actual rails or a gameplay scene.

Retained source-linked checks, unaffected by the final visual corrections:

- `build/xvhtv/offline-20261114-095934/engine.txt`: 66,591 production engine-bank
  checks against actual B99 engines, including the separate XV HTV envelope,
  unequal/reverse/stopped stage speeds, conserved steam and hot save round trips.
  The engine fixture compiles the production engine sources; it does not load
  the candidate DLL. Its source hashes are recorded in `VALIDATION.json`.
- The same run's `selection.txt`: 236 selection/save checks, including schema 8,
  six damaged-wheel slots, rejection of older XV HTV schemas and twelve distinct
  oil circuits. `build/xvhtv/oiling.txt`: 673 actual native oil migration/mask
  checks. `build/xvhtv/transitions.txt`: the existing axle-cache allocation and
  same-frame retirement checks pass. These are separate from visible cup use.

Earlier failed fixture runs remain in ignored `build/xvhtv` and independent-slip
outputs. Setup corrections included an already-bound native port, an ambiguous
reflection constructor overload, Unity fake-null Rigidbody handling and stale
fixture dependencies. Production corrections included buffer-face measurement,
hidden template ownership and the wheel rolling sign. Fixture-only changes did
not trigger production rebuilds. No original production meshes were made
CPU-readable for testing.

The added native slip test initially required positive HP intake at its final
sample while LP was stationary. The 80 L receiver can correctly back-pressure
HP until instantaneous intake stops. The final check measures conserved HP draw
over the interval and requires zero LP boiler draw throughout; the calibrated
receiver and production steam behavior were not altered to satisfy that fixture.

No new UMM release archive is prepared by this task. The built DLL is under
`build/stage7`; the previous complete 0.4.4 package is historical and does not
contain XV HTV. A future complete package must retain its verified unchanged
assets alongside the new runtime and version metadata.

## James-owned acceptance

After a separately requested installation: stop on clear, reasonably straight
track, close the regulator, detach both chains/hoses and select XV HTV. Check
forward/reverse motion, HP-to-LP response, separate slip and recovery, both cock
sets and the single chimney. Inspect the central rods, fixed frames and axle
appearance on curves; do not assume the historical radius transfers to DV.
Check all twelve cups and full water/coal servicing, brake response, both-end
coupling alignment, save/reload while hot and coupled, streaming, then stock
restoration. The cab and servicing controls retain their S060 operating sequence.
Offline checks do not replace these tests.

## Reference

[Period engineering reference, printed pages 474–476, TU Graz scan](https://diglib.tugraz.at/download.php?id=5914193a5bfdd&location=browse).
Use it alongside James's supplied photograph/text. Internal steam-space volumes,
exact intermediate axle locations, full valve diagram and continuous steaming
performance remain unverified. Do not promote those estimates to archival facts
or silently change the schema-8 geometry/plant recipe for existing saved XV HTVs.

## Shorter body and smaller drivers (8 December 2026)

James: the first sketch was too long. This replaces the dimensions above.

- Body and front engine 2.5 m shorter (buffer datum 12.160 m); one of the two
  steam domes goes with the removed section.
- Drivers 1.26 m, stroke 567 mm on the model, axle spacing 1.50 m, main rods
  1.93 m. The opposed inner cylinders stay, 0.645 m long.
- The rear engine moves 0.65 m back under the cab and bunker.
- Boiler, stores, mass and engine calibration figures are unchanged. The
  simulated stroke stays 630 mm, so the smaller wheels raise tractive force and
  steam use per metre by about 11%.

2026-12-08: frame plates close the chassis behind both buffer beams; bunker
rear fittings follow the rear sheet and the upper tail lamp has packing.

2026-12-08: drivers a further 10% down (1.134 m, stroke 510 mm). Engine centres
-2.24 / 4.16, axle spacing 1.50, rods and guides unchanged; the opposed
cylinders fill the wider space at 0.87 m. Frame bottom 0.50.

2026-12-08: seatings under the lower tail lamps close the gap to the floor plate.

2026-12-08: tank and bunker panel crops filled beyond the native sloped and
chamfered cuts; the bunker bottom strip uses the tiled side material.

2026-12-08: the two rear frame webs became one solid tapered buffer support.
