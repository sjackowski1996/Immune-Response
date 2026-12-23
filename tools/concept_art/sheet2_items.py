"""Concept sheet 2: the chosen germ plain, with two store items, and with four.
Run: blender -b --factory-startup --python tools/concept_art/sheet2_items.py -- <output.png>
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from germ8 import germ8
from ink import *
from items import antennae, armour, capsule, toxin_sac

W, H, UNITS = 1920, 1080, 9.6
sheet = Sheet(W, H, UNITS)
top, bottom = UNITS * H / W / 2, -UNITS * H / W / 2

bg = Pen(sheet)
bg.fill([(-5, bottom), (5, bottom), (5, top), (-5, top)], PAPER)
strip = -1.62
bg.fill([(-5, bottom), (5, bottom), (5, strip), (-5, strip)], BLOOD)
for x, y, r in ((-4.2, -2.3, 0.22), (-1.6, -2.0, 0.16), (1.5, -2.4, 0.2), (4.3, -2.0, 0.18)):
    bg.fill(ellipse(x, y, r, r * 0.9), BLOOD_LT)

outfits = ((), (antennae, armour), (antennae, armour, toxin_sac, capsule))
for i, worn in enumerate(outfits):
    x = (i - 1) * 3.0
    germ8(sheet, "final", x, 0.62, 0.92, seed=3, items=worn)
    sheet.letter("123"[i], x - 1.16, -1.25, 0.30)
    germ8(sheet, "final", x, -2.09, 0.19, seed=3, items=worn)  # roughly in-game size at 1080p

sheet.render(os.path.abspath(sys.argv[sys.argv.index("--") + 1]))
