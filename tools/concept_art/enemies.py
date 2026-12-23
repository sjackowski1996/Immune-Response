"""Immune-system enemies. Pale blue and white with dark blue "brain" nuclei, so they never read as the green germ."""
import math

from ink import *

CELL, CELL_LT, CELL_DK = "#cfe4ff", "#f6f9ff", "#93b4ea"
NUC, NUC_LT, NUC_DK = "#5670cf", "#8ea6f2", "#37469a"
RED, RED_DK, MOUTH = "#ff4a5a", "#b3243a", "#5b1530"


def polar(fn, n=72, sx=1.0, sy=1.0):
    return [(sx * fn(a) * math.cos(a), sy * fn(a) * math.sin(a)) for a in (math.tau * i / n for i in range(n))]


def eye(pen, x, y, r, look=(-0.05, -0.02), pupil=0.38, iris=None):
    white = ellipse(x, y, r)
    pen.fill(white, WHITE)
    pen.crescent(white, 90, 75, 0.35, SHADE_WHITE)
    px, py = x + look[0], y + look[1]
    if iris:
        pen.fill(ellipse(px, py, r * 0.58), iris)
    pen.fill(ellipse(px, py, r * pupil), INK)
    pen.fill(ellipse(px - r * 0.13, py + r * 0.16, r * 0.12), WHITE)
    pen.outline(white, 0.032, heavy=0.2)


def nucleus(pen, lobes):
    """Linked dark blue lobes seen through the cell, like an exposed brain."""
    for (x0, y0, _), (x1, y1, _) in zip(lobes, lobes[1:]):
        pen.line([(x0, y0), (x1, y1)], 0.10, NUC_DK, taper=(1, 1), sub=0)
    for x, y, r in lobes:
        pen.fill(ellipse(x, y, r + 0.035, (r + 0.035) * 0.9), NUC_DK)
    for (x0, y0, _), (x1, y1, _) in zip(lobes, lobes[1:]):
        pen.line([(x0, y0), (x1, y1)], 0.065, NUC, taper=(1, 1), sub=0)
    for x, y, r in lobes:
        pen.fill(ellipse(x, y, r, r * 0.9), NUC)
        pen.fill(ellipse(x - r * 0.3, y + r * 0.32, r * 0.34, r * 0.22), NUC_LT)


def teeth(pen, xs, y, h, width, up=False):
    """Blunt triangular teeth along a jaw line. y may be a function of x."""
    for x in xs:
        base = y(x) if callable(y) else y
        tip = base + (h if up else -h)
        pen.fill([(x - width / 2, base), (x - width * 0.12, tip), (x + width * 0.12, tip), (x + width / 2, base)], WHITE)


