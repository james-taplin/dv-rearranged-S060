Give the S060 a different wheel arrangement, from a small 0-4-0 to a double-ended Fairlie. Pick one with WHEEL REARRANGER on the comms radio or in Unity Mod Manager. It stays the same locomotive, with its cab, livery, damage and save.

This is a beta, so please back up your save. 0.9.0 replaces all earlier versions.

### New in 0.9.0

- **0-6-0 Tender** - open cab back and its own matching S060 Tender
- **0-6-0T Dryope** - small geared loco, Davenport style
- **0-6+6-0T Double Fairlie Compound** - double-ended, with a second boiler and double the water and coal
- **0-6-6-0T Saxon XV HTV** - big compound with two engine groups on rigid frames
- More coal in the longer bunkers on the 0-8-0 and 0-10-0
- A second cab gauge for low-pressure cylinder steam on the compounds
- Optional power boost for converted arrangements, off by default
- Optional support for ZCouplers and DV Multiplayer

### The unconventional ones

The Meyer, Fairlie and Saxon are compounds: high-pressure cylinders feed low-pressure ones, so the steam is used twice. The Meyer and Fairlie carry their engines on swivelling units, while the Saxon keeps both groups on rigid frames. The Franklin Dockside is a duplex, with two simple engines under one tank loco. The Shay and Dryope are geared, trading speed for low-speed pull.

### All arrangements

- 0-4-0T - stock-sized drivers
- 0-6-0T - stock
- 0-6-0T Short Wheelbase - 1.14 m drivers
- 0-6-0 Tender - stock drivers, 30,000 L water and 5,000 kg coal in the tender
- 0-6-2T - stock-sized drivers, trailing axle, 1,680 kg coal
- 0-8-0T - 1.14 m drivers, 1,800 kg coal
- 0-10-0T - 1.00 m drivers, 2,280 kg coal
- 0-4+4-0T Meyer Compound - 8,800 L water, 3,500 kg coal
- 0-4-4-0T Franklin Dockside - 1.00 m drivers, Franklin gear
- 0-6+6-0T Double Fairlie Compound - 9,000 L water, 2,400 kg coal
- 0-6-6-0T Saxon XV HTV - 8,500 L water, 5,500 kg coal
- Two-truck Shay - three cylinders, 4.3:1 gearing
- 0-6-0T Dryope - 2:1 gearing

### Features

- Pulling power, grip and weight to suit each arrangement
- Separate engine motion, wheelslip and sound for each powered unit on the articulated and duplex locos
- Working oil cups on the added axles, and cylinder cocks on the normal cab lever
- Optional random arrangements for newly spawned S060s

### Requirements

Derail Valley B99 and Unity Mod Manager 0.27.3 or newer, plus:

- [Loco Mesh Splitter](https://www.nexusmods.com/derailvalley/mods/867)
- [Custom Car Loader](https://www.nexusmods.com/derailvalley/mods/324) and its own requirements
- [DV Car Changer](https://github.com/WhistleWiz/dv-car-changer) **(new requirement)**

Rearranged S282 is not required.

### Installing and using

Close the game and drag `RearrangedS060-0.9.0-UMM.zip` into Unity Mod Manager.

To change arrangement, stop on plain track, close the regulator and uncouple the rear, including the air hose (both ends for the Saxon). Leave some clear track. Changing fills the coal and water; going back to a smaller layout keeps only what fits.

Refill at the usual S060 points. On the Fairlie, use the right-hand water hatch. The 0-6-0 Tender takes its coal at the tender.

### Known issues

- Realistic Firing by Acegi is not officially supported yet.
- Changing arrangement on a switch can put a powered unit on the wrong branch.
- After a derailment, the Meyer, Dockside, Fairlie and Saxon lose independent wheelslip. Rerail, save and reload to get it back.
- The Saxon's wheels can overlap its frames on the tightest curves.
- You can see through the Meyer's cab floor from below.
- Multiplayer has had little real-world testing. Everyone needs the same version.

### Reporting a problem

Tell me which arrangement you were using and what you did just before, sound problems included, and attach your Player.log from `%USERPROFILE%\AppData\LocalLow\Altfuture\Derail Valley`.

### Thanks

Meyer low-pressure sound tuning was informed by discorddraconequus's Verde compound, used with sincere thanks. Rearranged S060 is based on Rearranged S282 by SatiricRug (Peter Schinske).
