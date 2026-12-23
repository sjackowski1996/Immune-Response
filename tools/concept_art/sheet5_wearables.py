"""Concept sheet 5: all ten shop mutations, each worn alone, plus everything at once.
Run: blender -b --factory-startup --python tools/concept_art/sheet5_wearables.py -- <output.png>
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from germ8 import germ8
from ink import *
from items import WEARABLES

W, H, UNITS = 1920, 1080, 9.6
sheet = Sheet(W, H, UNITS)
Pen(sheet).fill([(-5, -3), (5, -3), (5, 3), (-5, 3)], PAPER)
outfits = [(fn,) for fn in WEARABLES.values()] + [tuple(WEARABLES.values())]
for i, worn in enumerate(outfits):
    germ8(sheet, "final", -3.95 + (i % 6) * 1.58, 1.30 - (i // 6) * 2.62, 0.52, seed=3, items=worn)
sheet.render(os.path.abspath(sys.argv[sys.argv.index("--") + 1]))