"""Store items the germ wears. Each item draws in up to three passes:
"back" (behind the body), "body" (over the body, under the face) and "front" (over everything).
Coordinates are the germ's own, sized for the "final" body in germ8.py.
"""
import math

from ink import *

SHELL, SHELL_LT, SHELL_DK = "#d3b48c", "#f3e2c4", "#97704f"


def antennae(pen, layer, v):
    """Quorum Sensing: two feelers with glowing tips (head slot, replaces the hairs)."""
    if layer != "back":
        return
    for side in (-1, 1):
        pen.tube([(0.26 * side, 1.25), (0.36 * side, 1.58), (0.62 * side, 1.72)], 0.05, GREEN_DK, taper=(1, 0.8))
        tip = ellipse(0.68 * side, 1.76, 0.15)
        pen.fill(tip, PURPLE_LT)
        pen.crescent(tip, -45, 90, 0.35, PURPLE)
        pen.fill(ellipse(0.68 * side - 0.05, 1.81, 0.04), WHITE)
        pen.outline(tip, 0.032)
        for r in (0.27, 0.37):  # signal waves
            a = 0.35 if side > 0 else math.pi - 0.35
            pen.line(ellipse(0.68 * side, 1.76, r, n=9, a0=a - 0.5, a1=a + 0.5), 0.026, PURPLE, sub=0)


def armour(pen, layer, v):
    """Endospore: tough spore-coat plates wrapped around the belly (body slot)."""
    if layer != "body":
        return
    cy, rx, ry = v["bottom"]

    def half(y):
        return rx * 1.05 * math.sqrt(max(0, 1 - ((y - cy) / (ry * 1.05)) ** 2))

    us = [i / 14 * 2 - 1 for i in range(15)]
    # Lower plate first so the upper one overlaps it.
    for y1, y2 in ((-0.74, -1.10), (-0.36, -0.80)):
        sag = 0.13
        top = [(half(y1) * u, y1 - sag * (1 - u * u)) for u in us]
        right = [(half(y1 + (y2 - y1) * t), y1 + (y2 - y1) * t) for t in (0.25, 0.5, 0.75)]
        low = [(half(y2) * u, y2 - sag * (1 - u * u)) for u in reversed(us)]
        left = [(-x, y) for x, y in reversed(right)]
        plate = top + right + low + left
        pen.fill(plate, SHELL)
        pen.fill([(x, y + 0.11) for x, y in reversed(low)] + low, SHELL_DK)
        pen.line([(half(y1) * u * 0.9, y1 - 0.09 - sag * (1 - u * u)) for u in (-0.85, -0.6, -0.3)], 0.035, SHELL_LT)
        for u in (-0.55, 0.0, 0.55) if y1 > -0.5 else ():  # rivets on the upper plate only
            pen.fill(ellipse(half(y1) * u, y2 + 0.205 - sag * (1 - u * u), 0.042), INK)
        pen.outline(plate, 0.045, heavy=0.2)


def toxin_sac(pen, layer, v):
    """Exotoxin Gland: a swollen sac plugged into his side (side slot)."""
    if layer != "front":
        return
    pen.tube([(0.50, 0.00), (0.72, 0.16), (0.98, 0.08)], 0.06, GREEN_DK, taper=(1, 1))
    sac = smooth([(1.02, 0.16), (1.18, 0.02), (1.30, -0.24), (1.20, -0.50), (0.98, -0.56), (0.78, -0.44), (0.74, -0.20),
                  (0.86, 0.04)])
    pen.fill(sac, PURPLE)
    pen.crescent(sac, -45, 95, 0.24, PURPLE_DK)
    for x, y, r in ((0.94, -0.32, 0.07), (1.08, -0.16, 0.05), (1.08, -0.42, 0.04)):
        pen.fill(ellipse(x, y, r), GREEN_LT)
    pen.line([(0.86, -0.18), (0.90, -0.04), (0.98, 0.05)], 0.035, PURPLE_LT)
    pen.outline(sac, 0.046)
    drop = smooth([(1.02, -0.66), (1.09, -0.80), (1.02, -0.87), (0.95, -0.80)])
    pen.fill(drop, GREEN_LT)
    pen.outline(drop, 0.020)


