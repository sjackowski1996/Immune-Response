"""Concept sheet 6: map styles that match the inked characters, each shown at the in-game camera size.
Run: blender -b --factory-startup --python tools/concept_art/sheet6_maps.py -- [A B C D]

Units are game units; the view is 492 x 277 (640 x 360 at the 1.3 camera zoom), looking at the arena's top-left corner.
Rule for every style: walls and loose objects get full ink, the floor only gets tinted lines, so enemies stand out.
"""
import math
import os
import random
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ROOT)
from enemies import antibody, macrophage, neutrophil
from germ8 import germ8
from ink import *
from weapons import held, spike_protein, toxin_spitter

OUT = os.path.abspath(os.path.join(ROOT, "..", "..", "docs", "concepts"))
W, H = 492, 277
LEFT, TOP, CORNER = -212, 92, 46  # where the walls end and the arena begins


def edge(offset=0.0, amp=0.0, wave=30.0, phase=0.0, sharp=1.0, step=2.0):
    """The wall's inner edge from bottom left, round the corner, to top right. offset > 0 moves into the arena."""
    r = CORNER
    up, arc = TOP - r + H, r * math.pi / 2
    total, pts, s = up + arc + W + 40, [], 0.0
    while s <= total:
        if s < up:
            x, y, nx, ny = LEFT, -H + s, 1, 0
        elif s < up + arc:
            a = math.pi - (s - up) / r
            nx, ny = -math.cos(a), -math.sin(a)
            x, y = LEFT + r - nx * r, TOP - r - ny * r
        else:
            x, y, nx, ny = LEFT + r + s - up - arc, TOP, 0, -1
        k = math.sin(s / wave * math.tau + phase)
        d = offset + amp * math.copysign(abs(k) ** sharp, k)
        pts.append((x + nx * d, y + ny * d))
        s += step
    return pts


def wall(pen, path, color):
    pen.fill(path + [(W, H), (-W, H), (-W, -H)], color)


def ink_line(pen, path, weight, color=INK):
    pen.line(path, weight, color, taper=(1, 1), sub=0)


def scatter(rng, gap, margin=10, tries=900, keep=None):
    """Evenly spread random spots on the arena floor."""
    out = []
    for _ in range(tries):
        p = (rng.uniform(LEFT + margin, W / 2 + 10), rng.uniform(-H / 2 - 10, TOP - margin))
        if math.hypot(min(0, p[0] - LEFT - CORNER), max(0, p[1] - TOP + CORNER)) > CORNER - margin:
            continue
        if all(math.dist(p, q) > gap for q in out) and (keep is None or keep(p)):
            out.append(p)
    return out


def blob(rng, x, y, r, squash=0.75, n=8, rough=0.16):
    pts = []
    for i in range(n):
        a = math.tau * i / n
        k = r * (1 + rng.uniform(-rough, rough))
        pts.append((x + math.cos(a) * k, y + math.sin(a) * k * squash))
    return smooth(pts)


def puddle(rng, x, y, r):
    """A flat splat with rounded lobes."""
    a0, a1 = rng.uniform(0, 6), rng.uniform(0, 6)
    pts = []
    for i in range(72):
        a = math.tau * i / 72
        k = r * (1 + 0.13 * math.sin(3 * a + a0) + 0.10 * math.sin(5 * a + a1))
        pts.append((x + 1.25 * k * math.cos(a), y + 0.62 * k * math.sin(a)))
    return pts


def inked(pen, pts, color, shade, light=None, weight=0.9, depth=0.28, ink=INK):
    pen.fill(pts, color)
    pen.crescent(pts, -50, 85, depth, shade)
    if light:
        pen.crescent(pts, 130, 38, 0.16, light)
    pen.outline(pts, weight, ink, heavy=0.3)


def red_cell(sheet, x, y, r, rot, body, shade, light, dent):
    pen = Pen(sheet, x, y, 1, rot)
    pts = ellipse(0, 0, r, r * 0.84)
    inked(pen, pts, body, shade, light, 0.8, ink="#4a0f24")
    hole = ellipse(0, 0, r * 0.45, r * 0.34)
    pen.fill(hole, dent)
    pen.line(ellipse(0, 0, r * 0.45, r * 0.34, n=16, a0=0.5, a1=2.7), 0.5, "#4a0f24")


