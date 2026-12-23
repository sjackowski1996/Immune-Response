"""Exports the inked bloodstream map (option A on concept sheet 6, darkened) into assets/cartoon.
Run: blender -b --factory-startup --python tools/concept_art/export_map.py

The numbers in capitals must match the constants in scripts/World/Arena.cs.
Everything is in game units with y up; the wall pieces are drawn for the top side and the top-left corner,
and Arena.cs rotates them round the other sides.
"""
import math
import os
import random
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ROOT)
from ink import *

OUT = os.path.abspath(os.path.join(ROOT, "..", "..", "assets", "cartoon"))
TEXELS = 6      # texture pixels per game unit
FLOOR = 320     # the floor repeats after this many units
WAVE = 40       # length of one ripple in the wall; also the width of the repeating wall piece
CORNER = 40     # radius of the arena's rounded corners
OUTER = 40      # how far the wall pieces reach outside the arena
INNER = 12      # and inside it (the wall's shadow)

FLOOR_COL, PATCH, FLOW = "#601729", "#6a1c30", "#4a0e1e"
CELL_COL, CELL_SHADE, CELL_LIGHT, CELL_INK = "#8c263c", "#6d1a2f", "#a93d51", "#3a0b1b"
SHADOW, WALL, WALL_LIGHT, WALL_MID, WALL_OUT = "#430c1b", "#bb465e", "#dc7484", "#8c2a45", "#611c37"


def canvas(w, h, cx=0.0, cy=0.0, clear=True):
    sheet = Sheet(round(w * TEXELS), round(h * TEXELS), max(w, h))
    sheet.scene.camera.location = (cx, -10, cy)
    if clear:
        sheet.scene.render.film_transparent = True
        sheet.scene.render.image_settings.color_mode = "RGBA"
    return sheet


def save(sheet, name):
    sheet.render(os.path.join(OUT, name + ".png"))


# ---- Floor: drawn with wrap-around so the edges join up ----

def spots(rng, gap, tries=1500):
    out = []

    def apart(p, q):
        return math.hypot(*((d + FLOOR / 2) % FLOOR - FLOOR / 2 for d in (p[0] - q[0], p[1] - q[1])))

    for _ in range(tries):
        p = (rng.uniform(0, FLOOR), rng.uniform(0, FLOOR))
        if all(apart(p, q) > gap for q in out):
            out.append(p)
    return out


def wrapped(x, y, reach):
    """Every copy of a spot that touches the tile."""
    for dx in (-FLOOR, 0, FLOOR):
        for dy in (-FLOOR, 0, FLOOR):
            if -reach < x + dx < FLOOR + reach and -reach < y + dy < FLOOR + reach:
                yield x + dx, y + dy


def floor():
    rng = random.Random(12)
    sheet = canvas(FLOOR, FLOOR, FLOOR / 2, FLOOR / 2, clear=False)
    pen = Pen(sheet)
    pen.fill([(-9, -9), (FLOOR + 9, -9), (FLOOR + 9, FLOOR + 9), (-9, FLOOR + 9)], FLOOR_COL)
    for x, y in spots(rng, 60):
        r = rng.uniform(15, 25)
        shape = [(r * (1 + rng.uniform(-0.16, 0.16)) * math.cos(a), r * 0.5 * (1 + rng.uniform(-0.16, 0.16)) * math.sin(a))
                 for a in (math.tau * i / 8 for i in range(8))]
        for wx, wy in wrapped(x, y, 32):
            pen.fill(smooth([(wx + px, wy + py) for px, py in shape]), PATCH)
    for x, y in spots(rng, 40):
        n, up = rng.uniform(11, 25), rng.uniform(0.7, 1.2)
        for wx, wy in wrapped(x, y, 30):
            pen.line([(wx - n, wy), (wx - n / 3, wy + 3 * up), (wx + n / 3, wy - 2 * up), (wx + n, wy + 1)], 0.85, FLOW, taper=(0.1, 0.1))
    save(sheet, "map_floor")


# ---- Walls ----

