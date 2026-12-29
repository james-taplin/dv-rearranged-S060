# S060 power matrix

> **Superseded in part, 9 December 2026 (later):** the compound stage now uses
> native admission (see "Compound admission fix" at the end). The pull tables,
> start-adhesion table and findings 1-2 below predate it; the CSVs in
> `power-matrix/2026-12-09/` are the post-fix run.


> **Stores and weights, 29 December 2026:** the 0-8-0 and 0-10-0 now carry coal
> in proportion to their bunkers (1,800 and 2,280 kg), so they work at 50.6 and
> 51.1 t. The Fairlie row now includes its doubled stores: 81.6 t, against
> 81.8 t in the 23 December trace. Pull is unchanged.

Run 9 December 2026 on `0.4.0-release` (S282 merge ledger item C2). First run after
`05a5f2e0`; grip revised the same day to each arrangement's working mass, after the
Meyer and Fairlie were given their added weight. This is a read-only diagnostic. It changes no runtime code and is not
shipped.

Rerun it with `.\Test.PowerMatrix.ps1`. Output goes to `build/power-matrix/`,
with provenance. The CSVs from this run are kept in
[power-matrix/2026-12-09](power-matrix/2026-12-09).

## Method

- **Inputs:** the installed stock S060 engine is extracted from
  `LocoS060/[sim]/steamEngine` (2 × 420 × 610 mm, 200 L chest, 2 kg/s,
  cutoff 0.05–0.90). Every arrangement then runs through the production
  `S060EngineBank` and the unmodified B99 engines (`tests/Articulated`,
  `--matrix` mode), with each arrangement's production driver radius, driven
  axles and adhesive share.
- **Fixed conditions:**
  - 16 bar abs and 200 °C supply, regulator fully open, cocks shut;
  - 5, 15, 30, 50 and 70 km/h;
  - reverser 1.0, 0.5 and 0.25 (cutoff 0.90, 0.475 and 0.26);
  - 6,000 warm-up ticks, then the mean of 3,000 ticks.
- **Grip:** the native kernel's dry grip, 0.26 × driver share × working mass ×
  g; sand ×1.25. The adhesion factor is adhesive weight ÷ pull; a factor of
  about 4 or more was the normal design rule.
- **Working mass:** the stock S060's 50 t datum (41 t dry plus supplies), plus
  whatever the runtime adds to dry mass and stores. The matrix reads these from
  source and fails if they drift.
- **Checks:**
  - the matrix's stock rows must equal the existing native traction envelope
    at 5, 15 and 30 km/h;
  - three production radii it copies are checked against source;
  - 585,100 checks pass.

**Not modelled:** the boiler (it is an infinite 16 bar supply), trains,
gradients, ECS slip, and driver technique. The
results show what each engine can deliver, not sustained haulage.

## Pull in kN (multiple of stock at the same point)

Full gear, reverser 1.0:

| Arrangement | 5 | 15 | 30 | 50 | 70 km/h | Steam at 30 (kg/s) | Chest at 30 (bar g) |
|---|---|---|---|---|---|---|---|
| Stock 0-6-0, 0-6-0 Tender, 0-4-0, 0-6-2 | 75 | 67 | 36 | 18 | 11 | 2.00 | 7.2 |
| Short 0-6-0, 0-8-0 | 92 (1.23) | 80 (1.19) | 34 (0.95) | 17 (0.90) | 9 (0.83) | 2.00 | 5.5 |
| 0-10-0 | 104 (1.39) | 78 (1.16) | 33 (0.91) | 15 (0.83) | 8 (0.71) | 2.00 | 4.7 |
| Meyer, Fairlie | 170 (2.27) | 135 (2.01) | 60 (1.65) | 30 (1.61) | 17 (1.53) | 2.00 | 5.9 |
| Saxon XV HTV | 226 (3.02) | 126 (1.88) | 51 (1.40) | 14 (0.75) | 9 (0.84) | 1.80 | 3.5 |
| Dockside | 110 (1.47) | 79 (1.18) | 33 (0.92) | 15 (0.83) | 8 (0.71) | 2.00 | 4.5 |
| Dryope | 149 (2.00) | 84 (1.26) | 34 (0.93) | 14 (0.76) | 6 (0.50) | 2.50 | 3.4 |
| Shay | 138 (1.85) | 58 (0.86) | 20 (0.56) | 6 (0.34) | 0 | 1.60 | 2.2 |

