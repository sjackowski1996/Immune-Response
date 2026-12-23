"""Exports the cartoon drawings as transparent game sprites into assets/cartoon.
Run: blender -b --factory-startup --python tools/concept_art/export_sprites.py

TEXELS must match Art.TexelsPerUnit in scripts/Core/Art.cs: every sprite has 8 pixels per game unit,
which is sharp at 1080p (3 screen pixels per unit) and at 4K (6).
"""
import math
import os
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ROOT)
import weapons as W
from enemies import CELL_DK, antibody, giant_leukocyte, macrophage, neutrophil
from germ8 import VARIANTS, flagellum, germ8
from ink import *
from items import ICONS, WEARABLES
from surface import finish

OUT = os.path.join(ROOT, "..", "..", "assets", "cartoon")
TEXELS = 8
W.SHOW_SHOTS = False  # the game draws the shots itself


def export(name, w, h, units, draw, look=None, body=14):
    """Renders draw(sheet) on a w x h canvas centred on (0, 0). units = game units per drawing unit.
    look = "germ" or "cell" adds that surface texture; body = how far its shading reaches in, in pixels."""
    px, py = round(w * units * TEXELS), round(h * units * TEXELS)
    sheet = Sheet(px, py, max(w, h))  # an ortho camera's scale spans the longer side
    sheet.scene.render.film_transparent = True
    sheet.scene.render.image_settings.color_mode = "RGBA"
    draw(sheet)
    if not len(sheet.drawing.strokes):
        return  # nothing on this layer
    path = os.path.abspath(os.path.join(OUT, name + ".png"))
    sheet.render(path)
    if look:
        finish(path, look, body=body)


def simple(fn, **kw):
    return lambda sheet: fn(Pen(sheet, **kw))


def toxin_shot(pen):
    drop = smooth([(0.85, 0), (0.60, 0.55), (0.05, 0.66), (-0.55, 0.36), (-1.35, 0.0), (-0.55, -0.36), (0.05, -0.66), (0.60, -0.55)])
    pen.fill(drop, GREEN_LT)
    pen.crescent(drop, -50, 85, 0.35, GREEN)
    pen.fill(ellipse(0.25, 0.28, 0.17, 0.13), WHITE)
    pen.outline(drop, 0.13, heavy=0.15)


def ball(color, shade):
    def draw(pen):
        pts = ellipse(0, 0, 0.8)
        pen.fill(pts, color)
        pen.crescent(pts, -50, 90, 0.35, shade)
        pen.fill(ellipse(-0.24, 0.28, 0.18), WHITE)
        pen.outline(pts, 0.13, heavy=0.15)
    return draw


def star_shot(pen):
    pts = [(r * math.cos(a), r * math.sin(a)) for r, a in ((1.0 if i % 2 == 0 else 0.45, math.tau * i / 8) for i in range(8))]
    pen.fill(pts, WHITE)
    pen.fill([(0, 0), pts[6], pts[7], pts[0]], CELL_DK)
    pen.outline(pts, 0.13, heavy=0.1)
    pen.fill(ellipse(0, 0, 0.30), "#ff4a5a")  # red centre: this one hurts you


def biomass(pen):
    pts = smooth([(0, 0.88), (0.42, 0.42), (0.80, 0.0), (0.46, -0.52), (0, -0.78), (-0.46, -0.52), (-0.80, 0.0), (-0.42, 0.42)])
    pen.fill(pts, "#d8ff5a")
    pen.crescent(pts, -50, 90, 0.35, "#94c92a")
    pen.fill(ellipse(-0.22, 0.20, 0.17, 0.22), WHITE)
    pen.outline(pts, 0.13, heavy=0.15)


def marker(pen):
    for w, col in ((0.30, INK), (0.17, "#ff4a5a")):
        for s in (1, -1):
            pen.line([(-0.62, -0.62 * s), (0.62, 0.62 * s)], w, col, taper=(1, 1), sub=0)


def virion_shot(sheet):
    W.virion(Pen(sheet), 0, 0, 1.0, -math.pi / 2)  # head first, legs trailing


GERM = 7.6
export("germ_body", 2.2, 3.9, GERM, lambda s: germ8(s, "final", 0, 0, seed=3, legs=False), "germ")
export("germ_body_bald", 2.2, 3.9, GERM, lambda s: germ8(s, "final", 0, 0, seed=3, legs=False, bald=True), "germ")  # under antennae
for name, leg in (("germ_leg_outer", VARIANTS["final"]["flagella"][3]), ("germ_leg_inner", VARIANTS["final"]["flagella"][2])):
    export(name, 1.6, 1.6, GERM, lambda s, leg=leg: flagellum(Pen(s), 0, 0, 1, leg[2], leg[3]), "germ")  # hip at the centre


def arm(sheet):
    """A slice of arm that GermRig.cs stretches along each arm: only its up-down profile matters."""
    pen = Pen(sheet)
    for w, y, col in ((1.35, 0, INK), (0.85, 0, GREEN_DK), (0.62, 0.23, GREEN)):
        pen.line([(-9, y), (9, y)], w, col, taper=(1, 1), sub=0)


def hand(sheet):
    pen, pts = Pen(sheet), ellipse(0, 0, 1.45)
    pen.fill(pts, GREEN)
    pen.crescent(pts, -50, 90, 0.35, GREEN_DK)
    pen.outline(pts, 0.32, heavy=0.2)


export("germ_arm", 4, 4, 1, arm)
export("germ_hand", 4.4, 4.4, 1, hand)



def worn(item, layers, cx=0.0, cy=0.0):
    def draw(sheet):
        for layer in layers:
            item(Pen(sheet, -cx, -cy, seed=3), layer, VARIANTS["final"])
    return draw


for key, item in WEARABLES.items():
    export(f"item_{key}_back", 3.5, 4.4, GERM, worn(item, ("back",)))
    export(f"item_{key}_front", 3.5, 4.4, GERM, worn(item, ("body", "front")))
    cx, cy, size = ICONS[key]
    export(f"icon_{key}", size, size, 34 / size, worn(item, ("back", "body", "front"), cx, cy))  # 34 game units wide

export("antibody", 2.3, 2.6, 7.5, simple(antibody), "cell", 11)
export("neutrophil", 3.4, 3.4, 6.2, simple(neutrophil, flip=True), "cell")  # the game expects sprites facing right
export("macrophage", 4.0, 2.4, 8.0, simple(macrophage), "cell")
export("giant_leukocyte", 3.7, 2.8, 19.0, simple(giant_leukocyte), "cell", 24)

for fn in W.WEAPONS:
    export("weapon_" + fn.__name__, 2.6, 2.0, 7.5, simple(fn))

export("proj_toxin", 3.2, 2.0, 3.6, simple(toxin_shot))
export("proj_burst", 2.0, 2.0, 3.2, simple(ball(GREEN_LT, GREEN)))
export("proj_spore", 2.0, 2.0, 3.8, simple(ball(PURPLE_LT, PURPLE)))
export("proj_virion", 3.0, 3.0, 3.8, virion_shot)
export("proj_antibody", 2.4, 2.4, 3.6, simple(star_shot))
export("mine_toxin", 2.0, 2.0, 6.0, simple(W.toxin_mine))
export("biomass", 2.2, 2.2, 3.6, simple(biomass))
export("spawn_marker", 2.0, 2.0, 5.0, simple(marker))
