# Current 0.4 work: Double Fairlie on 0.3.1

13 November 2026: the implemented Fairlie uses the preserved 0.3.1 independent-drive baseline. See [Fairlie handover](../../Fairlie/HANDOVER.md) for implementation, validation, scope and pending James-owned gameplay checks. The old small-wheel Meyer prototype below remains gated and is not the Fairlie donor.

Version reassignment, 12 November 2026: this isolated six-axle Meyer experiment is now 0.4.0. Historical evidence below retains its original labels and paths. It remains gated and is not the integrated 0.3.0 release.

# 0.4.0 original-layout Meyer: development checkpoint

9 November 2026. Baseline: local 0.23.2 source and the handover's installed
0.23.2 candidate. This directory is an isolated source copy; it is not the
original checkout and its output is not an installable 0.3 release.

## Retry: 9 November, later session

**Still not fitted, built or validated in Unity.** Retried the isolated
2019.4.40f1 editor. It again returned 0 before executing the requested method,
and its log again reports machine binding invalid in the sandbox. Do not
interpret its exit code as a successful asset build. No licence files were
changed. Evidence: `build/meyer-0660-editor-retry/inspect-unity.log`.

Refined the front-body check to remove the exact four obsolete slide-bar
islands already retired by the 0.23.2 Meyer clearance. The fixture contains
40 such triangles, matching the current handover. For the 0.90 m forward
cylinder candidate, the zero-contact yaw case on each side consisted solely
of those bars, so the earlier unqualified body-contact count overstated that
particular contact. The remaining yaw/side cases still show 43 or 242
non-coplanar triangle-pair crossings in the preview-masked body. At straight
track the contact samples include front members around x +/-0.59..0.93 m,
y 0.75..1.30 m, z 2.58..3.50 m; their precise runtime split ownership and a
safe modification are unverified. Report:
`build/meyer-0660-probe/front-contact-without-slides.json`.

Tested moving the whole front unit longitudinally by -1.2 to +0.4 m in 0.2 m
steps at the 0.90 m cylinder shift. Every sampled placement still produced
body crossings under the broader preview mask. Outward cylinder movement and
smaller cylinder castings also did not eliminate sampled body crossings in
the tested coarse grids. These exploratory candidates were not integrated
and do not prove all possible layouts fail.

An alternate mathematical model keeping the cylinders at their original
height while using 0.70-scale wheels passed 2,048 rod-position samples,
with minimum guide margin 0.190 m. Since the rod is inclined, sampled piston
travel is 0.4782 m, not simply twice the 0.23475 m crank radius. This is a
feasible linkage equation only; rod meshes, native animation, full physics,
original pipes and geometry still require checking. See
`build/meyer-0660-probe/rod-original-height.json`. This option was not
selected or applied to the prototype. The current prototype remains gated.

## Six-axle fitting attempt: 9 November, follow-up

**Not fitted or validated. Do not install the staged DLL or prototype.**
James requested fitting all six axles and checking cylinders, rods, pipes,
front engine and articulation. An isolated copy of the 2019.4.40f1 authoring
project exists in `Meyer/UnityProject`; the source checkout was not edited.
Unity was launched against that copy, but its log says the current sandbox
cannot verify the machine binding for its existing licence. Unity returned 0
without executing the requested method; no donor inspection or prefab was
produced. Do not delete, modify or reactivate the licence on that evidence.

`Meyer/Authoring/Meyer0660Prototype.cs` is a compiled but **unexecuted**
authoring draft: three 70%-radius wheelsets per unit, a three-hole coupling
rod, main rod on the middle axle, lowered and moved cylinders, and independent
crank clips. It is deliberately gated from producing a prefab because the
current fit fails collision probes. Its dynamic steam pipe fitting, live
powered axle integration, steam model, save ID and oiling are not complete.
The editor-authoring C# compiled against the existing SDK with zero errors;
the check reported 16 warnings in existing fixture/source files. This is not
an Editor compile or a valid asset export.

Evidence from the exported native geometry:

- Original rear LP barrel at the 0.70 wheel scale intersects the leading
  wheel: up to 320 native wheel vertices inside the barrel over 128 phases
  per side. Moving the barrel 0.70 m forward removes interior wheel vertices
  in that limited test. See `rear-cylinder-wheel.json`.
- With the 0.70 m shift, three referenced native body vertices per side enter
  the rear LP barrel at opposing six-degree yaw samples. Source triangles
  around these points form a body-space crossmember at x +/-1.30 m,
  y 0.79..1.21 m, z -4.00..-3.80 m. Confirm actual splitter ownership and
  triangle contacts before choosing a local relief or other fix.
  See `rear-cylinder-body.json`.
- The 0.70 m shifted *native front* cylinder has actual triangle crossings
  against the front wheel at sampled phases, both sides. A 0.90 m forward
  shift removes the crossings in that 16-phase non-coplanar wheel test, but
  causes 61..242 triangle-pair crossings against the preview-masked native
  body over yaw -6/0/+6 degrees. These are not accepted fits. Reports:
  `front-cylinder-wheel.json`, `front-cylinder-wheel-shift-090.json`, and
  `front-cylinder-body-shift-090.json` in `build/meyer-0660-probe/`.
- The middle-axle main-rod analytic model passes 2,048 side/phase samples,
  with 0.215 m minimum guide margin. It requires 0.46949679 m piston stroke,
  versus the current compound model's 0.6707097 m. Recalibrate the actual
  engine definitions/cycle, not merely the animations. See `rod-geometry.json`.