Mid gear, reverser 0.5:

| Arrangement | 5 | 15 | 30 | 50 | 70 km/h | Steam at 30 | Chest at 30 |
|---|---|---|---|---|---|---|---|
| Stock family | 73 | 70 | 65 | 36 | 23 | 1.90 | 13.7 |
| Short 0-6-0, 0-8-0 | 91 (1.25) | 85 (1.22) | 65 (1.00) | 34 (0.93) | 21 (0.90) | 1.90 | 13.9 |
| 0-10-0 | 103 (1.42) | 96 (1.37) | 63 (0.97) | 32 (0.89) | 20 (0.84) | 1.90 | 14.0 |
| Meyer, Fairlie | 103 (1.42) | 101 (1.45) | 78 (1.20) | 40 (1.11) | 24 (1.04) | 2.00 | 12.2 |
| Saxon XV HTV | 140 (1.92) | 130 (1.87) | 64 (0.99) | 29 (0.79) | 15 (0.64) | 1.80 | 7.9 |
| Dockside | 107 (1.47) | 100 (1.43) | 63 (0.97) | 32 (0.89) | 20 (0.83) | 1.90 | 14.1 |
| Dryope | 154 (2.12) | 139 (2.00) | 67 (1.03) | 32 (0.89) | 18 (0.77) | 2.37 | 14.1 |
| Shay | 135 (1.85) | 100 (1.44) | 41 (0.63) | 18 (0.50) | 9 (0.37) | 1.60 | 4.6 |

Short cutoff, reverser 0.25:

| Arrangement | 5 | 15 | 30 | 50 | 70 km/h | Steam at 30 | Chest at 30 |
|---|---|---|---|---|---|---|---|
| Stock family | 44 | 44 | 38 | 19 | 11 | 1.05 | 14.5 |
| Meyer, Fairlie | 48 (1.07) | 50 (1.14) | 48 (1.29) | 42 (2.21) | 25 (2.28) | 1.33 | 14.9 |
| Saxon XV HTV | 63 (1.41) | 60 (1.37) | 59 (1.57) | 28 (1.46) | 20 (1.78) | 1.72 | 14.6 |

The full grid, including the conventional and geared rows at short cutoff, is
in the CSV.

## Working mass, grip and adhesion at the start (5 km/h, full gear)

| Arrangement | Working mass | Dry grip | Start pull | Adhesion factor |
|---|---|---|---|---|
| Stock 0-6-0, Tender | 50.0 t | 127.5 kN | 75 kN | 6.6 |
| 0-4-0 (0.76 share) | 50.0 t | 96.9 kN | 75 kN | 5.0 |
| 0-6-2 (0.75 share, coal 1.4×) | 50.5 t | 96.5 kN | 75 kN | 5.0 |
| Short 0-6-0, 0-8-0 | 50.0 t | 127.5 kN | 92 kN | 5.3 |
| 0-10-0 | 50.0 t | 127.5 kN | 104 kN | 4.7 |
| Meyer | 74.1 t | 188.9 kN | 170 kN | 4.3 |
| Fairlie | 75.9 t | 193.6 kN | 170 kN | 4.4 |
| Saxon XV HTV | 96.0 t | 244.7 kN | 226 kN | 4.2 |
| Dockside | 50.0 t | 127.5 kN | 110 kN | 4.5 |
| Dryope | 50.0 t | 127.5 kN | 149 kN | 3.3 |
| Shay | 50.0 t | 127.5 kN | 138 kN | 3.5 |

