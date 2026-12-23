"""Concept sheet 1b: three figure-8 versions of the rod germ.
Run: blender -b --factory-startup --python tools/concept_art/sheet1b_germ8.py -- <output.png>
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from germ8 import germ8
from ink import *

W, H, UNITS = 1920, 1080, 9.6
sheet = Sheet(W, H, UNITS)
top, bottom = UNITS * H / W / 2, -UNITS * H / W / 2

bg = Pen(sheet)
bg.fill([(-5, bottom), (5, bottom), (5, top), (-5, top)], PAPER)
strip = -1.62
bg.fill([(-5, bottom), (5, bottom), (5, strip), (-5, strip)], BLOOD)
for x, y, r in ((-4.2, -2.3, 0.22), (-1.6, -2.0, 0.16), (1.5, -2.4, 0.2), (4.3, -2.0, 0.18)):
    bg.fill(ellipse(x, y, r, r * 0.9), BLOOD_LT)

for i, (kind, label) in enumerate((("even", "1"), ("head", "2"), ("pinch", "3"))):
    x = (i - 1) * 3.0
    germ8(sheet, kind, x, 0.94, 0.92, seed=i + 3)
    sheet.letter(label, x - 1.16, -1.22, 0.32)
    germ8(sheet, kind, x, -2.06, 0.18, seed=i + 3)  # roughly in-game size at 1080p

sheet.render(os.path.abspath(sys.argv[sys.argv.index("--") + 1]))
