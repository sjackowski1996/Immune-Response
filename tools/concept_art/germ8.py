"""Figure-8 germ (from sheet 1's rod): two lobes with a pinched waist and flagella underneath."""
import math

from germ import face
from ink import *
from items import HEAD_ITEMS

# top/bottom = lobe (centre y, x radius, y radius); waist = (y, half width)
# flagella = (start x, bend direction, length, thickness)
VARIANTS = {
    # Even 8: matching lobes, clear pinch, three wavy tails.
    "even": dict(top=(0.66, 0.84, 0.78), bottom=(-0.72, 0.84, 0.74), waist=(-0.03, 0.45), wrap=42, face=(0.02, 0.70, 0.98),
                 flagella=[(-0.42, -1, 0.80, 0.075), (0.02, 1, 0.95, 0.085), (0.44, 1, 0.80, 0.075)],
                 spots=[(-0.42, -0.60, 0.13), (-0.12, -0.98, 0.08), (0.36, -0.82, 0.14), (0.10, -0.52, 0.07)]),
    # Big head: heavy brow lobe on a small base, four stubby tails like legs.
    "head": dict(top=(0.46, 1.10, 0.96), bottom=(-0.92, 0.66, 0.54), waist=(-0.45, 0.40), wrap=42, face=(0.03, 0.50, 1.22),
                 flagella=[(-0.44, -1, 0.52, 0.090), (-0.15, -1, 0.62, 0.095), (0.17, 1, 0.62, 0.095), (0.46, 1, 0.52, 0.090)],
                 spots=[(-0.30, -0.88, 0.11), (0.02, -1.14, 0.07), (0.28, -0.98, 0.12), (0.62, 1.08, 0.08)]),
    # Hourglass: extreme pinch, wide heavy base, long sweeping tails.
    "pinch": dict(top=(0.78, 0.80, 0.72), bottom=(-0.66, 1.04, 0.80), waist=(0.11, 0.28), wrap=50, face=(0.02, 0.80, 0.93),
                  flagella=[(-0.58, -1, 0.80, 0.080), (-0.16, 1, 0.98, 0.090), (0.24, 1, 0.98, 0.090), (0.62, 1, 0.80, 0.080)],
                  spots=[(-0.58, -0.62, 0.15), (-0.24, -0.98, 0.09), (0.46, -0.86, 0.16), (0.12, -0.46, 0.08), (0.66, -0.46, 0.07)]),
}
# The chosen design: the even body on the big-head version's four stubby legs.
VARIANTS["final"] = dict(VARIANTS["even"], flagella=[(-0.56, -1, 0.52, 0.090), (-0.20, -1, 0.62, 0.095),
                                                     (0.20, 1, 0.62, 0.095), (0.56, 1, 0.52, 0.090)])


def lobe(cy, rx, ry, a0, a1, n=11):
    return [(rx * math.cos(math.radians(a0 + (a1 - a0) * i / (n - 1))),
             cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / (n - 1)))) for i in range(n)]


def body(v):
    wy, w = v["waist"]
    k = v["wrap"]
    return smooth(lobe(*v["top"], -k, 180 + k) + [(-w, wy)] + lobe(*v["bottom"], 180 - k, 360 + k) + [(w, wy)], sub=8)


def flagellum(pen, x, y, side, length, thick):
    """Wavy tail hanging from the underside, curling at the tip."""
    pts = [(x, y + 0.25)]
    for i in range(1, 15):
        u = i / 14
        wave = 0.105 * math.sin(u * math.tau * 1.15) * min(1, u * 3)
        pts.append((x + side * (wave + 0.30 * u ** 3), y - length * u))
    pen.tube(pts, thick, PURPLE)


def germ8(sheet, kind, x, y, scale=1.0, seed=1, items=(), legs=True, bald=False):
    v = VARIANTS[kind]
    shape = body(v)
    pen = Pen(sheet, x, y, scale, seed=seed)
    by, brx, bry = v["bottom"]
    ty, trx, try_ = v["top"]

    for item in reversed(items):  # last worn = outermost, so it goes furthest back
        item(pen, "back", v)
    for fx, side, length, thick in v["flagella"] if legs else ():
        edge = by - bry * math.sqrt(max(0, 1 - (fx / brx) ** 2))
        flagellum(pen, fx, edge, side, length, thick)

    hairs = () if bald or HEAD_ITEMS & set(items) else (64, 84, 104, 124)
    for i, deg in enumerate(hairs):
        a = math.radians(deg)
        ex, ey = trx * math.cos(a), ty + try_ * math.sin(a)
        dx, dy, ln = math.cos(a), math.sin(a), 0.20 + 0.06 * (i % 2)
        pen.tube([(ex - dx * 0.1, ey - dy * 0.1), (ex + dx * ln * 0.6, ey + dy * ln * 0.6),
                  (ex + dx * ln - 0.05, ey + dy * ln)], 0.042, GREEN_DK, ink=0.035, taper=(1, 0.8))

    pen.fill(shape, GREEN)
    # Each lobe is shaded on its own so the pinch reads as volume.
    k = v["wrap"]
    for (cy, rx, ry), lo, hi in ((v["top"], -k, 42), (v["bottom"], -112, k - 8)):
        pen.crescent(ellipse(0, cy, rx, ry, 180), (lo + hi) / 2, (hi - lo) / 2, 0.17, GREEN_DK)
    # Shadow the head lobe casts on the waist.
    wy, w = v["waist"]
    us = [i / 12 * 2 - 1 for i in range(13)]
    pen.fill([(w * 1.02 * u, wy + 0.05 - 0.05 * (1 - u * u)) for u in us]
             + [(w * 1.08 * u, wy - 0.07 - 0.07 * (1 - u * u)) for u in reversed(us)], GREEN_DK)
    for sx, sy, sr in v["spots"]:
        pen.fill(ellipse(sx, sy, sr, sr * 0.88), PURPLE)
        pen.fill(ellipse(sx - sr * 0.32, sy + sr * 0.32, sr * 0.30, sr * 0.22), PURPLE_LT)
    for cy, rx, ry in (v["top"], v["bottom"]):
        pen.line([(rx * 0.80 * math.cos(math.radians(a)), cy + ry * 0.80 * math.sin(math.radians(a)))
                  for a in (128, 146, 164)], 0.045, GREEN_LT, taper=(0.6, 0.6))
    pen.outline(shape, 0.056, heavy=0.22)
    for item in items:
        item(pen, "body", v)
    fx, fy, fs = v["face"]
    face(pen.child(fx, fy, fs), 0, 0)
    for item in items:
        item(pen, "front", v)
