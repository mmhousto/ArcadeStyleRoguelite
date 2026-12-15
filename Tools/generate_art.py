"""
Generates Ricomet's neon vector art.

Writes SVG source shapes to Art/Vector/ and exports glowing PNG sprites to
Assets/Resources/Art/ for the game to load. Shapes are white so the game can tint
them with the gameplay colors (player cyan, enemy magenta, danger orange...).

Usage (from the repository root):
    pip install cairosvg pillow numpy
    python3 Tools/generate_art.py

Edit a shape below and run again. To edit an SVG by hand instead, remove its entry from SHAPES or
ICONS and add its name to HAND_MADE, so the generator exports it without overwriting it.
"""
import io
import math
import os
import re

import cairosvg
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SVG_DIR = os.path.join(ROOT, "Art", "Vector")
PNG_DIR = os.path.join(ROOT, "Assets", "Resources", "Art")

SIZE = 256
# Every gameplay shape fits inside this radius around the center, leaving room for glow.
# The game uses it to size sprites in world units (see SpriteLibrary.ShapeRadiusPixels).
R = 88
C = SIZE / 2


def svg(body, stroke=10, size=SIZE):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{size}" height="{size}" viewBox="0 0 {size} {size}">'
            f'<g fill="none" stroke="#ffffff" stroke-width="{stroke}" stroke-linejoin="round" stroke-linecap="round">'
            f'{body}</g></svg>')


def poly(points, closed=True, extra=""):
    pts = " ".join(f"{x:.1f},{y:.1f}" for x, y in points)
    tag = "polygon" if closed else "polyline"
    return f'<{tag} points="{pts}" {extra}/>'


def regular(n, radius, rotation_deg=0.0, cx=C, cy=C):
    # SVG y points down; rotate counter-clockwise like Unity by negating the angle.
    return [(cx + radius * math.cos(math.radians(rotation_deg + i * 360 / n)),
             cy - radius * math.sin(math.radians(rotation_deg + i * 360 / n))) for i in range(n)]


def circle(r, cx=C, cy=C, extra=""):
    return f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="{r:.1f}" {extra}/>'


def filled(body):
    return f'<g fill="#ffffff">{body}</g>'


# ---------------------------------------------------------------- gameplay shapes

