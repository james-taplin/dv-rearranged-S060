# Fairlie in-game fixes on 0.4.6.2-indev, 17 November 2026

James tested the installed 0.4.6.2-indev in Derail Valley and reported five
Fairlie problems, with screenshots. This checkpoint fixes those five on branch
`codex/fairlie-fix-20261117`, in worktree `development-0.4-fairlie-fix`,
starting from `1ef590d`. The version stays at 0.4.6.2-indev; the integrating
session owns the version bump, packaging and installation.

**Commit only.** No install, no DV launch, no package, no push and no
publication. Every fix has been checked offline only. James owns gameplay
acceptance.

## The five fixes

| James's report | Cause found | Fix |
| --- | --- | --- |
| Extend the coal bunkers over the matching water hatch, and remove that hatch. Give the rear water hatch an actual lid. | Native S060 water-hatch lids (`WaterHatchL`/`R`, z −0.248 to +0.292) are separate external interactables. The bunkers ended at z −0.05, beside the left lid. The rear tanks copy the native tank tops, including both hatch openings, but not the lids. | Both bunkers now run to `S060FairliePlan.BunkerOuterZ` = +0.35. The tank-skin cut-out for the bunker uses the same limit, so the covered hatch openings are cut away at both ends. The front-left lid is hidden through Car Changer `ChangeObject` with hide-originals, the same path as Car Changer's own S060 `HideOriginalHatches`. Its grab colliders are disabled; its closed-lid refill blocker stays, so water is taken through the right hatch. The rear-left opening gets a render-only closed copy of the native lid from the livery's external-interactables prefab, with CC body/explosion material markers. The native coal pile, its shovel pickup and refill area are stretched to fill each longer bunker: 1.50 m between the end plates, keeping the original 0.045 m end clearance (`S060FairlieCab.CoalPlacement`). |
| Rear buffers far away and not attached. | `S060MeyerLights.BindBuffers` added the Fairlie rear coupler offset (−4.80 m) to a rig that `S060FairlieSupport.MoveCouplingVisuals` had already moved, because the rear rig carries `VisualCouplerInit`. The heads ended 4.80 m behind the beam. | When following the coupler (the Fairlie-only path), the buffer wrapper now uses the rig's current position. The Meyer path is unchanged. **Shared file:** `S060MeyerLights.cs`, one line. |
| Rear smokebox footplate needs a cutout like the front, for the steam pipes. | Both authored running plates (y 1.62–1.66) are solid where each moving chest collar (radius about 0.131 at plate height) passes through. | New `S060FairlieClearance.SteamLegSlots`: a **curved slot** that follows each collar's actual swing path. The socket is sampled every 0.5° of yaw from −6° to +6° and the path is widened by 0.18 m (collar, clearance and the ±1° pitch/roll offsets), with round ends. It is cut from adjacent convex segments by the existing trimmer, now generalised from boxes to convex prisms (the cylinder relief still uses boxes, as before). Applied to the two running plates only, at both ends, so the plates match. |
| Superfluous cranks on all wheels, not attached to anything. | Native `s060_Wheels_01` carries two Walschaerts return-crank pieces. The Meyer and Dockside already remove them (`S060MeyerGearMounts`); the Fairlie never did. | `S060FairlieModel.RemoveReturnCranks` removes exactly those two measured pieces (same bounds as the Meyer) from every Fairlie visual wheel. The native journal and crankpin stay. |
| Firebox fire and glow visible beside the cab ladder. | The native ember bed (`LocoS060_firebox_coal`, y 1.22–1.32, back at z −1.828) hangs below the interior firebox shell (y 1.328). The Fairlie removes the native cab underframe, and the exterior enclosure was open at the back. | Each enclosure side panel now closes its back face from y 1.16 to 1.34, below the cab floor pit and the native firedoor. The cab's view of the firedoor is checked to stay clear. |

## Builds and hashes