def antibody(pen):
    """Swarm drone: a shouting little Y with grabby tips."""
    stem = [(0, 0.05), (0.02, -0.45), (-0.02, -0.92)]
    arms = [[(0.02 * s, -0.02), (0.36 * s, 0.34), (0.60 * s, 0.70)] for s in (-1, 1)]
    claws = [[(0.60 * s, 0.70), (0.60 * s + d[0], 0.70 + d[1])] for s in (-1, 1) for d in ((-0.12 * s, 0.24), (0.24 * s, 0.10))]
    parts = [(stem, 0.23), (arms[0], 0.21), (arms[1], 0.21)] + [(c, 0.10) for c in claws]
    blob = ellipse(0, 0.02, 0.44, 0.40)
    for pts, w in parts:
        pen.line(pts, w + 0.055, INK, taper=(1, 1), sub=8 if len(pts) > 2 else 0)
    pen.fill(ellipse(0, 0.02, 0.495, 0.455), INK)
    for pts, w in parts:
        pen.line(pts, w, NUC_LT if w == 0.10 else CELL, taper=(1, 1), sub=8 if len(pts) > 2 else 0)
    pen.fill(blob, CELL)
    # shade down the right side, tip bands, stem stripes
    pen.line([(0.15, -0.40), (0.15, -0.70), (0.11, -0.98)], 0.07, CELL_DK, taper=(0.5, 0.7))
    pen.crescent(blob, -45, 60, 0.16, CELL_DK)
    for s in (-1, 1):
        pen.line([(0.60 * s - 0.13, 0.55 + 0.10 * s), (0.60 * s + 0.13, 0.55 - 0.10 * s)], 0.045, NUC, taper=(1, 1), sub=0)
    pen.line([(-0.13, -0.62), (0.13, -0.62)], 0.030, NUC, taper=(0.8, 0.8), sub=0)
    pen.line([(-0.13, -0.76), (0.13, -0.76)], 0.030, NUC, taper=(0.8, 0.8), sub=0)
    eye(pen, -0.18, 0.12, 0.165, (-0.03, -0.02))
    eye(pen, 0.17, 0.12, 0.150, (-0.03, -0.02))
    pen.line([(-0.40, 0.36), (-0.20, 0.30), (-0.04, 0.19)], 0.048, taper=(0.6, 0.9))
    pen.line([(0.04, 0.19), (0.20, 0.29), (0.38, 0.34)], 0.048, taper=(0.9, 0.6))
    mouth = smooth([(-0.15, -0.14), (0.0, -0.11), (0.15, -0.14), (0.11, -0.29), (0, -0.33), (-0.11, -0.29)])
    pen.fill(mouth, MOUTH)
    pen.fill([(-0.11, -0.13), (0.11, -0.13), (0.09, -0.185), (-0.09, -0.185)], WHITE)
    pen.outline(mouth, 0.026, heavy=0.1)


# Neutrophil spikes: (angle on the body, length, base width, how far it sweeps back). He faces left.
SPIKES = {
    "swept": [(120, 0.46, 0.46, 0.7), (-60, 0.44, 0.44, 0.7), (88, 0.62, 0.52, 0.7), (-28, 0.58, 0.50, 0.6),
              (54, 0.74, 0.54, 0.6), (4, 0.68, 0.52, 0.4), (28, 0.80, 0.56, 0.4)],
    "burr": [(8 + i * 30, 0.46 if i % 2 else 0.34, 0.46, 0.0) for i in range(12)],
    "horns": [(154, 0.58, 0.56, 0.0), (108, 0.74, 0.62, 0.0), (58, 0.74, 0.62, 0.0), (12, 0.66, 0.58, 0.0),
              (-34, 0.54, 0.54, 0.0), (206, 0.48, 0.50, 0.0)],
}


def spike(pen, deg, length, width, sweep, color, shade):
    """Cone rooted inside the body, so the body outline covers its base."""
    a = math.radians(deg)
    bx, by = 0.93 * math.cos(a), 0.87 * math.sin(a)
    dx, dy = math.cos(a) + sweep, math.sin(a)
    n = math.hypot(dx, dy)
    dx, dy = dx / n, dy / n
    nx, ny = -math.sin(a) * width / 2, math.cos(a) * width / 2
    tip = (bx + dx * (length + 0.06), by + dy * (length + 0.06))
    p, q = (bx + nx, by + ny), (bx - nx, by - ny)
    pen.fill([p, tip, q], color)
    pen.fill([(bx, by), tip, p if ny < 0 else q], shade)
    pen.line([p, tip], 0.036, taper=(1, 0.9), sub=0)
    pen.line([tip, q], 0.036, taper=(0.9, 1), sub=0)