def capsule(pen, layer, v):
    """Capsule: a see-through bubble around the body; the legs stay free (aura slot)."""
    bubble = ellipse(0, 0.03, 1.42, 1.58, 72)
    if layer == "back":  # tint stays behind him so his face keeps full contrast
        pen.fill(bubble, GREEN_LT, opacity=0.35)
    if layer != "front":
        return
    pen.outline(bubble, 0.034, GREEN_LT, heavy=0.1)
    pen.outline(ellipse(0, 0.03, 1.47, 1.63, 72), 0.018, GREEN_DK, heavy=0.2)
    pen.line([(1.30 * math.cos(math.radians(a)), 0.03 + 1.45 * math.sin(math.radians(a))) for a in (136, 150, 166)],
             0.060, WHITE, taper=(0.5, 0.5))
    pen.fill(ellipse(1.30 * math.cos(math.radians(178)), 0.03 + 1.45 * math.sin(math.radians(178)), 0.055), WHITE)


GOLD, GOLD_LT, GOLD_DK = "#ffc93c", "#fff0a8", "#d1881f"
TEAL, TEAL_LT, TEAL_DK = "#3fc9a8", "#a4f2dc", "#238a78"
IRON, IRON_LT, IRON_DK = "#e8703a", "#ffb388", "#a8451c"
PINK, PINK_DK = "#ff7ab0", "#c4437c"


def slime_coat(pen, layer, v):
    """Glycocalyx Coat: a glossy slime collar dripping down from his waist."""
    if layer != "body":
        return
    goo = smooth([(-0.50, 0.10), (0.0, 0.03), (0.50, 0.10), (0.66, -0.16), (0.74, -0.42), (0.62, -0.62), (0.50, -0.40),
                  (0.36, -0.34), (0.26, -0.70), (0.12, -0.72), (0.06, -0.36), (-0.10, -0.32), (-0.20, -0.52), (-0.33, -0.52),
                  (-0.40, -0.34), (-0.52, -0.42), (-0.60, -0.80), (-0.74, -0.76), (-0.72, -0.40), (-0.64, -0.12)])
    pen.fill(goo, GREEN_LT)
    pen.line([(0.56, -0.08), (0.64, -0.28), (0.64, -0.50)], 0.045, GREEN, taper=(0.5, 0.7))
    pen.line([(-0.42, -0.06), (-0.18, -0.12), (0.06, -0.12)], 0.040, WHITE)
    pen.outline(goo, 0.040, heavy=0.2)


def plasmid(pen, layer, v):
    """Plasmid Swap: a ring of DNA hovering over his head."""
    def ring(a0, a1, off):
        return [(0.50 * math.cos(a), 1.66 + 0.15 * math.sin(a) + off * 0.045 * math.sin(a * 6))
                for a in (a0 + (a1 - a0) * i / 40 for i in range(41))]
    span = (0, math.pi) if layer == "back" else (math.pi, math.tau) if layer == "front" else None
    if not span:
        return
    pen.line(ring(*span, 0), 0.105, INK, taper=(1, 1), sub=0)
    pen.line(ring(*span, 1), 0.040, PINK, taper=(1, 1), sub=0)
    pen.line(ring(*span, -1), 0.040, GOLD, taper=(1, 1), sub=0)


def siderophores(pen, layer, v):
    """Siderophores: an iron-hungry magnet claw on his hip."""
    if layer != "front":
        return
    pen.tube([(-0.62, -0.34), (-0.80, -0.30), (-0.94, -0.36)], 0.055, GREEN_DK, taper=(1, 1))
    path = [(-0.88, -0.76), (-0.88, -0.46), (-0.95, -0.27), (-1.12, -0.19), (-1.29, -0.27), (-1.36, -0.46), (-1.36, -0.76)]
    pen.tube(path, 0.085, IRON, ink=0.045, taper=(1, 1))
    pen.line([(-1.30, -0.44), (-1.25, -0.30), (-1.12, -0.23)], 0.03, IRON_LT)
    for x in (-0.88, -1.36):
        pen.line([(x, -0.68), (x, -0.78)], 0.085, WHITE, taper=(1, 1), sub=0)
        pen.line([(x - 0.09, -0.63), (x + 0.09, -0.63)], 0.022, INK, taper=(1, 1), sub=0)


