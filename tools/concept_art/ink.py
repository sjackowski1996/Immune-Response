"""Small cartoon-inking kit on top of Blender Grease Pencil (Blender 5.x).

Draws in 2D (x right, y up) with a Pen that can be moved, scaled and rotated,
then renders a flat PNG. Strokes stack in the order they are drawn.
"""
import math
import random

import bpy

INK = "#241133"
GREEN, GREEN_LT, GREEN_DK = "#6fd64a", "#c6ff8a", "#3f9a3a"
PURPLE, PURPLE_LT, PURPLE_DK = "#8a3cc8", "#c07af0", "#5e2592"
WHITE, SHADE_WHITE = "#f2f4ff", "#bfcbe8"
PAPER, BLOOD, BLOOD_LT = "#f1e6d6", "#5e1626", "#6e1e31"


def linear(hexcol):
    out = []
    for i in (1, 3, 5):
        c = int(hexcol[i:i + 2], 16) / 255
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (*out, 1.0)


def smooth(points, closed=True, sub=10):
    """Catmull-Rom curve through the control points."""
    n = len(points)
    out = []
    for i in range(n if closed else n - 1):
        if closed:
            p0, p1, p2, p3 = (points[(i + k) % n] for k in (-1, 0, 1, 2))
        else:
            p0, p1, p2, p3 = (points[min(max(i + k, 0), n - 1)] for k in (-1, 0, 1, 2))
        for j in range(sub):
            t = j / sub
            out.append(tuple(
                0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
                for a, b, c, d in zip(p0, p1, p2, p3)))
    if not closed:
        out.append(tuple(points[-1]))
    return out


def ellipse(cx, cy, rx, ry=None, n=48, a0=0.0, a1=math.tau):
    ry = rx if ry is None else ry
    full = abs(a1 - a0 - math.tau) < 1e-6
    d = n if full else n - 1
    return [(cx + rx * math.cos(a0 + (a1 - a0) * i / d), cy + ry * math.sin(a0 + (a1 - a0) * i / d)) for i in range(n)]


class Sheet:
    def __init__(self, width, height, units_wide):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.scene = sc = bpy.context.scene
        sc.render.resolution_x, sc.render.resolution_y = width, height
        sc.render.resolution_percentage = 100
        sc.view_settings.view_transform = "Standard"
        sc.render.image_settings.file_format = "PNG"
        self.gp = bpy.data.grease_pencils.new("art")
        self.gp.stroke_depth_order = "2D"
        art = bpy.data.objects.new("art", self.gp)
        sc.collection.objects.link(art)
        layer = self.gp.layers.new("ink")
        layer.use_lights = False
        self.drawing = layer.frames.new(1).drawing
        self.mats, self.fills = {}, 0
        cam = bpy.data.cameras.new("cam")
        cam.type, cam.ortho_scale = "ORTHO", units_wide
        co = bpy.data.objects.new("cam", cam)
        co.location, co.rotation_euler = (0, -10, 0), (math.pi / 2, 0, 0)
        sc.collection.objects.link(co)
        sc.camera = co

    def material(self, color, fill):
        key = (color, fill)
        if key not in self.mats:
            m = bpy.data.materials.new(f"{color}{'_fill' if fill else ''}")
            bpy.data.materials.create_gpencil_data(m)
            g = m.grease_pencil
            g.show_fill, g.show_stroke = fill, not fill
            g.color = g.fill_color = linear(color)
            self.gp.materials.append(m)
            self.mats[key] = len(self.gp.materials) - 1
        return self.mats[key]

    def stroke(self, pts, color, radii=None, closed=False, fill=False, opacity=1.0):
        self.drawing.add_strokes([len(pts)])
        s = self.drawing.strokes[len(self.drawing.strokes) - 1]
        s.cyclic, s.material_index = closed or fill, self.material(color, fill)
        if fill:
            self.fills += 1
            s.fill_id = self.fills
            s.fill_opacity = opacity
        for i, (x, y) in enumerate(pts):
            p = s.points[i]
            p.position, p.opacity = (x, 0, y), opacity
            p.radius = radii[i] if radii else 0.01

    def letter(self, ch, x, y, size=0.3):
        """Hand-lettered label. Only the letters used on the sheets so far."""
        glyphs = {
            "A": [[(-0.38, -0.5), (0, 0.5), (0.38, -0.5)], [(-0.24, -0.14), (0.24, -0.14)]],
            "B": [[(-0.3, 0.5), (-0.3, -0.5)],
                  [(-0.3, 0.5), (0.14, 0.45), (0.2, 0.24), (0.1, 0.05), (-0.3, 0.02)],
                  [(-0.3, 0.02), (0.2, -0.04), (0.32, -0.26), (0.18, -0.46), (-0.3, -0.5)]],
            "1": [[(-0.2, 0.3), (0.06, 0.5), (0.06, -0.5)], [(-0.2, -0.5), (0.3, -0.5)]],
            "2": [[(-0.3, 0.28), (0, 0.5), (0.3, 0.26), (0.1, -0.1), (-0.32, -0.5)], [(-0.32, -0.5), (0.34, -0.5)]],
            "3": [[(-0.3, 0.36), (0, 0.5), (0.27, 0.28), (0, 0.04)], [(0, 0.04), (0.33, -0.22), (0.02, -0.5), (-0.32, -0.36)]],
            "4": [[(0.12, -0.5), (0.12, 0.5), (-0.34, -0.18), (0.34, -0.18)]],
            "5": [[(0.28, 0.5), (-0.22, 0.5), (-0.27, 0.06)], [(-0.27, 0.06), (0.04, 0.14), (0.31, -0.16), (0.04, -0.5), (-0.3, -0.38)]],
            "6": [[(0.2, 0.48), (-0.16, 0.2), (-0.3, -0.2), (0, -0.5), (0.3, -0.2), (0.02, 0.06), (-0.27, -0.12)]],
            "7": [[(-0.3, 0.5), (0.32, 0.5), (-0.08, -0.5)]],
            "8": [[(0, 0.04), (-0.25, 0.27), (0, 0.5), (0.25, 0.27), (0, 0.04), (-0.31, -0.24), (0, -0.5), (0.31, -0.24), (0, 0.04)]],
            "C": [[(0.34, 0.32), (0.06, 0.5), (-0.28, 0.3), (-0.36, 0), (-0.28, -0.3), (0.06, -0.5), (0.34, -0.32)]],
            "D": [[(-0.3, 0.5), (-0.3, -0.5)], [(-0.3, 0.5), (0.12, 0.42), (0.34, 0), (0.12, -0.42), (-0.3, -0.5)]],
        }
        pen = Pen(self, x, y, size)
        for pts in glyphs[ch]:
            pen.line(pts, 0.085, taper=(1, 1), sub=0 if ch in "A147" else 8)

    def render(self, path):
        self.drawing.tag_positions_changed()
        self.scene.render.filepath = path
        bpy.ops.render.render(write_still=True)


