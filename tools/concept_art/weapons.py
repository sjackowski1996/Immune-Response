"""The 8 weapons, grown from germ parts. Each is about 2 units wide, faces right, and is centred on (0, 0).
GRIP is where a hand holds it, in the weapon's own coordinates.
"""
import math

from ink import *

PINK, PINK_LT, PINK_DK = "#ff7ab0", "#ffc2dc", "#c4437c"
GOLD, GOLD_LT, GOLD_DK = "#ffc93c", "#fff0a8", "#d1881f"
TAN, TAN_LT, TAN_DK = "#d3b48c", "#f3e2c4", "#97704f"
SHOW_SHOTS = True  # draw each weapon mid-attack; the sprite exporter turns this off


def blob(pen, pts, color, shade, depth=0.24, weight=0.045, mid=-50, span=95):
    pen.fill(pts, color)
    pen.crescent(pts, mid, span, depth, shade)
    pen.outline(pts, weight)


def glob(pen, x, y, r, color=GREEN_LT, shade=GREEN):
    pts = ellipse(x, y, r)
    blob(pen, pts, color, shade, 0.35, 0.024)
    pen.fill(ellipse(x - r * 0.3, y + r * 0.35, r * 0.22), WHITE)


def grip(pen, x, y, color=PURPLE_DK, lean=-0.10):
    pen.tube([(x, y), (x + lean * 0.5, y - 0.22), (x + lean, y - 0.44)], 0.12, color, ink=0.055, taper=(1, 1))


def toxin_spitter(pen):
    """Gland pistol: a sac of toxin squeezing out through puckered lips."""
    grip(pen, -0.38, -0.14)
    barrel = smooth([(-0.2, 0.22), (0.30, 0.15), (0.52, 0.22), (0.58, 0.02), (0.52, -0.18), (0.30, -0.12), (-0.2, -0.18)])
    blob(pen, barrel, GREEN, GREEN_DK)
    lips = ellipse(0.58, 0.02, 0.13, 0.27)
    blob(pen, lips, PINK, PINK_DK, 0.3, 0.034)
    pen.fill(ellipse(0.61, 0.02, 0.055, 0.15), INK)
    sac = smooth([(-0.92, 0.10), (-0.72, 0.46), (-0.32, 0.54), (0.02, 0.32), (0.04, -0.06), (-0.28, -0.26), (-0.72, -0.20)])
    blob(pen, sac, PURPLE, PURPLE_DK)
    for x, y, r in ((-0.52, 0.10, 0.09), (-0.24, 0.24, 0.07), (-0.26, 0.0, 0.05)):
        pen.fill(ellipse(x, y, r), GREEN_LT)
    pen.line([(-0.74, 0.18), (-0.62, 0.34), (-0.44, 0.41)], 0.05, PURPLE_LT)
    if SHOW_SHOTS:
        glob(pen, 0.94, 0.0, 0.13)


def spike_protein(pen):
    """Lance: a knotted stalk with a three-pronged protein head."""
    pen.tube([(-0.95, -0.06), (-0.5, 0.05), (-0.05, -0.05), (0.25, 0.0)], 0.10, PINK_DK, ink=0.055, taper=(1, 1))
    for x in (-0.72, -0.42):
        pen.line([(x, 0.09), (x + 0.05, -0.08)], 0.03, PINK_LT, taper=(0.8, 0.8), sub=0)
    for s in (1, -1):
        prong = smooth([(0.12, 0.10 * s), (0.18, 0.36 * s), (0.42, 0.46 * s), (0.72, 0.36 * s), (0.44, 0.27 * s), (0.36, 0.08 * s)])
        blob(pen, prong, PINK, PINK_DK, 0.24, 0.036)
    head = [(0.14, 0.0), (0.24, 0.20), (0.44, 0.21), (1.02, 0.0), (0.44, -0.21), (0.24, -0.20)]
    pen.fill(head, PINK_LT)
    pen.fill([(0.14, 0.0), (1.02, 0.0), (0.44, -0.21), (0.24, -0.20)], PINK)
    pen.outline(head, 0.040, heavy=0.2)
    glob(pen, 0.10, 0.0, 0.14, PINK, PINK_DK)


def spore_cloud(pen):
    """Puffball mortar: a mushroom pod lobbing spores."""
    grip(pen, -0.42, -0.16, TAN_DK)
    stalk = smooth([(-0.78, -0.26), (-0.58, 0.04), (-0.20, 0.24), (0.12, -0.04), (-0.16, -0.28), (-0.52, -0.42)])
    blob(pen, stalk, TAN_LT, TAN)
    cap = smooth([(-0.52, 0.42), (-0.22, 0.58), (0.18, 0.52), (0.42, 0.20), (0.40, -0.18), (0.20, -0.32), (0.0, -0.04), (-0.28, 0.24)])
    blob(pen, cap, TAN, TAN_DK, 0.28)
    for x, y, r in ((-0.16, 0.42, 0.08), (0.14, 0.34, 0.10), (0.24, 0.02, 0.08)):
        pen.fill(ellipse(x, y, r, r * 0.85), INK)
        pen.fill(ellipse(x + 0.015, y - 0.015, r * 0.62, r * 0.5), GREEN_LT)
    for x, y, r in ((0.62, 0.34, 0.15), (0.88, 0.58, 0.10), (0.44, 0.68, 0.10), (0.92, 0.20, 0.07)) if SHOW_SHOTS else ():
        glob(pen, x, y, r)


