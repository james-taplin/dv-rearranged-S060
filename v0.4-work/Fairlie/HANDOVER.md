# Double Fairlie 0.4.0 development — 13 November 2026

James authorised implementation on the isolated 0.4 line using installed 0.3.1
as its baseline. Rear boiler, backhead and firebox are decorative/inactive.
Scope is the 0-6+6-0T model and driving physics. James owns DV testing;
installation is separately authorised. No DV executable/profile was used.

13 November, subsequent dependency scoping: James chose DV Car Changer for the
0.4 pipeline. [Installed DLL scope and adoption sequence](CAR-CHANGER-SCOPE.md)
records the available features, exact 1.5.4 hashes and the separate Meyer
prototype evidence. DVCarChanger is now declared in requirements/load order,
with build references that do not copy its DLLs. The Fairlie has not yet been
migrated to its prefab/config lifecycle. The geometry/drive implementation and
its validation below remain separate from that future migration.
The dependency-only build is C946BC6C (zero warnings/errors); runtime C# sources
match geometry checkpoint 4e58b64. Earlier native/model evidence below is retained
with its original DLL hash, not presented as a new run of the dependency build.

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
It changes this car's mass controller and centre of mass only; native mass and
adhesion calculations remain authoritative. Changing away restores both.

## Validation and provenance

### Visual repair and exterior sweep — 13 November, following James's screenshots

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