- **Meyer, 74.1 t:** 50 t + 17.46 t added dry mass (fourth wheelset and rods,
  second engine unit, two bogie frames, 4.8 m more frame, new tanks and
  hopper) + 4.3 t more water + 2.3 t more coal.
- **Fairlie, 75.9 t:** 50 t + 14 t rear machinery and body + 11.9 t second
  boiler (8.3 t steel and 3.6 t water, sized from the stock S060 boiler).
- **Saxon, 96.0 t:** its existing 75.05 t dry plus 8.5 t water, 5.5 t coal and
  6.9 t boiler contents.

With these masses every arrangement's starting pull is within the normal
design range, except the geared Dryope and Shay. Those are on the edge, as
geared engines built to pull hard at low speed often were, and they will slip
on a full-gear start without sand.

## Cross-check of the compound model

The compound rows come from S060's own `MeyerCompoundCycle`, not a native
engine. Following S282's approach, the cycle is run as **one simple stage with
the native stock S060 cylinders, chest and flow**, exhausting to atmosphere,
and compared with the native stock engine at the same point:

| km/h | Reverser | Native kN (kg/s) | Raw cycle kN | Production stage kN (kg/s) | Stage / native |
|---|---|---|---|---|---|
| 5 | 1.00 | 74.7 (0.56) | 112.5 | 112.7 (0.69) | 1.51 |
| 5 | 0.50 | 72.8 (0.34) | 87.7 | 90.0 (0.37) | 1.24 |
| 5 | 0.25 | 44.4 (0.20) | 58.4 | 48.2 (0.20) | 1.09 |
| 15 | 1.00 | 67.1 (1.67) | 108.2 | 108.4 (2.00) | 1.62 |
| 15 | 0.50 | 69.5 (1.01) | 87.7 | 90.0 (1.09) | 1.30 |
| 30 | 1.00 | 36.4 (2.00) | 50.4 | 50.5 (2.00) | 1.39 |
| 30 | 0.50 | 65.2 (1.90) | 79.5 | 81.6 (2.00) | 1.25 |
| 30 | 0.25 | 37.5 (1.05) | 58.4 | 50.7 (1.21) | 1.35 |
| 50 | 0.25 | 18.8 (1.05) | 57.9 | 50.2 (2.00) | 2.67 |

"Production stage" is the real `MeyerNativeStage` in the production bank,
whose torque comes from native piston mechanics at the cycle's chest pressure.
With **identical cylinders** it gives **1.09–1.62× the native engine's pull**,
and 2.7× at speed on short cutoff, where it also uses about twice the steam.

**Likely cause:** native `ReciprocatingSteamEngine` takes its admission
pressure from the steam the chest shares with the cylinder at each admission
(chest mass × cylinder volume / (cylinder + chest volume)), which falls below
chest pressure. The compound stage passes the full chest-minus-back pressure
to the native torque. Its steam use per stroke (chest density × swept volume
× cutoff) also differs from native `steamMassPerChuff`. This is a hypothesis
from reading the native source; confirm it before changing anything.

## Findings

1. **Starting pull is now right for the weight; power at speed is not.** With
   their real working masses, the Meyer, Fairlie and Saxon start within normal
   adhesion. Power at speed is set by steam, not weight. There the Meyer and
   Fairlie still show 1.5–1.65× stock from the same 2 kg/s, and the
   cross-check shows about 1.1–1.6× of that arises even with stock cylinders
   and no compounding. The 9 December HP intake fix (`a2e655d5`) was correct
   against the native fill law, but it let more steam into a stage that
   already over-converts steam to pull, so the compounds are now stronger than
   before. This also bears on the original report: chest pressure should now
   behave, but expect noticeably strong compounds in game.
2. **The Saxon XV HTV fades at speed.** Its HP flow ceiling is 1.8 kg/s and its
   chests are small (70/160 L). In full gear the HP chest falls to 3.5 bar g at
   30 km/h, and it drops below stock from about 40 km/h (0.75× at 50 km/h).
   On short cutoff it stays strong, which is the right way to drive it.
