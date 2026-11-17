# Combined Fairlie/XV HTV staging with finished XV — 17 November 2026

James asked to rebuild the current 0.4 HEAD, re-run the XV HTV and Fairlie
offline checks, and stage one combined package. The earlier staged
**0.4.6.1-indev** ZIP (core `532D7366…`, 16 Nov 00:17) predates XV commit
`2a0152e` (level boiler, finished pipework, native inner brakes), so no staged
package contained both. That earlier core also fails `2a0152e`'s added
unchanged-height regression (see `XvHtv/HANDOVER.md`).

Source: branch `codex/consolidated-04-checkpoint-20261115`, HEAD `137c9ab`,
plus a version-only bump to **0.4.6.2-indev** in `Info.json`, the core project
and the optional multiplayer adapter project.

## Build

`Build.Runtime.ps1` and `Build.Multiplayer.ps1`: both zero warnings/errors.

| Artifact | SHA256 |
| --- | --- |
| Core `RearrangedS060.dll` | `E84DD93F15318D7A8AA9F9523B72F2EB6497F59366F46E364BEAB046069A9444` |
| Optional adapter `RearrangedS060.Multiplayer.dll` | `579DBBA7A4729ADC2D8821391290F7C3B9516EAB98924BE0CF44F3443FD99CBB` |
| Complete staged ZIP | `4163484B530878E1FED00A8FBAD03A847AE46622A33564EBFA2A825BFBA981A9` |

All **122 runtime C# sources** are byte-identical to the compiled inputs of the
validated XV finish build (`build/xvhtv/finish-20261116`, core `59CC186B…`).
Compared with 0.4.6.1, only the ten `S060XvHtv*.cs` files differ. The two cores
differ only by those sources and the version stamp.

## Fresh offline validation on this exact core

- XV HTV native/DVCC: **51,046 checks / 790 poses** passed, plus the native
  engine envelope and selection/save checks —
  `build/xvhtv/offline-20261117-115302`.
- Fairlie model/DVCC: **37,042 checks / 24 poses**, zero triangle and bogie-frame
  contacts, no visual issues — `build/fairlie-0.4/model-20261117-115358`.

Retained, not re-run (sources unchanged): XV automatic-motion player
(138 checks / five frames, `XvHtv/VALIDATION.json`) and managed
bridge/core/port tests from `build/fairlie-repair-20261115/multiplayer-final`.
Those use managed doubles and do not certify live peers.

## Package

`build/integration-0.4.6.2/RearrangedS060-0.4.6.2-indev-Fairlie-XVHTV-staged.zip`,
seventeen entries; the payload is also at `build/integration-0.4.6.2/package/RearrangedS060`.
The 0.4.6.1 package was verified against its receipt before reuse. Only
`Info.json`, both DLLs, `README.md` and `CHANGELOG.txt` changed; all six shipped
bundles are byte-identical. The archive was reopened and every entry verified.
Script and receipt: `build/integration-0.4.6.2/stage-package.py`,
`build/integration-0.4.6.2/package-receipt.json`.

**Staged only.** No installation, DV launch, push or publication. The installed
mod reads **0.3.7-mp** (moved on by separate 0.3.x work; untouched here).
James owns gameplay and live multiplayer acceptance: XV boiler level, pipework,
inner brakes and hot-brake glow, and the Fairlie checks listed in its handover.

## Installation — 17 November 2026

James then asked to install 0.4.6.2-indev for testing. Derail Valley was closed.
The installed **0.3.7-mp** folder (89 files) was first copied, hash-verified, to
`build/integration-0.4.6.2/installed-backup-0.3.7-mp`. All 17 payload files
were then copied to `Mods/RearrangedS060` and each matches the package receipt.
`Settings.xml` and all 71 diagnostics files keep their pre-install hashes;
no other files were added, and no other mod's manifest changed. No runtime
cache files were present. Receipt: `build/integration-0.4.6.2/install-receipt.json`.

This replaces the 0.3.7-mp install from separate 0.3.x work; to return to it,
copy the backup folder's files back over `Mods/RearrangedS060` with the game
closed. No DV launch or gameplay check was performed; James owns that testing.