SHAPES = {
    # Comet: bright ring with a hot core.
    "comet": svg(circle(R - 4) + filled(circle(R * 0.32)), stroke=12),
    # Drifter: triangle pointing +X, with an inner triangle.
    "drifter": svg(poly(regular(3, R)) + poly(regular(3, R * 0.42), extra='stroke-width="7"')),
    # Dart: arrowhead pointing +X.
    "dart": svg(poly([(C + R, C), (C - R * 0.6, C - R * 0.55), (C - R * 0.3, C), (C - R * 0.6, C + R * 0.55)])),
    # Splitter: hexagon with a crack line showing it will break apart.
    "splitter": svg(poly(regular(6, R, 30)) + poly(regular(6, R * 0.5, 30), extra='stroke-width="7"')),
    # Prism core: outer and inner triangles drawn separately so they can spin opposite ways.
    "prism_outer": svg(poly(regular(3, R, 90)), stroke=12),
    "prism_inner": svg(poly(regular(3, R * 0.7, 270)) + filled(circle(R * 0.16)), stroke=9),
    # Enemy orb.
    "orb": svg(circle(R * 0.8) + filled(circle(R * 0.38)), stroke=12),
    # Charge pip and Shatter fragment.
    "pip": svg(filled(circle(R * 0.7))),
    "shard": svg(poly([(C + R, C), (C, C - R * 0.28), (C - R, C), (C, C + R * 0.28)]), stroke=10),
    # Thin ring for landing / shockwave pulses.
    "ring": svg(circle(R + 20), stroke=6),
    # HUD shield.
    "shield": svg('<path d="M128 44 L196 70 L190 140 Q180 196 128 216 Q76 196 66 140 L60 70 Z"/>', stroke=14),
    "shield_full": svg('<path d="M128 44 L196 70 L190 140 Q180 196 128 216 Q76 196 66 140 L60 70 Z" fill="#ffffff" fill-opacity="0.45"/>', stroke=14),
    # Turret: ring with a barrel pointing +X.
    "turret": svg(circle(R * 0.62) + '<line x1="150" y1="128" x2="216" y2="128" stroke-width="18"/>' + filled(circle(R * 0.2)), stroke=11),
    # Spike Mine: eight-point star.
    "mine": svg(poly([(C + (R if i % 2 == 0 else R * 0.45) * math.cos(math.radians(i * 22.5)),
                       C - (R if i % 2 == 0 else R * 0.45) * math.sin(math.radians(i * 22.5))) for i in range(16)]) + filled(circle(R * 0.18)), stroke=9),
    # Serpent body segment and head (head points +X).
    "serpent_segment": svg(poly(regular(4, R, 0)) + poly(regular(4, R * 0.45, 0), extra='stroke-width="7"'), stroke=11),
    "serpent_head": svg(poly([(C + R, C), (C + R * 0.1, C - R * 0.85), (C - R * 0.8, C - R * 0.55), (C - R * 0.8, C + R * 0.55), (C + R * 0.1, C + R * 0.85)])
                        + filled(circle(R * 0.13, C + R * 0.15, C - R * 0.32) + circle(R * 0.13, C + R * 0.15, C + R * 0.32)), stroke=12),
    # Barrier: hexagon shell around the comet.
    "barrier": svg(poly(regular(6, R + 12, 30)), stroke=7),
    # Sector 3 enemies.
    "phantom": svg(poly(regular(3, R)) , stroke=10).replace('stroke-linecap="round"', 'stroke-linecap="round" stroke-dasharray="26 18"'),
    "mender": svg(circle(R * 0.8) + '<line x1="128" y1="78" x2="128" y2="178"/><line x1="78" y1="128" x2="178" y2="128"/>', stroke=12),
    "hive": svg(poly(regular(8, R, 22.5)) + filled(circle(12, C - 30, C) + circle(12, C + 30, C) + circle(12, C, C - 30) + circle(12, C, C + 30)), stroke=11),
    # The Core: big ringed sphere, and its orbiting nodes.
    "core": svg(circle(R) + circle(R * 0.66, extra='stroke-width="8"') + poly(regular(6, R * 0.36, 30), extra='stroke-width="8"'), stroke=12),
    "core_node": svg(poly(regular(4, R * 0.8, 45)) + filled(circle(R * 0.25)), stroke=12),
    # Pause icon.
    "icon_pause": svg('<line x1="100" y1="70" x2="100" y2="186"/><line x1="156" y1="70" x2="156" y2="186"/>', stroke=22),
}

# ---------------------------------------------------------------- upgrade icons (one per upgrade ID)