def neutrophil(pen, spikes="burr"):
    """Charger: leaning in, gritted teeth, three-lobed brain. spikes: a SPIKES style ("burr" was chosen), or None for the plain one."""
    if spikes:
        colors = {"swept": (NUC_LT, NUC), "burr": (CELL_LT, CELL_DK), "horns": ("#f3e2c4", "#c9a57c")}[spikes]
        for s in SPIKES[spikes]:
            spike(pen, *s, *colors)
    else:
        for y, ln in ((0.42, 0.42), (0.02, 0.58), (-0.40, 0.40)):  # rush lines trailing behind
            pen.line([(1.16, y), (1.16 + ln, y + 0.03)], 0.040, CELL_DK, taper=(1, 0.2), sub=0)
    body = ellipse(0, 0, 1.0, 0.94, 96) if spikes else polar(lambda a: 0.98 + 0.022 * math.sin(7 * a) + 0.02 * math.sin(3 * a + 1), 96, 1.04, 0.95)
    pen.fill(body, CELL)
    pen.crescent(body, -45, 105, 0.17, CELL_DK)
    nucleus(pen, [(-0.44, 0.56, 0.17), (0.00, 0.68, 0.19), (0.42, 0.54, 0.17)])
    for x, y, r in ((0.74, 0.12, 0.05), (0.62, -0.42, 0.06), (0.80, -0.16, 0.04)):
        pen.fill(ellipse(x, y, r), NUC_LT)
    pen.outline(body, 0.056, heavy=0.22)
    eye(pen, -0.42, 0.10, 0.23, (-0.08, -0.03))
    eye(pen, 0.10, 0.10, 0.22, (-0.08, -0.03))
    pen.line([(-0.74, 0.40), (-0.46, 0.34), (-0.20, 0.17)], 0.072, taper=(0.5, 0.9))
    pen.line([(-0.12, 0.17), (0.14, 0.33), (0.40, 0.38)], 0.072, taper=(0.9, 0.5))
    grit = smooth([(-0.56, -0.30), (-0.16, -0.25), (0.26, -0.30), (0.30, -0.42), (0.22, -0.54), (-0.16, -0.50), (-0.52, -0.54),
                   (-0.60, -0.42)])
    pen.fill(grit, WHITE)
    pen.line([(-0.58, -0.42), (-0.16, -0.375), (0.28, -0.42)], 0.020, taper=(1, 1))
    for x in (-0.40, -0.24, -0.08, 0.08):
        pen.line([(x, -0.27), (x, -0.51)], 0.018, taper=(1, 1), sub=0)
    pen.outline(grit, 0.036, heavy=0.1)


def macrophage(pen):
    """Tank: a slow, hungry blob reaching out to swallow you."""
    # Lopsided on purpose: one arm raised, one sweeping low, over a heavy spreading base.
    body = smooth([(0.0, 1.00), (0.45, 0.95), (0.80, 0.72), (0.98, 0.42), (1.18, 0.46), (1.32, 0.76), (1.52, 0.90), (1.70, 0.74),
                   (1.62, 0.40), (1.40, 0.06), (1.26, -0.28), (1.34, -0.62), (1.24, -0.92), (0.80, -1.04), (0.2, -1.06),
                   (-0.5, -1.06), (-0.95, -1.02), (-1.30, -0.98), (-1.66, -0.92), (-1.82, -0.68), (-1.66, -0.46),
                   (-1.36, -0.48), (-1.14, -0.30), (-1.06, 0.10), (-0.96, 0.46), (-0.76, 0.76), (-0.42, 0.96)])
    pen.fill(body, CELL)
    pen.crescent(body, -62, 48, 0.15, CELL_DK)
    nucleus(pen, [(-0.34, 0.68, 0.17), (-0.08, 0.76, 0.19), (0.20, 0.72, 0.18)])
    for x, y, r in ((0.80, 0.02, 0.07), (0.94, -0.44, 0.06), (-0.92, -0.10, 0.06), (-0.88, -0.66, 0.08), (0.60, 0.50, 0.05)):
        pen.fill(ellipse(x, y, r), CELL_LT)
        pen.outline(ellipse(x, y, r), 0.014, CELL_DK, heavy=0)
    pen.outline(body, 0.060, heavy=0.22)
    # Sleepy, hungry eyes: heavy lids.
    for x, r in ((-0.33, 0.215), (0.30, 0.20)):
        eye(pen, x, 0.30, r, (-0.02, -0.06))
        lid = ellipse(x, 0.30, r, n=24, a0=math.radians(12), a1=math.radians(168))
        pen.fill(lid, CELL_DK)
        pen.line([lid[0], lid[-1]], 0.034, taper=(1, 1), sub=0)
        pen.line(lid, 0.032, taper=(1, 1), sub=0)
    mouth = smooth([(-0.60, -0.06), (0.0, -0.01), (0.60, -0.06), (0.62, -0.36), (0.36, -0.68), (0, -0.76), (-0.36, -0.68),
                    (-0.62, -0.36)])
    pen.fill(mouth, MOUTH)
    pen.fill(smooth([(-0.34, -0.60), (-0.10, -0.42), (0.22, -0.44), (0.38, -0.60), (0.10, -0.73), (-0.12, -0.73)]), RED)
    teeth(pen, (-0.44, -0.27), lambda x: -0.035, 0.15, 0.17)
    teeth(pen, (0.24, 0.42), lambda x: -0.035, 0.15, 0.17)
    pen.outline(mouth, 0.045, heavy=0.15)
    # A swallowed scrap of germ, and some drool.
    scrap = smooth([(-0.04, -0.34), (0.12, -0.28), (0.20, -0.40), (0.08, -0.52), (-0.08, -0.47)])
    pen.fill(scrap, GREEN)
    pen.outline(scrap, 0.024, heavy=0.1)
    drool = smooth([(0.50, -0.48), (0.59, -0.46), (0.60, -0.72), (0.55, -0.82), (0.49, -0.72)])
    pen.fill(drool, CELL_LT)
    pen.outline(drool, 0.020, NUC)


