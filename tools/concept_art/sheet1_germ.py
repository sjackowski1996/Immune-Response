"""Concept sheet 1: germ body shapes.
Run: blender -b --factory-startup --python tools/concept_art/sheet1_germ.py -- <output.png>
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from germ import germ
from ink import *

W, H, UNITS = 1920, 1080, 9.6  # 200 px per unit
sheet = Sheet(W, H, UNITS)
top, bottom = UNITS * H / W / 2, -UNITS * H / W / 2

bg = Pen(sheet)
bg.fill([(-5, bottom), (5, bottom), (5, top), (-5, top)], PAPER)
strip = -1.52
bg.fill([(-5, bottom), (5, bottom), (5, strip), (-5, strip)], BLOOD)
for x, y, r in ((-4.2, -2.3, 0.22), (-1.9, -1.9, 0.16), (1.7, -2.4, 0.2), (4.3, -1.95, 0.18), (0.75, -1.8, 0.1)):
    bg.fill(ellipse(x, y, r, r * 0.9), BLOOD_LT)

for i, (kind, label) in enumerate((("round", "A"), ("rod", "B"), ("lumpy", "C"))):
    x = (i - 1) * 3.1 + 0.15
    germ(sheet, kind, x, 0.80, 0.96 if kind != "rod" else 0.92, seed=i + 3)
    sheet.letter(label, x, -1.02)
    # Small copy: about how big the germ would be on a 1080p screen.
    germ(sheet, kind, x, -2.12, 0.18, seed=i + 3)

sheet.render(os.path.abspath(sys.argv[sys.argv.index("--") + 1]))
