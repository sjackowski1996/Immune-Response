"""Concept sheet 3b: three spiky neutrophils.
Run: blender -b --factory-startup --python tools/concept_art/sheet3b_neutrophil.py -- <output.png>
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import neutrophil
from germ8 import germ8
from ink import *

W, H, UNITS = 1920, 1080, 9.6
sheet = Sheet(W, H, UNITS)
top, bottom = UNITS * H / W / 2, -UNITS * H / W / 2

bg = Pen(sheet)
bg.fill([(-5, bottom), (5, bottom), (5, top), (-5, top)], PAPER)
strip = -1.42
bg.fill([(-5, bottom), (5, bottom), (5, strip), (-5, strip)], BLOOD)
for x, y, r in ((-2.4, -2.35, 0.18), (0.9, -1.8, 0.16), (2.1, -2.4, 0.2), (4.4, -1.9, 0.18)):
    bg.fill(ellipse(x, y, r, r * 0.9), BLOOD_LT)

for i, kind in enumerate(("swept", "burr", "horns")):
    x = (i - 1) * 3.15
    neutrophil(Pen(sheet, x - (0.20 if kind == "swept" else 0), 0.80, 0.90, 0.10, seed=i + 3), kind)
    sheet.letter("ABC"[i], x, -0.98, 0.28)
    neutrophil(Pen(sheet, x, -2.05, 0.20, 0.10), kind)  # roughly in-game size
germ8(sheet, "final", -4.3, -2.02, 0.19, seed=3)

sheet.render(os.path.abspath(sys.argv[sys.argv.index("--") + 1]))