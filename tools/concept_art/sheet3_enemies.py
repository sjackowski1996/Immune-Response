"""Concept sheet 3: the immune-system enemies, with a size line-up against the germ.
Run: blender -b --factory-startup --python tools/concept_art/sheet3_enemies.py -- <output.png>
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import antibody, giant_leukocyte, macrophage, neutrophil
from germ8 import germ8
from ink import *

W, H, UNITS = 1920, 1080, 9.6
sheet = Sheet(W, H, UNITS)
top, bottom = UNITS * H / W / 2, -UNITS * H / W / 2

bg = Pen(sheet)
bg.fill([(-5, bottom), (5, bottom), (5, top), (-5, top)], PAPER)
strip = -1.42
bg.fill([(-5, bottom), (5, bottom), (5, strip), (-5, strip)], BLOOD)
for x, y, r in ((-3.6, -1.75, 0.16), (-0.7, -2.4, 0.2), (1.6, -1.8, 0.18), (4.5, -2.35, 0.2)):
    bg.fill(ellipse(x, y, r, r * 0.9), BLOOD_LT)

# (drawing, x, y, scale, tilt, label position)
cast = ((antibody, -3.55, 1.58, 0.78, 0.0, (-4.48, 0.92)), (neutrophil, -1.25, 1.62, 0.76, 0.10, (-2.32, 0.92)),
        (macrophage, -2.25, -0.26, 0.84, 0.0, (-4.48, -1.02)), (giant_leukocyte, 2.56, 0.72, 1.20, 0.0, (0.66, -1.02)))
for i, (draw, x, y, s, tilt, label) in enumerate(cast):
    draw(Pen(sheet, x, y, s, tilt, seed=i + 2))
    sheet.letter("1234"[i], *label, 0.28)

# Line-up at roughly in-game sizes: germ, a pack of antibodies, then the rest.
germ8(sheet, "final", -4.25, -2.02, 0.19, seed=3)
for x, y, tilt in ((-3.15, -1.85, 0.1), (-2.85, -2.25, -0.12), (-3.38, -2.33, 0.0)):
    antibody(Pen(sheet, x, y, 0.20, tilt))
neutrophil(Pen(sheet, -1.70, -2.05, 0.20, 0.10))
macrophage(Pen(sheet, 0.33, -2.05, 0.28))
giant_leukocyte(Pen(sheet, 3.12, -2.06, 0.50))

sheet.render(os.path.abspath(sys.argv[sys.argv.index("--") + 1]))
