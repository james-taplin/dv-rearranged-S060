# Fairlie rear cab windows and wipers: step 1 measurements (10 Dec 2026)

Goal (James): remove the native rear cab windows and wipers and replace them
with copies of the smaller front windows, their wall panel and their animated
wipers, turned onto the rear wall. Measured from the game's
`resources.assets` (UnityPy, x un-mirrored), with the native types read by
reflection from `Assembly-CSharp.dll`. Car space, metres.

## Glass (`LocoS060/LocoS060_Body/windows/*`, each with `LocoWindowMesh`)

| Glass | x | y | z | size |
|---|---|---|---|---|
| `s060_cab_window_FL` / `FR` | -/+ .751..1.201 | 2.818..3.393 | -1.320..-1.313 | .45 x .575 |
| `s060_cab_window_RL` / `RR` | -/+ .751..1.200 | 2.509..3.275 | -3.487..-3.479 | .45 x .766 |
| `s060_cab_window_CL` / `CR` (centre front) | -/+ .257...651 | 2.96..3.636 | -1.32 | not affected |

The rear glass is the same width but 0.19 m taller downward and 0.12 m lower
at the top. Matching anchors: `StuffThatCanBeDisabledWhenNotClose/Windows/
WindowFL/FR` (y 3.111, z -1.353) and `WindowRL/RR` (y 2.891, z -3.448).
Broken-glass copies are in `LocoS060_WindowsBroken` (`WindowsBreakingController`).

## Cab wall openings (interior `s060_cab`; renders in this folder)

- Front wall (`fairlie-cab-window-front-native.png`): opening x .75..1.20,
  y 2.82..3.39. Wiper motor above at y 3.40-3.45. Below is a plain wall panel
  (y 2.40-2.82) with a recessed box at y 2.45-2.55. The injector pipe across it
  at y 2.65 is plumbing, not part of the panel, and must not be copied.
- Rear wall (`fairlie-cab-window-rear-native.png`): opening x .75..1.20,
  y 2.51..3.28, motor at y 3.28-3.33, plain wall up to the roof (about 3.5+).
  So a front-sized opening fits the rear wall. The cut must close 2.51-2.82
  with panel and open 3.28-3.39, displacing the rear motor.
- Not yet measured: the exterior cab skin in the LMS body (`s060_body`). Its
  rear window openings must change to match, or the outside will not agree.

## Wipers (`LocoS060/StuffThatCanBeDisabledWhenNotClose/Wipers`)

- `WiperDriver_FL/FR` at (-/+.976, 3.429, -1.296): parallel-arm (pantograph)
  type. Children `s060_wiper_arm_1_*`, `s060_wiper_arm_2_*` (x +/-.039) and
  `s060_wiper_blade_*` (+/-.182, -.311, .007, with `Start`/`End` at y +/-.206).
- `WiperDriver_RL/RR` at (-/+.976, 3.316, -3.503), rotated about z by about
  22 degrees: a single-arm type (`s060_wiper_RL/RR`, `Start`/`End` y -.151/-.557).
  Note the meshes are cross-named natively (RL uses mesh `s060_wiper_RR`).
- Audio: `WiperAudioPneumaticFront` (0, 3.448, -1.236) and `...Rear`
  (0, 3.539, -3.574).
- Native types (reflection):
  - `DV.Rain.WiperController`: `speeds[]`, `timeBetweenWipes[]`,
    `WiperDriver[] wiperDrivers`. Copies animate only if added to this array.
  - `DV.Rain.RotaryWiperDriver : WiperDriver`: `rotationaryTransforms[]`
    (the arms), `stationaryTransform` (the blade, kept level), `maxAngle`,
    `speedCurve`, `initialAngle[]`, `initialStationary`, and from the base
    `master`, `wiper`, `speed`, `timeBetweenWipes`, `direction`, `currentPos`.
    Its `master` field suggests slaved drivers.
  - `DV.Rain.Wiper`: `List windows` (the glass it clears of rain), `start`,
    `end`, `driver`.
  - `DV.Rain.WiperAudio`: `wiperController`, `driver`, audio sources.
  - `WipersControl` (sim control by port id) drives the controller.

## Approach for steps 2-4 (not started)

1. Hide `WiperDriver_RL/RR` (proven: `S060TenderConversion` hides them) and
   the rear glass `s060_cab_window_RL/RR` and their broken copies.
2. Fairlie-only copy of `s060_cab` with the rear openings cut, then the front
   window frame and panel (y 2.40-3.45, x .70-1.25, excluding the injector
   pipe) sliced and turned 180 degrees about the cab centre onto the rear wall,
   with the same change to the exterior skin.
3. Copies of the `FL`/`FR` glass turned onto the rear, each keeping its
   `LocoWindowMesh`.
4. Copies of `WiperDriver_FL/FR` turned onto the rear, with their
   `RotaryWiperDriver`/`Wiper` references re-pointed to the copies and to the
   new rear glass, and added to `WiperController.wiperDrivers`; or a report of
   what blocks it.

Front FR to rear left: turning 180 degrees about the cab centre maps the front
right (x +) onto the rear left as seen from the cab, so FL becomes RR and FR
becomes RL.

## Step 2 (10 Dec 2026, committed switched off)

- `S060FairliePlan.ReplaceRearWindows` (false) gates all of it, so the build
  stays installable until step 3 fills the openings.
- `RearWindowCuts`: x +-(.70..1.25), y 2.40..3.45, z -3.56..-3.37. Measured:
  the outside wall and frame are flat at z -3.50 (84 body triangles touched);
  the outside grab handles at z -3.62..-3.65 and x .72-.77 are outside the box
  and stay; the inside wall, frame and wiper motor are z -3.50..-3.38 (1264
  `s060_cab` triangles touched, clipped by `TrimBoxes`, not dropped whole).
