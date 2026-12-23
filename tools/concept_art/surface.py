"""Subtle surface texture for finished renders: grit (fine specks) and pearl (a soft shell-like sheen).

It only touches coloured fills. Ink lines, eyes, teeth and red irises stay clean, so faces keep reading.
Chosen mix: grit alone on the germ, pearl plus grit on immune cells, nothing on the map, weapons or items.
"""
import math

import bpy
import numpy as np

def load(path):
    img = bpy.data.images.load(path)
    img.colorspace_settings.name = "Non-Color"  # keep the file's own values
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    return px.reshape(h, w, 4)


def save(px, path):
    h, w = px.shape[:2]
    img = bpy.data.images.new("out", w, h, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(np.clip(px, 0, 1).astype(np.float32).ravel())
    img.filepath_raw, img.file_format = path, "PNG"
    img.save()


def blur(a, r):
    """Three box blurs, close to a Gaussian."""
    r = max(1, int(round(r)))
    for _ in range(3):
        for axis in (0, 1):
            pad = [(r + 1, r) if i == axis else (0, 0) for i in range(2)]
            c = np.cumsum(np.pad(a, pad, mode="edge"), axis=axis, dtype=np.float64)
            n = a.shape[axis]
            a = (np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis) - np.take(c, np.arange(n), axis)) / (2 * r + 1)
    return a


def noise(rng, shape, size):
    """Smooth random blotches about size pixels across, roughly -1 to 1."""
    if size <= 1:
        return np.clip(rng.standard_normal(shape) / 2, -1, 1)
    a = blur(rng.standard_normal(shape), size / 2)
    return np.clip(a / (a.std() * 2 + 1e-9), -1, 1)


def texture(px, grain, body, grit, pearl):
    """grain = size of one speck in pixels, body = how far the rounded shading reaches in from the edges."""
    rng = np.random.default_rng(5)
    rgb, alpha = px[..., :3].copy(), px[..., 3]
    light = rgb @ np.array([0.30, 0.59, 0.11])
    fill = np.clip((light - 0.20) / 0.12, 0, 1) * (alpha > 0.5)  # leaves the ink alone
    top, low = rgb.max(axis=2), rgb.min(axis=2)
    strong = (top - low) / (top + 1e-6)  # how saturated: pale cells near 0.2, the germ near 0.65
    red = (rgb[..., 0] - rgb[..., 2] > 0.5) & (rgb[..., 1] < 0.5)
    fill *= np.clip((strong - 0.07) / 0.06, 0, 1) * ~red  # eyes, teeth and red irises stay clean too
    height = blur(alpha.astype(np.float64), body)
    gy, gx = np.gradient(height)
    slope = np.hypot(gx, gy).max() + 1e-9
    nx, ny = -gx / slope, -gy / slope  # which way the surface faces; y is up
    lit = np.clip(0.5 + 0.5 * (-0.6 * nx + 0.8 * ny), 0, 1)
    shape = alpha.shape

    if pearl:
        # Colours slide from pink through gold to blue-green as the surface turns, like the inside of a shell.
        phase = 0.9 * height + 0.45 * (nx - ny) + 0.22 * noise(rng, shape, body * 2.4)
        sheen = np.stack([0.5 + 0.5 * np.cos(math.tau * (phase + k)) for k in (0.0, 0.36, 0.68)], axis=-1)
        k = (pearl * fill * (0.45 + 0.75 * lit) * (1 - 0.75 * np.clip((strong - 0.2) / 0.4, 0, 1)))[..., None]
        soft = np.where(sheen < 0.5, rgb - (1 - 2 * sheen) * rgb * (1 - rgb), rgb + (2 * sheen - 1) * (np.sqrt(np.clip(rgb, 0, 1)) - rgb))
        rgb = rgb * (1 - k) + soft * k
        glow = pearl * 0.24 * fill * np.clip(lit - 0.62, 0, 1) / 0.38
        rgb += (np.array([1.0, 0.97, 0.95]) - rgb) * glow[..., None]
    if grit:
        grainy = 0.65 * noise(rng, shape, grain) + 0.35 * noise(rng, shape, grain * 3)
        patchy = 0.75 + 0.25 * noise(rng, shape, body)
        rgb *= (1 + grit * fill * patchy * (1.25 - 0.5 * lit) * grainy)[..., None]
        specks = noise(rng, shape, grain * 1.6) > 0.93  # a few darker pits, mostly on the shaded side
        rgb *= (1 - 1.5 * grit * fill * specks * (1.1 - lit))[..., None]
    return np.dstack([rgb, alpha])


def finish(path, look, grain=2.7, body=14):
    """Textures a saved sprite in place. grain and body are in texture pixels, see texture()."""
    grit, pearl = {"germ": (0.13, 0), "cell": (0.11, 0.58)}[look]
    save(texture(load(path), grain, body, grit, pearl), path)
