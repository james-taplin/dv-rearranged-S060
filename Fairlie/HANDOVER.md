Latest installed state (27 November): [0.4.6.6-indev](../docs/INTEGRATION-0.4.6.6.md) adds the 0-6-2 bunker, 20% longer with coal 1,440 kg (1.2x native 1,200), to 0.4.6.5. Core C4262CA2; bunker audit 3,345, XV 45,892 and Fairlie 37,593 pass. Installed; James owns in-game checks.

Latest installed state (27 November): [0.4.6.5-indev](../docs/INTEGRATION-0.4.6.5.md): VR shader swap regression fix plus native valve-gear material on new steel meshes (core F5229F87). Installed over 0.3.8-mp (backed up). The 0-6-2 20% bunker is in a separate builder (codex/bunker-062-20261127). James owns in-game checks.

**Installed 0.4.6.4-indev has a regression** (fences/world textures break after a Meyer or Dockside loads). Fix staged 20 November as [0.4.6.5-indev](../docs/INTEGRATION-0.4.6.5.md) (ported 0.3.x b1e857a; core 1BACC65B; XV 45,892 and Fairlie 37,593 offline checks pass). Staged only; replace the installed 0.4.6.4 when James authorises.

Latest staged state (19 November): [0.4.6.4-indev](../docs/INTEGRATION-0.4.6.4.md) ports the missing 0.3.x fixes (VR stereo shader on all six bundles, conventional native brakes, native rods/guide oil cups, pipe sweeps, Meyer slip sparks and buffer compression/coupled spacing incl. 0.3.5 hotfix f35266f). Core 4F8676A4; XV 45,892 and Fairlie 37,593 offline checks pass with the other affected suites. Installed 19 November at James's request (payload and settings hash-verified; 0.4.6.3 backed up in build/integration-0.4.6.4). James owns VR, gameplay and live multiplayer testing.

Latest installed state (18 November): [0.4.6.3-indev](../docs/INTEGRATION-0.4.6.3.md) merges the Saxon XV HTV (e1e6a3d) and Fairlie (69035e5) in-game fixes from James's 0.4.6.2 testing. Core EB7871B0, rebuilt Fairlie bundle 7BDBF5E0. Fresh offline checks on that exact core: XV 45,892 / 790 poses, Fairlie 37,593 / 24 poses with zero contacts. Installed with payload and settings hash-verified; 0.4.6.2 is backed up in build/integration-0.4.6.3. James owns gameplay/live multiplayer testing.

Latest checkpoint (17 November, evening): [five in-game Fairlie fixes](../docs/FAIRLIE-INGAME-FIXES-20261117.md) from James's 0.4.6.2-indev testing, on branch `codex/fairlie-fix-20261117`. Bunkers extended over the water hatches (front-left lid hidden the CC way; rear-left gets a closed native-lid copy). Rear buffers re-seated: the Fairlie coupler offset had been applied twice, 4.80 m. Curved steam-leg slots in both running plates, and the coal piles stretched to fill the longer bunkers. Native return cranks removed from every wheel. Firebox enclosure back closed below the cab floor. Core 742B2E76…, rebuilt bundle 7BDBF5E0… (21 meshes). Offline: Fairlie 37,593 checks / 24 poses with zero contacts and no regressions; the old core fails all five groups (100 checks). XV 51,046 / 790 unchanged. **Shared file touched:** `S060MeyerLights.cs` (one line, Fairlie follow-coupler path only). Version unchanged at 0.4.6.2-indev; committed only (not packaged, installed, pushed or published). James owns gameplay acceptance.

Latest staged state (17 November): [combined 0.4.6.2-indev](../docs/INTEGRATION-0.4.6.2.md) adds XV HTV finish commit 2a0152e (level boiler, fitted pipework, native inner brakes) to the Fairlie 0.4.6 repairs; the earlier 0.4.6.1 ZIP predates it. Core E84DD93F builds cleanly; fresh offline checks on that exact core pass XV 51,046 checks / 790 poses and Fairlie 37,042 checks / 24 poses with zero contacts. Installed 17 November at James's request (payload and settings hash-verified; 0.3.7-mp backed up in build/integration-0.4.6.2). James owns gameplay/live multiplayer testing.

