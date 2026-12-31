# Rearranged S060 0.9.0 (beta)

Give Derail Valley's S060 a different wheel arrangement, from a small 0-4-0 to a
Double Fairlie. Pick one with WHEEL REARRANGER on the comms radio or in Unity Mod
Manager. It stays the same locomotive, with its cab, livery and save.

This is a beta. Please keep a backup of your save.

## Arrangements

| Arrangement | Notes |
|---|---|
| 0-6-0 | Stock locomotive, 1.42 m drivers |
| 0-4-0 | Stock-sized drivers |
| 0-6-0 Short Wheelbase | 1.14 m drivers |
| 0-8-0 | 1.14 m drivers, longer bunker, 1,800 kg coal |
| 0-10-0 Tank | 1.00 m drivers, longest bunker, 2,280 kg coal |
| 0-6-2 | Trailing axle, longer bunker, 1,680 kg coal |
| 0-6-0 Tender | Stock drive with its own S060 Tender |
| 0-4+4-0T Meyer Compound | Two swivelling powered units, 8,800 L water, 3,500 kg coal |
| 0-4-4-0T Franklin Dockside | Two simple-expansion units under one tank engine |
| Two-truck Shay | Three-cylinder geared engine |
| 0-6-0T Dryope | Geared |
| 0-6+6-0T Double Fairlie Compound | Two powered units, second boiler, double water and coal |
| 0-6-6-0T Saxon XV HTV | Compound with two engine groups on rigid frames |

Converting fills the coal and water. Going back to a smaller layout keeps only
what fits.

Refill at the usual S060 coal and water points. On the Fairlie, use the
right-hand water hatch; the front bunker covers the left one. The 0-6-0 Tender
takes coal at its tender.

## Requirements

- Derail Valley B99 and Unity Mod Manager 0.27.3 or newer
- [Loco Mesh Splitter](https://www.nexusmods.com/derailvalley/mods/867)
- [Custom Car Loader](https://www.nexusmods.com/derailvalley/mods/324) and its own requirements
- DV Car Changer

DV Multiplayer and ZCouplers are optional. Rearranged S282 is not required.

## Installing

Close the game and drag `RearrangedS060-0.9.0-UMM.zip` into Unity Mod Manager.
See INSTALL.txt when upgrading from an early test version.

## Changing arrangement

Stop, close the regulator, and uncouple the rear (both ends for the Saxon),
including the air hoses. Leave clear track where the engine will get longer.

## Known issues

- After a derailment, engines with two independently driven groups (Meyer,
  Dockside, Fairlie, Saxon) go back to the game's shared wheelslip. Save and
  reload after rerailing to get independent slip back.
- Change arrangement on plain track, not on a switch. The powered units can
  otherwise be placed on the wrong branch.
- On the tightest curves the Saxon's wheels can overlap its rigid frames.
- Brake parts that would not fit a layout are hidden.
- Multiplayer support is optional and has had little real-world testing.
  Everyone needs the same version.

## Reporting a problem

Say which arrangement you used and what you did just before it, and attach
`%USERPROFILE%\AppData\LocalLow\Altfuture\Derail Valley\Player.log`. The mod's
own `diagnostics\recent` folder helps with driving and wheelslip problems.

## Source and credits

See CREDITS.md and LICENSE. In the source repository, BUILDING.md covers
building and docs/ holds the design notes; docs/history/ is older material.
