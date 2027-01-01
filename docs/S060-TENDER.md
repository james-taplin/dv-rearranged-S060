# S060 0-6-0 Tender

The radio and mod options offer the 0-6-0 Tender arrangement on the native S060. It uses the stock three powered axles and driver diameter. The save record uses arrangement ID 11 and schema 9, including wheel damage inherited from earlier arrangements.

## Service station detection, 19 December 2026

DV's `PitStop` only accepts a collider tagged `MainTriggerCollider`. CCL applies
that tag from `ServiceCollider`, which the tender pack lacked, so service
stations could not see it (static finding, same cause as the S282 tenders). The
build now adds it to the collision box and fails without it. Rebuilt
`build/Tender/ccl_bundle` (same pack ID and version 1.0.0). The Dockside and
Meyer packs are parts donors that are never spawned, so they are unchanged.

In-game check: stop the tender at a service station and confirm water and coal
can be bought; fill from a water tower and coal loader; shovel as before.

## S060 Tender fork checkpoint, 18 December 2026

Branch `codex/s060-tender-fork` from `1b7b054f`. Authoring checkpoint
`db8a41c7`, final implementation `a898b370577f15e47f36e3d05d8d80fc03e4142e`.
This documentation checkpoint follows it. No merge, release ZIP, installation,
game launch or push. James owns gameplay acceptance.

- Root is `B:\GitHub repo\rearranged-s060\development-0.4-tender\v0.4-work`.
  The verified private export is `build/Tender/ccl_bundle`, SHA-256
  `8235F0D93D3646883E23EB56C081303C8EC889744FD2C6F034C34B4D9B919901`.
  Use this worktree's export when assembling the reviewed release. The bundle
  is ignored by Git. Stage.Tender.ps1 copies only that file to
  `RearrangedS060/assets/Tender/ccl_bundle`. Package.Nexus and Package.Indev045
  call it. Their existing version and evidence gates remain in place.
- Twelve comparisons in `build/Tender/{Green,DVRT,Primer}-{left,right,rear,top}.png`,
  overview `build/sheet.png`. Reviewed against the native s060_body mesh in
  shared Unity lighting, with extracted diffuse and metallic maps. The reference
  omits separately mounted running gear. These are editor previews, without
  live normal/detail shading or gameplay. Repeated weathering is visible on
  the green sheets. Look for LOD changes and seams on custom skins.
- B99 s060_body mesh 3441 yielded these UV windows. Side tank +X and rear
  sheet use U .703–.743 V .005–.295, −X uses U .846–.886 V .151–.441.
  The top, rear deck and hatch use the tank top at Y 2.8, U .379–.452
  V .005–.041. Bunker interior, steps, rails, ladder, stems, buffer pads and
  other fittings use dark frame steel U .818–.826 V .606–.648. The native
  beam at Z −4 is red, so the separate rear beam faces use U .659–.686
  V .345–.537. LOD2/3 merge the beam into the sheet and LOD3 also merges
  the frame. Those faces use sheet paint to preserve the exact triangles.
  Side density in px/m is 143, 143, 103, 74 versus native 166.8–166.9.
  Larger distant triangles constrain density within the padded regions.
  Water retains LocoS282B_TenderWater and running gear retains bogie2.
- No confirmed cause for the reported old S060 paint copying. S282's matcher
  requires its own locomotive. Installed Skin Manager 4.4.1 has a radio path
  and a tender chooser gated on IsMUSteamLocomotive, which DV.ThingTypes
  restricts to LocoSteamHeavy. Skin Manager also supplies empty exterior
  sets on spawn and intercepts UpdateTheme. S060TenderPaint fills body
  slots from the S060 original where available, matches on coupling, fuel
  restoration and either exterior setter, and shares the S060 skin textures
  through an optional reflected skin entry. Only the new front-to-rear pair
  qualifies. A recursion guard and one warning contain paint failures.
- Verified clean Unity 2019.4.40f1 linear build, Car Creator 3.1.9
  (`build/checked.log`). The wizard hardcodes the same internal name and CAB
  for all packs. Unity's named export of the validated pack gives
  `rearrangeds060_shorttender` its own CAB. Both packs loaded concurrently in
  the editor. The installed CCL importer scans each mod recursively for
  ccl_bundle. Compared all 29 exported mesh surfaces with installed 1.0.7
  (73302ef51baf…). Checked ten body replacements, triangle containment,
  nonzero UV areas, finite tangents and native island coverage at texel
  spacing. Checked ID/version, 22 t, 0.45 m radius, two axles 3.90 m apart,
  coupler rigs, rear lamp and port, 30000 L water, 5000 kg coal, physical
  and desktop shovel targets. Reproduction in ../TenderVariants/S060/README.md.
