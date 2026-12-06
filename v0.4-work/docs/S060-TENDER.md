# S060 0-6-0 Tender

The radio and mod options offer the 0-6-0 Tender arrangement on the native S060. It uses the stock three powered axles and driver diameter. The save record uses arrangement ID 11 and schema 9, including wheel damage inherited from earlier arrangements.

## Body and coupling

The body, underframe, cab interior and collision edits are per locomotive. The rear cut follows the back of the cab doorway pillars at Z −3.47 m and opens the space between them above the native deck. The roof, doorway pillars and grab handles are retained. The coal bunker, rear glazing, rear lamps and wipers, and rear buffer beam and hardware are removed from the presentation. The side tank skins outside the marked cut serve as exterior bodywork.

The locomotive has a centreline clevis, vertical pin and drawgear housing at the stock rear joint datum. The game still uses its existing coupling joint, interaction and brake hose. The existing shortened CCL tender supplies the mating car. This change covers the locomotive half of the drawgear, without authoring a connecting link or changing the CCL tender pack.

B99's baked player and item collision meshes are CPU-unreadable. The conversion substitutes a compound mesh made from the trimmed stock exterior LOD2 and the readable native cab mesh, which provides the cab deck. The front and side window collision comes from the retained window meshes. The visual rear cut applies to the split exterior meshes, the lower exterior LODs and the streamed interior.

## Fuel

The locomotive has zero water and coal storage and no local fill targets or shovel pickup. With the front of the canonical **S282 Shortened Tender** coupled to the S060's rear, the native boiler reads and draws directly from that tender's water container. Uncoupling leaves the injector without a water source. Coal is shovelled from the tender into the locomotive's stock firebox.

Changing to or from the arrangement requires a free rear coupling and disconnected rear hose. Fuel held in the locomotive is discarded on conversion. Reverting to stock restores its tanks and fill points with empty stores.

## Tender spawning, coupling and handbrake (6 December 2026)

Applying the arrangement from the radio or options spawns the canonical
shortened tender behind the locomotive and couples it, including the air hose
and cocks. Saved consists restore their own tender, and multiplayer clients
receive the host's car. The tender's front coupler is hidden, as on the native
S282, so it cannot be hooked by hand. While the arrangement is applied the
locomotive carries the game's `SteamTenderAutoCoupleMechanism`, which couples
any tender whose front comes within 2.5 m of the rear coupler, exactly as the
native steam locomotives do. Leaving the arrangement uncouples the shortened
tender and deletes it when nothing is coupled behind it; otherwise it is left
uncoupled.

The S060's own handbrake and its label are removed from the cab and the
handbrake is released on conversion; the tender's handbrake is used instead.

The player and item collision mesh now trims the stock LOD2 shell before
combining it with the cab, so the back wall no longer blocks the rear opening.
Walkable, item and camera-dampening primitives above the deck behind
Z −3.47 m are disabled or shortened to that plane.

## Verification

The Release runtime compiled with zero warnings and errors. The articulated functional suite passed 243 checks, including the tender arrangement's save round-trip and compatibility with saved wheel damage. Offline rays from the installed B99 geometry confirmed clearance at 35 sampled points per shell for exterior LOD0, LOD1, LOD2 and the readable cab. The sampled roof and deck surfaces and the rear pillar and grab-handle region were retained.

James owns in-game testing. The first checks are rear access and collision, coupling and braking on curves, siphoning water through the injector, shovelling coal, and save/reload with the tender coupled.