def biomass(pen):
    """Same drop as in export_sprites.py."""
    pts = smooth([(0, 0.88), (0.42, 0.42), (0.80, 0.0), (0.46, -0.52), (0, -0.78), (-0.46, -0.52), (-0.80, 0.0), (-0.42, 0.42)])
    pen.fill(pts, "#d8ff5a")
    pen.crescent(pts, -50, 90, 0.35, "#94c92a")
    pen.fill(ellipse(-0.22, 0.20, 0.17, 0.22), WHITE)
    pen.outline(pts, 0.13, heavy=0.15)


# ---- The four styles ----

def bloodstream(sheet):
    """A: the map as it is now, redrawn with ink: chunky vessel wall, flowing current, fat red cells."""
    rng, pen = random.Random(4), Pen(sheet)
    pen.fill([(-W, -H), (W, -H), (W, H), (-W, H)], "#7a1f35")
    for x, y in scatter(rng, 62):
        pen.fill(blob(rng, x, y, rng.uniform(16, 26), 0.5), "#852439")
    for x, y in scatter(rng, 40):  # current lines, all flowing the same way
        n = rng.uniform(12, 26)
        pen.line([(x - n, y), (x - n / 3, y + 3), (x + n / 3, y - 2), (x + n, y + 1)], 0.9, "#651629", taper=(0.1, 0.1))
    for x, y in scatter(rng, 74, 26):
        red_cell(sheet, x, y, rng.uniform(7, 9.5), rng.uniform(-0.6, 0.6), "#a02c44", "#821f37", "#bd4659", "#821f37")
    wall(pen, edge(15, 4, 44, sharp=0.8), "#5a1226")
    wall(pen, edge(9, 4, 44, sharp=0.8), "#d4526a")
    ink_line(pen, edge(9, 4, 44, sharp=0.8), 1.5)
    ink_line(pen, edge(4.5, 4, 44, sharp=0.8), 1.0, "#f08a98")
    wall(pen, edge(-7, 3, 44, 0.5), "#a93450")
    ink_line(pen, edge(-7, 3, 44, 0.5), 1.1)
    wall(pen, edge(-21, 3, 44, 1.0), "#7d2240")
    ink_line(pen, edge(-21, 3, 44, 1.0), 1.1)


