# 0.4.5-indev integration and installation — 14 November 2026

Installed to `B:/SteamLibrary/steamapps/common/Derail Valley/Mods/RearrangedS060`.
All 17 payload files match the final package; 175 protected files (Settings.xml
and unrelated mod manifests) retain their pre-install hashes. No DV launch,
gameplay, audible acceptance or live multiplayer session was performed. James
owns those checks. No commit or push was made.

## Included inputs

- Latest 0.3.5-mp.1 work from `B:/GitHub repo/rearranged-s060-032-polish-20261113/source`,
  including optional multiplayer and the 0.3.4 native donor-visibility fix.
  The older canonical checkout was not mistaken for the current source.
- Existing 0.4.4 carry-forward, including the earlier 0.3.1–0.3.3 repairs.
- Fairlie duplicate lamp-LOD load fix and the corrected **front-left/rear-right**
  fireman-side external bunkers, facing the original chimney. Both use one finite
  coal store, paired native depletion stages, two shovel targets and refill areas.
  See [the corrected bunker evidence](fairlie/FAIRLIE-DIAGONAL-COAL-0.4.5.md).
- Dryope's shared Shay sound set, preserving its two-cylinder, four-beat cadence,
  existing gearing, native wheels and earlier geometry corrections.
- Saxon commit **2c1c383**, including its wheel/spring/stay clearance repairs.

## Multiplayer integration decisions

The proven optional S060 bridge is retained; native DV Multiplayer owns transport
and movement. Multiplayer is LoadAfter-only, not a required dependency. Its API
DLL is a build reference and is not shipped. The bridge targets API 1.1 from
DVMP 0.1.16.0-beta; live compatibility remains to be tested.

The 0.4 wire protocol is 3. ShortWheelbase uses wire ID 11, avoiding Fairlie 8,
Dryope 9 and XV HTV 10; saved arrangement identities are unchanged. The handshake
fingerprint includes both DLLs and all six asset bundles. Guests follow native
replicated phase/RPM/slip, including Dryope's two-turn gearing. XV HTV guests
retain native replicated boiler/vessel values rather than resizing or publishing
them. Host-approved Fairlie/XV conversions retain native track/bogie checks.

One independent code-review agent found a derailed late-join edge case. Pending
host state now waits without timing out while either the car or any bogie is
derailed, then resumes after rerailing. Regression cases cover Fairlie, Dryope
and XV HTV, including bogie-only derailment. The reviewer rechecked the correction
and reported no further actionable findings in the scoped integration review.

## Exact build and asset provenance

One integrated production build completed with **zero warnings and errors**.
No production change followed that build.

- Core SHA256: `B0E3482E12DF6610C0646497627E1FA692EFFC8F9555654B350D85FEA5E57C38`
- Bridge SHA256: `D1F9279F39FAD81DDA7ED1ECC3E6D0BFBCDF235F0B34DD97A97B14B69787CB1E`
- ZIP SHA256: `21153CF73B22278DAFB4A0B5F633C8788507ED1F70AB3FB9713F898F669846FE`
- Fairlie bundle SHA256: `180F8AF17A9F7F95F0B05C97D6E0C5157B70E20E67BDDB7A61CD8F1BB04C0631`

The five unchanged bundles reuse verified 0.4.4 package bytes. Fairlie reuses the
corrected 23-mesh export from `build/fairlie-diagonal-coal-20261114/candidate`.
Neither unchanged production assets nor the earlier isolated Fairlie DLL were
rebuilt or substituted for this integrated runtime.

`build/integration-0.4.5/runtime/build-receipt.json` records the build inputs and
binaries; `build/integration-0.4.5/validation.json` pins evidence and six asset
hashes. `merge-inputs.json` and `premerge` retain merge provenance and original
working files. Existing uncommitted authoring work was preserved.

## Bounded verification

| Check | Result | Evidence under build/ |
| --- | --- | --- |
| Managed multiplayer bridge/core/ports | 219 / 61 / 32 passed | integration-0.4.5/multiplayer |
| Actual native ECS, engines, group traction, guest authority and Dryope animation fixture | 203 passed | independent-slip-0.4.5-indev/native-20261114-210338-960 |
| Fairlie exact model and DVCC | 18,494 passed; 24 poses; zero contact cases | fairlie-0.4/model-20261114-210113 |
| Saxon exact model, native LMS and DVCC | 19,146 passed; 790 poses | xvhtv/offline-20261114-210302 |
| Production engine-bank / selection regression | 66,591 / 236 passed | integration-0.4.5/regression |
| Shay/Dryope native audio setup | 6,244 passed | shay/exhaust-20261114-210451 |
| Native donor visibility | 32 passed | release-0.3.4/donors-candidate-20261114-210650 |
| Actual UMM ZIP install/update/uninstall/legacy migration | 76 passed | nexus-0.4.5-indev-single/umm-proof-20261114-210944 |
| Six UMM-extracted bundles reopened in Unity | 51 passed | nexus-0.4.5-indev-single/combined-bundle-validation.json |
| Installer fixture: hashes, preservation and rejection gates | 24 passed | nexus-install-fixture-20261114-211012 |

Fixture corrections were limited to using the matching existing private Unity
player and selecting the rear group at `axlesPerGroup` for six-contact models.
An ad hoc shell guard read stale LASTEXITCODE after the successful audio script;
its actual JSON report passed. These were validation-harness issues; the final
production DLL did not change. Earlier detailed geometry evidence retains its
original export provenance and is not presented as a new authoring run.

The Fairlie 38 DVCC checks are included within its model total, not added again.
Managed tests use documented boundary doubles; native fixtures use synthetic
cars/tracks and intercepted world-force boundaries. They do not establish live
rail dynamics, network transport, complete game conversion or audible quality.

## Delivery and next checks

Package: `build/nexus-0.4.5-indev-single/RearrangedS060-0.4.5-indev-UMM.zip`.
Delivery copy: `../outputs/RearrangedS060-0.4.5-indev-UMM.zip` relative to the
v0.4-work root. Exact package and real-install receipts are in
`build/nexus-0.4.5-indev-single` (`nexus-package-receipt.json` and
`install-receipt-latest.json`). The package receipt describes the artifact at
creation; the install receipt is authoritative for the completed installation.

James: check Fairlie conversion/load, both bunkers' coal use/refill, Dryope's
sound and gear motion, Saxon wheel clearance/steering, and save/reload. For
multiplayer, use identical packages on both peers and follow the bundled
`MULTIPLAYER_TESTING.txt`, including permissions, late join and rerailing.
