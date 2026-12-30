# 0.4.4-indev — merge from the released 0.3.3

14 November 2026. James explicitly requested merging the new 0.3.3 changes,
rebuilding, and installing as **0.4.4-indev**. This supersedes the earlier
staging-only restriction. James still owns DV gameplay/listening acceptance.

The authoritative release source remains
`B:/GitHub repo/rearranged-s060-032-polish-20261113/source`; its directory name
is historical. Its released and initially installed 0.3.3 DLL has SHA-256
`58021510E7E4C5529E6A3C3B4FB7762A752E5F4D8CA5FA16784F5BBC06437699`.
The canonical checkout still advertises 0.3.1 and is not the merge input.
Read the source's `docs/RELEASE-0.3.3.md`, `INTEGRATION-0.3.3.md` and
`GEARED-POLISH-0.3.2.md` for its exact release and authoring provenance.

The local checkout already contains commits a008bee (Shay exhaust) and 5c12c1d
(0-4-0 reservoirs). They are retained once, along with all 0.4 Fairlie/Dryope
selection, save, oiling, physics and DVCC additions.

Newly merged runtime changes:

- Circular Shay pipe elbows and stays seated outside the native information board.
- Dockside removes only the unused native return-crank islands and restores
  the exact original wheel meshes when removed.
- Meyer rear return descends at X=1.47/Z=-3.80 through the two native step
  brackets. The flexible connection turns upward into the fixed downpipe.
  This supersedes the older descent behind the bunker. The DVCC pinned
  drawgear and open plate gap remain unchanged.
- The final 0.3.3 0-4-0 cleanup repair: DriverScale retires fixed gear after
  cylinder fitting, then restores mesh owners in reverse order. The added
  reservoir owner controls only its generated equipment.

Reused exact release bundles:

- Shay: `73F7BEBE896DF06C5F5BBE13BB920E4B2A68AEF9485ADADB27896A63F8E6A7CE`.
  Includes the 60 original six-phase exhaust/loop clips and retained running gear.
- Dockside: `1CFEBAC631EF1A1CD85F3674116767D76846D58C228DB9027FD3E3FCC7890819`.
  Restores the original Franklin gearbox/shaft geometry; all 17 original meshes
  have the prior 0.3.3 exact-source comparison and motion evidence.
- Meyer donor remains `6EDE55EE728FFE366302DA1EA4CF0DCB56F5485CC36C70462553F0659875E351`.

The already verified 0.4.4 Meyer DVCC, Fairlie and Dryope bundles are preserved
byte-for-byte. Their unchanged authoring sources and historical evidence are
recorded in `build/dryope-0.4/asset-reuse-current.json`. They were not rebuilt
just to refresh report provenance. The new runtime is tested against those
actual bundles. The original 54,440 authoring assertions retain their original
13 November runtime provenance; they are not claimed as a new export.

One runtime build completed with zero warnings/errors. SHA-256:
`0A618425046D8EC4A039769375CE91E5A3C1AC63A44D03E8F4127B2E588C5853`.
Info.json and assembly informational version are 0.4.4-indev; mod identity,
requirements and arrangement IDs remain unchanged.

Current workflow uses Build.Runtime, Dryope/Prepare.Merge033, the bounded
Integration, Merge032 (conventional/Shay), Merge033 (audio/040/Franklin), Model
and Performance checks, then Dryope/Stage. Native UMM extraction and
Dryope/Test.Package033 reopen the extracted bundles. Install.Nexus accepts
the revision's explicit PackageRoot and the indev version suffix. Its existing
closed-game, exact-payload and settings-preservation checks remain in force.

Remaining James-owned checks: listen to Shay under power/coasting; inspect
Meyer step brackets and drawgear on curves; inspect Franklin motion; change
into and out of scaled 0-4-0; confirm retained Dryope and Fairlie behavior.
Offline fixtures cannot establish audible quality or gameplay acceptance.

Validation on this exact DLL:

- DVCC lifecycle: 149 checks; rear chain: 96, retained from the completed
  runs in `build/dryope-0.4/integration-20261114-080750`.
- Meyer pipe/frame: 8,886 checks over 27 poses; Fairlie: 15,325, under
  `build/dryope-0.4/integration-20261114-081442`. Floor margin is 57.71 mm;
  all permitted step contacts and forbidden contacts passed. The first Meyer
  sweep reached its five-minute timeout without a failed assertion. Only that
  unfinished sweep was rerun with progress recording and a ten-minute bound.
- Shay audio: 6,073 current-DLL checks, including the 36-check Dryope branch,
  under `build/integration-0.3.3/presentation-20261114-082638/shay-audio`.
- 0-4-0 restoration: 30 current-DLL checks at stock/minimum/maximum scales;
  Franklin: 802 current-DLL checks, 33 phases per unit and four gearboxes,
  under `build/integration-0.3.3/presentation-20261114-083330`.
- The initial 0-4-0 full sweep also reached its five-minute bound. The existing
  focused presentation/restoration mode was then used for the changed cleanup
  behavior. The released 0.3.3 full 2,118-check wheel/rod sweep is retained with
  its original DLL hash and report hash in `merge033-current.json`. FourCoupled,
  CouplingRods, DriverScale and the shared Builder match the release source
  after CRLF normalization. Do not report that historical sweep as a new
  0.4.4-indev full contact test.
- Conventional/Shay geometry, finish recovery and fixed-gear restoration:
  3,065 current-DLL checks in `build/dryope-0.4/merge032-20261114-083404`.
- Native engine reference: 2,485 checks plus 221 selection/save checks.
  Dryope remains approximately 149.29 kN at 5 km/h under the documented warm,
  16-bar-absolute, full regulator/cutoff, dry/sanded reference conditions.

The time-limit and fixture-mode adjustments did not change production or
trigger another build. `build/merge-0.3.3/source-merge-receipt.json` records
the matching source files and the preserved 0.4-specific behavior.

Final packaging and installation completed 14 November 2026, 08:46 UTC:

- Dryope: 6,395 checks, 130 linkage phases, zero sampled contacts, including
  wheel/brake, tooth-mesh and crank-clearance sweeps, under
  `build/dryope-0.4/model-20261114-083702`. This is current-DLL evidence.
- Actual native UMM ZIP install/update/uninstall/migration: 70 checks,
  including preservation of the `0.4.4-indev` version label.
- Unity reopened all six UMM-extracted bundles: 51 checks passed.
- Existing scoped installer fixture: 22 checks passed, including running-game
  and tampered-payload rejection, settings preservation and repeat install.
- Installed to `B:/SteamLibrary/steamapps/common/Derail Valley/Mods/RearrangedS060`
  using `Install.Nexus.ps1`, with the game closed. All 15 payload files were
  hash-verified again after installation. Existing Settings.xml and protected
  unrelated mod metadata retained their original hashes. No game was launched.

Package and installation evidence is under
`build/nexus-0.4.4-indev-033-merge-single`; `install-receipt-latest.json` records
the actual installation. The package receipt intentionally records its earlier
staging state; the separate install receipt supersedes it for installation status.
The delivery ZIP is also copied to `../outputs/RearrangedS060-0.4.4-indev-UMM.zip`.
ZIP SHA-256: `9FBB1CCA627FB9EA7FA7FED85EECED4D2581C89EA40C492576C36BDC123A6E57`.

Build and offline validation are complete with the historical 0-4-0 geometry
provenance limitation above. Gameplay/listening acceptance remains with James.
