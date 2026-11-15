Latest installed state (14 November): [integrated 0.4.5-indev](../docs/INTEGRATION-0.4.5.md) includes the shared Shay sounds and optional multiplayer replicated gear phase, retaining existing wheels, gearing and four-beat cadence. Current audio/native animation and package/install checks passed. James owns listening, driving and live multiplayer acceptance. Earlier no-install statements below are historical.

Latest: [0.4.5-indev shared Shay sounds and Fairlie lamp fix](../docs/FAIRLIE-DRYOPE-FIX-0.4.5.md). Built/offline checked; not installed. Dryope's four-beat cadence and one gear pair are retained. Installed [0.4.4-indev merge from released 0.3.3](MERGE-0.3.3.md) remains unchanged.

# Latest 0.4.4 revision — 0.3.2 merge

See [the 0.3.2 merge handover](MERGE-0.3.2.md) for the current candidate. It preserves the Dryope crank correction below, merges the current 0.3.2 fixes and exports all ten Meyer bodywork/drawgear meshes through DVCC. The earlier plate bridge and low exhaust route are superseded by the open gap, pinned drawgear and restored upper return. The earlier ZIP and evidence below remain preserved history.

# Dryope 0.4.4 — crank/connecting-rod clipping correction

13 November 2026. James reported clipping in the crank/pinion close-up. The
0.4.3 exact-mesh baseline reproduced 724 contacts in 1,548 targeted pair checks:
516 main-rod/crank-web contacts and 208 main-rod/shaft contacts across both LODs.
The rod and web shared X=+/-1.08 m, and the shaft extended to +/-1.065 m. Prior
clearance checks did not test these moving-part pairs; their earlier zero-contact
result was incomplete for this defect. Baseline evidence:
`build/dryope-0.4/crank-clearance-20261113-220723`.

The web now runs at X=+/-0.96 m, 120 mm inboard of the rod. The two 86 mm-thick
forgings have 34 mm lateral clearance. A 70 mm-diameter crank-pin journal bridges
the web and big-end bearing. The shaft body ends at +/-1.00 m; its retained
collars stop at +/-1.025 m, leaving 12 mm to the main rod's inner face.
Cylinder positions, stroke, main-rod length, wheel motion, 24:48 gearing, steam
pipes and traction calibration are unchanged. No gameplay or installation.

The permanent regression check tests rod/web, rod/shaft and rod/pinion pairs
in both LODs at 129 phases from -2 to +2 crank turns. It is part of the normal
model audit; `Dryope/Test.Model.ps1 -CrankOnly` runs that bounded check alone.
The close-up motion preview uses an oblique view to show the separate planes.
Current exact evidence and package hashes are recorded in the 0.4.4 receipts.

One integrated repair export: `build/dryope-0.4/authoring-20261113-220912`,
54,428 authoring assertions, 60 meshes. Build has zero warnings/errors.
Model: `build/dryope-0.4/model-20261113-221021`, 6,395 assertions, zero contacts;
the added 1,548 moving-pair samples now all pass. Other motion/material checks,
130 forward/reverse poses and both LOD tooth-mesh checks also pass.
The native engine reference remains 149.29 kN at 5 km/h; 2,485 engine and 221
selection/save checks pass. Original operating-condition limits below apply.
Preview: `build/dryope-0.4/dryope-0.4.4-crank-clearance.gif` (offline, slowed).

Runtime SHA256: `41EEA600A8C84D94E6F70111175533CD82A4258731BDBDA2B1DF75C3C003FF32`.
Dryope bundle: `97B540E2F1148182A61A730354E0FC08934C12704FA337C8E6D0D5B93B510F3A`.
Repaired Meyer asset remains byte-identical to 0.4.3. Earlier ZIPs and previews
are preserved. Current package is `build/nexus-0.4.4-single/`.
Final integration: `build/dryope-0.4/integration-20261113-221313` — Meyer CC
86, chain 96, pipe/frame 3,666 and Fairlie 15,325 assertions passed. Native UMM
scratch fixture: `build/nexus-0.4.4-single/umm-proof-20261113-221610`, all 66
assertions passed. Staged ZIP: `RearrangedS060-0.4.4-Dryope-staged.zip`; exact
payload hashes are in the adjacent package receipt. No installed files changed.

---

# Earlier Dryope 0.4.3 — native wheels, running gear, brakes and suspension