class Pen:
    """Draws on a sheet in local coordinates. Line weight scales with the drawing."""

    def __init__(self, sheet, x=0, y=0, scale=1.0, rot=0.0, seed=1, flip=False):
        self.sheet, self.x, self.y, self.s, self.rot = sheet, x, y, scale, rot
        self.flip = flip  # mirror left-right
        self.rng = random.Random(seed)

    def child(self, x, y, scale=1.0):
        """A pen placed at (x, y) in this pen's coordinates."""
        (wx, wy), = self._at([(x, y)])
        return Pen(self.sheet, wx, wy, self.s * scale, self.rot, self.rng.random(), self.flip)

    def _at(self, pts):
        c, s = math.cos(self.rot), math.sin(self.rot)
        if self.flip:
            pts = [(-px, py) for px, py in pts]
        return [(self.x + self.s * (px * c - py * s), self.y + self.s * (px * s + py * c)) for px, py in pts]

    def fill(self, pts, color, opacity=1.0):
        self.sheet.stroke(self._at(pts), color, fill=True, opacity=opacity)

    def outline(self, pts, weight=0.055, color=INK, heavy=0.35):
        """Closed marker line: heavier toward the lower right, with a slight hand wobble."""
        n = len(pts)
        cx, cy = sum(p[0] for p in pts) / n, sum(p[1] for p in pts) / n
        ph = self.rng.random() * 6
        radii = []
        for i, (x, y) in enumerate(pts):
            a = math.atan2(y - cy, x - cx)
            wob = 0.07 * math.sin(i / n * math.tau * 3 + ph) + 0.04 * math.sin(i / n * math.tau * 7 + ph * 2)
            radii.append(weight * self.s * (1 + heavy * math.cos(a + math.radians(50)) + wob))
        self.sheet.stroke(self._at(pts), color, radii, closed=True)

    def line(self, pts, weight=0.05, color=INK, taper=(0.35, 0.35), sub=10):
        """Open marker line through the points. taper = relative width at each end."""
        path = smooth(pts, closed=False, sub=sub) if sub else pts
        n = len(path) - 1
        radii = []
        for i in range(n + 1):
            t = i / n
            k = min(1, taper[0] + (1 - taper[0]) * min(1, t * 3), taper[1] + (1 - taper[1]) * min(1, (1 - t) * 3))
            radii.append(weight * self.s * k)
        self.sheet.stroke(self._at(path), color, radii)

    def tube(self, pts, weight, color, ink=0.045, taper=(1, 0.45)):
        """Outlined tentacle/tail."""
        path = smooth(pts, closed=False)
        n = len(path) - 1
        for extra, col in ((ink, INK), (0, color)):
            radii = [self.s * (weight * (taper[0] + (taper[1] - taper[0]) * i / n) + extra) for i in range(n + 1)]
            self.sheet.stroke(self._at(path), col, radii)

    def crescent(self, pts, a_mid, a_span, depth, color):
        """Shadow or light hugging the inside edge of a closed shape, centred on angle a_mid (degrees)."""
        n = len(pts)
        cx, cy = sum(p[0] for p in pts) / n, sum(p[1] for p in pts) / n
        edge = []
        for x, y in pts:
            d = (math.degrees(math.atan2(y - cy, x - cx)) - a_mid + 180) % 360 - 180
            if abs(d) <= a_span:
                edge.append((d, x, y))
        edge.sort()
        inner = []
        for d, x, y in reversed(edge):
            k = 1 - depth * math.cos(d / a_span * math.pi / 2) ** 0.8
            inner.append((cx + (x - cx) * k, cy + (y - cy) * k))
        self.fill([(x, y) for _, x, y in edge] + inner, color)