- Build.Runtime and Build.Multiplayer passed. Functional with ArticulatedTest
  passed 264 including six new policy checks. Transactions passed 47.
  Both package scripts parsed. Separate host and client staging checks produced
  the same hash. Multiplayer fingerprints include the bundle. Remote apply
  skips spawning, HUD reads both stores and only authority balances water.
  These are source and offline checks. No live CCL import or network run.
- James to check fresh host conversion and one replicated client tender,
  coupling, save/reload, Green/DVRT/Primer/Museum and Skin Manager repaint
  from either vehicle, shovel pickup, hatch, lamp, brakes, F4 and water
  balance. Retain the old pack for saves that reference it. Check that a
  legacy tender still feeds the HUD and uncouples without deletion or repaint,
  and that S282 consists remain unaffected.

## Body and coupling

The body, underframe, cab interior and collision edits are per locomotive. The rear cut follows the back of the cab doorway pillars at Z −3.47 m and opens the space between them above the native deck. The roof, doorway pillars and grab handles are retained. The coal bunker, rear glazing, rear lamps and wipers, and rear buffer beam and hardware are removed from the presentation. The side tank skins outside the marked cut serve as exterior bodywork.

The locomotive has a centreline clevis, vertical pin and drawgear housing at the stock rear joint datum. The game still uses its existing coupling joint, interaction and brake hose. The embedded S060 Tender supplies the mating car. No separate connecting link is authored.

B99's baked player and item collision meshes are CPU-unreadable. The conversion substitutes a compound mesh made from the trimmed stock exterior LOD2 and the readable native cab mesh, which provides the cab deck. The front and side window collision comes from the retained window meshes. The visual rear cut applies to the split exterior meshes, the lower exterior LODs and the streamed interior.

## Fuel

