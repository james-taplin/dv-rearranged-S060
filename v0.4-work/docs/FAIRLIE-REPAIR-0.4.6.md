# Fairlie 0.4.6 repair candidate — 16 November 2026

Staged only. James owns Derail Valley testing and installation is separately
authorised. No DV launch/profile/gameplay, installation, commit or push occurred.
Installed metadata read before and after remains **0.3.6-mp**. Work was confined
to the separate 0.4 development line.

Complete candidate: `build/fairlie-repair-20261115/RearrangedS060-0.4.6-indev-Fairlie-repair-staged.zip`.
The seventeen-file UMM payload is also in that directory's `package/RearrangedS060`.
The ZIP was reopened and every entry hashed. The five other arrangement bundles
match the verified complete 0.4.5 payload byte for byte. Private native fixture
art and dependency DLLs are excluded.

## Repairs

- Both units use complete native S060 cylinders/chests, three-eye coupling rods,
  main rods, crossheads, piston rods, guides, fittings, six calipers and complete
  curved brake shoes. Axle pitch and rod length were measured rather than scaled.
- Short admission feeds follow actual connected native boiler wall sections and
  chest sockets, seated throughout the sampled articulation sweep. Long external
  receiver/exhaust trunks and decorative tee/ball pieces are removed as requested.
  Those routes remain in the unchanged simulation.
- James identified green on the short pipe behind the front plate. The generated
  reducer/collar's metric UVs crossed the native atlas green tank/cab islands.
  Only those generated pipe UVs now fit within the proven Meyer dark-steel island,
  with recalculated tangents. Native neck UVs, bend, plate and bodywork bundle were
  left unchanged. The revised close render shows the green band removed.
- Original native doors, movable window frame/glass, interior/water fittings and
  controllers are retained outright. The former replacement path assigned the
  exterior Body material to nonglass interior surfaces.
- Rear body copies now join matching native near/far LOD levels. Normal native
  material-slot arrays survive refresh, with distinct damage/recovery checks.
- Both bunker openings cut the actual split tank as well as the combined shell.
  Original cab-end bumper/subframe/equalizer pieces are retired; opposed outer
  ends use the native S060 front pilot and low supports.
- Stepped exterior firebox cover closes side sightlines, preserving the firedoor.
  Cylinder relief clips owned per-car fixed meshes against expanded measured
  swept **AABB** bounds, not an exact cylinder-surface boolean. Subsequent actual
  triangle contact checks pass.
- Mirroring the native front about cab centre −2.4 m puts the rear coupler at
  **−9.37 m**, replacing −9.02 m. Native rear stems/heads/supports use the related
  −4.8 m relocation. Only Fairlie skips the legacy Meyer stem-flange correction.

Engine simulation, arrangement identity, single finite coal supply and external
front-left/rear-right fireman bunker placement are unchanged.

## Exact validation

Final core SHA256:
`DD5F725F9AAF78B65AC4B2C82609187C296A0022DAD633A7E2B3372725791F3E`.
Adapter SHA256:
`7E357A966DD1CA0B364731400686E678796856B8578E0A3B03D245A6F9CA7ACF`.
Both compiled with zero warnings/errors. The adapter's public boundary was
unchanged by the later core-only pipe UV correction.

Final `build/fairlie-0.4/model-20261116-000745` passes **37,042** checks,
including **43** actual DVCC presentation/lifecycle checks, 24 articulation poses,
zero sampled body/gear and wheel/frame contacts, and no visual sample failures.
Donor mesh/LOD restoration and all four reducers/collars' UV bounds/tangents pass.
Native end, rear, side, bunker and pipe close renders accompany the report.

Managed fixtures pass 219 bridge, 61 core and 32 native port-adapter checks in
`build/fairlie-repair-20261115/multiplayer-final`; no live peers were tested.

Original-only **21-mesh** fixed bundle SHA256:
`CE7A1F7689BC288B9B716FBED5ED8F7CFDC955CDFFCB787CDA058F99489CE1B6`.
Export/reopen evidence `build/fairlie-0.4/car-changer-authoring-20261115-235630`
pins pre-pipe-UV core `9382A034...`. Fixed authoring source is identical in the
final core; its latest edit only remaps runtime-generated pipe meshes. Retain
this provenance rather than rebuilding unchanged assets. The final model pass
reopens this exact bundle with the final core.

Actual LMS body-construction benchmark, 4,413,527 input/source vertices:

| Fixture | Time | Gen0 collections |
| --- | ---: | ---: |
| 0.4.5 baseline | 3339.13 ms | 381 |
| Final 0.4.6 | 711.68 ms | 111 |

Lazy referenced-vertex transformation and untouched-triangle fast paths reduce
measured body-construction cost about 79%. This is offline conversion work,
**not** verified live FPS or proof every reported spike is solved. Per-thread
allocated bytes were unavailable (recorded −1).

## Baseline lessons and remaining checks

The old combined-body/single-material fixture passed 18,494 checks while missing
reported defects. Its replacement uses actual installed LMS SplitMesh near/far
parts (both roots active under native LOD ownership), distinct cab/body/glass
materials, actual native gear and exact exported coupling geometry. The revised
baseline exposed the old replacement of native water fittings. A Unity fake-null
fixture error was corrected before relying on it. Native donor UV2 absence and
zero RGB vertex colors were checked; they do not establish the black-patch cause.

An integrated repair build/export was followed by a correction after concrete
native-geometry failures (tank lid, obsolete cab-end parts and low end support
clearance), passing 37,026 checks. James's later pipe-color request justified a
core-only mapping rebuild and final 37,042-check pass, without another bundle
export. No fleet audit or game-control workflow was added.

The requested implementation helper supplied native gear; the independent
reviewer checked reasoning, material/LOD ownership, pipe fits and final evidence.
See `build/fairlie-repair-20261115/review/final-review.md`, `validation.json`
and `package-receipt.json` for review and exact source/package/evidence hashes.

James's game checks: inside door/window appearance after streaming/opening;
both ends' cylinder/short-feed fit and dark finish; rear boiler/tank rendering;
side firebox leakage; rods/guides/brakes/end gear on curves; conversion spike
and normal driving. Gameplay/live multiplayer acceptance remains outstanding.
Offline coupling fixture materials and coal shading are simplified; previews do
not exercise the full streamed cab shaders, rail dynamics or loaded interaction.