The rear and front tests have limited scope, not comprehensive collision
certificates. Most notably the original admission/transfer/exhaust pipes,
actual front and rear cylinder/cab/boiler/body collision with real runtime
split ownership, buffer equipment, full articulation and live gameplay still
need validation. The 0.90 m front shift is a diagnostic and was not adopted in
the authoring draft, whose 0.70 m setting also fails. Reconsider geometry or
measured body clearances, then explicitly remove the authoring gate only after
the candidate's contacts are resolved. Runtime compiled with zero warnings or
errors; functional tests passed 206 and old geometry tests passed 229, but
neither proves a working 0-6+6-0.

## Driver rescaling investigation

James authorized reducing the driver size to fit. A new preliminary geometry
definition, `RearrangedS060/S060Meyer0660Plan.cs`, sets 70% radial scale:
0.9969792 m nominal driver diameter and 1.12 m pitch for three equally spaced
axles per bogie. Scaling retains the original lateral X scale and mirror so
the gauge is not narrowed. This definition is not yet connected to a donor,
the native powered axles, wheel animation, or steam simulation.

`Meyer/tools/Probe.SixCoupledScale.py` surveys the rear-most wheel of a
centred three-axle group against the R2 buffer-beam band using the native wheel
fixture and the original zero bogie offset. Results are in
`build/meyer-0660-probe/scaled-rear-fit.json`. At 70%, 13,932 sampled poses
give a minimum longitudinal gap of 125.47 mm, above the existing 15 mm
target. At 75% the clearance plane is exceeded by 28.38 mm. These are the
conservative beam-band envelope checks only. They do not validate the other
wheels, rods, cylinders, steam pipes, axle supports, full body geometry,
track physics, visual quality, or the front engine.

The modified runtime compiles with zero warnings/errors and the measured
geometry suite passes 229 checks, including five new checks on the candidate
geometry and lateral scale. The driver is not yet resized in game.

## Scope

Add a separate Meyer-style 0-6+6-0 with the original cylinder and steam-pipe
layout. Retain the existing 0-4+4-0 and its save identity. The Double Fairlie
is outside this checkpoint. James owns Derail Valley gameplay acceptance.

## Work completed

- Copied the relevant 0.23.2 source, tests, documentation, authoring scripts,
  and native wheel geometry fixture into this working directory. The original
  repository and the installed game were not modified.
- Added a sixth wheel-condition identity in `S060WheelSlots` and
  `S060WheelCondition`. Appended save schema 5 for six saved wheel conditions;
  1-4 remain recognized under their original shape restrictions. A damaged
  sixth wheel is kept when the active arrangement has fewer wheels. This is a
  prerequisite only: no six-axle arrangement is registered or selectable.
- Added functional checks for six distinct slots, persistence after selection
  changes, retention of damaged dormant wheels, and refusal to read six-wheel
  data under old schema numbers. Older mod versions cannot read schema 5;
  their handling of such data needs live-version compatibility validation.
- Added `Meyer/tools/Probe.SixCoupledRear.py` and measured the native rear
  wheel fixture against the current R2 body-mounted beam. Results are in
  `build/meyer-0660-probe/rear-wheel-fit.json`.

## Fit evidence and limits

The probe reproduces the existing 0.23.2 minimum rear-beam gap exactly:
21.5446 mm, using the same sample sweep and native fixture as the existing
rear-wheel audit. Under that limited test, a centred three-axle bogie at the
existing 1.60 m pitch and the original zero visual offset crosses the beam
clearance plane by about 706 mm. This is a longitudinal envelope violation,
not a complete triangle-intersection test. Shifting the whole axle group
forward by 0.80 m leaves an 86 mm sampled beam gap, but moves the leading axle
far forward and is not a validated solution. Cylinder, rod, front-unit,
track, support, pipe and body contacts are not checked by this probe.

## Validation

- 0.23.2 copied baseline runtime compiled: zero warnings/errors.
- Modified runtime compiled: zero warnings/errors. The assembly retains
  0.23.2 metadata because this is not a 0.3 package.
- Functional articulated suite: 206 checks passed, no game execution.
- Functional non-articulated suite: 149 checks passed.
- Existing measured geometry suite: 224 checks passed; it does not validate
  the new six-coupled layout.
- No Unity donor export, full native audit, package, install or DV run.

## Next work

1. Recover and compare the pre-0.23.0 forward-facing Meyer cylinder and pipe
   presentation against the user's intended original version; document the
   exact reference instead of assuming it.
2. Resolve the three-axle fit of both engine units as a whole. Assess moving
   or extending rear body/beam and coupling equipment, the forward-shifted
   axle group, pivot loading, cylinder and rod geometry, real mesh sweeps,
   clearances and traversal. The probe above cannot select a final geometry.
3. Author a separate three-axle donor/clip and powered-wheel bindings for
   both engines. Keep the current two-axle donor and arrangement available.
4. Complete six-wheel save mapping, add the distinct arrangement ID and safe
   schema handling, and expand oil-circuit persistence from 14 to the required
   twelve active cups while preserving all existing oiling IDs and old saves.
5. Integrate compound simulation and original pipe layout, then validate the
   full build using the project's native audits and manual gameplay checklist.

The current work does not yet make the requested 0-6+6-0 selectable or driveable.