def fangs(pen, layer, v):
    """Lytic Enzymes: dripping fangs for stealing life."""
    if layer != "front":
        return
    for s in (-1, 1):
        x = 0.04 + 0.14 * s
        tooth = [(x - 0.085, 0.305), (x + 0.005 * s, 0.03), (x + 0.085, 0.305)]
        pen.fill(tooth, WHITE)
        pen.fill([(x - 0.032, 0.13), (x + 0.005 * s, 0.03), (x + 0.032, 0.13)], GREEN_LT)
        pen.outline(tooth, 0.017, heavy=0.1)
    drop = smooth([(0.17, -0.01), (0.215, -0.10), (0.17, -0.145), (0.125, -0.10)])
    pen.fill(drop, GREEN_LT)
    pen.outline(drop, 0.018, heavy=0.1)


def wings(pen, layer, v):
    """Hypermotile: little golden speed wings on his temples."""
    if layer != "back":
        return
    for s in (-1, 1):
        wing = smooth([(0.70 * s, 0.82), (0.98 * s, 1.20), (1.42 * s, 1.42), (1.34 * s, 1.16), (1.40 * s, 1.06), (1.24 * s, 0.92),
                       (1.26 * s, 0.80), (1.04 * s, 0.70), (0.72 * s, 0.62)])
        pen.fill(wing, GOLD)
        pen.line([(0.84 * s, 0.90), (1.08 * s, 1.16), (1.34 * s, 1.32)], 0.045, GOLD_LT)
        for a, b in (((0.90, 0.88), (1.30, 1.10)), ((0.90, 0.78), (1.18, 0.86))):
            pen.line([(a[0] * s, a[1]), (b[0] * s, b[1])], 0.030, GOLD_DK, taper=(0.5, 1), sub=0)
        pen.outline(wing, 0.046, heavy=0.2)


def biofilm(pen, layer, v):
    """Biofilm: bubbling patches of healing goo."""
    if layer != "body":
        return
    patches = ([(-0.62, 1.10), (-0.36, 1.32), (-0.04, 1.42), (0.12, 1.30), (-0.10, 1.20), (-0.34, 1.12), (-0.56, 0.90), (-0.72, 0.86)],
               [(0.18, -1.28), (0.50, -1.20), (0.76, -0.94), (0.72, -0.72), (0.52, -0.80), (0.42, -1.00), (0.20, -1.08)])
    for pts in patches:
        goo = smooth(pts)
        pen.fill(goo, TEAL)
        pen.crescent(goo, -50, 80, 0.3, TEAL_DK)
        pen.outline(goo, 0.034, heavy=0.2)
    for x, y, r in ((-0.46, 1.14, 0.07), (-0.20, 1.30, 0.05), (0.58, -0.94, 0.07), (0.36, -1.14, 0.05), (-0.64, 0.98, 0.04)):
        pen.fill(ellipse(x, y, r), TEAL_LT)
        pen.outline(ellipse(x, y, r), 0.016, heavy=0.1)


# Every shop mutation by id (data/mutations.json), innermost first. Keep in step with GermRig.WearOrder.
WEARABLES = {
    "biofilm": biofilm, "endospore": armour, "glycocalyx": slime_coat, "hypermotile": wings, "quorum_sensing": antennae,
    "exotoxin_gland": toxin_sac, "siderophores": siderophores, "lytic_enzymes": fangs, "plasmid_swap": plasmid, "capsule": capsule,
}
# Shop icon framing for each: centre x, centre y, width in drawing units.
ICONS = {
    "biofilm": (-0.30, 1.14, 1.15), "endospore": (0, -0.75, 2.2), "glycocalyx": (0, -0.35, 1.8), "hypermotile": (1.06, 1.02, 1.15),
    "quorum_sensing": (0, 1.56, 2.15), "exotoxin_gland": (0.92, -0.33, 1.5), "siderophores": (-1.0, -0.48, 1.2),
    "lytic_enzymes": (0.04, 0.10, 0.75), "plasmid_swap": (0, 1.66, 1.4), "capsule": (0, 0.03, 3.5),
}

HEAD_ITEMS = {antennae}  # items that replace the hairs