ICONS = {
    # Shockwave: dot with expanding arcs.
    "icon_impact_shockwave": svg(filled(circle(18)) + circle(50) + circle(84, extra='stroke-dasharray="40 22"'), stroke=10),
    # Arc: lightning bolt.
    "icon_chain_lightning": svg(poly([(150, 36), (86, 136), (132, 136), (104, 220), (176, 112), (128, 112)]), stroke=11),
    # Shatter: burst of shards.
    "icon_split_shatter": svg("".join(
        f'<line x1="{C + 30 * math.cos(math.radians(a)):.1f}" y1="{C - 30 * math.sin(math.radians(a)):.1f}" '
        f'x2="{C + 92 * math.cos(math.radians(a)):.1f}" y2="{C - 92 * math.sin(math.radians(a)):.1f}"/>'
        for a in range(0, 360, 60)) + filled(circle(16)), stroke=12),
    # Reserve: battery with a plus.
    "icon_energy_capacity": svg('<rect x="58" y="84" width="128" height="88" rx="12"/><line x1="200" y1="110" x2="200" y2="146" stroke-width="16"/>'
                                '<line x1="122" y1="104" x2="122" y2="152"/><line x1="98" y1="128" x2="146" y2="128"/>', stroke=12),
    # Overdrive: double chevrons.
    "icon_energy_rush": svg(poly([(70, 64), (134, 128), (70, 192)], closed=False) + poly([(130, 64), (194, 128), (130, 192)], closed=False), stroke=16),
    # Bulwark: shield with a plus.
    "icon_def_shield": svg('<path d="M128 40 L198 68 L192 140 Q182 198 128 218 Q74 198 64 140 L58 68 Z"/>'
                           '<line x1="128" y1="96" x2="128" y2="168"/><line x1="92" y1="132" x2="164" y2="132"/>', stroke=12),
    # Greed: stacked gems.
    "icon_eco_greed": svg(poly([(128, 40), (178, 100), (128, 160), (78, 100)]) + poly([(84, 150), (128, 204), (172, 150)], closed=False), stroke=12),
    # Heavy: weight.
    "icon_impact_heavy": svg(poly([(88, 96), (168, 96), (196, 200), (60, 200)]) + circle(22, 128, 66), stroke=12),
    # Overload: bolt in a ring.
    "icon_chain_overload": svg(circle(90) + poly([(140, 60), (100, 134), (130, 134), (112, 196), (160, 116), (128, 116)]), stroke=10),
    # Barrier: hexagon shell.
    "icon_def_barrier": svg(poly(regular(6, 88, 30)) + poly(regular(6, 50, 30), extra='stroke-opacity="0.6"'), stroke=12),
    # Mine Layer: star with a trail.
    "icon_trail_mine": svg(poly([(150 + (56 if i % 2 == 0 else 24) * math.cos(math.radians(i * 45)),
                                  110 - (56 if i % 2 == 0 else 24) * math.sin(math.radians(i * 45))) for i in range(8)])
                           + '<path d="M40 210 Q70 170 104 168" stroke-dasharray="14 12"/>', stroke=10),
    # Evolutions (Legendary): framed with a star burst.
    "icon_evo_inferno": svg('<path d="M40 190 L100 70 L150 170 L216 60"/>' + '<path d="M40 214 L100 94 L150 194 L216 84" stroke-opacity="0.5"/>', stroke=12),
    "icon_evo_storm": svg(circle(26) + "".join(
        f'<line x1="{C + 40 * math.cos(math.radians(a)):.1f}" y1="{C - 40 * math.sin(math.radians(a)):.1f}" '
        f'x2="{C + 96 * math.cos(math.radians(a + 20)):.1f}" y2="{C - 96 * math.sin(math.radians(a + 20)):.1f}"/>' for a in range(0, 360, 45)), stroke=10),
    "icon_evo_meteor": svg(circle(40, 160, 160) + '<line x1="40" y1="40" x2="128" y2="128" stroke-width="18"/><line x1="70" y1="30" x2="140" y2="100"/><line x1="30" y1="70" x2="100" y2="140"/>', stroke=10),
    "icon_evo_lightspeed": svg(poly([(40, 70), (100, 128), (40, 186)], closed=False) + poly([(100, 70), (160, 128), (100, 186)], closed=False) + poly([(160, 70), (220, 128), (160, 186)], closed=False), stroke=14),
    "icon_evo_fortress": svg('<path d="M128 34 L204 64 L198 140 Q186 204 128 224 Q70 204 58 140 L52 64 Z"/>' + poly(regular(6, 46, 30)), stroke=12),
    # Phase: ghosted, dashed circle.
    "icon_def_phase": svg(circle(80, extra='stroke-dasharray="30 20"') + circle(36, extra='stroke-opacity="0.6"'), stroke=12),
}

# ---------------------------------------------------------------- UI (nine-sliced at runtime)

UI_SIZE = 96
UI = {
    "ui_frame": svg('<rect x="18" y="18" width="60" height="60" rx="14"/>', stroke=4, size=UI_SIZE),
    "ui_fill": f'<svg xmlns="http://www.w3.org/2000/svg" width="{UI_SIZE}" height="{UI_SIZE}"><rect x="18" y="18" width="60" height="60" rx="14" fill="#ffffff"/></svg>',
}


