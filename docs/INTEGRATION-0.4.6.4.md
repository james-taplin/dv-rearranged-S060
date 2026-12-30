# 0.4.6.4-indev — 0.3.x fixes ported to 0.4 — 19 November 2026

James asked, via the 0.3.x session, for the 0.3.7-mp VR shader fix to be
ported to 0.4, together with "any other recent fixes not already merged with
0.4". The 0.3.x and 0.4 histories are separate, so every fix was compared
with 0.4 by content: each patch was applied forwards and in reverse, file by
file. **Staged only.** Not installed, pushed or published. Installed 0.4.6.3
is unchanged.

## What was ported, already present or skipped

| 0.3.x commit | Fix | 0.4 before | Result |
| --- | --- | --- | --- |
| `7cb1085` | VR single-pass stereo Standard shader | Missing | Ported and extended to all six 0.4 bundles |
| `5d81079` | Shay/Meyer pipe sweeps, 0-4-0 middle brakes removed | Missing | Ported (runtime clean; audits adapted) |
| `00b129e` (+`14d3981`/`2fdd080` packaging and docs) | Native heated brakes on short 0-6-0, 0-8-0 and 0-10-0 | Missing | Ported; 0.3.x release packaging skipped |
| `a5cc9f7` | Native conventional rods; guide oil cups seated on the slidebar | Missing | Ported (all runtime files clean) |
| `1ebdbb8` | Meyer slip sparks from visual wheel centres; physical rear anchor at the stock buffer offset | Missing | Ported |
| `f35266f` (0.3.5 hotfix) | Meyer rear buffer compression: move the whole native rig | **Missing** (not on the original list; `1ebdbb8` depends on it) | Ported on the Meyer path only |
| `006164e` exporters | Native smokebox door in QA fixtures | 0.4 had the audit check, not the exporter | Fixture exporters taken (test tooling only) |
| `cb437c6` | 0.3.7-mp version bump | — | Skipped |

Skipped on purpose: 0.3.x release packaging (`Package.Multiplayer.ps1`,
release notes), HANDOVER/README edits, the `meyer-articulation-validation.json`
report restructuring in `MeyerSmoothSteamAudit`, and the `Test.IndependentSlip.ps1`
and `tests/Nexus/NativeInstaller.ps1` changes (0.4 already had equivalents).

## Adaptations for 0.4

- **VR.** UnityPy found that all six 0.4 bundles carry their own Standard
  shader without `UNITY_SINGLE_PASS_STEREO`: Shay (10 materials), Meyer (14),
  Dockside (13), Dryope (2), Fairlie (1) and Meyer bodywork (2). They have no
  other shader types. XV HTV has no bundle. `S060StereoShaders.Apply` is
  hooked into the Shay, Dryope, Meyer-bodywork and Fairlie prefab loads and
  the articulated donor. The stereo bundle `BE6B565D…` is reused from 0.3.x
  and re-checked here. The multiplayer identity hashes it. Logger calls are
  null-safe, so an unavailable bundle falls back to the original shaders even
  outside UMM. Fixtures had exposed this; 0.3.x applied the same fix as `4e150fb`.
- **Brakes.** The `PositionBrakes` hook keeps 0.3.x's scope (rescaled and
  eight-coupled only). Fairlie and XV fit their own native brakes.
- **Rods and oil cups.** Native rod swaps are used only by 0-4-0/0-8-0/0-10-0
  coupling rods. Guide-cup fitting runs only on the conventional branch;
  XV, Dryope and Shay return earlier through their own seat paths.
- **Meyer buffers.** In `S060MeyerLights.BindBuffers`, the Meyer path now
  re-parents the complete native rig (0.3.5 hotfix). Fairlie's follow-coupler
  path, from the Fairlie builder, is unchanged. Restoration now restores every
  parent before rebuilding sibling order. `S060MeyerSupport` is Meyer-only.
