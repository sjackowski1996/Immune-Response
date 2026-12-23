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


HEAD_ITEMS = {antennae}  # items that replace the hairs