Latest staged state (16 November): [combined 0.4.6.1-indev](../docs/INTEGRATION-0.4.6.1.md) explicitly includes XV HTV repair a5a8762 and the validated 0.4.6 Fairlie repairs. The requested commit is already an ancestor; no cherry-pick/new merge commit was needed. Version-aligned core/adapter build cleanly; fresh XV native/DVCC validation passes 41,408 checks / 790 poses. All 121 runtime C# files and six bundles match 0.4.6, retaining its Fairlie evidence with original provenance. Complete ZIP staged only; installed metadata remains 0.3.6-mp. James owns gameplay/live multiplayer testing; installation is separately authorised.

Latest staged state (16 November): [Fairlie repair 0.4.6-indev](../docs/FAIRLIE-REPAIR-0.4.6.md). Native S060 cylinders/running gear/brakes and end equipment restored; cab originals retained; rear LODs/firebox cover repaired; long external pipes removed. Short reducer/collar green atlas spill is corrected to dark steel. Final core DD5F725F passes 37,042 offline checks, including 43 DVCC checks and 24 poses with zero sampled contacts. Complete verified ZIP is staged only; installed metadata remains 0.3.6-mp. James owns gameplay testing; installation is separately authorised. Older status entries below are historical.

Latest installed state (14 November): [integrated 0.4.5-indev](../docs/INTEGRATION-0.4.5.md) includes the load fix and corrected front-left/rear-right bunkers using the 23-mesh bundle. Current integrated runtime passed 18,494 model/DVCC checks and package/install verification. James owns gameplay acceptance. Earlier no-install statements below describe their original checkpoints.

Latest (14 November): James required **two external bunkers on opposite fireman sides**, not driver sides. Correct placement is **front left and rear right** when facing the original S060 chimney. Both use the unchanged single finite coal supply, native paired depletion stages, two native shovel targets and two refill areas. [Corrected layout and evidence](../docs/FAIRLIE-DIAGONAL-COAL-0.4.5.md). No installation; James owns DV acceptance. The preceding single rear-left bunker and older internal-bunker descriptions are superseded.

Earlier external-bunker checkpoint: [single-bunker implementation and retained baseline evidence](../docs/FAIRLIE-EXTERNAL-COAL-0.4.5.md).

Earlier 14 November: [Fairlie load failure reproduced and fixed in 0.4.5-indev](../docs/FAIRLIE-DRYOPE-FIX-0.4.5.md). Both native LMS lamp LODs are handled/restored through DVCC. That fix is preserved in the external-bunker baseline. Earlier entries below retain their historical provenance.

# Double Fairlie 0.4.0 development â€” 13 November 2026

James authorised implementation on the isolated 0.4 line using installed 0.3.1
as its baseline. Rear boiler, backhead and firebox are decorative/inactive.
Scope is the 0-6+6-0T model and driving physics. James owns DV testing;
installation is separately authorised. No DV executable/profile was used.

13 November, initial dependency scoping: James chose DV Car Changer for the
0.4 pipeline. [Installed DLL scope and adoption sequence](CAR-CHANGER-SCOPE.md)
records the available features, exact 1.5.4 hashes and the separate Meyer
prototype evidence. DVCarChanger is now declared in requirements/load order,
with build references that do not copy its DLLs. The Fairlie has not yet been
migrated at that scoping checkpoint. Implementation is recorded next.
The dependency-only build is C946BC6C (zero warnings/errors); runtime C# sources
match geometry checkpoint 4e58b64. Earlier native/model evidence below is retained
with its original DLL hash, not presented as a new run of the dependency build.

## Combined Meyer/Fairlie stage â€” current, 13 November 2026

James subsequently requested integrating the Meyer Car Changer prototype and
**staging only**. This is now a single 0.4 runtime and complete staged UMM ZIP:

`build/nexus-0.4.0-single/RearrangedS060-0.4.0-CarChanger-staged.zip`.

Runtime SHA256:
`BC3271003297D818856B402CAC6092341DD15E508D3DA9FE3AAE864D00CD2083`.

