"""Concept sheet 4: the 8 weapons, and the germ holding four of them.
Run: blender -b --factory-startup --python tools/concept_art/sheet4_weapons.py -- <output.png>
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from germ8 import germ8
from ink import *
from weapons import *

W, H, UNITS = 1920, 1080, 9.6
sheet = Sheet(W, H, UNITS)
top, bottom = UNITS * H / W / 2, -UNITS * H / W / 2

bg = Pen(sheet)
bg.fill([(-5, bottom), (5, bottom), (5, top), (-5, top)], PAPER)
strip = -1.62
bg.fill([(-5, bottom), (5, bottom), (5, strip), (-5, strip)], BLOOD)
for x, y, r in ((-4.5, -2.45, 0.16), (-1.6, -1.9, 0.14), (1.5, -2.4, 0.2), (4.4, -1.95, 0.18)):
    bg.fill(ellipse(x, y, r, r * 0.9), BLOOD_LT)

loadout = (held(flagellum_whip, -1, -0.50, (1.34, -0.62), rot=0.1), held(enzyme_beam, 1, -0.50, (1.34, -0.62)),
           held(spike_protein, -1, 0.35, (1.34, 0.30), 0.68, rot=0.12), held(toxin_spitter, 1, 0.35, (1.34, 0.30), rot=0.08))

for i, weapon in enumerate(WEAPONS):
    x, y = -4.06 + (i % 4) * 1.44, 1.52 - (i // 4) * 1.85
    weapon(Pen(sheet, x, y, 0.64, seed=i + 2))
    sheet.letter("12345678"[i], x, y - 0.78, 0.22)
    weapon(Pen(sheet, -4.02 + i * 0.75, -2.16, 0.24, seed=i + 2))  # roughly in-game size

germ8(sheet, "final", 3.02, 0.46, 0.71, seed=3, items=loadout)
germ8(sheet, "final", 3.12, -2.10, 0.19, seed=3, items=loadout)

sheet.render(os.path.abspath(sys.argv[sys.argv.index("--") + 1]))
