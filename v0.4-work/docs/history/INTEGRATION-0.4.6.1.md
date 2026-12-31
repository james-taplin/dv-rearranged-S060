# Combined Fairlie/XV HTV staging — 16 November 2026

James requested `a5a8762` in a staged **0.4.6.1-indev** package.
`git merge --no-edit a5a8762` returned **Already up to date**: the requested
commit `a5a8762294cce972c75f16c0f54b0da34ecabd84` is already an ancestor of
current HEAD `e7e74a9022c00a7345d2bed4feeef0163ba17641`. No new merge/cherry-pick
or commit was necessary. Its XV repair was already compiled into the staged
0.4.6 Fairlie core. The version-only rebuild and explicit package provenance
fulfil the requested combined staging without overwriting either repair.

All twelve XV production files changed by that commit are present unchanged.
The fifteen complete XV production files match `XvHtv/VALIDATION.json` hashes.
Only Plant/Support differ from the original commit, retaining later multiplayer
authority/remote-apply guards from the integration baseline.

`Info.json`, core and optional adapter projects now identify **0.4.6.1-indev**.
Both DLL assembly/file versions are **0.4.6.1**. Core and adapter each compiled
with zero warnings/errors. All **121 runtime C# files** are byte-identical to
the validated 0.4.6 core; all **six bundles** are byte-identical to that package.
No fixed asset export or unrelated runtime edits were needed.

Complete staged archive:
`build/integration-0.4.6.1/RearrangedS060-0.4.6.1-indev-Fairlie-XVHTV-staged.zip`.
The seventeen-file payload is also at `build/integration-0.4.6.1/package/RearrangedS060`.
Every prior package file was verified before overlay; the new archive was reopened
and every entry verified against its staged SHA256. No settings, dependency DLLs
or private native fixture art were introduced.

| Artifact | SHA256 |
| --- | --- |
| Core | `532D7366EC86A5AA6B1EA45E15074EAFF06068109D6B69DB48B317CE09456844` |
| Optional adapter | `7819A5D010417F236D16637C1E2B68BD9E871A75D462CA0F0ECEC5BC262370E6` |
| Complete staged ZIP | `8AC1011C8E1BD79F201D4F68544DACBA13B7E57625ABECCFC7653D3A7CBB8FFA` |

Fresh existing XV HTV native/DVCC offline validation against this exact core
passes **41,408 checks / 790 poses** at `build/xvhtv/offline-20261116-001556`.
It covers repaired native bodywork/skin, water hatches, coal stages, buffers,
servicing presentation, steering/linkage geometry and retained multiplayer guards.
Unchanged engine/selection checks were not repeated.

Retained evidence has its original runtime provenance, not the new core hash:

- Fairlie: **37,042 checks**, including **43 DVCC checks**, 24 poses and zero
  sampled contacts in `build/fairlie-0.4/model-20261116-000745`, core `DD5F725F...`.
  All 121 production C# sources are identical in the new version-only build.
- XV automatic motion: **138 checks / five native Unity update frames**, core
  `5C03A34D...`, pinned in `XvHtv/VALIDATION.json`. All fifteen XV sources match.
- Managed bridge/core/ports: **219 / 61 / 32** in
  `build/fairlie-repair-20261115/multiplayer-final`. Their source is unchanged;
  these use managed doubles and do not certify live peers.
- Original-only Fairlie 21-mesh bundle: `CE7A1F76...`, with its retained
  export/reopen provenance documented in [Fairlie repair](fairlie/FAIRLIE-REPAIR-0.4.6.md).

The requested implementation helper verified commit/source inclusion; the
independent reviewer checked integration scope, package and evidence provenance.
Exact hashes and review: `build/integration-0.4.6.1/package-receipt.json` and
`build/integration-0.4.6.1/review.md`.

**Staged only.** No installation, DV launch/profile/gameplay, Git commit or push.
Installed metadata still matches the task baseline **0.3.6-mp**. James owns
gameplay/live multiplayer acceptance, including the earlier Fairlie checks in
its handover and XV behavior after streaming/curves/servicing.