The imported Meyer source is the separately preserved prototype from checkpoint
`cdb0b34697c3c0e8fabf2045e709734f747e2c0c`. Its bodywork adapter is now enabled in
the normal 0.4 build, using the already-required Car Changer dependency. The
shared mesh Builder remains internal for the Fairlie authoring code. Only the
fixed Meyer bodywork path is changed: moving underframe, the fifteen physical
boxes, lights, physics, compound machinery, supplies and saves stay with their
existing owners. No second vehicle or radio/save authority was added.

The **corrected UV2** Meyer bundle is reused byte-for-byte, including its
deliberate mapping/tangents on four painted sections and unchanged canvas:
`AEE69B93B7D24B23B85306081B9E10966751F85C83AD3311D9A7DF1848EBD7D5`.
The superseded first-pass asset was not imported. Original authoring evidence
(2,408 assertions and 41 direct geometry/UV/tangent checks) retains its source
and asset provenance. The unchanged Fairlie bundle remains 0E2EF54E below.

Exact combined-runtime validation:

- Fairlie: 15,325 model/native lifecycle checks, 64 phases per engine and 24
  articulation poses; zero sampled body/support contacts or visual sample
  failures. Evidence: build/fairlie-0.4/model-20261113-031533.
- Meyer: 86 actual native CC geometry/material/explosion/removal checks,
  including unchanged moving frame and physical collider fingerprints. Evidence:
  build/fairlie-0.4/meyer-native-20261113-031224.
- Complete thirteen-file, one-entry ZIP: 63 actual native UMM assertions for
  extraction, update, settings preservation, removal and legacy three-entry
  migration. Evidence: build/nexus-0.4.0-single/umm-proof-20261113-031918.
  Only isolated fixture directories were written. The first fixture invocation
  lacked a 0.4 legacy archive; rerun supplied the existing 0.3.1 legacy ZIP.
- Runtime builds with zero warnings/errors. All 86 other pre-existing runtime
  C# sources remain byte-identical to the pre-migration snapshot. Fairlie refit
  and motion code are unchanged. General driving/simulation evidence below is
  retained with its original provenance, not claimed as a fresh loaded-game run.

Reproduction uses Fairlie/Import.MeyerCarChanger.ps1 for the verified UV2 asset,
Fairlie/Build.CarChanger.ps1, both Fairlie native test scripts, then
Fairlie/Stage.Combined.ps1. The stage script reuses hash-verified original asset
payloads from the preserved UV2 base package; its parameter allows an explicit
base-package location. The installed game is not the asset staging source.
Original Meyer authoring/native-fixture sources are preserved in Meyer/Authoring.
Build.Release/Package.Nexus include and require both CC bodywork assets/evidence.
The full historical release pipeline was not run or represented as publication.

This stage supersedes the earlier Fairlie-only development overlay. The existing
installed Meyer UV2 prototype and separate checkout were left untouched. No game
launch, gameplay automation, actual-game install, push or publication occurred.
Rear Fairlie boiler/backhead/firebox remain decorative. James owns live DV
testing of both arrangements after separately authorised installation.

## Fairlie migration implementation â€” preceding checkpoint

James authorised migrating Fairlie bodywork, cab fittings, lights and servicing
on 0.4, retaining driving physics and the decorative rear boiler/firebox, with
**no installation**. Current runtime SHA256:
`2EE1D7EA3C46066257289D9D8E84FF31EB6995486568B95F9D3910DB6048C67D`.

- The eighteen original fixed body meshes are exported to an original-only
  prefab, instantiated by actual Car Changer ChangeObject. The bundle reopens
  with identical positions/normals/UVs/topology, material/explosion markers,
  and no native meshes, textures, audio, colliders or rigidbodies. Repaired
  native boiler/door copies remain runtime references with fitted clipping;
  CC now handles their paint/damage materials too.
- S060FairlieCab uses the native CC S060 interactables and static-interior
  changers. Geometry-only templates reference the installed normal/exploded
  door, sliding-window, roof-hatch, water-hatch and cab meshes. Native joints,
  control scripts, primary fire and resource readers are retained. WindowSetup
  provides native rain-window duplicates. Existing cab shape and distant LOD
  remain appropriate; this is not a redesigned interior.
