# Fairlie issue ledger - 9 December 2026 (install `fcbe4c31`, 21:38 test)

James's in-game test of the full install. Each item records the claimed fix,
what the evidence shows, and why the claim did not hold.

| # | Issue | Claimed by | Evidence | Status |
|---|---|---|---|---|
| 1 | Z-fighting on every flat underside of the tanks (dark areas, image 1) | none yet | Not traced. Likely coincident faces: the opposed rear tank copies (`Fairlie rear s060_tank_*`) and the new inner-skin pass (`fcbe4c31`), or `s060_tank_floor` copies, overlapping native faces. | fixed 18 Dec, installed (`build/install-20261218`), not yet seen in game |
| 2 | Blue "water" fills both coal boxes, with coal floating in it (image 2) | `612ecbf3` (tank rungs out of the coal boxes) | `612ecbf3` only moved the rung cut-out. The blue sheet is a different mesh: probably the native tank's internal water surface or tank floor exposed by the bunker pocket. That commit never covered it. | open, triage: easiest. CORRECTED by James 9 Dec: the native S060 does have a blue water surface, visible through an open water hatch. My 21:45 claim was wrong: it came from a dump of the exterior hierarchy only, which has no mesh named for water. The surface is either part of the tank mesh under the hatch or lives in the interior prefab, which was not dumped. So the bunker pocket most likely exposes the native water surface. Next: find that mesh (dump the interior prefab and the tank's sub-meshes and materials), then cut it from the bunker footprint as the rungs were (`612ecbf3`). The superseded guess was the bunker floor box (`BuildFixedBody`, "Coal bunker bottom", baked in `fairlie_bodywork`): a `Box` mesh with no real UVs, using the body material, reflecting the sky as blue. Next: confirm in the bundle render, then give the floor proper UVs or a matte coal-floor material. The coal pile also covers only the middle of the floor, despite `abd7067c`; check its stage bounds in game. |
| 3 | Narrow coal doors missing at both boxes (images 3, 4) | `076d0352`, `a36a5d4d`, `1d9d7eee`, `7747e14a` | Player.log now shows "Fairlie front/rear coal hatch: 332 triangles from the interior s060_cab, scale 1.14", so both meshes are built. They are not at the white marks: the code keeps the native height (top y 2.40), while the marks run from about the floor (y 1.53) to about 0.6 m up, about 0.33 m wide. The placement was taken from the native pose, not from the marks. | fixed in source 10 Dec, not installed. Real cause: every hatch commit copied the wrong feature. The framed plate at x .81-1.14, y 2.09-2.39 on the native rear wall is a clipboard holder (James), not the coal door. The real door is the centre assembly (opening x +-.30, y 1.90-2.35, shutter raised in rails to y 2.78; measured from `s060_cab` via UnityPy). Now: slice x +-.40, y 1.62-2.80, uniform scale 0.5 with its top at y 2.42, centred x .975 on each bunker's cab wall, 75 mm proud so the rear copy covers the native clipboard holder. Runtime-built from the interior, so it is in the core DLL, not a bundle. Not yet verified against the marks in game: it ends about 0.2 m above the floor. |
| 4 | Dark slab protruding into the cab at front-left: see-through from the front, sides and top visible (image 5, red) | earlier "floating panel" note (8544531e) assumed bundle mismatch | It is still present with matching bundles, so that assumption was wrong. Likely the bunker's inner wall or end plate, or the tank pocket, extends behind the cab front wall (z < -1.313) with single-sided faces. | fixed in source, not installed. Cause found 9 Dec: `BuildFixedBody`'s "Firebox exterior enclosure" (from `137c9ab1`, 17 Nov) ran its upper part (y 1.60-2.88, x .44-.74) from z -1.95, 0.64 m into the cab past the front wall (-1.313), with an open back. Now the upper part starts at `CabFront`; the lower part still reaches -1.95 to close the ashpan below the cab floor. It is baked into `fairlie_bodywork`, so a core-only install would miss it: bundle rebuilt `BD9AF433...` (validation passed). |