The locomotive keeps its native side tanks, water hatches, fill points and
level indicators (restored 7 December 2026 at James's request); the boiler
draws from them as on stock. While the front of the **S060 Tender** or the legacy **S282 Shortened Tender** is coupled to the S060's rear, a balance pipe
(`S060TenderWaterLink`, fixed update) moves up to 150 L/s between the tender's
water container and the side tanks, through their native refill/consume ports,
toward equal fill levels. Filling either the tender or the side tanks
therefore fills both. Uncoupled, the S060 runs on its side tanks alone. Only
the simulation authority balances in multiplayer.

Coal is shovelled from the tender into the stock firebox; the locomotive's
bunker store stays at zero, with its coal fill point and indicator hidden.
The F4 HUD reads that hidden indicator, so while the tender is coupled it
shows the tender's coal.
Coal held in the locomotive is discarded on conversion, and reverting to stock
restores its bunker with an empty store.

## Tender spawning, coupling and handbrake (6 December 2026)

Applying the arrangement from the radio or options spawns the canonical
shortened tender behind the locomotive and couples it, including the air hose
and cocks. Saved consists restore their own tender, and multiplayer clients
receive the host's car. If the spawned tender does not finish the game's
setup (Shortened Tender packs before 1.0.2 lack a lights optimizer), it is
deleted and the log identifies the embedded bundle to check. The tender's front coupler is hidden, as on the native
S282, so it cannot be hooked by hand. While the arrangement is applied the
locomotive carries the game's `SteamTenderAutoCoupleMechanism`, which couples
any tender whose front comes within 2.5 m of the rear coupler, exactly as the
native steam locomotives do. Leaving the arrangement uncouples either short tender. The old S282 car always stays. The S060 car is removed only if nothing is coupled behind it.

The S060's own handbrake and its label are removed from the cab and the
handbrake is released on conversion; the tender's handbrake is used instead.

The player and item collision mesh now trims the stock LOD2 shell before
combining it with the cab, so the back wall no longer blocks the rear opening.
Walkable, item and camera-dampening primitives above the deck behind
Z −3.47 m are disabled or shortened to that plane.

## Open rear bay (7 December 2026)

James's second test still found an invisible wall at the cab rear, floating
cab-back fittings (roof-hatch ladder, shelf lip, roof-corner gussets) and
wanted the rear doorway pillars and doors gone. The cut now also removes
everything between Z −3.56 and −3.24 m above the deck up to the doorframe
tops at Y 3.28 m (pillars, grab handles, ladder, shelf lip), and below the
roof up to Y 3.74 m (|X| ≤ 1.0 m) / 3.6 m (|X| ≤ 1.21 m) for the gussets.
The door lintels and roof stay. The cab doors (`Interactables/Doors`, with
their collider and walkable boxes) are hidden.

Walkable, item and camera primitives above the deck that reach behind
Z −3.24 m (or −3.47 m for roof slabs above Y 3.4 m) are disabled, or
shortened if mostly forward. This includes ladder climbing triggers and the
full-width walkable box behind the cab (Y 0.79–2.06 m), which the earlier
"above Y 1.2 m" rule missed.

Until 7 December these removals did not run on a live car: the game moves the
`[walkable]`, `[items]` and `[camera dampening]` groups onto the car interior,
and the code looked only under `[colliders]`. It now follows them there. This
covers the rear ladders and the body, window and camera mesh colliders. Against the extracted native collider set:
82 disabled, 17 shortened, none left in the walkway from the deck to the
tender.

## Close coupling and low drawbar (7 December 2026)

James's third test found a gap of about 0.7 m between the frame end and the
tender, a jutting drawgear at buffer height, the tender's front buffer heads
and a stray air hose.

- The rear coupling datum (`[coupler rear]`) moves 0.68 m forward from the
  stock −4.57 m, with the chain, hose rig and rear buffer rigs, as the
  conventional bunker stretch does in the other direction. Inter-coupler
  distance and logic length follow; everything restores with the arrangement.
  The tender face (0.085 m ahead of its front coupler) then sits about 1 cm
  behind the frame end at −3.795 m. A tender already coupled by a save is
  uncoupled before the move and recoupled afterwards.
- The drawbar is lowered to 0.55–0.77 m above the rail and runs from below
  the frame end to a pin 0.30 m under the tender front, whose lowest centre
  edge is 0.915 m.
- The leftover buffer heads and air hose were the S060's own rear gear,
  not the tender's (its front coupler is removed by CCL and has none). The
  one-off `forceRenderingOff` hide did not hold: Dad's Toolbox's bogie
  presenter copies renderers and its copies follow `Renderer.enabled`, and
  the game instantiates hose ropes later under the reparented hose rig. A
  small `S060TenderRearGear` watcher now disables every renderer under
  `Buffer_RL`, `Buffer_RR`, `HookPlate_R`, the rear chain and the rear hose
  rig every 0.25 s, and restores them with the arrangement. The logical air
  connection remains.

## Verification

The Release runtime compiled with zero warnings and errors. The articulated functional suite passed 243 checks, including the tender arrangement's save round-trip and compatibility with saved wheel damage. Offline rays from the installed B99 geometry confirmed clearance at 35 sampled points per shell for exterior LOD0, LOD1, LOD2 and the readable cab. The sampled roof and deck surfaces and the rear pillar and grab-handle region were retained.

James owns in-game testing. The first checks are rear access and collision, coupling and braking on curves, siphoning water through the injector, shovelling coal, and save/reload with the tender coupled.

## Rear floor closure (7 December 2026)

The below-deck stubs of the rear door pillars and their cut handrails are cut
away. A chassis-painted slab (top 1.30 m, rear lip to 0.85 m) and a riser in
the cab floor paint close the see-through step behind the deck, with walkable
and item colliders. Checked by offline renders; appearance in game is for James.

## Buffer heads and drawbar height (7 December 2026)

- The rear buffer heads still showed in game: `TrainBufferController` moves
  them under its own anchors, outside `Buffer_RL`/`Buffer_RR`. The watcher now
  takes the heads from the rear controller.
- The drawbar assembly is raised 0.12 m (now 0.67–0.89 m), so the pin head
  reaches the tender underside at 0.915 m, measured on the ShortenedTender
  bundle. This replaces the heights given above.

## Rear roof edge (7 December 2026)

The stepped cuts that left notches under the rear roof are replaced by narrow
cuts below the ceiling, so the roof ends in one line at Z -3.47. The single
roof sheet behind the ceiling liner is closed with an end face, an underside
strip and two eave corner blocks. Appearance in game is for James.

## 8 December: side doorway blockers

The stock door leaf has a player box and a walkable box per side (X 1.20-1.23,
Y 1.62-2.40, Z -3.39 to -2.81). Hiding the door objects left a blocker in game;
door-shaped box colliders in either doorway are now disabled wherever parented,
rechecked with the rear-gear watcher and restored with the conversion. Where the
game had put them is not established. Needs James to walk out both sides.

## Roof corners and ceiling gaps (31 December 2026)

The interior is cut in its own space, because its live pose can differ from the
car's by a few millimetres and the roof cuts clear the ceiling by only 4 mm. The
door lintels no longer keep the pillar tops below them: those end at Y 3.357 m,
and the eave corner blocks reach in to X 1.222 m to close the ends. Checked
offline with `SixTwo/Test.RearStretch.ps1 -Audit Tender`; appearance in game is for James.