- Existing finite coal indicator and shovel/refill roots move via native CC
  transform markers. CC resource-receiver helpers replace coal and both water
  refill collider areas. Capacities and the primary resource/boiler simulation
  are unchanged. Both streaming and repaint rebind the helpers; removal restores
  original transforms/receivers. A destroyed previous streamed instance is
  explicitly handled before native receiver cleanup.
- CC transform markers position rear lamps/glass, and its S060 headlight
  changers handle front/rear glare and beams. Native controlled lens renderer
  and mesh references are retained. The redundant cab-back upper lamp is hidden;
  rear high glass fits the opposed smokebox housing. CC 1.5.4's HighBeamMesh
  setter incorrectly writes the low filter, so both replacement-mesh fields
  stay null and native transform markers perform the fitting instead.
- Existing drawgear ownership stays in S060MeyerLights.BindFairlieDrawgear;
  other arrangements keep their previous lamp path. No new CC radio choice,
  AppliedChange or modification-ID save is created. CC presentation is owned
  below the existing Fairlie arrangement and current save ID 8.

S060FairlieCarChanger follows the demonstrated Meyer ChangeObject approach.
It uses the installed native internal helper types via a small 1.5.4-specific
bridge. This supplies a deliberate streamed/repaint/cleanup lifecycle rather
than claiming ChangeObject automatically owns the full configuration lifecycle.
Private native seams are covered by the actual-DLL fixture. No new hook/DLL,
simulation implementation or parallel saved selection was introduced.

All 87 other existing runtime C# files byte-match the pre-migration snapshot.
Only Fairlie presentation/wiring, model authoring separation and the shared
lamp/drawgear gate changed, plus the new presentation adapter. Independent drive,
compound stages, calibration, wheel/save/oiling state and Fairlie support are
unchanged. The three-axle refit and Fairlie motion code are unchanged.

Build and evidence:

- Runtime compiles with zero warnings/errors. Final candidate is staged under
  `build/fairlie-0.4/car-changer-candidate/RearrangedS060` with its Info.json and
  `assets/Fairlie/fairlie_bodywork`. This is a development overlay, not a newly
  validated complete release ZIP. Required existing Meyer/Dockside/Shay donors
  remain part of a full installation. No dependency DLLs are redistributed.
- Bodywork bundle SHA256:
  `0E2EF54E4AFB9BEB265FEAF8CE0E73D9D7AD0601DE20F2BFA909A610626D7E50`.
  Authoring evidence: car-changer-authoring-20261113-023653. Its runtime provenance
  is 192512DB; subsequent corrections only touched CC lifetime/lighting code,
  so unchanged bodywork was not re-exported for those corrections.
- Final native CC fixture passes 27 checks: material refresh, native explosion
  and recovery, receiver ownership, finite coal fitting, retained joints and
  rigidbodies, rebind/repaint, destroyed streamed-instance cleanup, immediate
  restoration, retained controlled glass, and no extra AppliedChange/save.
  Exact installed resources also contain every one of the 26 required normal/
  exploded external/interior paths. Native mesh/shape evidence remains private.
- The full model audit includes the new CC fixture, 64 phases per engine and
  24 articulation poses. Final reports and eight previews are under
  `build/fairlie-0.4/model-20261113-030008` and current receipts under
  `build/fairlie-0.4`. The earlier 024803 pass is retained as intermediate
  evidence for DLL 2DDD353E.
- Affected existing drawgear/cleanup suites pass 64 + 145 checks at
  `build/radio-0.4.0/runtime-audits-20261113-025033`, exact DLL 2DDD353E.
  Retained after the final change confined to the new CC lamp adapter; the
  shared Meyer light/drawgear and all cleanup sources are identical.
- Earlier independent-drive and simulation suites below retain their original
  DLL provenance; they were not represented as fresh final-DLL runs.

Authoring uses `Fairlie/Build.CarChanger.ps1`; native/full validation uses
`Fairlie/Test.Model.ps1` (`-CarChangerOnly` for affected lifecycle checks).
Build.Release and Package.Nexus now include/require the new asset and a passing
current model receipt. Those full release/package commands were not run here.
The authoring project already has DVLangHelper.Data in CarCreator/Bin: do not
import another copy. It prevented script compilation. The CC Common import also
requires Newtonsoft.Json 13, copied privately for authoring.