def giant_leukocyte(pen):
    """Boss: hulking cell with a bristling crown, clenched fists and red eyes."""
    def r(a):
        up = max(0, math.sin(a))
        return 1.0 + 0.12 * up * math.cos(10 * (a - math.pi / 2))

    body = polar(r, 132, 1.12, 1.02)
    for s in (-1, 1):  # arms behind the body
        pen.tube([(0.86 * s, 0.10), (1.28 * s, 0.02), (1.36 * s, -0.38)], 0.20, CELL_DK if s > 0 else CELL, ink=0.055,
                 taper=(1, 0.9))
    pen.fill(body, CELL)
    pen.crescent(body, -45, 100, 0.17, CELL_DK)
    nucleus(pen, [(-0.60, 0.50, 0.16), (-0.23, 0.63, 0.20), (0.21, 0.63, 0.20), (0.58, 0.50, 0.16)])
    pen.outline(body, 0.052, heavy=0.22)
    for s in (-1, 1):  # fists in front
        fist = ellipse(1.34 * s, -0.56, 0.31, 0.28)
        pen.fill(fist, CELL)
        pen.crescent(fist, -45, 90, 0.26, CELL_DK)
        pen.outline(fist, 0.046)
        for k in (-0.10, 0.04):
            pen.line([(1.34 * s + k, -0.40), (1.34 * s + k + 0.02, -0.57)], 0.026, taper=(0.9, 0.5), sub=0)
    eye(pen, -0.36, 0.10, 0.225, (0.0, -0.03), pupil=0.26, iris=RED)
    eye(pen, 0.36, 0.10, 0.225, (-0.04, -0.03), pupil=0.26, iris=RED)
    pen.line([(-0.78, 0.42), (-0.44, 0.34), (-0.08, 0.10)], 0.088, taper=(0.5, 1))
    pen.line([(0.08, 0.10), (0.44, 0.34), (0.78, 0.42)], 0.088, taper=(1, 0.5))
    # Scar across his left eye socket.
    pen.line([(0.62, 0.30), (0.70, 0.02), (0.64, -0.24)], 0.028, NUC_DK)
    for y in (0.14, -0.02, -0.16):
        pen.line([(0.61, y), (0.75, y + 0.02)], 0.020, NUC_DK, taper=(0.7, 0.7), sub=0)
    # Underbite scowl.
    mouth = smooth([(-0.52, -0.52), (-0.28, -0.36), (0, -0.31), (0.28, -0.36), (0.52, -0.52), (0.46, -0.66), (0.22, -0.60),
                    (0, -0.58), (-0.22, -0.60), (-0.46, -0.66)])
    pen.fill(mouth, MOUTH)
    teeth(pen, (-0.36, 0.36), -0.625, 0.19, 0.16, up=True)
    teeth(pen, (-0.18, 0.0, 0.18), -0.595, 0.13, 0.15, up=True)
    pen.outline(mouth, 0.042, heavy=0.15)
