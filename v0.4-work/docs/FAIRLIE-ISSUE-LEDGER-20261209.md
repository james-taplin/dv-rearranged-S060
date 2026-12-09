# Fairlie issue ledger - 9 December 2026 (install `fcbe4c31`, 21:38 test)

James's in-game test of the full install. Each item records the claimed fix,
what the evidence shows, and why the claim did not hold.

| # | Issue | Claimed by | Evidence | Status |
|---|---|---|---|---|
| 1 | Z-fighting on every flat underside of the tanks (dark areas, image 1) | none yet | Not traced. Likely coincident faces: the opposed rear tank copies (`Fairlie rear s060_tank_*`) and the new inner-skin pass (`fcbe4c31`), or `s060_tank_floor` copies, overlapping native faces. | open, triage: medium |
| 2 | Blue "water" fills both coal boxes, with coal floating in it (image 2) | `612ecbf3` (tank rungs out of the coal boxes) | `612ecbf3` only moved the rung cut-out. The blue sheet is a different mesh: probably the native tank's internal water surface or tank floor exposed by the bunker pocket. That commit never covered it. | open, triage: easiest. CORRECTED by James 9 Dec: the native S060 does have a blue water surface, visible through an open water hatch. My 21:45 claim was wrong: it came from a dump of the exterior hierarchy only, which has no mesh named for water. The surface is either part of the tank mesh under the hatch or lives in the interior prefab, which was not dumped. So the bunker pocket most likely exposes the native water surface. Next: find that mesh (dump the interior prefab and the tank's sub-meshes and materials), then cut it from the bunker footprint as the rungs were (`612ecbf3`). The superseded guess was the bunker floor box (`BuildFixedBody`, "Coal bunker bottom", baked in `fairlie_bodywork`): a `Box` mesh with no real UVs, using the body material, reflecting the sky as blue. Next: confirm in the bundle render, then give the floor proper UVs or a matte coal-floor material. The coal pile also covers only the middle of the floor, despite `abd7067c`; check its stage bounds in game. |
| 3 | Narrow coal doors missing at both boxes (images 3, 4) | `076d0352`, `a36a5d4d`, `1d9d7eee`, `7747e14a` | Player.log now shows "Fairlie front/rear coal hatch: 332 triangles from the interior s060_cab, scale 1.14", so both meshes are built. They are not at the white marks: the code keeps the native height (top y 2.40), while the marks run from about the floor (y 1.53) to about 0.6 m up, about 0.33 m wide. The placement was taken from the native pose, not from the marks. | open: re-place from the marks, not the native pose |
| 4 | Dark slab protruding into the cab at front-left: see-through from the front, sides and top visible (image 5, red) | earlier "floating panel" note (8544531e) assumed bundle mismatch | It is still present with matching bundles, so that assumption was wrong. Likely the bunker's inner wall or end plate, or the tank pocket, extends behind the cab front wall (z < -1.313) with single-sided faces. | fixed in source, not installed. Cause found 9 Dec: `BuildFixedBody`'s "Firebox exterior enclosure" (from `137c9ab1`, 17 Nov) ran its upper part (y 1.60-2.88, x .44-.74) from z -1.95, 0.64 m into the cab past the front wall (-1.313), with an open back. Now the upper part starts at `CabFront`; the lower part still reaches -1.95 to close the ashpan below the cab floor. It is baked into `fairlie_bodywork`, so a core-only install would miss it: bundle rebuilt `BD9AF433...` (validation passed). |

## Why fixes keep failing to show

- Bundles baked from runtime code were skipped by core-only installs (fixed by
  the full-package rule, install-20261209g).
- Some code silently skipped work (coal hatch: wrong mesh, empty slice, no log).
  Now logged.
- Placements were taken from native poses or screenshot estimates. Without an
  in-cab render in the offline fixture (it has no real interior), nothing
  checks them against James's marks before install.