BANDS = (  # (distance into the arena, ripple size, ripple phase, fill, ink weight)
    (5.5, 3.6, 0.0, SHADOW, 0),
    (-0.5, 3.6, 0.0, WALL, 1.4),
    (-15.5, 2.8, 0.5, WALL_MID, 1.0),
    (-28.5, 2.8, 1.0, WALL_OUT, 1.0),
)


def draw_wall(sheet, path_of, far):
    pen = Pen(sheet)
    for offset, amp, phase, color, ink in BANDS:
        path = path_of(offset, amp, phase)
        pen.fill(path + far, color)
        if ink:
            pen.line(path, ink, INK, taper=(1, 1), sub=0)
        if color == WALL:
            pen.line(path_of(offset - 4.4, amp, phase), 0.95, WALL_LIGHT, taper=(1, 1), sub=0)


def ripple(offset, amp, phase, waves):
    k = math.sin(waves * math.tau + phase)
    return offset + amp * math.copysign(abs(k) ** 0.85, k)


def side(offset, amp, phase):
    """Along the top wall; the arena is below y = 0."""
    return [(x, -ripple(offset, amp, phase, x / WAVE)) for x in range(-20, WAVE + 21)]


def corner(offset, amp, phase):
    """Round the top-left corner, which sits at (0, 0). Two ripples fit the curve, so it meets the sides cleanly."""
    pts = [(ripple(offset, amp, phase, s / WAVE), -CORNER + s) for s in range(-20, 0)]
    for i in range(61):
        a = math.pi - i / 60 * math.pi / 2
        r = CORNER - ripple(offset, amp, phase, i / 30)
        pts.append((CORNER + r * math.cos(a), -CORNER + r * math.sin(a)))
    return pts + [(CORNER + s, -ripple(offset, amp, phase, s / WAVE)) for s in range(1, 21)]


def walls():
    sheet = canvas(WAVE, OUTER + INNER, WAVE / 2, (OUTER - INNER) / 2)
    draw_wall(sheet, side, [(99, 99), (-99, 99)])
    save(sheet, "map_wall")
    size = OUTER + CORNER
    sheet = canvas(size, size, (CORNER - OUTER) / 2, (OUTER - CORNER) / 2)
    draw_wall(sheet, corner, [(99, 99), (-99, 99), (-99, -99)])
    save(sheet, "map_corner")


# ---- Things drifting in the blood, and the shadow under every character ----

def cell(pen, pts):
    pen.fill(pts, CELL_COL)
    pen.crescent(pts, -50, 85, 0.28, CELL_SHADE)
    pen.crescent(pts, 130, 38, 0.15, CELL_LIGHT)
    pen.outline(pts, 0.8, CELL_INK, heavy=0.3)


def decor():
    sheet = canvas(22, 20)
    pen = Pen(sheet)
    cell(pen, ellipse(0, 0, 8.6, 7.3))
    pen.fill(ellipse(0, 0, 3.9, 2.9), CELL_SHADE)
    pen.line(ellipse(0, 0, 3.9, 2.9, n=16, a0=0.5, a1=2.7), 0.5, CELL_INK)
    save(sheet, "map_cell")
    sheet = canvas(22, 12)
    cell(Pen(sheet), smooth([(-8.4, 0), (-7.0, 3.2), (-3.6, 3.0), (0, 1.9), (3.6, 3.0), (7.0, 3.2), (8.4, 0),
                             (7.0, -3.2), (3.6, -3.0), (0, -1.9), (-3.6, -3.0), (-7.0, -3.2)]))
    save(sheet, "map_cell_side")
    sheet = canvas(12, 10)
    cell(Pen(sheet), smooth([(-3.6, 0.2), (-2.2, 2.4), (0.8, 1.8), (3.4, 1.4), (3.2, -1.2), (0.6, -2.2), (-2.6, -2.0)]))
    save(sheet, "map_platelet")
    sheet = canvas(20, 6)
    Pen(sheet).fill(ellipse(0, 0, 9.6, 2.7), WHITE)  # tinted by the game
    save(sheet, "shadow")


floor()
walls()
decor()