- Cut: split `s060_body` (near and distant LMS copies) in `BuildBody`; the live
  interior `Static/s060_cab*` on `InteriorLoaded` (restored on unload and
  release); the car's `[interior LOD]/s060_cab_LOD1` (readable donor, as the
  Tender conversion does). `s060_cab_LOD2` and `s060_body_LOD2/3` (distant) are
  not cut yet.
- Retired through the DVCC lease (`BindRearWindows`): `s060_cab_window_RL/RR`
  and `WiperDriver_RL/RR`. The broken-glass prefab's rear cells are not
  handled yet.
- Offline, switched on: the model audit fails only the known water-hatch
  check; Car Changer 44 checks pass. The fixture has no live interior and no
  rear-wall review camera, so the openings themselves are not seen yet.
- Audit fix found on the way: `FairlieNativeAudit` required the firebox
  enclosure itself to block side rays at z -1.70 inside the cab, which is the
  part removed for ledger #4. It now checks the upper part only forward of
  the cab front wall; the cab side wall closes that sightline.

## Step 3 (10 Dec 2026, committed switched off)

- Finding: the outside needs nothing. The Fairlie's rear body is already the
  native front turned about the cab, front-wall windows included, and the
  native rear wall is retired (`z < CabRear`). Straight-on rear renders with
  the switch on and off are identical. So the step 2 outside cut (it matched
  nothing) and the outside frame copy (it would have z-fought the existing
  one) are removed. Only the inside and the glass change.
- Inside (`S060FairlieModel.BuildRearWindows`): each front-wall window region
  of the interior `s060_cab` (x +-(.70..1.25), y 2.40..3.45, z -1.55..-1.29),
  clipped to that box by the shared `BoxSlice` (the coal door uses the same
  slicer), turned 180 degrees about the cab centre (`RearPoint`) onto the
  rear wall, filling the step 2 cut exactly. Faces more than 2 cm proud are
  left out (the injector pipe, its bend and downpipes, the gauge) except the
  wiper motor (y > 3.35) and the box under the window. A missing interior is
  logged, not thrown, and never aborts the body.
- Glass (`BindRearWindows`): `s060_cab_window_FL/FR` instantiated in the
  native windows root, turned the same way, so they keep the glass material,
  `LocoWindowMesh` and the native broken-glass hide. They land at
  z -3.48..-3.487 on the turned outside openings.
- Checked from game data (`fairlie-rear-windows-inside-step3.png`, rear wall
  seen from inside the cab): both openings take the smaller front shape with
  the panel below, edges meet the uncut wall, motors above, no pipe.
- Headlight switch: the front-left panel carries the switch housing and its
  wires (x -.96..-.69, y 2.45..2.83, 0.2-7 cm proud). James: leave it out.
  Proud faces in that patch are dropped; the wall behind stays. The
  box-under-the-window exception is now the front-right box only, since on
  the left it let the bottom of the switch through.
- Not covered: the distant interior LOD2; the rear broken-glass cells; rain
  on the new glass (step 4 with the wipers).
- Bug found and fixed on the way: the first run destroyed the empty inside
  mesh and then read its count for the log line, aborting the second side.

## Step 4 (10 Dec 2026, committed switched off)

From the decompiled native sources (`CCL_5AT/reference/cp34_gameplay/game/
DV.Rain`):

- `WiperDriver` with `master` set copies the master's `currentPos`, speed,
  `timeBetweenWipes`, direction and droplet flags every `FixedUpdate`. So
  each rear wiper is a turned copy of a front driver slaved to the live
  front driver. It follows the native wiper switch without joining
  `WiperController.wiperDrivers`, which logs an error for slaved drivers.
- `RotaryWiperDriver.Start` takes its rest angles from the arms' current pose,
  and `Window.Awake` destroys its `windowEdges` and registers with its
  `wipers`. So both copies come from the car prefab (`carLivery.prefab`),
  arms parked and edges intact, never from the running objects.
- `BindRearWiper` (`S060FairlieCarChanger`): clone `WiperDriver_FL/FR` and
  `Windows/WindowFL/FR` from the prefab into an inactive holder.
  - Driver: `master` = the live front driver; its `Wiper` must be inside the
    clone (checked) with an empty `windows` list.
  - Rain window: `wipers` = the rear wiper; `visuals` = the rear glass copy;
    no duplicates; no shared droplet texture; `rb` from the live front window.
  - Pose: set while still asleep, then reparented under the live
    `Wipers`/`Windows` roots keeping that pose, so `Window.Awake` sets up its
    simulation where it will stay.
  - A failure is logged per side and never stops the glass or the rest.
- The native `WindowRL/RR` rain windows retire with the rear glass and wipers
  (their `OnDisable` leaves the rain manager; `OnEnable` rejoins on restore).
- Car Changer audit: until now it called `BindLights` but never
  `BindRearWindows`, so steps 2-3's hides and glass had not actually run
  offline (my step 2 report overstated this). It now builds native glass,
  wiper and rain-window stand-ins, calls `BindRearWindows`, and checks the
  following. Switched on, 48 checks pass; switched off, 46.
  - The six native parts retire.
  - The front-right glass lands at (-.976, 3.105, -3.484), turned 180 degrees.
  - With no prefab offline, each wiper fails cleanly with no half-built copy.
  - Release restores the native parts and removes the copies.
  - Switched off, nothing is touched.
- Not verified offline: the wiper and rain-window cloning itself (the fixture
  has no car prefab or real DV.Rain components). Their log lines in
  Player.log ("Fairlie rear wiper from FL/FR: slaved to the front driver,
  with its own rain window") are the first in-game evidence.
