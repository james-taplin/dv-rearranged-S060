# 0.4.6.6-indev — 0-6-2 bunker 20% longer — 27 November 2026

James asked for the 0-6-2 bunker builder's work to be installed as soon as
possible. Merged `refs/heads/codex/bunker-062-20261127` (`f08d891c`) as
`16c6c93f`, onto installed 0.4.6.5 (native valve-gear finish and VR shader fix).
There were two conflicts, both resolved:
- `S060SteamPipes.cs`: the same editor guard on both sides; kept ours.
- `docs/HANDOVER.md`: kept both entries.

Details are in `SixTwo/HANDOVER.md`. The bunker is 1.2× native, about 0.142 m
further back. The native body, LOD and interior meshes are fitted, and the
rear beam equipment and coupler datum move together. Coal stages and the
refill area fit the new length. Coal is 1.2× the native container:
**1,440 kg** (native is 1,200 kg, not the 2,200 kg first assumed).

The new `S060XvHtvBunker.Attach` overload made the XV audit's reflection
lookup ambiguous. The audit now selects the one-argument overload
(`XvHtv/XvHtvNativeAudit.cs`); runtime behaviour is unchanged.

Core `C4262CA2C63E5A2A80EC803268793BC55CF26091D808B3DBF8A183AA102C0207`,
zero warnings. Offline results on this exact core, all passing:
- 0-6-2 bunker 3,345;
- managed multiplayer;
- native audits: cleanup, Meyer rear coupling, 0-4-0 brakes, quartering;
- Fairlie 37,593;
- XV HTV 45,892 / 790 poses;
- conventional oil/rods 4,794 (includes the 0-6-2);
- conventional brakes 300.

Staged ZIP `CBB491D3E9E009420B5479DBF6970CE97EEBA600290F0CB612F636CA451BC7E5`.

**Installed 27 November at James's request** over 0.4.6.5-indev, which was
backed up with verified hashes to
`build/integration-0.4.6.6/installed-backup-0.4.6.5-indev`. All 18 payload
files are verified. Settings, diagnostics and other mods are unchanged.
No game launch; James owns the in-game checks.