3. **The Dryope draws up to 2.5 kg/s.** That is 25% above the stock engine's
   2 kg/s ceiling, from the same stock boiler. The boiler is not modelled
   here, so whether it can sustain this is untested.
4. **Conventional arrangements behave as designed:** smaller drivers trade
   speed for starting pull on the same steam, and the 0-4-0, 0-6-2 and Tender
   match stock power with different grip. The Shay is geared and is
   effectively done by 50 km/h.

## Suggested next steps (not done)

- **Compound stage:** make the compound stage use native admission pressure
  and per-chuff steam use, then rerun the matrix. The target is the production
  stage matching native within a few per cent on the single-stage
  cross-check. That makes compound gains come only from compounding. It
  changes driving feel, so it needs James's go-ahead and an in-game drive.
- **Boost flow (C3):** after that, choose the boost's flow figure from the
  rerun matrix.
- **Dryope and Saxon:** decide whether 2.5 kg/s on the Dryope, and the Saxon's
  1.8 kg/s ceiling and small chests, are intended.
- **Boiler:** add a sustained-steaming estimate from the native boiler and
  firebox definitions, to check what the 2 kg/s and 2.5 kg/s draws cost in
  firing.

## Admission probe: why the compound stage over-pulls (9 December 2026)

`tests/Articulated/AdmissionProbe.cs` runs the real `MeyerNativeStage` as one
simple stage with stock cylinders and changes only the admission pressure it
hands the native torque mechanics. Results:
`power-matrix/2026-12-09/power-matrix.admission-probe.csv`.

- **Main cause, confirmed: no chest sharing.** The stage drives the pistons at
  full chest pressure. Native `SimulateValveFlow` shares chest steam with the
  cut-off volume, so admission is 72% (full gear) to 90% (short cutoff) of
  chest. Applying that alone brings work per kg of steam from 1.08–1.40× native
  to 0.86–1.04×.
- **Second cause, confirmed: too much steam per stroke.** The remaining excess
  matches the stage taking more steam than native (1.2× in full gear at low
  speed; 1.9× at 50 km/h, 25% reverser, where native's valve-flow cap of
  throttleMaxFlow for the time the valve is open limits it to 1.05 kg/s).
- **Not a cause:** the enthalpy cap on work never binds (delivered/requested 0.95–1.0).
- Capping the admission pressure without also capping the steam overshoots
  (0.64× work per kg at 50 km/h, 25%), so both must change together.

The probe was retired once the fix below made it redundant (it would apply
the correction twice); its results remain in the CSV.

## Compound admission fix (9 December 2026)

`MeyerCompoundCycle.Expand` now follows native `SimulateValveFlow`:

- Steam per stroke is the cut-off volume's share of the chest, capped by the
  valve's flow for the time it is open; four strokes per revolution.
- Admission pressure is that steam's pressure in the cut-off volume, from
  native SteamTables. The chest vessel's ideal gas runs near gamma x boiler
  temperature after filling, where 1 kg gives ~1.5x native pressure; using it
  left flow-limited speeds ~1.4x over.
- A stationary crank sees full chest pressure, as native.
- Receiver to LP chest now uses the same flat native fill law as boiler to HP.
- Saxon chests resized to the stock S060's proportion (2.37x one cylinder):
  HP 70 -> 225 L, LP 160 -> 540 L. The old estimates were smaller than one
  cylinder's full-gear fill and halved admission under the native law.

**Single-stage cross-check** (stock cylinders, no compounding): steam now
equals native in every row; pull is within 5% except full gear at 15-50 km/h,
1.16-1.17x. Native's chest sags between its discrete chuffs in full gear; this
continuous model does not. That residual remains.

**Arrangements, 5 km/h full gear:** Meyer and Fairlie 99.8 kN (was 170;
1.34x stock), Saxon 147 kN (was 226; 1.97x stock, adhesion factor 6.4).

