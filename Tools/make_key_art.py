"""
Builds Ricomet's App Store creative assets: the product page header and the search result image.

Each one is the same neon scene drawn at full resolution: the comet at the end of a ricochet
trail that bounces off the arena walls, shattering enemies, with the Prism boss to the right.
The comet, logo and tagline stay inside Apple's art safe area for that size, so nothing
important gets cropped on any device. PNG, no transparency.

    Header          3840x1646  (21:9)  safe area 1646x661 at (1097, 493)
    Search result   3840x2560  (3:2)   safe area 2168x1030 at (836, 765)
    Universal       5244x2950  (16:9)  safe area 1402x962 at (1921, 660), usable for both

Usage (from the repository root; needs numpy and Pillow):
    python3 Tools/make_key_art.py
Writes Marketing/AppStore/KeyArt/*.png.
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

import make_trailer as mt

ROOT = mt.ROOT
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
OUTPUT = os.path.join(ROOT, "Marketing", "AppStore", "KeyArt")

LOGO = "RICOMET"

# (file name, width, height, safe area x, y, width, height)
CANVASES = [
    ("Header_3840x1646", 3840, 1646, (1097, 493, 1646, 661)),
    ("SearchResult_3840x2560", 3840, 2560, (836, 765, 2168, 1030)),
    ("Universal_5244x2950", 5244, 2950, (1921, 660, 1402, 962)),
]

# Enemies outside the safe area, in fractions of the canvas: (x, y, sprite, size as a fraction
# of the height, rotation). Ones that would cover the logo or the trail are skipped.
ENEMIES = [
    (0.05, 0.30, "drifter", 0.075, 10),
    (0.09, 0.82, "dart", 0.065, -30),
    (0.20, 0.52, "splitter", 0.085, 0),
    (0.31, 0.15, "turret", 0.07, 0),
    (0.29, 0.88, "mine", 0.06, 0),
    (0.66, 0.14, "hive", 0.08, 0),
    (0.62, 0.86, "drifter", 0.065, -40),
    (0.71, 0.70, "dart", 0.06, 160),
    (0.74, 0.30, "phantom", 0.07, 200),
    (0.97, 0.16, "splitter", 0.07, 15),
    (0.96, 0.86, "mender", 0.07, 0),
    (0.45, 0.10, "dart", 0.055, 120),
    (0.52, 0.90, "splitter", 0.065, 20),
]

PICKUPS = [(0.13, 0.62), (0.24, 0.30), (0.40, 0.88), (0.57, 0.17), (0.69, 0.48), (0.90, 0.60),
           (0.04, 0.60), (0.79, 0.88)]


class Scene:
    def __init__(self, w, h, safe):
        self.w, self.h = w, h
        sx, sy, sw, sh = safe
        self.safe = safe
        self.wall_top = h * 0.07
        self.wall_bottom = h * 0.93
        # The comet sits in the left part of the safe area, the logo to its right.
        self.radius = min(sh * 0.30, sw * 0.15)
        self.comet = (sx + self.radius * 1.35, sy + sh * 0.5)
        text_left = self.comet[0] + self.radius * 1.45
        self.text_box = (text_left, sy, sx + sw, sy + sh)
        cx, cy = self.comet
        self.path = [(-h * 0.05, h * 0.66), (cx * 0.36, self.wall_top), (cx * 0.70, self.wall_bottom),
                     (cx, cy)]
        margin = w - (sx + sw)
        self.boss = (w - margin * 0.4, h * 0.5)
        # Small enough that its shield ring stays clear of the logo.
        self.boss_size = int(min(h * 0.46, margin * 0.75))
        self.unit = h / 1000  # Line widths and glow scale with the canvas.

    def layer(self):
        return Image.new("RGBA", (self.w, self.h), (0, 0, 0, 0))

    def glow(self, image, radius, strength=2):
        out = self.layer()
        blurred = image.filter(ImageFilter.GaussianBlur(radius * self.unit))
        for _ in range(strength):
            out.alpha_composite(blurred)
        out.alpha_composite(image)
        return out


def tinted(name, color, size, rotation=0):
    sprite = Image.open(os.path.join(ART, name + ".png")).convert("RGBA")
    if rotation:
        sprite = sprite.rotate(rotation, resample=Image.BICUBIC)
    sprite = sprite.resize((size, size), Image.LANCZOS)
    pixels = np.asarray(sprite).astype(np.float64)
    pixels[..., :3] = pixels[..., :3] / 255.0 * np.array(color, dtype=np.float64)
    return Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8), "RGBA")


def paste_center(image, sprite, center):
    image.alpha_composite(sprite, (int(center[0] - sprite.width / 2), int(center[1] - sprite.height / 2)))


def segment_distance(point, a, b):
    ax, ay = a
    bx, by = b
    px, py = point
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy)))
    return math.dist(point, (ax + dx * t, ay + dy * t))


def background(scene):
    w, h, u = scene.w, scene.h, scene.unit
    image = Image.new("RGBA", (w, h), mt.BACKGROUND + (255,))
    draw = ImageDraw.Draw(image)
    step = h / 9
    x = (w / 2) % step
    while x < w:
        draw.line([(x, 0), (x, h)], fill=(38, 28, 84, 255), width=max(2, int(2.5 * u)))
        x += step
    y = (h / 2) % step
    while y < h:
        draw.line([(0, y), (w, y)], fill=(38, 28, 84, 255), width=max(2, int(2.5 * u)))
        y += step

    # Purple light behind the comet and the boss, dark toward the edges.
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    light = np.zeros((h, w), np.float32)
    for (cx, cy), reach in ((scene.comet, 0.9), (scene.boss, 0.6)):
        d = np.hypot(xx - cx, yy - cy) / (h * reach)
        light = np.maximum(light, np.clip(1.0 - d, 0, 1) ** 2)
    vignette = np.clip(1.25 - np.hypot((xx - w / 2) / w, (yy - h / 2) / h) * 1.3, 0.3, 1)
    pixels = np.asarray(image).astype(np.float32)
    tint = np.array([46, 22, 100, 0], np.float32)
    pixels = pixels * vignette[..., None] + tint * light[..., None]
    pixels[..., 3] = 255
    image = Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8), "RGBA")

    # The arena walls the trail bounces off.
    walls = scene.layer()
    wd = ImageDraw.Draw(walls)
    for y in (scene.wall_top, scene.wall_bottom):
        wd.line([(0, y), (w, y)], fill=mt.VIOLET + (255,), width=int(9 * u))
    image.alpha_composite(scene.glow(walls, 14, 2))
    return image


def trail(scene):
    """A ribbon along the ricochet path that widens and whitens toward the comet."""
    image = scene.layer()
    draw = ImageDraw.Draw(image)
    u = scene.unit
    a, b = scene.path[-2], scene.path[-1]
    cut = (scene.radius * 1.3) / math.dist(a, b)
    path = scene.path[:-1] + [(b[0] + (a[0] - b[0]) * cut, b[1] + (a[1] - b[1]) * cut)]
    lengths = [math.dist(path[i], path[i + 1]) for i in range(len(path) - 1)]
    total = sum(lengths)
    travelled = 0.0
    for i, length in enumerate(lengths):
        a, b = path[i], path[i + 1]
        steps = int(length / (2 * u)) + 1
        for k in range(steps):
            f = (travelled + length * k / steps) / total
            x = a[0] + (b[0] - a[0]) * k / steps
            y = a[1] + (b[1] - a[1]) * k / steps
            r = (8 + 34 * f) * u
            mix = f ** 1.5 * 0.7
            color = tuple(int(mt.CYAN[c] + (255 - mt.CYAN[c]) * mix) for c in range(3))
            draw.ellipse([x - r, y - r, x + r, y + r], fill=color + (int(70 + 185 * f),))
        travelled += length
    return scene.glow(image, 24, 3)


def impacts(scene):
    """Enemies shattering where the comet hit them, at each bounce."""
    image = scene.layer()
    u = scene.unit
    hits = [scene.path[1], scene.path[2], ((scene.path[2][0] + scene.comet[0]) / 2,
                                           (scene.path[2][1] + scene.comet[1]) / 2)]
    for n, (hx, hy) in enumerate(hits):
        # Push the hit point off the wall so the shards fly into the arena.
        if hy <= scene.wall_top + 1:
            hy += 70 * u
        elif hy >= scene.wall_bottom - 1:
            hy -= 70 * u
        for k in range(6):
            angle = n * 40 + k * 60 + 15
            dist = (60 + 22 * (k % 3)) * u
            x = hx + math.cos(math.radians(angle)) * dist
            y = hy + math.sin(math.radians(angle)) * dist
            shard = tinted("shard", mt.MAGENTA, int(70 * u), rotation=-angle + 90)
            paste_center(image, shard, (x, y))
        spark = tinted("spark", (255, 220, 240), int(170 * u))
        paste_center(image, spark, (hx, hy))
    return scene.glow(image, 10, 1)


def enemies(scene):
    image = scene.layer()
    w, h, u = scene.w, scene.h, scene.unit
    tx0, ty0, tx1, ty1 = scene.text_box
    sx, sy, sw, sh = scene.safe
    for fx, fy, name, size, rotation in ENEMIES:
        x, y = fx * w, fy * h
        r = size * h / 2
        if sx - r < x < sx + sw + r and sy - r < y < sy + sh + r:
            continue
        if math.dist((x, y), scene.boss) < h * 0.30 + r:
            continue
        if any(segment_distance((x, y), scene.path[i], scene.path[i + 1]) < r + 45 * u
               for i in range(len(scene.path) - 1)):
            continue
        if not (scene.wall_top + r * 0.8 < y < scene.wall_bottom - r * 0.8):
            y = min(max(y, scene.wall_top + r * 0.9), scene.wall_bottom - r * 0.9)
        paste_center(image, tinted(name, mt.MAGENTA, int(size * h * 1.6), rotation), (x, y))
    for fx, fy in PICKUPS:
        x, y = fx * w, fy * h
        if sx < x < sx + sw and sy < y < sy + sh:
            continue
        if math.dist((x, y), scene.boss) < h * 0.30:
            continue
        if any(segment_distance((x, y), scene.path[i], scene.path[i + 1]) < 60 * u
               for i in range(len(scene.path) - 1)):
            continue
        paste_center(image, tinted("spark_pickup", mt.YELLOW, int(60 * u)), (x, y))
    return scene.glow(image, 14, 1)


def boss(scene):
    """The Prism boss in its shield ring, at the right."""
    image = scene.layer()
    size = scene.boss_size
    outer = tinted("prism_outer", mt.MAGENTA, size, rotation=18)
    inner = tinted("prism_inner", (255, 150, 230), int(size * 0.5), rotation=-12)
    ring = tinted("ring", mt.MAGENTA, int(size * 1.5))
    paste_center(image, ring, scene.boss)
    paste_center(image, outer, scene.boss)
    paste_center(image, inner, scene.boss)
    return scene.glow(image, 22, 2)


def comet(scene):
    image = scene.layer()
    draw = ImageDraw.Draw(image)
    u = scene.unit
    x, y = scene.comet
    r = scene.radius
    ring = r * 0.2
    draw.ellipse([x - r, y - r, x + r, y + r], outline=mt.CYAN + (255,), width=int(ring))
    core = r * 0.36
    draw.ellipse([x - core, y - core, x + core, y + core], fill=mt.CYAN + (255,))
    image = scene.glow(image, 40, 4)
    hot = scene.layer()
    h = core * 0.65
    ImageDraw.Draw(hot).ellipse([x - h, y - h, x + h, y + h], fill=(255, 255, 255, 255))
    image.alpha_composite(hot.filter(ImageFilter.GaussianBlur(4 * u)))
    edge = scene.layer()
    ImageDraw.Draw(edge).ellipse([x - r, y - r, x + r, y + r], outline=(210, 255, 255, 200),
                                 width=int(ring * 0.3))
    image.alpha_composite(edge.filter(ImageFilter.GaussianBlur(2 * u)))
    return image


def text(scene, image):
    tx0, ty0, tx1, ty1 = scene.text_box
    width = tx1 - tx0
    center_x = (tx0 + tx1) / 2
    center_y = scene.comet[1]
    logo_size = mt.fit(LOGO, int((ty1 - ty0) * 0.42), width * 0.96)
    gap = logo_size * 0.2
    tag_size = mt.fit(mt.TAGLINE, int(logo_size * 0.3), width * 0.94)
    block = logo_size * 0.75 + gap + tag_size * 0.75
    top = center_y - block / 2
    u = scene.unit
    mt.glow_text(image, LOGO, logo_size, mt.CYAN, (center_x, top + logo_size * 0.375), glow=int(30 * u))
    mt.glow_text(image, mt.TAGLINE, tag_size, mt.MAGENTA,
                 (center_x, top + logo_size * 0.75 + gap + tag_size * 0.375), glow=int(12 * u))


def render(name, w, h, safe, debug=False):
    scene = Scene(w, h, safe)
    image = background(scene)
    image.alpha_composite(boss(scene))
    image.alpha_composite(enemies(scene))
    image.alpha_composite(impacts(scene))
    image.alpha_composite(trail(scene))
    image.alpha_composite(comet(scene))
    text(scene, image)
    if debug:
        sx, sy, sw, sh = safe
        ImageDraw.Draw(image).rectangle([sx, sy, sx + sw, sy + sh], outline=(255, 255, 0, 255), width=4)
    path = os.path.join(OUTPUT, name + ("_safe" if debug else "") + ".png")
    image.convert("RGB").save(path, optimize=True)
    print("Wrote " + os.path.relpath(path, ROOT))


def main():
    import sys
    os.makedirs(OUTPUT, exist_ok=True)
    debug = "--safe" in sys.argv
    for name, w, h, safe in CANVASES:
        render(name, w, h, safe, debug)


if __name__ == "__main__":
    main()
