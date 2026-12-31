# Car Changer dependency scope for S060 0.4

13 November 2026. James requested inspection of the installed DLL and adoption
as a dependency, with particular interest in the Fairlie. This is a capability
and integration assessment, not a claim that the Fairlie has been migrated.
The subsequent authorised migration is now implemented; see the current
[Fairlie handover](../../../Fairlie/HANDOVER.md). The scoping decision below is retained history.

## Decision and current changes

Adopt DV Car Changer as a required framework for the 0.4 line. Info.json now
requires DVCarChanger and explicitly loads after it. The runtime project
references CarChanger.Common and CarChanger.Game with Private=false, checks
that both installed assemblies exist, and builds successfully against 1.5.4.
No dependency DLL is copied into our output. Requirements currently declares
the mod ID; 1.5.4 is the inspected target, not an enforced minimum-version string.
Car Changer itself requires DVLangHelper; installed Language Helper is 1.2.1.
Existing LMS/CCL requirements remain needed by the current production model.

No runtime C# implementation, authored geometry, simulation, radio selection
or save format was changed in this scoping step. No installation, DV launch,
package publication or feature migration was performed. The existing 0.4 model
and its recorded validation remain the preceding geometry candidate.

The dependency build completed with zero warnings/errors; its DLL SHA256 is
C946BC6C3BE6CBCF43BD9DD9592EA00FFA22B5FC0DE3428F313ACFF933EEE9B9.
The earlier geometry/drive reports retain their original DLL provenance.
They were not rerun as final-DLL gameplay or model acceptance for this build.

## Exact evidence

Installed directory: B:/SteamLibrary/steamapps/common/Derail Valley/Mods/DVCarChanger.
Info.json reports 1.5.4, also the first release in the upstream repository.json
when inspected. Do not use upstream main's placeholder info.json as a version.

- CarChanger.Game.dll SHA256:
  3BDED0C56A7B6F5344ECA7B2C36520EEF25EE792AB7219FB2DFED054AB2A34E9
- CarChanger.Common.dll SHA256:
  299EA4F8D828D7B9878BDA06A53A05E97104444766A04C276FF10A3576DB8084

Both installed assemblies were decompiled locally with ilspycmd. Inspection
covered the S060 configuration and driver changer; generic bogie changer;
component processor and authoring markers; interior/interactable, light,
collider and save lifecycles; public ChangeObject; and configuration events.
Generated sources are private ignored evidence under
build/car-changer-scope-20261113, not committed production code.

A separate existing Meyer bodywork prototype in B:/GitHub repo/rearranged-s060
already uses these exact DLL hashes. Its native-audit-run5 receipt reports 74
passing offline checks of actual ChangeObject/material processing, repaint,
explosion/recovery, removal, failure cleanup and unchanged physical ownership.
It is not installed or gameplay accepted, and was not copied into this branch.
See that checkout's docs/CAR-CHANGER-MEYER-PROTOTYPE.md and
build/car-changer-bodywork-prototype-20261113/native-audit-run5/
car-changer-bodywork-validation.json. This is useful implementation evidence,
not proof of every capability below in a Fairlie.

## Confirmed features and Fairlie uses

The capability column describes installed 1.5.4 code. Fairlie uses are proposed
applications requiring fitting and affected offline/native validation.

| Capability | Installed implementation | Useful Fairlie application |
|---|---|---|
| Authored body prefab | CarConfig.BodyPrefab and ChangeObject; optional hiding of original body | Rigid joined boiler/tanks, fitted cladding, smokebox ends and cold backhead as reviewable authored pieces |
| Static cab and distant cab | CarWithInteriorConfig.InteriorPrefab and InteriorLODPrefab; AppliedChange binds BasicInteriorChanger to interior loading and cleanup | Centre-cab shell, floor, roof and matching distant appearance; live controls remain separate |
| S060 doors, sliding windows and sunroof | LocoS060440Config plus LocoS060440InteractablesChanger; normal/exploded prefab slots | Complete moving cab furnishings rather than static approximations |
| Existing control fitting | ChangeThisControl supports local offset, joint axis/limits, grab colliders, static interaction collider and interaction point | Adjust a retained control's physical interaction to the new cab; the marker must be at its prefab root under the corresponding ControlSpec |
| Reversible native fitting | MoveTransformsOnChange, HideTransformsOnChange, DuplicateTransformsOnChange | Place or retire selected existing details by verified paths; restore their transforms when removed |
| Materials and repaint | UseDefaultMaterial, PaintMaterial, MaterialHolder; full AppliedChange handles paint reapplication | Native body/interior/window materials and coal/water materials without distributing game textures |
| Explosion and recovery | SwapMaterialOnExplosion, SwapGameObjectOnExplosion, DisableGameObjectOnExplosion; explosion manager | Coherent damaged body and cab rather than a pristine added rear boiler after an explosion |
| Headlights | S060 front/rear beam meshes, beam positions and glare positions | Fit lamps and actual light/glare at both ends together |
| Coal/water presentation and servicing | S060 coal models by percentage; water meshes; replacement hatch and coal/water receiver-area colliders | A finite side bunker and useful refill areas; these change presentation/receivers, not resource capacity or boiler physics |
| World/player/item collision | CarConfig collider prefabs and ColliderHolder | Author matching rigid-body collision, walkable cab and item surfaces; originals are not all automatically removed |
| Window weather behaviour | WindowSetup creates native Window duplicates with supplied visuals and size | Rain-aware replacement cab glass |
| Simple port-driven motion | PortValueToRotation and PortValueToAnimation bind an existing simulation port | Gauges or simple moving details; no new thermodynamic calculation is supplied |
| Brake heat | ExtraBrakeRenderer and bogie brake-renderer collection | Mark authored brake renderers where the chosen lifecycle actually processes them |
| Gadget surfaces | CustomizationPlacementMeshes processor creates gadget colliders and drilling blockers | Provide surfaces for gadgets on the new body; this code is present despite the README still listing gadget colliders as future work |
| Config groups, conflicts and persistence | CarChangePack, ModificationGroupConfig, blocked S060 regions, incompatible IDs, GUID-keyed saved modification IDs | Optional future complete appearance presets and conflict handling, once ownership with our arrangements is deliberately integrated |