- Core `RearrangedS060.dll`: `742B2E767BD653E41C052F85B0D4600D1DA99206665A29C737C76EA8D89319C5`. Zero warnings and zero errors. (The first build of this checkpoint, `0DAF2BC3…`, had the stepped plate openings and the old coal size; James asked for both to be fixed in this commit.)
- Fixed Fairlie bundle (unchanged by the coal and slot follow-up, which are runtime-only) `fairlie_bodywork`, rebuilt with `Fairlie/Build.CarChanger.ps1`: `7BDBF5E0070058BF988EA83790FED868F82B78E269E86E480A0CDE100BC0CE19`. It still holds 21 meshes, reopened with hash-identical geometry and no native assets. This replaces `CE7A1F76…`, which has the short bunkers and the open firebox back. Evidence: `build/fairlie-0.4/car-changer-authoring-20261117-221035`.
- The same unchanged source built in this worktree gives `5DFB5755…`, not the installed `E84DD93F…`. The difference is build path and identity only; that baseline also passed 37,042 checks / 24 poses here (`model-20261117-215848`).

## Validation

New core and new bundle, `build/fairlie-0.4/model-20261117-222426`:
**37,593 checks / 24 poses passed**, zero triangle and bogie-frame contacts,
no visual issues and no regressions. Maximum rear buffer error is 0.000006 m.

New checks (they record failures rather than stop, so an old-core run lists
every unfixed issue):

- Return cranks: no triangle in any Fairlie wheel still uses a crank vertex, and only the crank triangles are removed.
- Bunkers: tank skin and hatch opening are cut under both extended bunkers, and each bunker floor covers the hatch footprint and reaches ±0.35.
- Running plates: an opening for each steam leg at 5 yaws × 2 pitches, with 9 points on each collar; plate retained between the legs. Curved, not stepped: diagonally beyond each round slot end (0.23 m, where a square box would have cut) the plate is still present.
- Coal: the whole native pile fills each extended bunker (at least 1.45 m long) and stays inside the outer end plate; the lower depletion layers taper, as on the stock S060.
- Firebox: 54 sightlines from beside both cab steps to the ember bed end on the enclosure; 9 firedoor sightlines from the cab stay clear.
- Rear coupling (new `Fairlie/FairlieRearCouplingAudit.cs`): over the exact native coupling fixture, it runs the real `MoveRearCoupling` and `BindFairlieDrawgear`, both with and without the chain reparented, at two yaws. Each buffer head must sit at the opposed native front head position, keep its native standoff from the hook plate, sit on its relocated stem, and return to the rig on removal.
- Car Changer hatches: front-left lid hidden, front-right lid visible, grab collider disabled with the blocker kept; one rear lid at the opposed position, using the native mesh and live paint, render-only. Restored on streaming rebind and on removal.

**Old core and old bundle fail them** (`5DFB5755…` + `CE7A1F76…`,
`model-20261117-220857`): 100 failing checks covering all five reports.
Every rear-buffer check fails with a measured 4.80 m head error.
The first build of this commit (same source with stepped boxes and the old coal
size, rebuilt here as `7A2F3BCA…`, `model-20261117-222609`) fails only the new
curved-slot and coal-fill checks.

XV HTV offline suite on the new core, run because a shared file changed:
**51,046 checks / 790 poses passed**, unchanged from baseline, including the
native engine envelope and the selection/save checks
(first build `build/xvhtv/offline-20261117-221234`; rerun on the final core `742B2E76…`: 51,046 / 790, `build/xvhtv/offline-20261117-222807`).

## Remaining gaps (James's checks)

- Nothing here ran in the loaded game. In particular, check: buffer heads seated on the rear beam and buffering correctly when coupled; that the rear lid appears when the external interactables stream in; that water refills through the right hatch; and that no fire or glow shows from either cab step.
- The firebox's dynamic light, if it is not shadowed, can still light nearby frame parts. Only the ember-mesh sightline is closed.
- The slot edge is a polyline with 0.5° steps (about 2.6 cm chords) and 32-sided round ends.
- The front-left hatch control stays in the hierarchy, hidden and without colliders. If its saved state was open, its refill blocker is off until it is closed again.