def enzyme_beam(pen):
    """Ray gland: a glowing enzyme bulb focused by two folds."""
    if SHOW_SHOTS:
        pen.line([(0.40, 0.04), (1.12, 0.04)], 0.13, GOLD, taper=(1, 0.75), sub=0)
        pen.line([(0.40, 0.04), (1.10, 0.04)], 0.06, WHITE, taper=(1, 0.75), sub=0)
    grip(pen, -0.40, -0.14)
    body = smooth([(-0.84, 0.04), (-0.68, 0.34), (-0.24, 0.40), (0.22, 0.24), (0.44, 0.17), (0.44, -0.10), (0.18, -0.18),
                   (-0.26, -0.28), (-0.68, -0.22)])
    blob(pen, body, PURPLE, PURPLE_DK)
    bulb = ellipse(-0.36, 0.06, 0.25)
    blob(pen, bulb, GOLD, GOLD_DK, 0.3, 0.045)
    pen.fill(ellipse(-0.42, 0.14, 0.10, 0.07), GOLD_LT)
    for x, h in ((0.12, 0.31), (0.34, 0.25)):
        blob(pen, ellipse(x, 0.04, 0.075, h), PURPLE_LT, PURPLE, 0.4, 0.030)
    for a in (55, 90, 125) if SHOW_SHOTS else ():  # glow ticks
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        pen.line([(-0.36 + 0.52 * c, 0.10 + 0.46 * s), (-0.36 + 0.68 * c, 0.10 + 0.62 * s)], 0.035, GOLD_DK, taper=(1, 0.6), sub=0)


def toxin_mine(pen):
    """Mine: a lumpy cyst with trigger nubs and a glowing core."""
    for a in range(0, 360, 45):
        c, s = math.cos(math.radians(a + 22)), math.sin(math.radians(a + 22))
        pen.tube([(0.44 * c, 0.44 * s), (0.66 * c, 0.66 * s)], 0.055, PURPLE_LT, ink=0.050, taper=(1, 1))
        blob(pen, ellipse(0.71 * c, 0.71 * s, 0.095), PURPLE_LT, PURPLE, 0.4, 0.028)
    shell = ellipse(0, 0, 0.56)
    blob(pen, shell, PURPLE, PURPLE_DK, 0.22)
    pen.line([(-0.40, 0.12), (-0.32, 0.29), (-0.16, 0.40)], 0.05, PURPLE_LT)
    blob(pen, ellipse(0.02, -0.02, 0.27), GREEN_LT, GREEN, 0.3, 0.05)
    pen.line([(0.02, 0.12), (0.02, -0.04)], 0.045, taper=(1, 0.8), sub=0)
    pen.fill(ellipse(0.02, -0.15, 0.042), INK)


def flagellum_whip(pen):
    """Whip: a long flagellum cracking at the tip."""
    pen.tube([(-0.62, -0.30), (-0.30, 0.20), (0.05, 0.50), (0.42, 0.42), (0.50, 0.08), (0.24, -0.10), (0.10, -0.34),
              (0.40, -0.54), (0.92, -0.36)], 0.11, PURPLE, ink=0.052, taper=(1, 0.35))
    handle = [(-0.92, -0.66), (-0.76, -0.44), (-0.58, -0.22)]
    pen.tube(handle, 0.135, TAN, ink=0.055, taper=(1, 1))
    for x, y in ((-0.84, -0.54), (-0.70, -0.36)):
        pen.line([(x - 0.10, y + 0.07), (x + 0.10, y - 0.07)], 0.034, TAN_DK, taper=(0.9, 0.9), sub=0)
    for dx, dy in ((0.17, 0.02), (0.13, 0.14), (0.02, 0.18)) if SHOW_SHOTS else ():  # crack marks
        pen.line([(0.92 + dx * 0.7, -0.30 + dy * 0.7), (0.92 + dx * 1.5, -0.30 + dy * 1.5)], 0.032, GOLD_DK, taper=(1, 0.6), sub=0)


