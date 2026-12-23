"""The player germ: three candidate body shapes sharing one serious face."""
import math

from ink import *


def body_round():
    pts = []
    for i in range(24):
        a = math.tau * i / 24
        r = 1 + 0.025 * math.sin(2 * a + 0.6) + 0.02 * math.sin(3 * a + 1)
        pts.append((1.04 * r * math.cos(a), 0.97 * r * math.sin(a)))
    return smooth(pts, sub=5)


def body_rod():
    # Upright pill with a slight lean and a heavier bottom.
    return smooth([(0.08, 1.30), (0.52, 1.16), (0.76, 0.72), (0.78, 0.15), (0.80, -0.42), (0.68, -0.92), (0.30, -1.20),
                   (-0.18, -1.22), (-0.62, -0.98), (-0.80, -0.50), (-0.77, 0.10), (-0.72, 0.68), (-0.42, 1.14)])


def body_lumpy():
    return smooth([(0.10, 1.02), (0.50, 0.90), (0.78, 0.62), (0.86, 0.26), (1.12, -0.06), (1.18, -0.48), (0.90, -0.82),
                   (0.46, -0.80), (0.08, -0.94), (-0.38, -0.84), (-0.82, -0.88), (-1.14, -0.56), (-1.08, -0.14),
                   (-0.84, 0.16), (-0.86, 0.56), (-0.60, 0.88), (-0.24, 0.88)])


BODIES = {
    # face = eye-line centre; tail = where the flagellum joins; spots = (x, y, r)
    "round": dict(shape=body_round, face=(0.06, 0.14), tail=(-0.86, -0.36),
                  spots=[(-0.76, -0.42, 0.10), (0.56, 0.68, 0.08), (0.66, -0.44, 0.12), (0.40, -0.66, 0.07)],
                  hairs=[62, 84, 108, 132], shine=[(-0.74, 0.12), (-0.70, -0.06), (-0.62, -0.20)]),
    "rod": dict(shape=body_rod, face=(0.05, 0.42), tail=(-0.56, -0.92),
                spots=[(-0.44, -0.34, 0.12), (-0.22, -0.68, 0.08), (0.40, -0.56, 0.13), (0.10, -0.40, 0.06)],
                hairs=[70, 86, 103, 120], shine=[(-0.50, 0.92), (-0.60, 0.70), (-0.63, 0.44)]),
    "lumpy": dict(shape=body_lumpy, face=(0.02, 0.22), tail=(-1.00, -0.50),
                  spots=[(-0.80, -0.46, 0.13), (-0.52, -0.64, 0.07), (0.86, -0.42, 0.12), (0.58, -0.62, 0.07)],
                  hairs=[60, 80, 102, 124], shine=[(-0.66, 0.62), (-0.71, 0.44), (-0.69, 0.28)]),
}


def edge_point(shape, deg):
    """Point on the outline closest to an angle seen from the shape's centre, plus the outward direction."""
    a = math.radians(deg)
    best = max(shape, key=lambda p: math.cos(math.atan2(p[1], p[0]) - a))
    return best, (math.cos(a), math.sin(a))


def eye(pen, x, y, r, look=(0.05, -0.02)):
    white = ellipse(x, y, r, r * 1.04)
    pen.fill(white, WHITE)
    # soft shade under the brow
    pen.crescent(white, 90, 75, 0.38, SHADE_WHITE)
    px, py = x + look[0], y + look[1]
    pen.fill(ellipse(px, py, r * 0.40), INK)
    pen.fill(ellipse(px - r * 0.13, py + r * 0.15, r * 0.12), WHITE)
    pen.outline(white, 0.030, heavy=0.2)


def face(pen, x, y):
    eye(pen, x - 0.31, y, 0.275)
    eye(pen, x + 0.31, y, 0.255)
    # Heavy flat brows pressing down on the eyes: serious, not furious.
    pen.line([(x - 0.62, y + 0.285), (x - 0.34, y + 0.295), (x - 0.06, y + 0.235)], 0.068, taper=(0.55, 0.8))
    pen.line([(x + 0.07, y + 0.235), (x + 0.32, y + 0.285), (x + 0.58, y + 0.275)], 0.068, taper=(0.8, 0.55))
    # Flat, unimpressed mouth with a slight drop at the ends.
    pen.line([(x - 0.21, y - 0.455), (x - 0.08, y - 0.425), (x + 0.10, y - 0.425), (x + 0.23, y - 0.465)], 0.042,
             taper=(0.6, 0.6))
    pen.line([(x - 0.04, y - 0.56), (x + 0.07, y - 0.565)], 0.022, GREEN_DK)


def germ(sheet, kind, x, y, scale=1.0, seed=1):
    b = BODIES[kind]
    shape = b["shape"]()
    pen = Pen(sheet, x, y, scale, seed=seed)

    # Behind the body: flagellum tail and short hairs (pili).
    tx, ty = b["tail"]
    pen.tube([(tx + 0.2, ty + 0.05), (tx - 0.16, ty - 0.10), (tx - 0.34, ty + 0.12), (tx - 0.54, ty + 0.06),
              (tx - 0.62, ty - 0.16), (tx - 0.82, ty - 0.14)], 0.075, PURPLE)
    for i, deg in enumerate(b["hairs"]):
        (ex, ey), (dx, dy) = edge_point(shape, deg)
        ln = 0.20 + 0.05 * (i % 2)
        pen.tube([(ex - dx * 0.1, ey - dy * 0.1), (ex + dx * ln * 0.6, ey + dy * ln * 0.6),
                  (ex + dx * ln - 0.05, ey + dy * ln)], 0.042, GREEN_DK, ink=0.035, taper=(1, 0.8))

    pen.fill(shape, GREEN)
    pen.crescent(shape, -48, 100, 0.20, GREEN_DK)
    for sx, sy, sr in b["spots"]:
        spot = ellipse(sx, sy, sr, sr * 0.88)
        pen.fill(spot, PURPLE)
        pen.fill(ellipse(sx - sr * 0.32, sy + sr * 0.32, sr * 0.30, sr * 0.22), PURPLE_LT)
    pen.line(b["shine"], 0.050, GREEN_LT, taper=(0.6, 0.6))
    pen.outline(shape, 0.056, heavy=0.22)
    face(pen, *b["face"])