Car Changer does not author or repair mesh shape automatically. Our latest
cladding clipping and door seating remain necessary geometry work. It can make
the resulting assemblies easier to author, inspect, apply and restore.

## Limits that matter for this locomotive

LocoS060440Config derives from CarWithInteriorConfig, not either bogie-config
base. Its Driver1/2/3 slots replace renderers below the three original driver
transforms on both sides. ChangeDriversS060440 does not create six driven
axles or two articulated steam engine groups.

Generic bogie replacement does exist, including CustomCarWithBogiesConfig
targetable at stock or custom liveries and a Powered option. BogieChanger
replaces each existing bogie_car visual root, rebuilds wheel rotation/brake/spark
references and supports Gauge. It does not relocate traveller pivots or create
independent steam/slip systems. Its powered procedure copies the existing wheel
state array sequentially into the replacement powered axles. Expanding a stock
three-wheel-state S060 to six cannot be assumed to work through that path; it
needs explicit coordination and validation. This is a concrete limitation, not
a reason to discard the useful visual framework.

There is no compound receiver, HP/LP cylinder bank, independent wheelslip,
steam-pipe articulation, oiling migration or second fire/boiler controller in
the inspected features. Keep our current driving implementation. The rear
backhead/firebox remains decorative. DuplicateTransforms clones the selected
GameObject hierarchy, including components: never point it at a complete live
firebox/controller hierarchy merely to obtain a second static backhead.

Changing an entire interior only changes static meshes. Arbitrary regulator or
brake control rebuilding is not a free S060 config slot; applying a dedicated
ChangeThisControl prefab beneath the appropriate native control needs a small,
deliberate integration and a working native-joint check.

## Recommended adoption sequence

1. Reuse the established Meyer bodywork experiment for the first Fairlie asset
   conversion: authored fixed geometry, native material/explosion markers and
   removal/repaint behaviour. Preserve the newly repaired geometry exactly.
2. Fit cab shell, interior LOD, doors/windows/sunroof, lights and servicing areas
   using native configuration facilities where their lifecycle is selected.
   Check actual streamed interactables, not only static exterior previews.
3. Use the appropriate collision/teleport/gadget markers for the authored cab
   and rigid upper body. Remove an old owner only when its replacement is fitted.
4. Keep bogie travellers, six-wheel registration, independent drive, motion,
   compound steam and saved conditions under the current S060 owners. Generic
   bogie replacement is a separate integration decision, not the initial gain.

There are two supported levels, with different ownership costs. A normal
CarChangePack in a file named change_bundle is automatically discovered and
gets native radio/config/save/interior/repaint/explosion handling. The public
ModelConfig events expose apply/unapply and streamed interior/interactable
callbacks. This is the preferred full configuration route when those choices
are intended to belong to Car Changer.

Alternatively, public ChangeObject can process a prefab under an existing
S060-owned arrangement, as the Meyer experiment demonstrates. It only creates,
processes and clears that object; it does not confer the whole AppliedChange
lifecycle. The experiment still owns paint refresh/explosion cleanup and uses
reflection for the internal processor/explosion manager. Those are real
version-sensitive seams, not a stable public lifecycle API.

For the initial fixed-body conversion, reuse that bounded demonstrated route.
Before extending it to the whole cab, choose the full native config lifecycle
or a precise streamed binding; do not assume ChangeObject alone supplies both.
Current S060 arrangement ID 8, per-engine state and CC modification-ID saves
represent different state. Avoid two independently selectable full Fairlie
choices until their apply/remove/restore authority is explicitly integrated.
No such UI/save migration is performed by this scoping checkpoint.

## Primary references

- [Upstream project and README](https://github.com/WhistleWiz/dv-car-changer)
- [Release feed](https://raw.githubusercontent.com/WhistleWiz/dv-car-changer/main/repository.json)
- [Authoring setup: Unity 2019.4.40](https://github.com/WhistleWiz/dv-car-changer/wiki)
- [Supported modifications](https://github.com/WhistleWiz/dv-car-changer/wiki/Modifications)
- [Native material reference](https://github.com/WhistleWiz/dv-car-changer/wiki/Material-Reference)
- [Component processor source](https://github.com/WhistleWiz/dv-car-changer/blob/main/CarChanger.Game/ComponentProcessor.cs)

Where old documentation differs from installed code (notably gadget placement),
the inspected DLL hashes above define this assessment. Future versions need an
API comparison; this is not a promise of untested forward compatibility.