- **Slip sparks.** The shared group-slip code now measures from the native
  visual wheel centre, so the correction also reaches Dockside, Fairlie and XV.
  The owner probe's Fairlie variant uses its own 0.712 m rolling radius.
- **Tests.** `Test.Runtime.ps1` now copies `MeyerLightsAudit.cs` (0.4 never
  had) and runs the 0-4-0 brake audit. The cleanup fixture's rod triangle has
  UVs, because the native rod rebuild requires them, as real rods have.

## Build

Zero warnings/errors.

| Artifact | SHA256 |
| --- | --- |
| Core | `4F8676A4C27EF14B638B066591410F4ABBC9EEEE5456FB485142CE3F673C0845` |
| Optional adapter | `1140687BC930B729AC5539955859CC50AB06D172C188A9DF3569E93E02B602A4` |
| `assets/Shared/s060_stereo_standard` | `BE6B565D1AD26E946EE7ACA65927FB344D1449760BD4E9EEBAD39B757C2FE9F5` |
| Staged ZIP (18 entries) | `4D9A0ADFBC6FC8F901006C37CD3577168B542E05EC6A8277400592AE375832A0` |

## Offline validation on this exact core

Passed:
- XV HTV 45,892 / 790 poses.
- Fairlie 37,593 / 24 poses, with zero contacts and 0.000006 m rear buffer error.
- Managed multiplayer: bridge 219, core 61, ports 32.
- Independent slip 323 (native ECS player).
- Transitions, Meyer compound 89, Meyer geometry 1,151.
- Conventional brakes 300.
- Conventional oil/rods 4,794 (stock/short 0-6-0, 0-4-0, 0-8-0, 0-10-0, 0-6-2).
- Articulated oil cups 1,774 / 75 poses.
- Native runtime audits: 0-4-0 brakes 22, Dockside sleeves, Meyer rear
  coupling 280 (coupled buffer error 0.000065 m), inward body/phase, exhaust,
  exhaust failure, pipes, refill, cocks, cleanup 145, collision, contacts,
  quartering, Shay effects.

Not passing, with reasons:
- `meyer-inward-pipes` fails identically on the unchanged 0.4.6.3 core. The
  editor fixture loads Meyer bodywork through Car Changer without a mod path
  (pre-existing).
- `conventional` passes its new rod, brake and 0-8-0/0-10-0 checks, then stops
  at the same Car Changer type load. The 0.4.6.3 core fails it earlier, on the
  new native-rod check, as expected.
- `tests/Transactions` was already broken at `941838f`, with 32 compile errors
  from missing XV/Fairlie/Dryope stubs. It is unchanged here, apart from one
  stub line added by the brake port.

QA fixtures were stale (25 October). They were regenerated with
`Prepare.QA.ps1 -Force`, using the current exporters; the previous set is in
`build/qa-backup-20261119-before-regeneration`. Three Shay wheel fixture files
were copied from 0.3.x's local QA folder. They are local-only and never packaged.

Receipts: `build/integration-0.4.6.4/package-receipt.json`,
`validation-steps*.txt` and `runtime-audits-final.txt`.

VR in a headset, gameplay and live multiplayer are James's to test.

## Installation — 19 November 2026

James then asked to install 0.4.6.4-indev for testing. Derail Valley was
closed. The installed 0.4.6.3-indev folder was first copied, with its hashes
verified, to `build/integration-0.4.6.4/installed-backup-0.4.6.3-indev`.
That copy has 94 files, including one UMM runtime cache
(`RearrangedS060.dll.39040.cache`), which was removed after the backup.
All 18 payload files match the receipt, including the new
`assets/Shared/s060_stereo_standard`. `Settings.xml`, the 75 diagnostics files
and 176 other mod manifests are unchanged.
Receipt: `build/integration-0.4.6.4/install-receipt.json`.

No DV launch or gameplay check was performed. James owns VR, gameplay and
live multiplayer testing. Player.log should show
"S060 VR shaders: N bundle materials now use the single-pass stereo Standard shader."