def tissue(sheet):
    """B: the floor is living tissue: fat packed cells with nuclei, walled in by a row of round guard cells."""
    rng, pen = random.Random(7), Pen(sheet)
    pen.fill([(-W, -H), (W, -H), (W, H), (-W, H)], "#4a2358")
    size, corner = 25.0, {}

    def vertex(x, y):
        key = (round(x), round(y))
        if key not in corner:
            corner[key] = (x + rng.uniform(-5, 5), y + rng.uniform(-5, 5))
        return corner[key]

    for row in range(-5, 6):
        for col in range(-8, 9):
            cx, cy = (col + (row % 2) / 2) * size * math.sqrt(3), row * size * 1.5
            six = [vertex(cx + size * math.sin(math.tau * i / 6), cy + size * math.cos(math.tau * i / 6)) for i in range(6)]
            mx, my = sum(p[0] for p in six) / 6, sum(p[1] for p in six) / 6
            loop = []
            for i in range(6):  # corner and edge midpoints, pulled in to leave a gap between cells
                (ax, ay), (bx, by) = six[i], six[(i + 1) % 6]
                loop += [(mx + (ax - mx) * 0.86, my + (ay - my) * 0.86), (mx + ((ax + bx) / 2 - mx) * 0.93, my + ((ay + by) / 2 - my) * 0.93)]
            pts = smooth(loop, sub=6)
            base = rng.choice(["#6d3a78", "#6d3a78", "#733f7d", "#673573"])
            pen.fill(pts, base)
            pen.crescent(pts, -50, 80, 0.13, "#5c2e68")
            nx, ny = mx + rng.uniform(-5, 5), my + rng.uniform(-4, 4)
            pen.fill(blob(rng, nx, ny, 6.2, 0.8), "#5c2e68")
            pen.fill(ellipse(nx - 1.4, ny + 1.4, 1.7, 1.2), "#80498a")
    wall(pen, edge(13), "#3a1a48")
    wall(pen, edge(0), "#7c2f5e")
    path = edge(-2, step=1.0)
    for ring, (off, gap, r) in enumerate(((-22, 25, 15), (-1, 21, 12))):
        path = edge(off, step=1.0)
        for i in range(gap // 2 * ring, len(path), gap):
            x, y = path[i]
            if abs(x) < W / 2 + 20 and abs(y) < H / 2 + 20:
                pts = blob(rng, x, y, r + rng.uniform(-0.8, 0.8), 1.0, rough=0.05)
                inked(pen, pts, "#e0709a" if ring else "#b34a7c", "#b84a7c" if ring else "#8c3466", "#ffa8c4" if ring else None, 1.2)
                if ring:
                    pen.fill(ellipse(x + 0.5, y - 0.5, 3.6, 3.1), "#8c3466")
                    pen.fill(ellipse(x - 0.5, y + 0.6, 1.2, 0.9), "#ffa8c4")


def gut(sheet):
    """C: the gut: a light, warm floor with folds and slime puddles, ringed by finger-like villi."""
    rng, pen = random.Random(11), Pen(sheet)
    pen.fill([(-W, -H), (W, -H), (W, H), (-W, H)], "#d98a78")
    for x, y in scatter(rng, 58):
        pen.fill(blob(rng, x, y, rng.uniform(15, 25), 0.6), "#e09684")
    for x, y in scatter(rng, 46):  # soft folds
        n = rng.uniform(9, 17)
        for k in range(rng.choice((1, 2, 2))):
            pen.line([(x - n, y - 5 * k), (x - n / 3, y + 4 - 5 * k), (x + n / 3, y + 4 - 5 * k), (x + n, y - 5 * k)], 1.0, "#bd6c5f", taper=(0.15, 0.15))
    for x, y in scatter(rng, 122, 44):
        pts = puddle(rng, x, y, rng.uniform(13, 19))
        pen.fill(pts, "#d9a94e")
        pen.crescent(pts, 130, 80, 0.13, "#b98038")
        pen.fill(ellipse(x + 3, y - 2, 3.4, 1.3), "#ecd07c")
        pen.fill(ellipse(x - 5, y + 1, 1.5, 0.9), "#ecd07c")
        pen.outline(pts, 0.7, "#a4583f", heavy=0.3)
        drop = ellipse(x + 26, y - 9, 3.2, 2.0)
        pen.fill(drop, "#d9a94e")
        pen.outline(drop, 0.6, "#a4583f")
    wall(pen, edge(16, 1.5, 24), "#b5625a")
    wall(pen, edge(-6), "#7d2740")
    for ring, (off, gap, size, body, shade, light) in enumerate((
            (-26, 9, 7.0, "#b5445c", "#8c2f4c", None), (-9, 10, 7.6, "#ee7d86", "#c4566c", "#ffb9b4"))):
        path = edge(off, step=2.0)
        for i in range(ring * 4, len(path) - 1, gap):
            (x, y), (x2, y2) = path[i], path[i + 1]
            if abs(x) > W / 2 + 30 or abs(y) > H / 2 + 30:
                continue
            tip = Pen(sheet, x, y, 1, math.atan2(y2 - y, x2 - x) - math.pi / 2 + rng.uniform(-0.12, 0.12))
            n = size * rng.uniform(1.9, 2.5)
            pts = smooth([(-9, -size), (n * 0.4, -size * 0.95), (n * 0.95, -size * 0.75), (n + 3, 0), (n * 0.95, size * 0.75), (n * 0.4, size * 0.95), (-9, size)])
            tip.fill(pts, body)
            tip.crescent(pts, -40, 60, 0.22, shade)
            if light:
                tip.line([(n * 0.35, size * 0.45), (n * 0.85, size * 0.38)], 1.1, light)
            tip.outline(pts, 1.1, heavy=0.2)


def lung(sheet):
    """D: the lungs: a cool night-blue floor of air sacs, with branching airways for walls."""
    rng, pen = random.Random(21), Pen(sheet)
    pen.fill([(-W, -H), (W, -H), (W, H), (-W, H)], "#2f2a5c")
    for x, y in scatter(rng, 33, 0, 2600):
        r = rng.uniform(13, 18)
        pts = blob(rng, x, y, r, 0.92, rough=0.05)
        pen.fill(pts, "#39336c")
        pen.crescent(pts, -50, 95, 0.16, "#292450")
        pen.line([(x + r * 0.68 * math.cos(a), y + r * 0.62 * math.sin(a)) for a in (2.9, 2.5, 2.1, 1.7)], 0.9, "#4d4688", taper=(0.2, 0.2))
    for x, y in scatter(rng, 84, 30):  # loose air bubbles
        for dx, dy, r in ((0, 0, rng.uniform(5.5, 8)), (9, 5, 3.0)):
            pts = ellipse(x + dx, y + dy, r)
            inked(pen, pts, "#47407f", "#3a346d", None, 0.7, ink="#1f1a42")
            pen.fill(ellipse(x + dx - r * 0.35, y + dy + r * 0.38, r * 0.24, r * 0.17), "#8780c4")
    wall(pen, edge(14, 2, 40), "#211c45")
    wall(pen, edge(0), "#5b2a63")
    for off, r, body, shade, light in ((-24, 12, "#8a4a86", "#6a3570", None), (0, 9, "#c56f9c", "#97507f", "#f0a6c0")):
        ink_line(pen, edge(off, 1.6, 40), r + 1.3)
        ink_line(pen, edge(off, 1.6, 40), r, body)
        ink_line(pen, edge(off + r * 0.55, 1.6, 40), r * 0.42, shade)
        if light:
            ink_line(pen, edge(off - r * 0.45, 1.6, 40), 1.1, light)
        rings = edge(off, 1.6, 40, step=1.0)
        for i in range(0, len(rings) - 1, 17):  # cartilage rings across the tube
            (x, y), (x2, y2) = rings[i], rings[i + 1]
            a = math.atan2(y2 - y, x2 - x) + math.pi / 2
            pen.line([(x + math.cos(a) * r * k + math.cos(a - 1.57) * b, y + math.sin(a) * r * k + math.sin(a - 1.57) * b)
                      for k, b in ((-1, 0), (0, 2.6), (1, 0))], 0.75, INK, taper=(0.8, 0.8))


# ---- The same little battle on every map ----

def cast(sheet, letter, shadow):
    pen = Pen(sheet)

    def under(x, y, w):
        if shadow:
            pen.fill(ellipse(x, y, w, w * 0.30), shadow, 0.55)

    for x, y in ((-60, 40), (-88, -52), (22, -66), (52, 52), (118, -20), (-128, 22), (150, 60), (-30, -100)):
        biomass(Pen(sheet, x, y, 3.6))
    for x, y in ((-122, -22), (-138, -50), (-108, -72), (86, 28), (104, 46), (72, 62), (176, -88)):
        under(x, y - 9, 6)
        antibody(Pen(sheet, x, y, 7.5))
    for x, y, flip in ((-52, 66, True), (128, -64, False)):
        under(x, y - 11, 9)
        neutrophil(Pen(sheet, x, y, 6.2, flip=flip))
    under(176, 6, 15)
    macrophage(Pen(sheet, 176, 16, 8.0))
    under(0, -18, 9)
    germ8(sheet, "final", 0, 0, 7.6, seed=3, items=(
        held(spike_protein, -1, 0.0, (1.34, -0.10), 0.68, rot=0.12), held(toxin_spitter, 1, 0.0, (1.34, -0.10), rot=0.08)))
    if not letter:
        return
    badge = ellipse(222, -115, 14)
    pen.fill(badge, PAPER)
    pen.outline(badge, 1.3)
    sheet.letter(letter, 222, -115, 15)


STYLES = {"A": (bloodstream, "#4a0f20"), "B": (tissue, "#3a1a48"), "C": (gut, "#8f4a48"), "D": (lung, "#1a1638")}
wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else list(STYLES)
for key in wanted:
    if key.endswith(".png"):  # just the characters on a transparent background, to lay over a game screenshot
        s = Sheet(1920, 1080, W)
        s.scene.render.film_transparent = True
        s.scene.render.image_settings.color_mode = "RGBA"
        cast(s, None, None)
        s.render(key)
        continue
    draw, shadow = STYLES[key]
    s = Sheet(1920, 1080, W)
    draw(s)
    cast(s, key, shadow)
    s.render(os.path.join(OUT, f"sheet6_map_{key}_{draw.__name__}.png"))
