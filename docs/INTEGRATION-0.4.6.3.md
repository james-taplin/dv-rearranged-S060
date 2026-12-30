# 0.4.6.3-indev — Saxon XV HTV and Fairlie in-game fixes — 18 November 2026

James tested installed 0.4.6.2-indev and had two separate builder sessions fix
the Saxon XV HTV and the Fairlie, each committing on its own branch from
`1ef590d`. He then asked to merge all the latest commits, build and install 0.4.6.3.

## Merge

- `refs/heads/codex/xvhtv-fix-20261117` at `e1e6a3d` (`c003bd9`, `e558289`,
  `e1e6a3d`), merged as `e1996f8`. Changes `S060XvHtv*.cs` and the XV audits.
  Details: `XvHtv/HANDOVER.md`.
- `refs/heads/codex/fairlie-fix-20261117` at `69035e5`, merged as `e486f25`.
  Changes the Fairlie sources and audits, plus one line in the shared
  `S060MeyerLights.cs` (Fairlie follow-coupler path only). Details:
  `docs/FAIRLIE-INGAME-FIXES-20261117.md`.

The branches touch no common files; both merges were clean. Versions in
`Info.json`, the core and adapter projects now read **0.4.6.3-indev**.

## Build and validation

Both builds report zero warnings/errors (`Build.Runtime.ps1`, `Build.Multiplayer.ps1`).

| Artifact | SHA256 |
| --- | --- |
| Core | `EB7871B04F44EE83492252216BF5A21DD6409FF1B903AAA51C075103441CC282` |
| Optional adapter | `5960224BC206C85D8B3539A5E4589D9E164BA7F3FCDE8A5292119B361C7B15DD` |
| Fairlie bundle (rebuilt by the Fairlie builder with `Build.CarChanger.ps1`) | `7BDBF5E0070058BF988EA83790FED868F82B78E269E86E480A0CDE100BC0CE19` |
| Staged ZIP | `9A6FFD36A63A1FB1690B4A5034022BFE8E08FFD1FE83CCB9452AFC9DB3540040` |

Fresh offline results on this exact merged core:

- XV HTV: **45,892 checks / 790 poses**, plus engine and selection checks
  (`build/xvhtv/offline-20261118-095518`). The lower count compared with
  0.4.6.2 (51,046) is expected. The Saxon builder removed scaled-hatch and
  window checks that no longer apply to the repaired design, and added new
  repair audits.
- Fairlie: **37,593 checks / 24 poses**. There are zero contacts and no
  regressions. Maximum rear-buffer error is 0.000006 m
  (`build/fairlie-0.4/model-20261118-095627`). The audit ran against the
  rebuilt bundle.

## Package and installation

The package keeps 0.4.6.2's 17-file layout. The two DLLs, `Info.json`,
`README.md`, `CHANGELOG.txt` and the Fairlie bundle change. The other five
bundles are byte-identical. The ZIP was reopened and every entry verified.
Script and receipt: `build/integration-0.4.6.3/stage-package.py` and
`build/integration-0.4.6.3/package-receipt.json`.

Installation was done with Derail Valley closed. The installed 0.4.6.2-indev
folder (94 files) was first copied with its hashes verified to
`build/integration-0.4.6.3/installed-backup-0.4.6.2-indev`. That copy includes
one UMM runtime cache, `RearrangedS060.dll.51197.cache`, left by James's test
session. The cache was removed after the backup, as the earlier installer does.
All 17 payload files match the receipt. `Settings.xml`, the 75 diagnostics
files and 176 other mod manifests are unchanged.
Receipt: `build/integration-0.4.6.3/install-receipt.json`.

No DV launch, push or publication. None of the fixes have been checked in game
yet; James owns gameplay and live multiplayer testing.
