"""
Generates Ricomet's 1024x1024 app icon: the comet at the end of a ricochet trail, smashing
through enemies, in the game's neon colors on the arena grid.

No transparency and square corners, as the App Store wants (iOS rounds the corners itself).
Everything important stays inside the middle ~80% so the rounded mask never cuts it.

Usage (from the repository root):
    pip install pillow numpy
    python3 Tools/generate_icon.py
Writes Assets/Icons/AppIcon.png.
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUTPUT = os.path.join(ROOT, "Assets", "Icons", "AppIcon.png")

SIZE = 1024
SS = 4  # Supersampling for smooth edges.
S = SIZE * SS

BACKGROUND = (9, 7, 22)
GRID = (44, 32, 92)
CYAN = (0, 242, 255)
MAGENTA = (255, 46, 196)
YELLOW = (255, 230, 46)
WHITE = (255, 255, 255)

# Ricochet path in 1024 space: in from the lower left, off the top wall, into the comet.
COMET = (680, 640)
COMET_RADIUS = 140
PATH = [(120, 900), (420, 220), COMET]


def p(x, y):
    return (x * SS, y * SS)


def layer():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def glow(image, radius, strength=1):
    """Adds a blurred copy of the image under itself."""
    out = layer()
    blurred = image.filter(ImageFilter.GaussianBlur(radius * SS))
    for _ in range(strength):
        out.alpha_composite(blurred)
    out.alpha_composite(image)
    return out


def background():
    image = Image.new("RGBA", (S, S), BACKGROUND + (255,))
    draw = ImageDraw.Draw(image)
    step = SIZE // 8
    for i in range(1, 8):
        draw.line([p(i * step, 0), p(i * step, SIZE)], fill=GRID + (255,), width=3 * SS)
        draw.line([p(0, i * step), p(SIZE, i * step)], fill=GRID + (255,), width=3 * SS)

    # Light behind the comet, dark toward the corners.
    yy, xx = np.mgrid[0:S, 0:S] / SS
    d = np.hypot(xx - COMET[0], yy - COMET[1]) / SIZE
    light = np.clip(1.0 - d * 1.6, 0, 1) ** 2
    vignette = np.clip(1.15 - np.hypot(xx - SIZE / 2, yy - SIZE / 2) / (SIZE * 0.75), 0.25, 1)
    pixels = np.asarray(image).astype(np.float64)
    tint = np.array([40, 20, 90, 0], dtype=np.float64)
    pixels = pixels * vignette[..., None] + tint * light[..., None]
    pixels[..., 3] = 255
    return Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8), "RGBA")


def trail():
    """A ribbon along the path that widens and brightens toward the comet, cyan to white."""
    image = layer()
    draw = ImageDraw.Draw(image)
    # Stop at the comet's ring so the trail doesn't cross its hollow middle.
    a, b = PATH[-2], PATH[-1]
    cut = (COMET_RADIUS + 6) / math.dist(a, b)
    path = PATH[:-1] + [(b[0] + (a[0] - b[0]) * cut, b[1] + (a[1] - b[1]) * cut)]
    lengths = [math.dist(path[i], path[i + 1]) for i in range(len(path) - 1)]
    total = sum(lengths)
    travelled = 0.0
    steps = 160
    for i, length in enumerate(lengths):
        a, b = path[i], path[i + 1]
        for k in range(steps):
            t0 = travelled + length * k / steps
            f = t0 / total
            x = a[0] + (b[0] - a[0]) * k / steps
            y = a[1] + (b[1] - a[1]) * k / steps
            width = 16 + 52 * f
            mix = f ** 1.5
            color = tuple(int(CYAN[c] + (WHITE[c] - CYAN[c]) * mix * 0.7) for c in range(3))
            alpha = int(90 + 165 * f)
            r = width / 2
            draw.ellipse([p(x - r, y - r), p(x + r, y + r)], fill=color + (alpha,))
        travelled += length
    return glow(image, 30, 3)


def triangle(center, radius, angle_deg, width):
    pts = [p(center[0] + radius * math.cos(math.radians(angle_deg + i * 120)),
             center[1] + radius * math.sin(math.radians(angle_deg + i * 120))) for i in range(3)]
    image = layer()
    ImageDraw.Draw(image).polygon(pts, outline=MAGENTA + (255,), width=width * SS)
    return image


def enemies():
    image = layer()
    # A whole enemy waiting, and one shattering where the comet hit it.
    image.alpha_composite(triangle((830, 250), 70, -20, 14))
    image.alpha_composite(triangle((250, 470), 48, 25, 11))
    draw = ImageDraw.Draw(image)
    hit = (555, 430)
    for angle, dist, length in [(200, 66, 52), (250, 78, 44), (300, 64, 48), (20, 72, 40), (130, 70, 38)]:
        a = math.radians(angle)
        x, y = hit[0] + math.cos(a) * dist, hit[1] + math.sin(a) * dist
        dx, dy = math.cos(a + 1.2) * length / 2, math.sin(a + 1.2) * length / 2
        draw.line([p(x - dx, y - dy), p(x + dx, y + dy)], fill=MAGENTA + (255,), width=14 * SS)
    for x, y, r in [(820, 820, 11), (300, 640, 9), (880, 470, 8), (520, 160, 8)]:
        draw.ellipse([p(x - r, y - r), p(x + r, y + r)], fill=YELLOW + (255,))
    return glow(image, 18, 3)


def comet():
    image = layer()
    draw = ImageDraw.Draw(image)
    x, y = COMET
    r = COMET_RADIUS
    draw.ellipse([p(x - r, y - r), p(x + r, y + r)], outline=CYAN + (255,), width=30 * SS)
    core = 50
    draw.ellipse([p(x - core, y - core), p(x + core, y + core)], fill=CYAN + (255,))
    image = glow(image, 40, 4)
    # Hot white center, like the in-game bloom.
    hot = layer()
    ImageDraw.Draw(hot).ellipse([p(x - 32, y - 32), p(x + 32, y + 32)], fill=WHITE + (255,))
    image.alpha_composite(hot.filter(ImageFilter.GaussianBlur(4 * SS)))
    ring = layer()
    ImageDraw.Draw(ring).ellipse([p(x - r - 2, y - r - 2), p(x + r + 2, y + r + 2)],
                                 outline=(200, 255, 255, 200), width=8 * SS)
    image.alpha_composite(ring.filter(ImageFilter.GaussianBlur(2 * SS)))
    return image


def main():
    image = background()
    image.alpha_composite(enemies())
    image.alpha_composite(trail())
    image.alpha_composite(comet())
    image = image.resize((SIZE, SIZE), Image.LANCZOS).convert("RGB")
    os.makedirs(os.path.dirname(OUTPUT), exist_ok=True)
    image.save(OUTPUT)
    print("Wrote " + os.path.relpath(OUTPUT, ROOT))


if __name__ == "__main__":
    main()
