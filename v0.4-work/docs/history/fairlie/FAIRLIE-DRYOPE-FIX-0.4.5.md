# Fairlie lamp failure and Dryope sound set — 14 November 2026

James reported that Fairlie would not load, while Dryope ran well and should
use the Shay sound set. He also asked whether Dryope needed gears on both sides.
Inspected both Player.log and the actual UMM Log.txt before editing. UMM identifies
the tested session as **0.4.4-indev**, not an older numbered release. Three
Fairlie attempts failed (from Shay and stock); Dryope converted successfully.
The logs are preserved under `build/fairlie-dryope-20261114` with hashes.

## Confirmed Fairlie cause and fix

`S060FairlieCarChanger.BindLights` used `Single` for `s060_taillight_upper`.
LMS supplies both `Static/body/s060_split_body(Clone)` and
`Static/body/s060_split_body_LOD1(Clone)`, each with that named part. An existing
native S060 probe report independently records both paths. The working Meyer
light implementation already gathers all matching LOD housings.

The Fairlie fixture previously represented only one housing, so it could not
detect this error. It now models both observed LMS paths, both upper housings
and all four lower housings. Against the exact installed 0.4.4 DLL it reproduced
the same exception, method and offset after 13 completed assertions:
`build/fairlie-0.4/model-20261114-114833/car-changer-validation.json`.

The production fix retires all matching upper housings with one existing DVCC
ChangeObject lease, and still rejects a genuinely missing native donor. It
restores both on removal. No new hook, dependency or workaround was added.
The corrected DLL passes all 27 native DVCC lifecycle assertions, including
both LODs' light placement, visibility and exact restoration:
`build/fairlie-0.4/model-20261114-115013/car-changer-validation.json`.

## Dryope sound

Dryope now selects the same existing `S060ShayExhaust` sound configuration as
Shay. The native reader still consumes Dryope's own events and frequency:
two cylinders, four beats per crank revolution, 2:1 reduction and 1.2 m wheels.
The complete six-phase sound library is shared; Dryope emits its original four
phase indices. Running loops are selected/pitched by exhaust events per second.
Wet/ash effects, cylinder-cock sounds and engine physics remain native/unchanged.

The expanded existing audio fixture passes **6,244 checks** on the repaired
DLL: Shay regression, Dryope sample assignment, four phase indices in all three
pressure bands, loop cadence at its 5/20 km/h reference frequencies, streaming,
switch-away restoration and one native subscription. Evidence:
`build/shay/exhaust-20261114-115030/shay-exhaust-validation.json`.
This exercises actual native reader/hooks with the one-shot output intercepted;
it does not establish audible quality. James owns listening/gameplay acceptance.

## Gearing

A second gear pair is not mechanically required: the common transverse
crankshaft feeds one coupled axle, and side rods connect the other axles.
[Davenport patent US1397716](https://patents.google.com/patent/US1397716)
describes one pinion and one axle gear midway between the frames. It supports
the shared-drive principle, not exact Dryope dimensions. Our visible right-hand
24:48 pair is an S060 adaptation rather than a verified historical placement.
No gearing, geometry, animation, traction calibration or bundle was changed.

## Build and current state

The working checkout had already advanced to **0.4.5-indev**, including the
committed XV HTV cab/tank repairs, before this investigation. Those changes were
preserved. Only `S060FairlieCarChanger.cs` and `S060ExhaustPresentation.cs` changed
among production sources; all other files match the pre-fix build receipt.
One runtime build completed with zero warnings/errors. SHA-256:
`1195D68A33D6F004F73B74740A1D852D201C88873E6E8BF8C87C37DD9DE27DAC`.
Build output: `build/stage7/RearrangedS060.dll`; immutable local repair snapshot:
`build/fairlie-dryope-20261114/RearrangedS060-fixed.dll`.

`build/fairlie-dryope-20261114/validation.json` records baseline/current DLLs,
source scope, log/report hashes and limits. Earlier full geometry, engine and
XV HTV checks keep their original runtime provenance; they were not rerun or
relabeled as current-DLL passes for this two-file repair. No asset rebuild,
package refresh, installation, game launch, commit or push was performed.
Installed 0.4.4-indev remains `0A618425046D8EC4A039769375CE91E5A3C1AC63A44D03E8F4127B2E588C5853`.
Do not install the new DLL under old 0.4.4 metadata; package the 0.4.5 build when
installation is requested. After that, James should select Fairlie from stock
and Shay, switch back, and listen to Dryope under power/coasting/reverse.
