"""Exports the title screen art (logo, hero germ, looming boss) into assets/cartoon.
Run: blender -b --factory-startup --python tools/concept_art/export_title.py

These are shown large, so they have their own density: TEXELS here must match Title.Texels in scripts/UI/Title.cs.
"""
import os
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ROOT)
from enemies import CELL, CELL_DK, CELL_LT, giant_leukocyte
from germ8 import germ8
from ink import *
from surface import finish
from weapons import enzyme_beam, flagellum_whip, held, spike_protein, toxin_spitter

OUT = os.path.join(ROOT, "..", "..", "assets", "cartoon")
TEXELS = 5

# Letter strokes in a box 1 tall: (width, [(points, smooth?), ...])
BOWL = [(0.05, 1), (0.40, 0.98), (0.60, 0.75), (0.40, 0.50), (0.05, 0.47)]
LETTERS = {
    "I": (0.12, [([(0.06, 0), (0.06, 1)], False)]),
    "M": (0.95, [([(0.05, 0), (0.12, 1), (0.47, 0.35), (0.82, 1), (0.90, 0)], False)]),
    "U": (0.70, [([(0.05, 1), (0.05, 0.40), (0.16, 0.08), (0.35, 0), (0.54, 0.08), (0.65, 0.40), (0.65, 1)], True)]),
    "N": (0.70, [([(0.05, 0), (0.05, 1), (0.65, 0), (0.65, 1)], False)]),
    "E": (0.60, [([(0.58, 1), (0.05, 1), (0.05, 0), (0.58, 0)], False), ([(0.05, 0.5), (0.48, 0.5)], False)]),
    "R": (0.65, [([(0.05, 0), (0.05, 1)], False), (BOWL, True), ([(0.32, 0.46), (0.63, 0)], False)]),
    "S": (0.62, [([(0.57, 0.84), (0.34, 1), (0.08, 0.80), (0.28, 0.54), (0.56, 0.28), (0.32, 0), (0.03, 0.15)], True)]),
    "P": (0.62, [([(0.05, 0), (0.05, 1)], False), (BOWL, True)]),
    "O": (0.74, [([(0.37, 1), (0.10, 0.80), (0.05, 0.45), (0.14, 0.12), (0.37, 0), (0.60, 0.12), (0.69, 0.45), (0.64, 0.80), (0.37, 1)], True)]),
}


def export(name, w, h, units, draw, look=None, body=0):
    sheet = Sheet(round(w * units * TEXELS), round(h * units * TEXELS), max(w, h))
    sheet.scene.render.film_transparent = True
    sheet.scene.render.image_settings.color_mode = "RGBA"
    draw(sheet)
    path = os.path.abspath(os.path.join(OUT, name + ".png"))
    sheet.render(path)
    if look:
        finish(path, look, 4.4, body)


def word(sheet, text, y, size, color, light, dark, gap=0.36, drips=()):
    """Fat inked letters with a darker lower edge and a highlight. drips = (letter index, x in letter, length)."""
    width = sum(LETTERS[c][0] for c in text) + gap * (len(text) - 1)
    x, pens = -width / 2 * size, []
    for i, c in enumerate(text):
        pens.append((Pen(sheet, x, y + (0.05 if i % 2 else -0.03), size, (0.035, -0.03, 0.02, -0.04)[i % 4]), LETTERS[c][1]))
        x += (LETTERS[c][0] + gap) * size

    def every(weight, col, dx=0.0, dy=0.0):
        for pen, strokes in pens:
            for pts, curved in strokes:
                pen.line([(px + dx, py + dy) for px, py in pts], weight, col, taper=(1, 1), sub=10 if curved else 0)
        for i, dx0, length in drips:
            pens[i][0].line([(dx0 + dx, dy), (dx0 + dx, dy - length)], weight * 0.62, col, taper=(1, 1), sub=0)

    every(0.225, INK, 0.0, -0.05)
    every(0.215, INK)
    every(0.135, dark, 0.0, -0.035)
    every(0.120, color, 0.0, 0.012)
    every(0.026, light, -0.045, 0.062)


def logo(sheet):
    word(sheet, "RESPONSE", -1.35, 1.0, GREEN, GREEN_LT, GREEN_DK, drips=((1, 0.42, 0.30), (3, 0.05, 0.38), (5, 0.65, 0.28)))
    word(sheet, "IMMUNE", 0.10, 1.18, CELL, CELL_LT, CELL_DK)


def hero(sheet):
    loadout = (held(flagellum_whip, -1, -0.50, (1.34, -0.62), rot=0.1), held(enzyme_beam, 1, -0.50, (1.34, -0.62)),
               held(spike_protein, -1, 0.35, (1.34, 0.30), 0.68, rot=0.12), held(toxin_spitter, 1, 0.35, (1.34, 0.30), rot=0.08))
    germ8(sheet, "final", 0, 0, seed=3, items=loadout)


export("title_logo", 8.6, 4.1, 33, logo)
export("title_germ", 5.4, 4.8, 46, hero, "germ", 52)
export("title_boss", 3.7, 2.8, 100, lambda s: giant_leukocyte(Pen(s)), "cell", 78)
