# Fairlie bunkers on both fireman sides — 14 November 2026

James corrected the single external bunker: there must be **two bunkers on
opposite fireman sides, with neither on a driver's side**. The previous rear-left
placement was wrong for the opposed rear boiler. It is superseded by this work.

## Orientation and geometry

Left/right below are measured facing the original S060 chimney. The installed
native interior has `Right/TrainBrake` at X +1.127 m and `Right/CutoffReverser`
at X +0.684 m. This confirms the original driver's side is right; rotating the
rear-facing arrangement through 180 degrees puts its driver's side on the left.

The two external compartments therefore occupy **front left and rear right**:

- Front left: X -1.42 to -0.86 m, Z -1.30 to -0.05 m.
- Rear right: X +0.86 to +1.42 m, Z -4.75 to -3.50 m.
- Both: floor Y 2.35 m, rim Y 3.05 m, entirely outside the central cab.

The original front shell and opposed rear shell both have their fireman-side
tank top clipped around the coal compartment. Their driver-side tank tops are
retained. Existing UV/material sections, normals and tangents survive clipping;
front relief returns vertices to the native mesh filter's own coordinate space.
Each bunker uses five original plates, making **23 original-only fixed meshes**
in the DVCC bundle. The loader, exporter and fixtures use that new count.

## One native finite supply, two access locations

Inspected the actual installed `IndicatorModelChangerHelper`,
`IndicatorModelChanger`, `IndicatorPortReader`, `LocoResourceReceiverHelper` and
`ShovelCoalPile` before choosing the implementation. The native indicator helper
supports replacing every depletion stage with a paired front/rear model. The
native shovel component resolves its coal controller through its owning TrainCar;
the receiver helper supports multiple collider areas under that same car.

The existing reader and finite resource store remain authoritative. Each native
coal stage now contains one front and one rear render/collider copy, driven
together by the original indicator. Only stage presentation is cloned; unexpected
stage scripts are rejected. Native layers/colliders and live material references
are retained. Both bunkers empty and refill together from the unchanged total
coal capacity; no additional resource controller, reader, simulation, dependency,
hook, saved arrangement or coal capacity was introduced.

The original finite shovel target moves to the front-left bunker. A second
native finite shovel target is instantiated for the rear-right bunker. One
existing DVCC resource helper provides two refill areas. Repaint/stream rebind
and disposal remove these additions and restore the original indicator stage
references, transforms, pickup and receiver. The rear boiler/firebox remains
decorative; this request does not add another firing simulation.

## Build and evidence

Production changes are limited to `S060FairlieModel.cs`, `S060FairlieCab.cs` and
the fixed-mesh-count guard in `S060FairlieCarChanger.cs`. The earlier two-LOD
Fairlie lamp fix remains included. The verified single-bunker baseline is
runtime `1EDCBAF5`, with 15,345 offline checks at
`build/fairlie-0.4/model-20261114-133619`; its evidence is retained as baseline,
not relabeled as this candidate's results.

The isolated source snapshot extends the preceding verified Fairlie snapshot,
preserving other checkout work and shared `build/stage7` output. It does not
include later XV HTV development. Details are in
`build/fairlie-diagonal-coal-20261114/source-snapshot.json`. Future combined
builds should integrate from the working source rather than treating this
Fairlie development overlay as the latest complete product.

One runtime build passed with zero warnings/errors. SHA256:
`B178EDBE2B7FFC01D8BD2755D4A6EA67B6F0668827F35655CB0E2C4C5FFC7A59`.
One authoring/export passed with all 23 meshes reopening unchanged and no
bundled native or physical assets. Bundle SHA256:
`180F8AF17A9F7F95F0B05C97D6E0C5157B70E20E67BDDB7A61CD8F1BB04C0631`.
Authoring evidence: `build/fairlie-0.4/car-changer-authoring-20261114-172331`.
Current offline audit/renders: `build/fairlie-0.4/model-20261114-172430`.

The exact candidate passed **18,494 offline model/native checks**, including
**38 installed-DVCC lifecycle checks**, 24 articulation poses, zero sampled
moving/fixed or wheel/frame contacts and no visual sample failures. The focused
checks establish two five-plate external bunkers on the correct diagonal, open
tops on both, paired low/full/empty indicator selection, exactly two native
finite shovel pickups, two refill areas, repaint/rebind without multiplication,
destroyed streamed-instance recovery and exact original-stage restoration.
The top view and both close views were inspected; their evidence supports the
layout, not loaded-game reach or firing acceptance. No new exceptions or C#
compilation errors were found in the model-audit log.

The immutable development overlay is at
`build/fairlie-diagonal-coal-20261114/candidate/RearrangedS060`, with
`build/fairlie-diagonal-coal-20261114/validation.json` recording the exact hashes,
baseline and limits. Both this DLL and the new 23-mesh Fairlie bundle must be
used together in a future authorised installation; this is not a complete
release ZIP. There was one runtime build and one authoring export for this
correction, with no further production builds for reports or documentation.

No installation, Derail Valley launch, gameplay automation, commit or push was
performed. James owns game acceptance: both bunker appearances and shovel
reach, depletion/refill from both access locations, streaming/reload and
switch-away restoration. Offline coal previews use the native layered geometry
with simplified charcoal shading, not the live texture or indicator state.