No DV executable/profile/session or gameplay automation was used. Native tests
use an inactive TrainCar; they establish helper/geometry behaviour, not loaded
rail simulation, actual joint input, night-time light output or live streaming.
James should check cab doors/windows/roof hatch, rain glass, primary firing,
side-bunker shovelling and coal/water refill, both light ends, damage/recovery,
save/stream/reload and switch-away restoration when installation is authorised.

Installed-state observation at the Fairlie-only checkpoint: the installed S060 DLL matched
the separately prepared Meyer CC prototype BDA876CB, rather than the historical
7A9AED64 release. This task did not write it or merge that separate prototype
into 0.4 at that point. The subsequent combined stage above resolves that source
integration; both candidates remain uninstalled by this task. The separate
checkout/source was only read.

## Source and identity

The canonical 0.3.1 source checkpoint is
`c982c8824ad74ca21f503abeb525317b33ce6f1c`, branch
`codex/independent-slip-0.3.1-20261112` in B:/GitHub repo/rearranged-s060.
That source was imported into this existing v0.4-work directory. The prior
six-wheel WheelSlots, WheelCondition and SavedState groundwork was retained.
The original unfitted small-wheel Meyer prototype remains gated and is not
used by Fairlie. Old WORK_0.4_START notes are historical.

Fairlie appends arrangement ID 8 and save schema 6. Six wheel conditions remain
stored when changing away, using the existing experimental schema 5 as needed.
Other arrangement IDs, engine slot IDs and compound simulation are unchanged.
The existing Meyer compound mode supplies HP/front and LP/rear; no new engine
bank or additional boiler/firebox component is created.

## Implemented structure

- One existing TrainCar/GUID, rigid upper body and two relocated native bogies,
  travellers, rigidbodies and suspension joints. Body-mounted drawgear retained.
- Three powered axles per engine, 1.424256 m rolling diameter; actual donor wheel
  mesh/gauge and approximately 3.0984 m coupled wheelbase are retained.
- Bogie pivots are car Z +0.1498 / -4.9498. Rear engine faces 180 degrees; its
  visual crank direction is reversed while its native engine RPM remains in
  the car's common forward convention. Main rods use the innermost axle.
- Original three-pin coupling rods, main rods, crossheads, guides, piston rods,
  frames, leaf springs and brake equipment are built from authored geometry.
  Existing CCL donor wheel aliases, cylinder meshes and native fitted effects
  are reused. No new bundle or runtime dependency is required.
- Rear upper boiler/tanks and closed smokebox door reuse the live native forward
  geometry, rotated around the retained cab centre Z -2.4. The cold backhead is
  an original static mesh. Door outer face reaches approximately Z -8.898;
  coupling anchor Z -9.02.
- Fixed stock lower frame members are retired in the Fairlie-owned shell copy;
  closed plates/end beams and firebox cheeks replace them. Original meshes are
  restored when changing away. Do not bring the old Meyer clearance coordinates
  or its smaller-wheel fitting into this arrangement.
- Native brakes, heating renderers, six wheel conditions and twelve active oil
  circuits/cups are registered. Fourteen stored oil circuits already accommodate
  the twelve active cups; oil storage was not expanded.
- Independent drive declares each engine's actual three native contacts. The
  unchanged 0.3.1 finite receiver consumes separate HP/LP RPM and owns steam,
  condensate, lubrication, damage and phase. HP alone draws boiler steam.
- Primary boiler/firebox/resources retain 0.3.1 capacities and tuning. LP exhaust
  still uses the working front chimney. Rear chimney has no smoke/fire reader.
  Visible receiver/exhaust trunks have cached moving union transforms.
- The original finite coal indicator and pickup/refill roots are transformed
  together into an accessible left-side cab bunker. No extra coal controller,
  resource store or ignition target is created. Streaming rebind and restoration
  are owned by S060FairlieCab. The primary native backhead is retained.