**New problem, not fixed:** at speed on short cutoff the compounds are now
weaker than stock from the same steam: at 50 km/h, 25% reverser the Meyer is
0.67x and the Saxon 0.42x. HP and LP share one cutoff, so the receiver backs
up and HP does little work. Real compounds gave LP a longer cutoff than HP.
The Saxon also fades in full gear at speed (1.8 kg/s HP flow, small drivers).

## LP cutoff (9 December 2026)

James approved giving LP a longer cutoff. `MeyerCompoundCycle.LpCutoff`:
LP cutoff = max(HP cutoff, HP/LP swept-volume ratio), within maxCutoff. So
LP's cut-off volume never falls below HP's swept volume and can take HP's
exhaust near HP release pressure. Fixed LP cutoff: Meyer 0.50, Saxon 0.42;
full gear stays full gear on both. The LP stage's native valve events and
expansion use the same cutoff.

| Pull vs stock, same point | Before | After |
|---|---|---|
| Meyer 30 km/h, 25% | 0.91 | 1.04 |
| Meyer 50 km/h, 25% | 0.67 | 0.80 |
| Meyer 50 km/h, 50% | 0.98 | 0.98 |
| Saxon 30 km/h, 25% | 0.55 | 0.62 |
| Saxon 50 km/h, 25% | 0.42 | 0.61 |

Receiver pressure on short cutoff at speed now falls to about 1-2 bar g, so
HP no longer backs up. The remaining shortfall at 50 km/h on short cutoff
comes from elsewhere, probably the drop as HP releases into the receiver plus
the native valve-flow cap. It is not yet isolated. The Saxon also fades from
its 1.8 kg/s HP flow and small drivers.

## Short-cutoff weakness traced (9 December 2026)

`tests/Articulated/CompoundLossProbe.cs` (runs with the matrix) instruments
each compound stage against the native stock engine at the weak points.
Output: `power-matrix/2026-12-09/compound-loss-probe.txt`. Findings and fixes:

1. **LP fed steam below saturation.** The ideal-gas receiver fell to about
   99 C at 2 bar (saturation 120 C). LP reads that as intake temperature, so
   its native condensation ratio dropped below 1, where native mean pressure
   subtracts work. LP did 0.6 kNm from 1.05 kg/s. Fixed: the receiver
   temperature handed to LP is floored at native SteamTables saturation.
   Meyer 50 km/h, 25%: 0.80 -> 0.86x stock.
2. **HP valve flow under-sized for the cylinders.** Native caps each
   stroke's steam at throttleMaxFlow for the time the valve is open; stock
   is 2 kg/s for 84.5 L. The Saxon HP had 1.8 kg/s for 95.8 L on small
   drivers (admission 4.5 bar where stock gets 7.2), and the Meyer's
   longer-stroke HP had 2 kg/s for 92.9 L. Fixed in stock proportion: Meyer
   HP 2.2, Saxon HP 2.27 kg/s. LP flows stay (they are also the blast
   capacity, so changing them would weaken the draught; tested, no pull effect).
3. **LP cutoff rule is not the lever.** Volume ratio x0.7 was worse and x1.4
   gained at most 6%; the x1.0 rule stays.

Result, pull vs stock:

| Point | Meyer | Saxon |
|---|---|---|
| 30 km/h, 25% | 1.36 | 1.15 |
| 50 km/h, 25% | 1.07 | 0.85 |
| 50 km/h, 50% | 1.15 | 1.08 |
| 70 km/h, 25% | 0.92 | 0.82 |
| 70 km/h, 50% | 1.04 | 0.66 |

Both now draw up to their scaled HP flow (2.2 / 2.27 kg/s) where steam
limits. The Saxon still fades above about 50 km/h: its 0.567 m drivers turn
1.26x faster than stock at the same speed, so each stroke has less valve
time. That follows the native valve law for small drivers.
