# 0.4.4 — 0.3.2 merge and Meyer DVCC conversion

James requested the current 0.3.2 fixes in 0.4.4 on 13 November 2026.
Version remains 0.4.4. This revision is staged separately from the previous
0.4.4 crank-clearance package; no installation or game testing is authorized.

The authoritative source is
`B:/GitHub repo/rearranged-s060-032-polish-20261113/source`.
Its final DLL matches the installed 0.3.2 DLL, SHA-256
`13B4278E275096B1741818734F7E2EAB481B1781FAD48E16F5BBBB6AD49B3777`.
The canonical checkout's older 0.3.1 handover is not the latest source.

Merged changes:

- Meyer pinned drawgear: 675 mm rigid eye-to-eye link, front sliding shank,
  retained pins and rear fork at the native leading crossmember. The running
  plate, lips, bearers and all three collider layers end at Z=-4.38 m.
- Restored smooth upper exhaust return, as accepted in 0.3.2. The earlier
  0.3.1 plate bridge and low exhaust route are superseded, not retained as
  compatibility requirements. The rear-chain anchor repair remains.
- Tender paint uses the measured clean native atlas patch, without the
  duplicated foothold/handle decals. Export preserves these UVs exactly;
  the old second UV projection is no longer used.
- Shay resolves original finish slots before activation, clears inherited
  atlas maps, restores overwritten custom finishes and preserves native wheels.
- Displaced fixed valve-gear castings are retired reversibly for resized
  conventional drivers and Dockside. Stock geometry restores exactly.

All ten original Meyer bodywork, rear-frame and drawgear meshes are exported
into the existing Meyer DVCC bundle. The runtime uses the existing ChangeObject
visual lease; it creates no second radio entry, AppliedChange or saved identity.
The rear frame and rear fork remain under `Rear unit visuals` within that lease.
The drawgear motion owner copies native bogie position/rotation to this group
before seating the rigid link. This preserves DVCC material/explosion/cleanup
coverage of the moving pieces. Native bogie physics and colliders are retained.
The former procedural bodywork builder is retained only as the offline exporter.

The restored exhaust uses the existing articulated pipe implementation. No
new pipe controller or simulation joint was introduced. Dryope and Fairlie
geometry, arrangement IDs, gearing and traction tuning remain intact.

Build/export workflow:

1. `Build.Runtime.ps1` and wait for completion.
2. `Dryope/Build.Assets.ps1` (hidden Unity; no DV).
3. `Dryope/Test.Integration.ps1`, `Dryope/Test.Model.ps1`,
   `Dryope/Test.Merge032.ps1`, `Dryope/Test.Performance.ps1`.
4. `Dryope/Stage.ps1` defaults to revision `032-merge`, preserving the previous
   `build/nexus-0.4.4-single` package.
5. Native UMM scratch proof accepts `-PackageRoot` for the revision directory.

The latest private native-preview fixture includes the actual separate
smokebox-door hierarchy. This repairs preview coverage; no production door
replacement is needed. Existing exact-geometry checks are adapted for the
DVCC-owned rear group rather than forcing production ownership to fit the old
procedural fixture. Geometry, clean UVs, drawbar pin seating, bogie following,
native repaint/explosion/recovery, cleanup, collider bounds and preserved
arrangement behavior are the bounded offline acceptance checks.

Gameplay remains awaiting James: inspect the Meyer open gap/drawgear and upper
return on curves, repaint/reload it, and confirm Shay finish restoration and
conventional/Dockside fixed-gear cleanup. Offline evidence does not establish
gameplay or sustained drawbar/boiler performance.

Validation provenance for this revision:

- Runtime: `B5AA669A2B0FE06C2A1C02DB6928C6152A33632F39F55E42F3A569D15FB42E6B`;
  one build, zero warnings/errors.
- Export: `build/dryope-0.4/authoring-20261113-222846`, 54,440 assertions.
  Meyer bundle: `18170F4752277B666D12829BFE0672AE84D48F95FAB8253B942FB4CE645164E1`.
  Dryope bundle: `848CB6D193CB19ED26F980D1B8EA3A0AF60EFDB1E881DBA91D7067F6623E9DC0`.
- Integration: `build/dryope-0.4/integration-20261113-223012`: DVCC 149,
  rear chain 96, Meyer pipe/frame/drawgear 8,938 and Fairlie 15,325 assertions.
  All 27 articulated poses passed; 7,317 frame/drawgear triangle comparisons,
  maximum pin seating error below 0.0001 mm and 45.73 mm front shank travel.
  The clean tender UV and actual native smokebox-door preview checks passed.
- Shay/conventional: `build/dryope-0.4/merge032-20261113-223609`, 3,062 checks.
  The first run used the older conventional hierarchy without the door and
  failed at fixture construction. Only its input path was corrected to the
  matching 0.3.2 conventional export; production was not changed or rebuilt.
- Engine/save reference remains 149.29 kN at 5 km/h under the stated warm,
  16-bar-absolute, dry/sanded conditions; 2,485 native engine and 221
  selection/save checks passed. This does not prove sustained boiler output.
- `build/dryope-0.4/merge032-source-receipt.json` records exact source matches
  for DriverScale, FixedValveGear, Shay and MeyerExhaustPipe. Conversion retains
  0.4 selection additions; bodywork adapts 0.3.2 geometry to the existing DVCC lease.

Final Dryope validation: `build/dryope-0.4/model-20261113-223722`,
6,395 assertions across 130 phases; zero tested contacts. The existing crank
clearance regression remains included. No production rebuild followed the
fixture-only corrections.

Staged package: `build/nexus-0.4.4-032-merge-single/RearrangedS060-0.4.4-Dryope-staged.zip`.
Native UMM scratch install/reinstall/remove/legacy-migration proof:
`build/nexus-0.4.4-032-merge-single/umm-proof-20261113-224054`, 66 assertions.
The package has fourteen files, one mod identity, and no bundled dependency DLLs.
The installed 0.3.2 runtime remains untouched. The prior 0.4.4 ZIP remains under
`build/nexus-0.4.4-single`; it does not include this merge.

ZIP SHA-256: 1223941233A96063EF84EDA5BBBF422D461D0EA331D63C4FB5BEE70E1C8CC588.

