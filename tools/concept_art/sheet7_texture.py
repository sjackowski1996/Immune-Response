"""Concept sheet 7: a subtle surface texture on the characters: grit, pearl, or both.
Run: blender -b --factory-startup --python tools/concept_art/sheet7_texture.py -- <work folder> [transparent character render ...]

Draws a line-up, then writes <name>_grit.png, <name>_pearl.png and <name>_both.png for it and for every extra image.
The texture only touches the coloured fills: ink lines stay clean, which is what keeps the characters readable.
"""
import os
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ROOT)
from enemies import antibody, giant_leukocyte, macrophage, neutrophil
from germ8 import germ8
from ink import *
from surface import load, save, texture
from weapons import held, spike_protein, toxin_spitter


def lineup(path):
    sheet = Sheet(2400, 520, 21)
    sheet.scene.render.film_transparent = True
    sheet.scene.render.image_settings.color_mode = "RGBA"
    germ8(sheet, "final", -7.8, 0.05, 1.0, seed=3, items=(
        held(spike_protein, -1, 0.0, (1.34, -0.10), 0.68, rot=0.12), held(toxin_spitter, 1, 0.0, (1.34, -0.10), rot=0.08)))
    antibody(Pen(sheet, -3.55, 0, 1.3))
    neutrophil(Pen(sheet, -0.35, 0, 1.05, flip=True))
    macrophage(Pen(sheet, 3.35, 0, 0.95))
    giant_leukocyte(Pen(sheet, 7.75, 0, 1.45))
    sheet.render(path)


args = sys.argv[sys.argv.index("--") + 1:]
work = os.path.abspath(args[0])
lineup(os.path.join(work, "lineup.png"))
for path, grain, body in [(os.path.join(work, "lineup.png"), 2.2, 26)] + [(os.path.abspath(p), 1.3, 7) for p in args[1:]]:
    px = load(path)
    for name, grit, pearl in (("grit", 0.10, 0), ("pearl", 0, 0.60), ("both", 0.09, 0.56)):
        save(texture(px, grain, body, grit, pearl), path[:-4] + f"_{name}.png")
print("textures done")
