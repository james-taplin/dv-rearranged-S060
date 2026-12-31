# External Fairlie coal bunker — 14 November 2026

**Superseded layout:** James subsequently required two opposite fireman-side
bunkers. See [front-left/rear-right correction](FAIRLIE-DIAGONAL-COAL-0.4.5.md).
The single-bunker evidence below is retained only as its historical baseline.

James reviewed the existing render and required the coal bunker to be external.
The previous left-side box occupied the central cab. This corrects that layout;
the historical handover's description of an internal side bunker is superseded.

The open bunker now occupies the upper cab end of the **rear left side tank**,
entirely behind the cab rear plane. Its footprint is X -1.42 to -0.86 m and
Z -4.75 to -3.50 m, with floor Y 2.35 m and rim Y 3.05 m. It uses the existing
five bunker meshes, within the same eighteen-mesh original-only DVCC bundle.
The native rear tank copy is clipped around this compartment, preserving its
material sections and interpolated UVs/normals/tangents. The floor/end plates
close the cut tank compartment. The central cab box is removed.

The retained finite S060 coal pile, shovel pickup root and refill receiver move
together using the existing DVCC/native helpers. Capacity, resource ownership,
firebox simulation, streaming/repaint/restoration and arrangement save ID stay
with their existing owners. The rear boiler/firebox is still decorative.

Only `S060FairlieModel.cs` and `S060FairlieCab.cs` change production behavior.
The existing offline audit adds external-location and open-top checks. The
render now includes the actual seven native coal meshes, extracted privately
using the existing UnityPy exact-mesh reader; they are never bundled with the
mod. Their native parent/child translations cancel, with identity rotation and
scale. Preview coal uses plain charcoal shading, not its live texture/indicator
state. It establishes shape and placement, not gameplay interaction.

## Build isolation and provenance

Other XV HTV work was changing in the shared checkout. This candidate therefore
uses the exact hash-matched source baseline of DLL `1195D68A` plus the two Fairlie
changes, leaving all concurrent working edits and shared `build/stage7` output
untouched. Six XV source files were recovered into a private build snapshot
from hash-matched committed versions. Details:
`build/fairlie-external-coal-20261114/source-snapshot.json` and
`baseline-build-receipt.json`. This snapshot does **not** incorporate later XV
HTV work; integrate from the working source when making a future combined build.

One runtime build succeeded with zero warnings/errors. Runtime SHA256:
`1EDCBAF5A04D355A4D9586DC3B3B6FD0598C30BDA4D16848B7CA5FBE7F29CD49`.
One bodywork authoring/export succeeded, reopening all eighteen original meshes
with preserved geometry and no bundled native/physical assets. Bundle SHA256:
`721CEC3B6B4E4505C0F2A38FD8CF23194CB07291681303598FC8751279B9FAF5`.
Authoring evidence: `build/fairlie-0.4/car-changer-authoring-20261114-133537`.
`Fairlie/Build.CarChanger.ps1` now accepts an explicit `-RuntimePath` alongside
`-SkipRuntimeBuild` so this exact private DLL can be authored without touching
the shared runtime output.

The baseline model audit passed 15,325 checks, 24 articulation poses, zero
sampled geometry contacts and no visual sample failures on exact DLL 1195D68A:
`build/fairlie-0.4/model-20261114-132926`. The first sandboxed baseline attempt
could not access Windows machine licensing/WMI and produced no audit report;
the same offline command succeeded with the required machine access. No Unity
license files or machine settings were changed.

Current validation/render evidence is under
`build/fairlie-0.4/model-20261114-133619`. Final results are recorded below.

The exact candidate passed **15,345 offline model/native assertions**, including
**28 actual installed-DVCC lifecycle assertions**, 24 articulation poses, zero
sampled moving/fixed or wheel/frame contacts and no visual sample failures.
Six downward ray checks establish that the native tank lid no longer covers
the bunker, five bodywork bounds checks establish that all bunker plates are
outside the cab, and all seven native coal-layer bounds fit outside the cab
between the new floor and rim. The close bunker and cab-top renders were
visually inspected. The rectangular-looking charcoal surface in the preview
uses exact native layered meshes with simplified shading, not the live texture.

Immutable local candidate and validation receipt:
`build/fairlie-external-coal-20261114/candidate/RearrangedS060` and
`build/fairlie-external-coal-20261114/validation.json`. This is a development
overlay, not a complete release ZIP. Both its DLL **and** changed Fairlie bundle
are required together; do not install only the new DLL with the old bundle.
No unchanged production rebuild was made for documentation or receipt edits.

No installation, Derail Valley launch, gameplay automation, commit or push was
performed. James owns loaded-game acceptance: external bunker appearance,
shovel reach from the cab/side, refilling, depletion, stream/reload and restoration
on switching away. Offline results do not claim those interactions have passed.