Added dry mass is provisionally 14,000 kg for the rear machinery/body. This is
an engineering estimate, not a historical weighing or accepted gameplay tune.
On 9 December 2026 (James) a second boiler's weight was added on top: 11,900 kg,
being 8,300 kg estimated steel and 3,600 kg water, sized from the native S060
boiler (1.25 m x 4.6 m, 3,600 kg spawn water). It sits at the mirrored barrel,
z -6.44, y 2.2. The rear boiler stays unsimulated, so its water is fixed weight
and does not drain. Total added mass is 25,900 kg.
It changes this car's mass controller and centre of mass only; native mass and
adhesion calculations remain authoritative. Changing away restores both.

## Validation and provenance

### Visual repair and exterior sweep â€” 13 November, following James's screenshots

Current candidate SHA256:
`BDD279D12EAC1B899A5169E7B39369BD0EF8676300715EE536E03DAD5F3F9FD6`.

James reported missing cladding over the decorative firebox and a recessed
smokebox door. Both were real production geometry faults. The earlier contact
sweep did not establish visual completeness and missed them.

- The boiler donor selector discarded an entire triangle when any vertex lay
  behind the cab cut. Native jacket faces span that cut, leaving a large hole.
  Section now clips crossing polygons at the cab and lower-shell planes while
  interpolating native UVs, normals and tangents and retaining material sections.
- The primitive rear door was about 0.23-0.31 m behind the native face at the
  sampled points and its axis was about 0.13 m too high. The readable native
  S060 door already supplies the correct shape, depth, hinge and fasteners.
  It is now mirrored with the boiler; the primitive disc/boss/spokes were removed.
  No added asset, component or simulation was needed.
- The wider visual review found floating outer spring packs/brake-hanger heads
  and a 10 mm frame-to-horn gap. Added outer carriers, ties between wheel crowns
  and spring-end shackles, and joined the inner rails to the horns. Both bogies
  use this same fitted geometry.

One integrated production build completed with zero warnings/errors. Only
S060FairlieModel.cs changed in runtime source since checkpoint 03e30f7; driving
physics, motion, saves and service code are unchanged. No extra production build
was performed for fixture/report changes.

The expanded native-mesh fixture includes the exact native door, absent from
the old preview. Its 20 roof samples and three door-face samples reproduce the
reported defects on retained DLL 35168C85 (model-20261113-013638: 19 issues),
then pass on the current DLL. The source native geometry is the comparison,
rather than a second copy of the proposed placement constants. Native fixture
meshes are private local exports and are not bundled or committed.

Final evidence: build/fairlie-0.4/model-20261113-014525:
15,303 checks, 64 crank phases per engine, 24 articulation poses, no visual
sample failures, no fixed-body triangle contacts and no rotating-wheel contact
with the upper frame/spring carriers. Eight views were reviewed: both ends,
two opposite overall views, the other side, cab top, close bogie and underside.
The rear door and continuous cladding are visible in the close views.

The first new carrier check incorrectly included intended native axle/bearing
seat contact around Y .61-.81 (model-20261113-014308). It now checks the upper
frame region Y 1.14-1.50; wheel-crown and carrier triangles are still tested
against actual surfaces. The production DLL was unchanged between those runs.
This is a fixture correction, not a loosened clearance for a colliding support.

The preview covers the authored exterior shell and running gear. Streamed native
cab/interactables, roof hatch, controlled lamps/glass and coupling/buffer
assemblies are not fully represented by this fixture. Their absence in a
preview is not proof of missing live geometry. Live appearance, LOD/skin and
cab access still await James's testing. No install or DV launch occurred.

### Retained initial implementation evidence

Previous candidate SHA256:
`35168C854EF4E11919C3100F5E06456B6918C1DB177676D640B8680CF55F3940`.

- Runtime compiles with zero warnings/errors.
- Fairlie model: 15,758 checks; 64 motion phases per engine; 24 articulation
  combinations (yaw -6/0/+6, pitch/roll +/-1 degree), actual native wheel,
  cylinder and rod surfaces against the fixed body; zero triangle contact cases.
  Actual production model/motion are late-loaded, not reimplemented in a probe.
  The rear backhead has no script/ignition/control component. Side coal-pile
  placement/restoration is checked against an inactive native TrainCar fixture.
  Evidence: build/fairlie-0.4/model-20261113-011750.
