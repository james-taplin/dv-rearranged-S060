# Codex brief: fork the short tender as the S060's own, on the S060 atlas

Written 18 December 2026 for James. Read `AGENTS.md`, `docs/S060-TENDER.md`
and `../TenderVariants/PROVENANCE.md` first.

## Goal

The S060's 0-6-0 Tender arrangement borrows the S282 mod's short tender
(`RearrangedS282_ShortenedTender`). Make an S060-owned tender with the same
shape and behaviour, its UVs laid out on the **S060 body atlas**, so that it
wears the S060's paint and follows the S060's theme the way the S282 mod's
tenders follow the S282. This is a texture and identity fork, not a redesign.

## Where to work

- Make a new worktree, `B:\GitHub repo\rearranged-s060\development-0.4-tender`,
  on a new branch `codex/s060-tender-fork` cut from `0.4.0-release`. Other
  sessions use the `development-0.4` checkout: do not edit, switch or commit there.
- The S282 repo (`B:\GitHub repo\rearranged-s282-multiplayer`) is **read-only**
  reference. Do not change its code, branches or tender packs.
- Local commits only. Do not push, publish, install into the game, launch the
  game, or merge to `0.4.0-release`. James tests in game.
- Do not commit game textures, extracted meshes, game DLLs or generated
  bundles. Commit tools, source, docs and tests.

## What is there now (checked 18 December 2026)

**Geometry and pack**
- Our copy in `../TenderVariants` is the 1.0.5 source (S282 `9ef7b7bd`). Start
  from 1.0.7 instead, S282 commit `858ea11d`: it adds the native shovel
  triggers (`8ea24f6b`) and desktop coal pickup (`858ea11d`), plus
  `check_shovel.py`. Installed 1.0.7 `ccl_bundle` SHA-256 starts `73302ef51baf`.
- `Extended/prepare.py --shortened` extracts and shortens the native S282B
  tender; `Extended/ExtendedTenderBuild.cs` builds the CCL pack (Unity
  2019.4.40f1, CCL Car Creator 3.1.9, built-in renderer, linear colour).
- Working Unity projects to copy from (never build in them) are under
  `rearranged-s282-multiplayer/build/*/unity`, for example `3.2.2/unity`. The
  builder refuses to run if the tender's asset folders already exist.

**Why the paint is wrong**
- The bundle ships placeholders, and CCL's `MaterialGrabberRenderer` swaps in
  native materials by name at import (`NativeMaterials` and `DrawNative` in
  the builder). The tank, hatch and fittings ask for `LocoS282B_Body`
  (id 389), the running gear for `bogie2` (398).
- The tank keeps the stock S282B UVs. They only make sense on
  `LocoS282B_Body_01d`.
- The S060 body uses one material, **`LocoS060Green_Body`** (note: not
  `LocoS060_Body`), whose main texture is `LocoS060_Body_01d` (2048 px). The two
  atlases share no layout, so changing the material name alone will scramble
  the tender. **The UVs must be remapped.**
- CCL 3.1.x already knows the names `LocoS060Green_Body`, `LocoS060_Interior`
  and `LocoS060_TenderWater` (`CCL.Types.dll`), so the same grabber works.

**Paint following**
- S282's `RearrangedS282/TenderPaint.cs` does the matching. It only acts when
  the locomotive is the canonical `LocoS282A` (`S282Target.IsCanonical`), so it
  never runs for an S060, and the S060 mod has no tender paint code at all.
- Skin Manager's radio also repaints a coupled tender, but only for game cars
  it counts as `IsMUSteamLocomotive`, and only if the skin supports the
  tender's livery.
- James reports that the tender "tries to copy the texture of the loco". The
  mechanism for that on an S060 is **not established**. Find it or say it was
  not found; do not assume.

## What to build

### 1. Identity
- New stable livery ID **`RearrangedS060_ShortTender`**, display name
  `S060 Tender`, version 1.0.0. New generated-asset and bundle names, so it can
  be installed beside the S282 tenders without clashing.
- Keep the sources in a new `TenderVariants/S060/` folder. Record the source
  commit, what changed and the credits in `PROVENANCE.md`. Leave the imported
  S282 copies alone.
- Keep unchanged: the 2.01 m shortening, 3.90 m wheelbase, 0.45 m wheel radius,
  22 t, 30,000 L water, 5,000 kg coal, coupler positions, colliders,
  handbrake, brake release, hatch, coal stages, lamp and shovel triggers.

### 2. UV remap to the S060 atlas
- Remap every LOD of the tank shell, the water hatch, and any other tender part
  using `LocoS282B_Body`, then have them ask for `LocoS060Green_Body`.