def virion(pen, x, y, s, rot):
    """One little virus: hexagonal head on spindly legs, with a cross face."""
    p = Pen(pen.sheet, *pen._at([(x, y)])[0], pen.s * s, pen.rot + rot, flip=pen.flip)
    for k in (-1, 1):
        for dx, dy in ((0.62, -0.95), (0.24, -1.12)):
            p.line([(0, -0.45), (dx * k, -0.62), (dx * k * 1.1, dy)], 0.085, taper=(1, 0.8), sub=0)
    hexa = [(0.62 * math.cos(math.radians(a)), 0.12 + 0.66 * math.sin(math.radians(a))) for a in range(30, 390, 60)]
    p.fill(hexa, GOLD)
    p.fill([hexa[5], hexa[0], (0.2, 0.12), hexa[4]], GOLD_DK)
    p.outline(hexa, 0.10, heavy=0.2)
    for k in (-1, 1):
        p.fill(ellipse(0.24 * k, 0.10, 0.17), WHITE)
        p.fill(ellipse(0.24 * k + 0.05, 0.08, 0.085), INK)
        p.line([(0.46 * k, 0.40), (0.07 * k, 0.24)], 0.07, taper=(0.8, 1), sub=0)


def virion_swarm(pen):
    """Hatchery: a ripe pod with little viruses escaping."""
    grip(pen, -0.50, -0.18)
    pod = smooth([(-0.96, 0.02), (-0.80, 0.36), (-0.42, 0.46), (-0.02, 0.34), (0.16, 0.06), (0.0, -0.26), (-0.42, -0.34), (-0.82, -0.26)])
    blob(pen, pod, GREEN, GREEN_DK)
    pen.line([(-0.80, 0.12), (-0.70, 0.27), (-0.52, 0.34)], 0.045, GREEN_LT)
    for x, y, r in ((-0.52, 0.02, 0.15), (-0.18, 0.14, 0.13), (-0.18, -0.14, 0.11)):
        blob(pen, ellipse(x, y, r), INK, INK, weight=0.03)
        pen.fill(ellipse(x + 0.01, y - 0.02, r * 0.55), GOLD)
    if SHOW_SHOTS:
        virion(pen, 0.42, 0.44, 0.26, -0.35)
        virion(pen, 0.82, 0.06, 0.26, -0.15)
        virion(pen, 0.42, -0.30, 0.26, 0.15)


def cell_burst(pen):
    """Blunderbuss: a fat gullet with a flared mouth, spraying globs."""
    grip(pen, -0.54, -0.12, TAN_DK)
    horn = smooth([(-0.80, 0.18), (-0.30, 0.21), (0.05, 0.28), (0.30, 0.52), (0.38, 0.05), (0.30, -0.42), (0.05, -0.18),
                   (-0.30, -0.12), (-0.80, -0.10), (-0.92, 0.04)])
    blob(pen, horn, GREEN, GREEN_DK, 0.2)
    for x, h in ((-0.56, 0.19), (-0.22, 0.21)):
        blob(pen, ellipse(x, 0.04, 0.07, h), TAN, TAN_DK, 0.4, 0.030)
    blob(pen, ellipse(0.32, 0.05, 0.17, 0.48), PINK, PINK_DK, 0.3, 0.036)
    pen.fill(ellipse(0.35, 0.05, 0.075, 0.33), INK)
    for x, y, r in ((0.64, 0.42, 0.10), (0.92, 0.26, 0.11), (0.66, 0.10, 0.12), (0.94, -0.10, 0.10), (0.64, -0.28, 0.10)) if SHOW_SHOTS else ():
        glob(pen, x, y, r)


WEAPONS = (toxin_spitter, spike_protein, spore_cloud, enzyme_beam, toxin_mine, flagellum_whip, virion_swarm, cell_burst)
GRIP = {toxin_spitter: (-0.42, -0.34), spike_protein: (-0.55, 0.02), spore_cloud: (-0.46, -0.36), enzyme_beam: (-0.44, -0.34),
        toxin_mine: (0, -0.56), flagellum_whip: (-0.76, -0.44), virion_swarm: (-0.54, -0.38), cell_burst: (-0.58, -0.32)}


def held(weapon, side, shoulder_y, hand, scale=0.62, rot=0.0):
    """A germ item: a stubby pseudopod arm gripping a weapon. side is 1 (right) or -1 (left, mirrored)."""
    hx, hy = hand

    def item(pen, layer, v):
        if layer == "back":
            pen.tube([(0.55 * side, shoulder_y), (0.95 * side, shoulder_y - 0.06), (hx * side, hy)], 0.10, GREEN, ink=0.05,
                     taper=(1, 0.9))
        if layer == "front":
            gx, gy = GRIP[weapon]
            c, s = math.cos(rot), math.sin(rot)
            ox, oy = scale * (gx * c - gy * s), scale * (gx * s + gy * c)
            (wx, wy), = pen._at([((hx - ox) * side, hy - oy)])
            weapon(Pen(pen.sheet, wx, wy, pen.s * scale, rot * side, flip=side < 0))
            blob(pen, ellipse(hx * side, hy, 0.15, 0.135), GREEN, GREEN_DK, 0.3, 0.042)
    return item