13 November 2026. James requested improved shafts/gearing, reuse of the native
S060 wheels, better brakes/suspension, visible meshing teeth and thicker steam
pipes. This is a bounded presentation
revision; the 1.2 m rolling diameter, 550 mm bore, 2:1 gearing, steam tune and
native adhesion are unchanged from 0.4.2. Earlier candidates remain preserved.

The main/coupling rods and crank webs now have waisted, bevelled forged profiles
instead of plain round tubes. Separate circular bearing ends retain their shape
through the motion cycle and have stepped caps, hex retaining nuts and near-LOD
locking pins. Crossheads have defined guide shoes and wrist-pin hardware.

The crankshaft has machined journal shoulders, flanged couplings, bolt circles
and collars, with smooth journal shading. Its visible couplings rotate with the
crank in both LODs, opposite the reduced driving axles. Bearing sleeves, feet,
cap studs/nuts and oil bosses make the supports legible. Piston-rod glands
complete the detail. At James's subsequent request, the drive is now visible:
one right-hand 24-tooth crank pinion meshes with a 48-tooth driven gear attached
to the front wheel assembly. Open guards expose the tooth engagement. Both
LODs retain all teeth, with 20-degree involute flanks, common module, full-depth
roots and small backlash. Gear spokes clear the native coupling pin. The pinion
shares the crankshaft pose; the driven gear is a child of the driven axle.
There is no separate animation timer and no cosmetic free-spinning gear.

The installed S060 middle-driver meshes are aliased in both LODs. The front
driver's extended main-rod pin is deliberately not used. Native wheel widths,
UVs, body materials and lateral gauge remain unchanged; Y/Z scale is
0.60/0.712128. Left/right native quartering is retained and the coupling rods
follow the resized native 0.33535485 m crank-pin throw (about 0.28255 m).
No game wheel geometry is copied into the bundle. Native source hierarchy and
identity transforms of its far LOD were checked against resources.assets.

Curved tread shoes/backings, forked hangers, pivots, mounting brackets and
crossbeams replace the plain brake blocks. Six cambered leaf packs have separate
leaves, centre clamps, eyes, shackles and pins. Chamfered axleboxes have cover
plates, hex fasteners, horn guides and keepers. Brake heating still registers
the separate shoe renderers; these are presentation changes, not new physics.

The actual native wheels exposed a clearance gap in the earlier layout: a
transverse shaft inside the wheel's radial envelope can intersect its spokes.
The shaft is now ahead of that sweep at Z/Y 2.15/1.05 m, with a 0.40 m connecting
rod preserving the original cylinder position and 0.3556 m piston stroke.
The visible 2:1 gears follow the new centre distance. Supports and bolted
couplings sit farther inboard; wheel/shaft and pin-bearing/shaft pairs are
included in the actual mesh sweep. The shorter rod required wider crosshead
guides and matching shoes; the measured guide contacts were corrected. Do not
restore the earlier Z=1.65 shaft or the narrower guide spacing.