- Map by kind of surface, following the S060's own look:

| Tender part | Take from the S060 atlas |
|---|---|
| Tank sides and rear sheet | The green riveted side-tank panels (`s060_tank_l/r`) |
| Tank top and deck | What the S060's own tank tops use |
| Coal space inside | Dark bunker or plain dark steel |
| Frame, steps, ladder, handrails, buffer stems | Dark frame and fitting areas |
| Buffer beam | The red beam, only if the S060's own rear beam is red |

- Find the regions from the native S060 meshes' real UVs (which triangles of
  the tank, bunker, frame and beam use which area), not by eye from the image.
- Known safe spots already used by this mod: flat dark paint at UV
  (.6868, .8948); frame-side strip U .792-.806, V .676-.791
  (`S060TenderConversion.AddRearFloor`).
- Split vertices at UV seams. Keep texel density close to the S060's side
  tanks and even across a panel. Keep grain and rivet rows the right way round.
  Never sample across a neighbouring region or the lamp, wheel or number areas;
  leave padding for mipmaps.
- Recalculate tangents after the remap: the S060 material has a normal map.
- Only UVs, seams and tangents may change. Vertex positions and triangle
  surfaces must match the 1.0.7 tender.
- `bogie2` on the wheels and suspension, `Coal`, `headlights` and the native
  accessories can stay. Use `LocoS060_TenderWater` for the water only if it
  looks right on that mesh; otherwise keep the current material.

### 3. Paint that follows the S060
- Add `S060TenderPaint.cs` to the S060 mod, modelled on S282's `TenderPaint.cs`.
  When the new tender is behind an S060, give it the S060's current exterior
  theme. Update on coupling, on either vehicle's repaint and after loading.
- Build the tender's `TrainCarPaint` sets with `LocoS060Green_Body` as the
  original material, so that the game's own themes (DVRT, Primer, Museum
  and so on) substitute correctly. Read the original from the native S060's
  own `TrainCarPaint` sets if possible.
- With Skin Manager, the atlas is now shared, so the S060 skin's own textures
  apply directly: add a skin entry for the tender's livery holding the
  `LocoS060` skin's textures. Keep Skin Manager optional (reflection, as S282
  does). S282's name-pairing code is not needed.
- Act only on an S060 with our tender. Never touch S282 locomotives or the S282
  tenders. Guard against repaint loops. A failure logs once and leaves the
  tender usable.

### 4. Use it in the mod
- `S060TenderConversion` spawns the new ID. The ID is currently declared twice
  (`S060TenderConversion.cs:14`, `S060TenderFuel.cs:25`): make it one constant.
- Saved games may already have an S060 coupled to the old S282 short tender.
  The fuel link and the detach code must accept **both** IDs. Only new spawns
  use the new one. Do not convert or delete existing tenders.
- Check other places that depend on the ID: multiplayer sync, HUD coal and
  water, and `MissingSetup` and its "Install S282 Shortened Tender" messages.
- Ship the tender **inside the S060 mod** at `assets/Tender/ccl_bundle`. The
  mod already does this with `assets/Meyer` and `assets/Dockside`: CCL scans
  each mod's folder for `ccl_bundle`, and CCL is already a requirement. Confirm
  that both the host and client path work. Add it to the package scripts.

## Checks before you commit

1. **Geometry unchanged:** positions and surfaces match the 1.0.7 tender, LOD
   by LOD.
2. **UVs:** all within 0-1, no triangle crossing into a neighbouring region, no
   accidental zero-area UVs, texel density reported against the S060 side tank.
3. **Bundle:** ID, version, material names requested, axles, capacities,
   couplers, lamp, and `check_shovel.py` against the native tender.
4. **Renders:** left, right, rear and top, with the native S060 beside it in the
   same light, in the default green, DVRT and Primer themes. Look at them and
   fix what looks wrong.
5. **Code:** `Build.Runtime.ps1`, `Build.Multiplayer.ps1`, the functional suite
   (258 checks on 18 December) and the Transactions suite (47). Add tests for
   the two accepted IDs and for which car pairs get painted.
6. State plainly anything you could not check without the game.

## Hand back

Commit on `codex/s060-tender-fork` in sensible steps, honestly labelled as
checkpoints. Update `docs/S060-TENDER.md` and add a `docs/HANDOVER.md` entry with:
- the final commit and where the built bundle is, with its SHA-256;
- where the render images are;
- which atlas region each part uses;
- what you found about the current paint copying;
- what was and was not verified, and what James should look at in game.

Another session will review, merge, package and install it when James says so.
