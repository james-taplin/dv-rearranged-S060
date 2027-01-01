"""Draws the TE / FoA graph from te-foa.csv: SVG plus a 4K PNG. Run from any folder."""
import csv
from pathlib import Path
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Patch
here = Path(__file__).parent
LABELS = [("Stock 0-6-0", "Stock\n0-6-0"), ("0-4-0", "0-4-0"), ("Short 0-6-0", "0-6-0\nshort\nwheelbase"),
    ("0-6-0 Tender", "0-6-0\nTender"), ("0-6-2", "0-6-2"), ("0-8-0", "0-8-0"), ("0-10-0", "0-10-0"),
    ("Meyer 0-4+4-0T", "Meyer\n0-4+4-0T"), ("Fairlie 0-6+6-0T", "Double\nFairlie\n0-6+6-0T"), ("Saxon XV HTV", "Saxon\nXV HTV\n0-6-6-0T"),
    ("Dockside 0-4-4-0T", "Franklin\nDockside\n0-4-4-0T"), ("Shay", "Shay\ngeared\ntwo-truck"), ("Dryope geared", "Dryope\ngeared\n0-6-0T")]
rows = {r["arrangement"]: r for r in csv.DictReader(open(here / "te-foa.csv", encoding="utf-8"))}
assert set(rows) == {k for k, _ in LABELS}, "every arrangement is drawn once"
te = [float(rows[k]["tractiveEffortKN"]) for k, _ in LABELS]; foa = [float(rows[k]["factorOfAdhesion"]) for k, _ in LABELS]
dte = [round(v - te[0], 1) + 0.0 for v in te]; dfoa = [round(v - foa[0], 2) + 0.0 for v in foa]
BLUE, RED, INK, GREY = "#205A99", "#BE202B", "#111111", "#555555"
plt.rcParams.update({"font.family": ["Arial", "DejaVu Sans"], "svg.fonttype": "path"})
fig = plt.figure(figsize=(19.2, 9.0), dpi=200, facecolor="white")
ax = fig.add_axes([.062, .235, .876, .565]); ax2 = ax.twinx()
TOP, SCALE = 100, 25  # 25 kN lines up with 1.0 FoA on both axes
assert max(map(abs, dte)) < TOP * .96 and max(map(abs, dfoa)) < TOP / SCALE * .96
ax.set_ylim(-TOP, TOP); ax2.set_ylim(-TOP / SCALE, TOP / SCALE); ax.set_xlim(-.5, len(te) - .5)
ticks = range(-TOP, TOP + 1, 25)
sign = lambda v, f: format(v, f).replace("-", "\u2212")
ax.set_yticks(ticks, ["0" if t == 0 else sign(t, "+d") for t in ticks], fontsize=14, color=GREY)
ax2.set_yticks([t / SCALE for t in ticks], ["0.0" if t == 0 else sign(t / SCALE, "+.1f") for t in ticks], fontsize=14, color=GREY)
ax.set_axisbelow(True); ax.grid(axis="y", color="#DDE1E5", lw=1); ax.axhline(0, color="#333333", lw=1.8, zorder=3)
W, OFF = .32, .20
def bar(x, height, text, colour):
    if height: ax.bar(x, height, W, color=colour, zorder=2)
    else: ax.plot(x, 0, "o", color=colour, ms=6, zorder=4)
    up = height >= 0
    ax.annotate(text, (x, height), (0, 7 if up else -7), textcoords="offset points", ha="center", va="bottom" if up else "top", fontsize=13, fontweight="bold", color=colour, zorder=5,
        bbox=dict(facecolor="white", edgecolor="none", pad=1.2))
for i in range(len(te)):
    if i == 0:
        ax.plot([-OFF], [0], "o", color=BLUE, ms=6, zorder=4); ax.plot([OFF], [0], "o", color=RED, ms=6, zorder=4)
        ax.annotate("STOCK = 0", (0, 0), (0, 13), textcoords="offset points", ha="center", fontsize=14.5, fontweight="bold", color=INK); continue
    bar(i - OFF, dte[i], "0.0" if dte[i] == 0 else sign(dte[i], "+.1f"), BLUE)
    bar(i + OFF, dfoa[i] * SCALE, "0.00" if dfoa[i] == 0 else sign(dfoa[i], "+.2f"), RED)
ax.set_xticks(range(len(te)), [l for _, l in LABELS], fontsize=14, color="#222222", linespacing=1.3)
ax.get_xticklabels()[0].set_fontweight("bold")
ax.tick_params(axis="x", length=8, color="#999999", pad=7); ax.tick_params(axis="y", length=0, pad=10); ax2.tick_params(axis="y", length=0, pad=10)
for a in (ax, ax2):
    for s in a.spines.values(): s.set_color("#999999"); s.set_linewidth(1.1)
fig.text(.014, .5175, "TE delta from stock (kN)", rotation=90, ha="center", va="center", fontsize=17, fontweight="bold", color=BLUE)
fig.text(.986, .5175, "FoA delta from stock", rotation=270, ha="center", va="center", fontsize=17, fontweight="bold", color=RED)
fig.text(.5, .945, "REARRANGED S060 0.9.0 | TE AND FoA RELATIVE TO STOCK", ha="center", va="center", fontsize=27, fontweight="bold", color=INK)
fig.text(.5, .902, "Warm near-start mean at 0.1 km/h \u00b7 16 bar absolute \u00b7 200 \u00b0C \u00b7 full regulator and gear \u00b7 full working weight \u00b7 power boost off", ha="center", va="center", fontsize=14.5, color=GREY)
fig.legend(handles=[Patch(color=BLUE, label="Tractive effort delta (kN)"), Patch(color=RED, label="Factor of adhesion delta")], loc="center", bbox_to_anchor=(.5, .853), ncol=2, frameon=False, fontsize=16, columnspacing=6, handlelength=1, handleheight=1)
notes = [f"Stock baseline: {te[0]:.1f} kN TE and FoA {foa[0]:.2f}. FoA = weight on the driving wheels / TE. A negative FoA delta means it slips more easily; a positive one means it grips better.",
    "TE is before grip limits. The Meyer, Fairlie and Saxon are shown with their low-pressure cylinders working; from a standstill they start on high-pressure steam alone.",
    "Calculated from the mod's own engine code and each locomotive's full working weight, not measured in game. The tender's weight is not counted."]
for i, n in enumerate(notes): fig.text(.062, .096 - i * .031, n, fontsize=13, color=GREY, va="center")
fig.savefig(here / "s060-te-foa-0.9.0.png", dpi=200); fig.savefig(here / "s060-te-foa-0.9.0.svg")