# SVGs edited by hand (in Illustrator or similar) and so no longer listed above. The generator
# exports their PNGs straight from Art/Vector/ and never rewrites them.
HAND_MADE = [
    "splitter_cracked",
    "spark_pickup",
    "icon_bounce_wall",
    "icon_bounce_enemy",
    "icon_trail_fire",
    "icon_energy_refund",
    "icon_energy_focus",
    "icon_eco_magnet",
]


def export(name, source, size, glow_radius, glow_strength, write_svg=True):
    if write_svg:
        with open(os.path.join(SVG_DIR, name + ".svg"), "w") as f:
            f.write(source)

    png = cairosvg.svg2png(bytestring=source.encode(), output_width=size, output_height=size)
    shape = Image.open(io.BytesIO(png)).convert("RGBA")
    alpha = shape.getchannel("A")

    # Neon glow: a blurred copy of the shape behind the crisp line.
    if glow_radius > 0:
        glow = alpha.filter(ImageFilter.GaussianBlur(glow_radius))
        glow = np.clip(np.array(glow, dtype=np.float32) * glow_strength, 0, 255)
        alpha = Image.fromarray(np.maximum(np.array(alpha, dtype=np.float32), glow).astype(np.uint8))

    # White everywhere (even fully transparent pixels) so filtering never adds dark fringes.
    out = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    out.putalpha(alpha)
    out.save(os.path.join(PNG_DIR, name + ".png"), optimize=True)


def fit_canvas(name, source, size):
    """A hand-made SVG whose artboard isn't size x size (say, cropped to the artwork on export)
    would stretch to fill the sprite. Center it on a size x size canvas at its own scale instead."""
    match = re.search(r'viewBox="([-\d.]+)[ ,]+([-\d.]+)[ ,]+([\d.]+)[ ,]+([\d.]+)"', source)
    if not match:
        return source
    x, y, w, h = (float(v) for v in match.groups())
    if (w, h) == (size, size):
        return source
    print(f"Note: {name}.svg is {w:g}x{h:g}, not {size}x{size}; centering it. Set its artboard to "
          f"{size}x{size} to place it yourself.")
    box = f'viewBox="{x - (size - w) / 2:g} {y - (size - h) / 2:g} {size} {size}"'
    return source[:match.start()] + box + source[match.end():]


def spark():
    """Soft round dot for particles."""
    size = 64
    img = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    px = img.load()
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - size / 2 + 0.5, y - size / 2 + 0.5) / (size / 2)
            a = max(0.0, 1.0 - d) ** 2
            px[x, y] = (255, 255, 255, int(255 * a))
    img.save(os.path.join(PNG_DIR, "spark.png"), optimize=True)


def main():
    os.makedirs(SVG_DIR, exist_ok=True)
    os.makedirs(PNG_DIR, exist_ok=True)

    for name, source in SHAPES.items():
        export(name, source, SIZE, glow_radius=9, glow_strength=1.6)
    for name, source in ICONS.items():
        export(name, source, SIZE, glow_radius=7, glow_strength=1.3)
    for name, source in UI.items():
        export(name, source, UI_SIZE, glow_radius=5 if name == "ui_frame" else 0, glow_strength=1.5)
    for name in HAND_MADE:
        with open(os.path.join(SVG_DIR, name + ".svg")) as f:
            source = fit_canvas(name, f.read(), SIZE)
        if name.startswith("icon_"):
            export(name, source, SIZE, glow_radius=7, glow_strength=1.3, write_svg=False)
        else:
            export(name, source, SIZE, glow_radius=9, glow_strength=1.6, write_svg=False)
    spark()

    print(f"Wrote {len(SHAPES) + len(ICONS) + len(UI)} SVGs to {SVG_DIR}, kept {len(HAND_MADE)} hand-made ones")
    print(f"Wrote PNG sprites to {PNG_DIR}")


if __name__ == "__main__":
    main()