- Native independent drive on previous candidate 35168C85: 156 checks, including the original two-axle groups
  and new three-axle groups at radius 0.712128. Separate RPM, force-once,
  contact ownership, native spark/audio binding and cleanup pass. Retained for
  this geometry-only repair, not rerun against the current DLL. Evidence:
  build/independent-slip-0.4.0/native-20261113-011737-973.
- Functional/save: 215; production engine-bank/save: 2,419; native oil migration
  and masks: 643; pure compound conservation/physics: 89 checks pass.
- Six existing-arrangement native regression suites: 8,281 checks pass (rear
  coupling 64, exhaust 611, cocks 284, cleanup 145, collision 7,062, quartering
  115). Evidence: build/radio-0.4.0/runtime-audits-20261113-010404. This is exact
  evidence for preceding DLL C2B76B64, retained for the final donor-selection-only
  correction: all other runtime C# sources match source checkpoint 56c134e after
  line-ending normalization. It is not claimed as a fresh final-DLL suite run.
- IndependentDrive, EngineBank, EngineMapping, SteamCalibration,
  MeyerCompoundCycle and MeyerNativeStage sources byte-match the preserved
  0.3.1 checkpoint. The installed 0.3.1 DLL remains
  7A9AED643B80A47D58A75CEFB1F4F62D64FC207D06D47878174176942389F1B7.

The Documents workspace was an empty Git scaffold, not an existing named 0.4
Git branch. This source line is recorded on `codex/fairlie-0.4` here, separate
from the canonical 0.3.1 checkout. Local imported upstream model/export/archive
references remain outside the source checkpoint, as do binaries, native mesh
fixtures, generated Unity projects, build reports and packages.

Fixture corrections were kept separate from production: preview host needed
native mechanism roots, the external-interactable property uses a backing field,
the imported LF bootstrap needed the exact preserved CRLF bytes for player
reuse, and native engine calibration had to be supplied in this workspace.
The larger wheel has partial slip under the fixed fixture demand; its test
checks positive independent spin instead of copying the smaller wheel's
arbitrary saturated-RPM threshold. Native force limits are still asserted.

Real production corrections were measured fixed-frame/cylinder contacts, then
the cab-front fixed hanger contacts exposed when actual wheels were added to
the sweep. These were removed from the Fairlie-only mesh copy, with closed
replacement running plates. Failed reports remain in their original folders.
No tolerance was loosened to accept a contact. Production was rebuilt only
after source corrections, not for fixture/report changes.

Final installed-asset inspection found 84 native body MeshFilters; only
`broken_windows` is unreadable. Rear-boiler copying now ignores windows and
inactive renderers. The added unreadable-window fixture fails the retained C2
DLL at the expected mesh-read boundary (model-20261113-011658) and passes the
final DLL above without changing native Read/Write settings. The final model
and independent-drive checks were rerun; unchanged existing-arrangement
regression evidence was retained with its original DLL/source provenance.

## Boundaries and next checks

This is a development implementation, not gameplay acceptance or a published
release. The native traction fixture uses a private Unity release player with
the final Bogie.ApplyForce intercepted; it does not run loaded rail dynamics.
The model fixture uses exact native exported meshes and the actual model code,
but does not establish live LOD/skin/streaming appearance, cab accessibility,
audible balance, FPS, servicing or native world startup. Steam unions and brake
shoes have not received an exhaustive all-component contact certificate.

After separately authorised installation, James should check:

1. Select Fairlie while stopped/regulator closed, rear uncoupled and hose off,
   with clear track behind. Check both engine units swivel beneath rigid tanks.
2. Drive both directions; induce unequal slip, sand/recover, then brake and stop.
   Check wheel roll, quartering, three-pin rods, cocks, brake heat and front chuff.
3. Inspect the cold rear backhead/chimney, side coal supply and primary firing
   access; shovel/refill through the moved native targets and service twelve cups.
4. Save/reload hot, stream the car/interactables, rerail after derailment, and
   switch Fairlie -> stock/Meyer/Dockside. Check resources, damage, coupling,
   mass, lights, original meshes and support positions restore.

No install, push or publication is authorised by the implementation request.