## Why fixes keep failing to show

- Bundles baked from runtime code were skipped by core-only installs (fixed by
  the full-package rule, install-20261209g).
- Some code silently skipped work (coal hatch: wrong mesh, empty slice, no log).
  Now logged.
- Placements were taken from native poses or screenshot estimates. Without an
  in-cab render in the offline fixture (it has no real interior), nothing
  checks them against James's marks before install.

## 10 December 2026

- #2 found and fixed in source: the water is the native level indicator
  `LocoS060_ExternalInteractables/Indicators/I_WaterStorageL/scaler/water`
  (0.52 x 4.01 m plane, x -1.26..-0.74, z -1.25..2.76, rising to y 2.67 when
  full). It runs under the front-left bunker (z -1.30..0.35), and since
  conversions now fill the tanks it stands full height in the coal box.
  `S060FairlieCab.TrimWater` shortens it to start at the bunker's outer end
  (restored on release). The right plane does not reach the rear-right
  bunker, so blue in the REAR box is not explained yet; needs an in-game look.
- #1 (tank underside z-fighting) not started.

## 18 December 2026

- James: "4 is in" (read as: #4 is confirmed in game).
- Install receipt `build/install-20261210` (source `5c146000`, hashes match the
  stage7 core before today's change): the #2 water trim and the #3 coal door
  are installed. Neither has an in-game result recorded here.
- #1 found and fixed in source, not installed. The native tank floors have
  faces at y 1.62 (facing down, about 9.7 m2) and y 1.66 (facing up, 2.8 m2),
  and both authored running plates were boxes from y 1.62 to 1.66, so their
  faces lay on the tank faces, front and rear. The plates are now y 1.625..1.655.
  Baked in `fairlie_bodywork` (rebuilt, authoring passed), so the bundle must be
  installed with the core. Checks: bundle plate meshes read 1.625..1.655; 258
  functional checks and 48 Car Changer checks pass; the model audit fails only
  its 16 water-hatch footprint items (stale: the bunkers moved). Not seen in game.

Installed 18 December from `50e5f64f` (James: "install"): core, multiplayer and
`fairlie_bodywork` replaced, hashes verified, game not launched.

## Rear end inside out - 18 December 2026

James: the Fairlie back end was see-through. An edge/winding check on the built
meshes found the whole-triangle copies of mirrored LMS parts (negative scale)
inside out: rear buffer-beam section, lower lamps, lubricator. `WholeTriangles`,
`CoalHatchSlice` and `BoxSlice` now swap corners for a mirrored source, as
`Section` already did. Rechecked: no inside-out triangles in any rear copy, and
the model audit now checks this. 264 functional and the Car Changer checks pass;
the model audit fails only its 16 stale water-hatch items. The hatches and rear
windows are not in the offline fixture. Not installed, not seen in game.

## Coal layers and Fairlie stores - 18 December 2026

- James: coal still short in both bunkers. Low levels are a narrow top layer
  plus the wide base; both were fitted by their combined size. Each layer mesh
  is now fitted by its own.
- James: readout 4.5 water / 1.2 coal (stock). The Fairlie now has twice the
  native capacities (`S060MeyerCapacity.ScaleStores`), restored on release.
  Saves keep the filled fraction, as for the Meyer.
- Build, 264 functional and Car Changer checks pass; the model audit fails only
  its 16 stale water-hatch items. Neither change is exercised offline. Not
  installed, not seen in game.

## Under-cab structure and floor - 18 December 2026

- James: no floor under the cab, brake release floating, restore native
  under-cab structure. The native frames (to |x| .67) and floor plating at
  y >= 1.50 between the cab walls are kept, and a plate at y 1.53..1.59 closes
  the underside of the cab floor. The release (BrakeCylinderRelease, x .227,
  y .99) is not moved; it should meet the restored structure.
- Model audit fails only its 16 stale water-hatch items; 264 functional and Car
  Changer checks pass. Offline renders show the frames; the release handle is
  not in the fixture. The frames may clip a driver briefly on tight curves.
  Not installed, not seen in game.

## Cab glass over steam - 18 December 2026

- James: Fairlie windows render through particle effects. Likely cause (from
  shader data, not observed): DV/NewWindowDropletsShader samples one named grab
  taken early in the frame, so a pane drawn after steam paints the steam out.
- Fix: seen from outside, the Fairlie cab panes use a copy of the material at
  queue 2999 (before effects); inside the cab the stock material returns
  (`S060FairlieGlassOrder`). Side effect: steam behind a pane draws over it.
- Build, 264 functional and 48 Car Changer checks pass; not exercised offline.
  Not installed, not seen in game.

## Bogie spring rails - 18 December 2026

- James: the power-bogie suspension rails stood too far out and too low.
  Moved from x 1.20 to .91 and raised 12 cm (rail y 1.34..1.375); spring
  seats and cross ties follow. Audits and 264 functional checks pass apart
  from the stale water-hatch items. Not installed, not seen in game.

## Installed - 18 December 2026

The five 18 December fixes above (`72922b03`..`219fda59`) and the S060 Tender
were built from `219fda59`, packaged as 0.4.0 and installed for James to test.
Receipt: `build/install-20261218c`. Not seen in game yet.

## Model audit: hatch checks fixed, wheel contacts open - 31 December 2026

- The 16 water-hatch failures were a stale probe. It stopped at y 2.34, but the
  bunker floors moved to y 1.80 on 9 December. It now follows `S060FairliePlan`
  and requires the floor at its planned height. All 16 pass on the 0.9.0 r4 core.
- They had hidden the next check. "Fails only its stale water-hatch items" above
  and in the handover was wrong: the same reports also hold moving-gear contacts,
  28 then 52 on 9 December and 80 from 18 December, when the native under-cab
  frames were restored at James's request.
- All 80 are driving wheels against the kept native frames, front and rear:
  - straight ahead: 22, all the axle shaft passing through frame plates;
  - at 6 degrees of bogie swing, each way: 14 axle and 15 wheel contacts.
- Not established: whether stock S060 axles cross the same plates, or whether any
  of it is visible in the game. The check is unchanged and still fails.

## Brake release and footwell pan - 1 January 2027

- James: move the brake release up and back to his yellow box. Shift (0, +.22, -.169),
  so the wire ends in the floor plate and the pipe end is hidden in a cross stretcher.
- James: cab floor see-through from below. The plate at y 1.53 sat above the sunken
  footwell (floor y 1.40, x +/-.62, z -2.40..-1.35). A pan now covers it: y 1.315 over
  z -2.72..-2.06, y 1.385 forward of that, where wheel crowns can rise into it above
  about 2 degrees of bogie swing.
- Model audit: new checks pass; contacts go from 80 to 88, the 8 new ones all at 6
  degrees of swing, none straight ahead. Not installed, not seen in game.

## Rear end, second whistle and rear exhaust - 1 January 2027

- James: still see-through at the rear end. The cylinder relief was measured from the
  bogies as they stood when the conversion was applied. On a curve they are turned, and
  the relief then cut away the end beam's back, the frame behind it and the lamp
  undersides. Building offline with the bogies at 3 degrees reproduces his screenshot.
  The relief and the steam-leg slots now use the designed straight pose. The faces were
  not wound the wrong way.
- The rear frame now turns down behind the beam, as the front does, so the beam is
  carried by the frame. The block is full width only as a plate against the beam, on
  both ends: the relief had cut the front one's sides open.
- Rear dynamo jet removed; rear whistle steam kept.
- Second whistle on the same cord, at the rear whistle: native chime, 5:4 above the
  main one, 70 % level, no second steam hiss.
- Rear funnel: the S282 Erie Triplex tender's white exhaust, pulsed by the LP (rear)
  engine, with the LP chuffs sounding there. The front funnel's smoke and chuffs now
  follow the HP (front) engine; before, they followed the LP. Presentation only.
- Exhaust audit 675 checks pass. Model audit: new checks pass, run on turned bogies too;
  it still fails its known 88 wheel contacts. Not installed, not seen or heard in game.
