# Saxon XV HTV sketch — 0.4.5-indev

## Current: wheel clearance repaired and animation updated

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

The HP/LP chest volumes are estimated at 70/160 litres, the short central
receiver at 80 litres, with HP/LP flow ceilings of 1.8/4.3 kg/s. These are explicit
DV engineering calibration, not archival measurements. The inherited compound
solver conserves mass and energy but uses ideal-vapour/constant-gamma expansion;
it is not a full steam-table or two-phase receiver model.

Native boiler implementations and ports remain. Factory-derived caches use a
1.450 m diameter, estimated 7.500 m effective length and 0.80 free-volume factor
(about 9.91 cubic metres). Valve opening/closing is 16.0/15.5 bar absolute,
representing 15 bar gauge working pressure. Injector consumption is one-to-one;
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
