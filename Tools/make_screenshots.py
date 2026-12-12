"""
Builds Ricomet's App Store screenshots from frames of the clips in Marketing/.

Each screenshot is a caption plus a game frame in a neon border, on the arena grid:
    iPhone 6.3" landscape  2622x1206  caption on the left
    iPad 13" landscape     2752x2064  caption on top
App Store Connect scales these down for smaller devices. PNG, no transparency.

Usage (from the repository root; needs ffmpeg, numpy and Pillow):
    python3 Tools/make_screenshots.py
Writes Marketing/AppStore/Screenshots/{iPhone,iPad}/NN_name.png.
"""
import os
import subprocess
import sys
import tempfile

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_trailer as mt  # noqa: E402

ROOT = mt.ROOT
OUT = os.path.join(ROOT, "Marketing", "AppStore", "Screenshots")

# (file name, clip, seconds, framing, iPhone caption, iPad caption, caption color, subcaption)
# Framing: "crop" for gameplay (arena only), "full" for menus. "|" breaks a caption line.
# The first screenshot shows in search results, so it carries the hook.
SCREENSHOTS = [
    ("01_ricochet", 13, 1.0, "crop", "DRAG.|RELEASE.|RICOCHET.", "DRAG. RELEASE. RICOCHET.", mt.CYAN,
     "One finger. Total chaos."),
    ("02_refund", 11, 0.2, "crop", "EVERY KILL|REFUNDS|YOUR DASH", "EVERY KILL|REFUNDS YOUR DASH", mt.MAGENTA,
     "Chain kills to keep flying."),
    ("03_builds", 15, 0.3, "crop", "BUILD|SOMETHING|RIDICULOUS", "BUILD SOMETHING|RIDICULOUS", mt.YELLOW,
     "Over 20 upgrades and evolutions."),
    ("04_bosses", 8, 42.0, "crop", "TAKE DOWN|3 BOSSES", "TAKE DOWN 3 BOSSES", mt.ORANGE,
     "The Prism, the Serpent and the Core."),
    ("05_quick_runs", 14, 18.0, "crop", "QUICK RUNS.|BIG COMBOS.", "QUICK RUNS. BIG COMBOS.", mt.CYAN,
     "Runs take 3 to 8 minutes."),
    ("06_core", 19, 4.0, "crop", "SURVIVE|THE CORE", "SURVIVE THE CORE", mt.MAGENTA,
     "Clear all three sectors to win."),
    ("07_daily", 24, 0.5, "full", "A NEW|DAILY RUN|EVERY DAY", "A NEW DAILY RUN|EVERY DAY", mt.CYAN,
     "Missions, unlocks and leaderboards."),
    ("08_style", 21, 10.0, "full", "UNLOCK|COMETS, SKINS|AND TRAILS", "UNLOCK COMETS,|SKINS AND TRAILS", mt.VIOLET,
     "6 comets. 39 skins and trails."),
]


class Canvas:
    """Size and layout of one device's screenshots."""

    def __init__(self, name, w, h, shot, caption_center, caption_width, caption_size, side):
        self.name, self.w, self.h = name, w, h
        self.shot = shot                      # (x, y, width) of the game frame; height is 16:9
        self.caption_center = caption_center  # (x, y)
        self.caption_width = caption_width
        self.caption_size = caption_size
        self.side = side                      # True: caption beside the frame, False: above it
        self.tall = False


IPHONE = Canvas("iPhone", 2622, 1206, (783, 100, 1788), (402, 549), 676, 108, True)
IPAD = Canvas("iPad", 2752, 2064, (100, 520, 2552), (1376, 250), 2400, 136, False)


def grab(clip, seconds, framing, path):
    """One full-resolution frame, cropped to the arena for gameplay."""
    source = os.path.join(mt.CLIPS, f"Movie_{clip:03d}.mp4")
    x, y, w, h = mt.ARENA_CROP
    vf = f"crop={w}:{h}:{x}:{y}" if framing == "crop" else "null"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", f"{seconds:.3f}", "-i", source,
                    "-frames:v", "1", "-vf", vf, path], check=True)
    return Image.open(path).convert("RGBA")


def caption(image, canvas, text, color, sub):
    lines = text.split("|")
    # One size for every line, so a short line doesn't come out bigger than the rest.
    size = min(mt.fit(line, canvas.caption_size, canvas.caption_width) for line in lines)
    step = size * 1.18
    sub_gap = size * 0.95
    block = step * (len(lines) - 1) + sub_gap
    cx, cy = canvas.caption_center
    top = cy - block / 2
    for i, line in enumerate(lines):
        mt.glow_text(image, line, size, color, (cx, top + i * step), glow=22)
    mt.glow_text(image, sub, int(size * 0.42), mt.SOFT_WHITE, (cx, top + block), glow=6,
                 max_width=canvas.caption_width)


def frame(image, canvas, shot, color):
    x, y, w = canvas.shot
    h = int(w * 9 / 16)
    shot = shot.resize((w, h), Image.LANCZOS)

    border = Image.new("RGBA", image.size, (0, 0, 0, 0))
    ImageDraw.Draw(border).rounded_rectangle([x - 10, y - 10, x + w + 10, y + h + 10], radius=28,
                                             outline=color + (255,), width=10)
    image.alpha_composite(border.filter(ImageFilter.GaussianBlur(26)))
    image.alpha_composite(border.filter(ImageFilter.GaussianBlur(10)))

    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, w - 1, h - 1], radius=20, fill=255)
    image.paste(shot, (x, y), mask)
    image.alpha_composite(border)


def build(canvas, work):
    folder = os.path.join(OUT, canvas.name)
    os.makedirs(folder, exist_ok=True)
    for name, clip, seconds, framing, phone_text, pad_text, color, sub in SCREENSHOTS:
        text = phone_text if canvas.side else pad_text
        shot = grab(clip, seconds, framing, os.path.join(work, f"{name}.png"))
        image = mt.grid_background(canvas)
        frame(image, canvas, shot, color)
        caption(image, canvas, text, color, sub)
        path = os.path.join(folder, name + ".png")
        image.convert("RGB").save(path)
        print("Wrote " + os.path.relpath(path, ROOT))


def main():
    with tempfile.TemporaryDirectory() as work:
        for canvas in (IPHONE, IPAD):
            build(canvas, work)


if __name__ == "__main__":
    main()