Steam admission outside diameter is now 130 mm, exhaust branches 150 mm and
the riser 180 mm. The exhaust branches rise above the moving valve spindles.
The piston stroke remains 355.6 mm with 177.8 mm crank throw, matching the
14-inch reference in James's supplied report. Actual crosshead travel is
checked at both dead centres. The 550 mm bore is the enlarged S060 adaptation
for the requested traction target; it is not a verified historical Dryope bore.
The native-wheel coupling throw does not set piston stroke. Davenport's
[original patent](https://patents.google.com/patent/US1397716) supports the
separate parallel crankshaft/geared-axle principle, not these chosen dimensions
or the exposed outboard presentation.

The existing Shay oily-steel material and generated grime finish are retained.
There are 60 original meshes plus 12 native wheel placeholders across both LODs
(72 renderers, including 46 moving steel parts). Far LOD reduces circular detail
and omits small locking pins. Car Changer owns material/damage processing,
including native wheels. No extra physics, dependencies or save identity.

Runtime SHA256: `04AEA3297E31B05C48DC2D2B1102083E09B29CF9A8531C4BEF60D71AF7CC73B2`.
Dryope bundle: `D44FCD2B6F9B4F8846AD05E6AA1F8D8BC761A189DA2822B0B87AF07E2E77CA9D`.
Repaired Meyer bodywork remains byte-identical to 0.4.2. All three repaired
0.3.1 fixes and Fairlie remain included.

Build: zero warnings/errors. Native performance/save checks remain 2,485/221;
the 16 bar absolute, warm full-gear engine reference remains 149.29 kN at
5 km/h. Dry/sanded usable budgets remain 148.36–149.29 kN for the declared
50–56.6 t benchmarks; the prior pressure/weather/boiler limits below still apply.
Authoring validates 54,140 mesh/UV/bundle assertions. Native-wheel fixtures are
exact local-only exports from the installed game via Prepare.WheelEvidence.py.
The model fixture rejects fixed triangles outside the actual rod lanes before
exact contact tests and asserts every tested moving bound stays within its lane;
this changes fixture cost, not production geometry or contact acceptance.
Final model/integration/UMM results and package hashes are recorded in the
current receipts and the 0.4.3 package folder.
Final model: `build/dryope-0.4/model-20261113-215058`, 4,847 assertions,
130 forward/reverse poses, zero tested contacts. This includes exact native
wheel/shaft and wheel/brake checks and 49 sub-tooth samples in each LOD across
one complete engagement period. Native CC repaint/explosion/recovery/removal
checks include the aliased wheels and both gear meshes.
The final motion preview uses the staged meshes and production pose code:
`build/dryope-0.4/dryope-0.4.3-gearing.gif`, 120 frames over two crank turns and
one wheel revolution, displayed at 20 fps (about 0.45x the 5 km/h reference).
It is an offline mechanism close-up, not gameplay. Its source frames are in
`build/dryope-0.4/motion-preview-20261113-215345`.
Final integration: `build/dryope-0.4/integration-20261113-215409` — Meyer CC
86, rear chain 96, pipe/frame 3,666 and Fairlie 15,325 assertions passed.
Final UMM scratch fixture: `build/nexus-0.4.3-single/umm-proof-20261113-215729`
— 66 native installer assertions passed, including fresh install, replacement,
removal and upgrade from the preserved 0.3.1 archive. This touched only scratch
folders, not the installed game.

Candidate: `../build/nexus-0.4.3-single/RearrangedS060-0.4.3-Dryope-staged.zip`.
See the adjacent package receipt for exact payload/ZIP hashes. Staged only;
no installation, game launch or publication. James checks appearance in normal
lighting, forward/reverse motion, LOD transitions and repaint/damage in DV.

---

# Earlier 0.4.2 — enlarged machinery and 150 kN target

13 November 2026. James requested bigger wheels/cylinders, more substantial
gear in the light rod material used on the Shay, and about 150 kN usable at
5 km/h. Implemented and staged in the existing checkout. No game launch,
installation, publication or push. The 0.4.1 ZIP remains preserved.

## Current dimensions and appearance

- Drivers: **1.2 m diameter**, up from 0.9 m. Standard gauge retained.
- Coupled wheelbase: **2.70 m**, enlarged to fit the wheels and brake shoes.
  Axle Z positions: -1.2002, +0.1498, +1.4998 m; all axes Y 0.60 m.
- Cylinder bore: **550 mm**, up from 300 mm. Visible casing diameter 650 mm
  with 690 mm covers; working stroke remains 355.6 mm.
- Main rods: 120 mm section diameter; coupling rods: 110 mm; crank webs:
  150 mm. Crossheads, guides, shafts, bosses and wheel spokes are heavier.
- Crank centre Z/Y: 1.65/1.05 m; coupling rod plane X +/-0.94 m, main rod
  plane +/-1.08 m. Guides and crossheads are fitted to clear the larger rods.
- All 38 moving rod/crank/shaft renderers across both LODs use the actual
  `S060ShayFinish.Steel` output, including the original generated grime map.
  Frames, wheels and cylinders retain the native body material. Car Changer's
  explosion marker also covers steel and restores its original finish.
- Six oil seats and brake equipment were repositioned for the larger wheels.

These are engineering choices for this S060 adaptation, superseding the
historical wheelbase/bore targets and the earlier 0.9 m request. The existing
2:1 reduction and 92% efficiency remain. Steam chest is now 180 litres and
maximum engine flow 2.5 kg/s. Native boiler, cab, stores, mass, adhesion and
sanding behavior remain; no extra grip or weight is invented.

## Pull at 5 km/h

The production engine bank running the actual B99 engine gives **149.29 kN
mean wheel-rim force** (130.81–165.37 kN instantaneous range) at 5 km/h,
16 bar absolute supply, warm cylinders, full regulator/full gear, no brakes.
Engine speed is 44.21 RPM and wheel speed 22.10 RPM. Mean engine inlet flow
is 1.280 kg/s and wheel power about 207 kW.

Each force sample was capped against the actual native adhesion kernel's
output at the declared benchmark masses, with three driven axles:

| Rail / sand condition | 50 t reference | 56.6 t reference |
|---|---:|---:|
| Dry, sand multiplier 1.25 | **148.36 kN** | **149.29 kN** |
| Dry, unsanded | 127.53 kN | 141.35 kN |
| Wetness 0.5, sand multiplier 1.25 | 79.71 kN | 90.23 kN |

Thus the approximate 150 kN target requires dry rail and sand in this native
adhesion configuration. At 13 bar absolute, the native engine reference falls
to 120.04 kN before adhesion. These are fixed-pressure offline force/grip
budgets, not a measured drawbar pull, coupled dynamic wheelslip simulation or
sustained boiler test. James still checks live traction and steam management.
The native oiling topology and saved condition behavior are unchanged.

## Current artifact and evidence

- Package: `../build/nexus-0.4.2-single/RearrangedS060-0.4.2-Dryope-staged.zip`.
  Exact ZIP and all fourteen file hashes: adjacent `nexus-package-receipt.json`.
- Runtime SHA256: `F8EADAA08594C48339C214D3EE15BE76AFD0510A6346EA84F80D24FE12FCE200`.
- Dryope bundle SHA256: `C504529125E61D87B3335A856DE374F3B1B523F482A65304302BB2079353A6C4`.
- Repaired Meyer bundle remains byte-identical to 0.4.1:
  `17B1BE30EA54C0BDA0FBC0FE2C9CDAC95B2386DC69D5265FE8F86ACFFCE3555C`.
- Fairlie and all three 0.3.1 Meyer fixes remain integrated; prior IDs/schemas
  are preserved. No new selection identity or dependency was introduced.

Current evidence under `build/dryope-0.4`: `engine-revised.txt` (2,485 native
engine/adhesion assertions), `traction-revised.json`, `performance-current.json`,
`functional-revised.txt` (221), `authoring-current.json` (25,623), and
`model-20261113-172804/dryope-validation.json` (2,154; 130 motion poses;
zero tested contacts). Preview PNGs are in that model folder.
Combined integration: `integration-20261113-173001` (86/96/3666/15325 passed).
Native UMM: 66 passed in `../nexus-0.4.2-single/umm-proof-20261113-173321`.
Final ZIP SHA256: `6E1F0D5EBBBBD55B9137CDAA2FC20FF39F7CA699E118F8BEBA6B66BADC65C12B`.
Earlier native oiling results remain applicable because its implementation and
circuit topology did not change. All 98 production source hashes match the
runtime build receipt. Build completed with no warnings/errors.

Bounded corrections during this revision: Unity changes a saved material's name
to its asset filename, so the material test now checks its actual texture,
colour, metallic and gloss properties. The frame-contact fixture now explicitly
selects the combined fixed-frame mesh (its previous first-child lookup selected
a brake shoe), and its body bounds include the enlarged gear. That stronger
check found real main-rod/guide contact. Widening the guide spacing and matching
the crosshead height resolved it; the affected production asset was rebuilt.
No additional production rebuild was made for reports/documentation.

Rebuild path: `Build.Runtime.ps1`, `Dryope/Test.Performance.ps1`,
`Dryope/Build.Assets.ps1`, `Dryope/Test.Model.ps1`, `Dryope/Test.Integration.ps1`,
`Dryope/Stage.ps1`, then the existing native UMM scratch fixture with version
0.4.2 and the preserved 0.3.1 legacy archive. Performance staging is hash-bound
alongside the native model/integration receipts. [Updated layout](layout.svg).

James's checks after separately authorized installation: inspect the larger
wheels/cylinders and lighter heavy rods in normal game lighting; drive forward
and reverse, including dry/sanded pulling at 5 km/h with full boiler pressure;
monitor steam balance and slip. Check brakes, cup access, LODs, save/reload,
switch-away restoration and repaint/damage recovery. Earlier Meyer/Fairlie
checks below remain applicable. No DV gameplay was automated.

---

# Dryope 0.4.1 â€” staged only, 13 November 2026

James requested implementation and staging of the supplied report, all recent
0.3.1 fixes carried into 0.4, and then 0.9 m drivers. Completed in the existing
`v0.4-work` checkout. No installation, game launch, publication or push.
James owns Derail Valley testing.

## Candidate

- ZIP: `../build/nexus-0.4.1-single/RearrangedS060-0.4.1-Dryope-staged.zip`
- ZIP SHA256: `DD3A38C57B9738B9FF2174AEA3B2C4F4CD5D44DF6DFDA3DC1482BE5DB07EF648`
- Runtime SHA256: `B4EDE7CC6B08F60CAFB35C195848F009211BC9397106AC7E0BC1ECBD8BAB06FF`
- Dryope bundle: `326BAAE4781F014B397AFBB679C394B07A0C26BF9C6055228B4AA3ADEE019E46`
- Repaired Meyer CC bundle: `17B1BE30EA54C0BDA0FBC0FE2C9CDAC95B2386DC69D5265FE8F86ACFFCE3555C`

The fourteen-file package retains one RearrangedS060 identity, all existing
Dockside/Meyer/Shay/Fairlie assets and dependencies. Only the Meyer bodywork
bundle is replaced; Dryope's original machinery bundle is added. No dependency
DLLs or copied game meshes/textures/audio are added. The preserved 0.4.0 ZIP is
unchanged. `nexus-package-receipt.json` records every packaged file hash.

## Implemented scope and calibration

Dryope appends arrangement ID 9; Fairlie remains 8 and prior IDs are unchanged.
The radio and options menu expose the fixed-size arrangement. Save schema 7
stores Dryope selection while accepting prior schemas with their existing
validation. Existing engine/axle condition is preserved when switching.

Three native powered-wheel contacts use radius 0.45 m. Authored tread diameter
is 0.9 m, wheelbase 2.1336 m, with equal spacing. Axle car Z coordinates are
-0.9170, +0.1498, +1.2166 m. Standard-gauge lateral proportions are preserved.
The separate transverse crankshaft drives the coupled wheels at 2:1 reduction.
Two horizontal cylinders have 0.3556 m stroke, quartered cranks and 0.9 m main
rods. The gearcase is enclosed; moving wheel/rod/crank relationships are driven
by saved native engine phase. Both LODs share that phase.

The 2:1 ratio, 0.30 m bore, 50 litre steam chest, 1.5 flow limit and 92%
transmission efficiency are provisional tuning, not verified historical data.
The 0.9 m diameter explicitly supersedes the report's 0.8128 m historical
reference. Native S060 working cab, boiler, mass and stores remain. This is an
S060-derived Davenport-style adaptation, not a historical replica. See
[dimensioned machinery layout](layout.svg).

The existing native engine bank gains one two-cylinder implementation, with
native RPM multiplied before its tick and torque multiplied once by ratio and
efficiency. The auxiliary engine stays dormant. Native engine code owns steam
consumption, cylinder water, damage and four exhaust beats per crank revolution
(eight per wheel revolution at this ratio). Phase persists across save/reload
and reverse motion. Native coupled traction remains the owner, without a new
independent-drive hook or another DLL.

Six upright oil cups retain the existing six native circuits and quantities;
the extra circuits remain dormant. Native oil-reservoir consumption retains
the existing wheel-RPM input, as in the current geared implementation; engine
condition/damage evaluates geared crank RPM. This is not a separate lubrication
model for each gearbox bearing. Dryope effects reuse the processed two-cylinder
Dockside readers, relocated to its cylinder drains and bound to the main engine.
Native chuff timing is tested; visible jets, actual sound playback and live cup
access still require James's gameplay check.

The new bundle contains original frame, axlebox, spring, brake, wheel, rod,
crank, cylinder and pipe geometry. Car Changer processes its material markers,
repaint and explosion handling through the existing adapter. It creates no
second selection/save authority. The conversion restores native shell meshes,
axles, readers, brake arrays and presentation ownership when removed.

## 0.3.1 carry-forward

Compared source checkpoints `c982c8824ad74ca21f503abeb525317b33ce6f1c` and
`120a67b5325d10b25555e8596f3c3a5cdace5e49` in the canonical repository. The three
runtime repair files were reconciled from
`B:/GitHub repo/rearranged-s060-031-repairs-20261113/source`:

1. Meyer rear chain visibility reset: capture/update/restore the native cached
   `originalLocalPosition` together with the coupling transform. The same
   necessary fix was applied to Fairlie's duplicated coupling adapter.
2. Under-cab running plate and fixed bearers extend to Z -3.92, including the
   matching walkable collider. The existing corrected UV2 Meyer CC asset was
   extended at the affected plate/bearer vertices, preserving the other meshes.
3. Low LP exhaust return at the repaired frame course replaces the roof route,
   including its dip and hangers.

Meyer support and exhaust source files match the repaired source byte-for-byte.
Bodywork retains the 0.4 CC integration with the same repair dimensions. The
native fixture improvements for coupling cache, frame joins and efficient mesh
contact checks were reused. Old package/documentation scripts were not blindly
copied over the 0.4 packaging workflow.

Meyer source-geometry JSON retains its original `7A9...` baseline provenance.
The transformed authored geometry is identified by this run's authoring receipt
and new bundle hash; that old JSON field is not a claim that the repaired asset
was produced by the old runtime. `DryopeAuthoring.RepairMeyer` performs the
bounded vertex extension and reauthors UVs only on the two affected sections.

## Validation and provenance

All production source hashes (98 files) match the final build receipt. Runtime
build completed without warnings or errors. Evidence under `build/dryope-0.4`:

| Check | Result | Evidence |
|---|---:|---|
| Selection, saves, migration | 221 passed | `functional-checks.txt` |
| Actual B99 engine bank, phase, gearing, damage, chuffs, traction envelopes | 2,481 passed | `engine-checks.txt`, `traction-envelope.json` |
| Native oiling circuit behavior | 658 passed | `oiling-checks.txt` |
| Reopened authored bundle, meshes/UVs/markers | 25,575 passed | `authoring-current.json` |
| Dryope native CC lifecycle, actual geometry and motion | 2,153 passed; 130 poses; zero tested contacts | `model-current.json`, `model-20261113-170138` |
| Repaired Meyer CC lifecycle | 86 passed | `integration-20261113-170149/meyer-cc` |
| Native Meyer coupling cache/reset | 96 passed | `integration-20261113-170149/meyer-chain` |
| Meyer pipes/frame and retained Dockside route | 3,666 passed; 27 poses | `integration-20261113-170550/meyer-pipe-frame` |
| Preserved Fairlie model/native integration | 15,325 passed; 24 poses | `integration-20261113-170550/fairlie` |
| Actual UMM fresh install/update/removal/legacy migration in scratch | 66 passed | `../nexus-0.4.1-single/umm-proof-20261113-171107/native-umm-validation.json` |

The model audit checks actual 0.9 m tread vertices, wheel direction, linkage
closure, both sides' three coupling pins, brake clearance, native shell contact,
six oil seats, material repaint/explosion/recovery and repeated CC cleanup.
Preview images are offline native-shell composites; they are not gameplay shots.
The engine/oiling checks exercise production source against native assemblies.
Unity checks bind their receipts to the exact built DLL and authored bundles.
Oiling evidence predates the diameter-only revision; its implementation/topology
did not change. No broader fleet or unchanged production rebuild was performed.

Fixture corrections: sandbox Unity licensing/WMI required an elevated hidden
batch process. A slow old contact reader was replaced by the proven repaired
0.3.1 reader. The local three-mesh preview lacked rods, so the pipe fixture uses
the complete five-mesh repaired031 export. A missing Dockside donor environment
path was supplied. Those were fixture failures, not production changes. Passed
same-DLL Meyer checks were retained while rerunning the affected pipe fixture.
The final pipe report has `sourceRoutePreview=false`.

These checks do not establish live rail dynamics, servicing reach, audiovisual
acceptance or streamed save/reload behavior. No DV test session was started.
No installed game/mod files were written. Read-only observation at handoff found
installed Info version 0.3.1 and DLL hash
`BBA33D317AE8A46BE7B0C36DAD4C8C9908C93630BEA17580F97CF7880EF5269A`,
which differs from the older canonical handover's `4F091...` claim. The cause
was not investigated or inferred; use current disk evidence for future installs.

## James's testing after separately authorized installation

Select Dryope from an existing S060; inspect both sides, all three 0.9 m drivers,
brakes, oil cups and LOD changes. Drive forward/reverse, coast, slip and brake;
check the crank runs twice wheel speed and sound/cocks follow engine phase.
Refill all six cups and verify interaction, lid movement and consumption. Save
and reload Dryope, then switch stock/Dryope/Meyer/Fairlie and back; check damage,
oil and wheel condition persist and old meshes/effects do not remain. Check
repaint and damaged presentation. Recheck Meyer's rear chain visibility, frame
join and low pipe on curves. Historical tuning/performance remains provisional.

Build path: `Build.Runtime.ps1`, `Dryope/Build.Assets.ps1`,
`Dryope/Test.Model.ps1`, `Dryope/Test.Integration.ps1`, `Dryope/Stage.ps1`.
The final step checks evidence hashes and preserved baseline asset hashes.
Use the existing Windows PowerShell native UMM fixture with the 0.3.1 legacy ZIP.
