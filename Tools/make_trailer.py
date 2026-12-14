"""
Builds Ricomet's trailers from the clips in Marketing/ (Unity Recorder, 1920x1080 60 fps).

Cuts land on the beat of a 120 BPM synthwave track made with the same synth as the game's
music (Tools/generate_audio.py), with neon title cards in Orbitron and a few game sound
effects on the hits. Clip audio is dropped so the music stays clean.

Cuts:
    full            Marketing/Ricomet_Trailer.mp4             64 s, 1920x1080 (release trailer)
    short           Marketing/Ricomet_Trailer_30s.mp4         30 s, 1920x1080 (ads, X)
    vertical        Marketing/Ricomet_Trailer_Vertical.mp4    30 s, 1080x1920 (TikTok, Shorts, Reels)
    preview-iphone  Marketing/AppStore/Preview_iPhone.mp4     29.5 s, 1920x886 30 fps (App Preview)
    preview-ipad    Marketing/AppStore/Preview_iPad.mp4       29.5 s, 1600x1200 30 fps (App Preview)
    clips           Marketing/X/*.mp4  short gameplay clips with the game's own audio, for posts
    shorts          Marketing/Shorts/*.mp4  the same clips at 1080x1920 with hooks (TikTok, Shorts)

App Previews may only show the app itself, so they have titles over footage but no title
cards or end card.

To re-cut with new footage, record the clips again under the same names (or edit the shot
lists below) and re-run.

Usage (from the repository root; needs ffmpeg, numpy and Pillow):
    python3 Tools/make_trailer.py              # every cut
    python3 Tools/make_trailer.py vertical     # just one (or several)
    python3 Tools/make_trailer.py --launch short vertical shorts   # "OUT NOW" versions, *_Launch.mp4
"""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate_audio as ga  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CLIPS = os.path.join(ROOT, "Marketing")
FONT = os.path.join(ROOT, "Assets", "Resources", "Fonts", "Orbitron-Bold.ttf")
SFX = os.path.join(ROOT, "Assets", "Resources", "Audio", "Sfx")

FPS = 60
BPM = 120
BAR = 4 * 60.0 / BPM  # 2 seconds: every cut is a whole or half bar.
SR = 44100

# Game colors (UITheme).
CYAN = (0, 242, 255)
MAGENTA = (255, 46, 196)
YELLOW = (255, 230, 46)
ORANGE = (255, 140, 26)
VIOLET = (158, 128, 255)
SOFT_WHITE = (190, 190, 210)
BACKGROUND = (7, 6, 15)

TAGLINE = "DRAG.  RELEASE.  RICOCHET."
CALL_TO_ACTION = "COMING SOON TO iOS"
# With --launch, cuts say this instead and are written with a _Launch suffix.
LAUNCH_CALL_TO_ACTION = "OUT NOW ON iOS"
output_suffix = ""

# The game window leaves margins around the arena; this crop fills a 16:9 frame with it and
# leaves out the HUD. The vertical cut trims the sides a little more (3:2) so it reads bigger.
ARENA_CROP = (220, 144, 1480, 832)
ARENA_CROP_TALL = (336, 144, 1248, 832)

# A shot: (clip number, start seconds, length in bars, framing, title, title color, sound).
# Framing: "crop" gameplay, "full" whole screen, "menu" a menu with the title below it,
# "card" a title card on the grid, "end" the end card.
FULL_SHOTS = [
    # Hook: the biggest hits first.
    (13, 0.0, 1, "crop", None, None, "explosion"),
    (6, 8.8, 1, "crop", None, None, None),
    # Drag. Release. Ricochet.
    (2, 3.2, 1, "crop", "DRAG.", CYAN, "dash"),
    (3, 1.4, 1, "crop", "RELEASE.", MAGENTA, "dash"),
    (16, 1.2, 1, "crop", "RICOCHET", YELLOW, "dash"),
    (15, 0.0, 1, "crop", "THROUGH EVERYTHING.", CYAN, "dash"),
    # Momentum.
    (4, 0.0, 1, "crop", "EVERY KILL", MAGENTA, "combo"),
    (7, 0.3, 1, "crop", "REFUNDS YOUR DASH", MAGENTA, None),
    (11, 0.0, 0.5, "crop", None, None, None),
    (6, 2.0, 0.5, "crop", None, None, None),
    (9, 0.3, 0.5, "crop", None, None, None),
    (10, 0.3, 0.5, "crop", None, None, None),
    # Builds.
    (18, 0.0, 0.5, "menu", None, None, "shop_open"),
    (15, 9.4, 1, "crop", "BUILD SOMETHING", YELLOW, None),
    (15, 3.0, 1, "crop", "RIDICULOUS.", YELLOW, None),
    (5, 2.4, 0.5, "crop", None, None, None),
    (12, 0.0, 0.5, "crop", None, None, None),
    (1, 57.5, 0.5, "crop", None, None, None),
    # Bosses.
    (None, 0.0, 1, "card", "3 SECTORS  /  3 BOSSES", ORANGE, "boss_warning"),
    (8, 40.3, 1, "crop", "THE PRISM", MAGENTA, "beam_fire"),
    (8, 44.5, 1, "crop", None, None, None),
    (14, 3.0, 1, "crop", "THE SERPENT", MAGENTA, "serpent_roar"),
    (14, 10.4, 1, "crop", None, None, None),
    (14, 17.5, 1, "crop", None, None, None),
    (19, 0.6, 1, "crop", None, None, "core_pulse"),
    (19, 3.4, 1, "crop", "THE CORE", MAGENTA, None),
    (19, 25.0, 1, "crop", None, None, None),
    (19, 32.0, 1, "crop", None, None, "arena_shrink"),
    (19, 39.6, 1, "full", None, None, "boss_defeat"),
    # Meta.
    (23, 0.0, 1, "menu", "6 COMETS", CYAN, "shop_buy"),
    (21, 6.2, 1, "menu", "SKINS AND TRAILS", VIOLET, None),
    (21, 9.2, 1, "menu", None, None, None),
    (24, 0.0, 1, "menu", "DAILY RUNS AND MISSIONS", CYAN, None),
    (22, 1.2, 1, "menu", "UPGRADE IN THE LAB", YELLOW, "shop_buy"),
    # End card.
    (None, 0.0, 2, "end", None, None, "explosion"),
]

# (music, first bar, bars): one entry per section, lined up with the shots.
FULL_MUSIC = [
    ("game", 0, 2),     # hook
    ("sparse", 2, 4),   # drag, release, ricochet
    ("game", 6, 8),     # momentum and builds
    ("riser", 0, 1),    # boss card
    ("boss", 0, 10),    # bosses
    ("game", 0, 5),     # meta
    ("end", 0, 2),      # end card
]

SHORT_SHOTS = [
    (13, 0.0, 1, "crop", None, None, "explosion"),
    (6, 8.8, 1, "crop", None, None, None),
    (2, 3.3, 0.5, "crop", "DRAG.", CYAN, "dash"),
    (3, 2.3, 0.5, "crop", "RELEASE.", MAGENTA, "dash"),
    (16, 1.2, 0.5, "crop", "RICOCHET", YELLOW, "dash"),
    (15, 0.0, 1, "crop", "THROUGH EVERYTHING.", CYAN, "dash"),
    (4, 0.0, 1, "crop", "EVERY KILL REFUNDS YOUR DASH", MAGENTA, "combo"),
    (6, 2.0, 0.5, "crop", None, None, None),
    (9, 0.3, 0.5, "crop", None, None, None),
    (18, 0.0, 0.5, "menu", None, None, "shop_open"),
    (15, 9.4, 1, "crop", "BUILD SOMETHING RIDICULOUS.", YELLOW, None),
    (8, 40.3, 1, "crop", "3 BOSSES", ORANGE, "beam_fire"),
    (14, 10.4, 1, "crop", None, None, "serpent_roar"),
    (19, 3.4, 1, "crop", None, None, "core_pulse"),
    (19, 32.0, 1, "crop", None, None, None),
    (21, 6.2, 1, "menu", "SKINS AND TRAILS", VIOLET, "shop_buy"),
    (None, 0.0, 2, "end", None, None, "explosion"),
]

SHORT_MUSIC = [
    ("game", 0, 2),      # hook
    ("sparse", 2, 2.5),  # drag, release, ricochet
    ("game", 6, 3.5),    # momentum and builds
    ("boss", 0, 4),      # bosses
    ("game", 0, 1),      # style
    ("end", 0, 2),       # end card
]

# The 30 s cut without the end card (previews must be screen captures), ending on comets and
# the main menu. Just under 30 s so the file never runs over Apple's limit.
PREVIEW_SHOTS = SHORT_SHOTS[:-1] + [
    (23, 0.0, 1, "menu", "6 COMETS", CYAN, "shop_buy"),
    (25, 0.5, 0.75, "full", None, None, None),
]
PREVIEW_MUSIC = SHORT_MUSIC[:-1] + [("game", 1, 1.75)]

CUTS = {
    "full": ("Ricomet_Trailer.mp4", FULL_SHOTS, FULL_MUSIC, "wide"),
    "short": ("Ricomet_Trailer_30s.mp4", SHORT_SHOTS, SHORT_MUSIC, "wide"),
    "vertical": ("Ricomet_Trailer_Vertical.mp4", SHORT_SHOTS, SHORT_MUSIC, "tall"),
    "preview-iphone": (os.path.join("AppStore", "Preview_iPhone.mp4"), PREVIEW_SHOTS, PREVIEW_MUSIC, "preview-iphone"),
    "preview-ipad": (os.path.join("AppStore", "Preview_iPad.mp4"), PREVIEW_SHOTS, PREVIEW_MUSIC, "preview-ipad"),
}

# Gameplay clips for posts: (file name, clip, start, seconds, framing). Continuous footage
# with the game's own music and sound, so they feel like real play.
X_CLIPS = [
    ("01_mega_kill", 13, 0.0, 6.0, "crop"),
    ("02_bounce_chain", 15, 0.0, 12.5, "crop"),
    ("03_aim_and_dash", 2, 2.5, 6.5, "crop"),
    ("04_prism_boss", 8, 38.0, 10.0, "crop"),
    ("05_serpent_boss", 14, 8.0, 12.0, "crop"),
    ("06_the_core", 19, 0.0, 12.0, "crop"),
    ("07_run_clear", 19, 30.0, 13.4, "full"),
    ("08_style", 21, 0.0, 16.0, "full"),
]


# ---------------------------------------------------------------- layouts

class Layout:
    """Frame size and where things go: footage, titles and the end card."""

    def __init__(self, shape):
        self.shape = shape
        self.tall = shape == "tall"
        self.fps = FPS
        self.crop = ARENA_CROP_TALL if self.tall else ARENA_CROP
        self.menu_title_size = 84
        self.w, self.h = (1080, 1920) if self.tall else (1920, 1080)
        if shape == "preview-iphone":
            # 2.17:1, like the phone: a wider slice of the arena fills it.
            self.w, self.h, self.fps = 1920, 886, 30
            self.crop = (80, 154, 1760, 812)
            self.gameplay = (0, 0, 1920, 886)
            self.menu = (330, 10, 1260, 709)
            self.full = (172, 0, 1575, 886)
            self.title_y = 770
            self.menu_title_y = 800
            self.title_size = 88
            self.menu_title_size = 72
            self.max_width = 1760
        elif shape == "preview-ipad":
            # 4:3: footage on top, title underneath.
            self.w, self.h, self.fps = 1600, 1200, 30
            self.gameplay = (0, 110, 1600, 900)
            self.menu = self.gameplay
            self.full = self.gameplay
            self.title_y = 1105
            self.menu_title_y = 1105
            self.title_size = 84
            self.menu_title_size = 84
            self.max_width = 1500
        elif self.tall:
            # Footage in the middle; logo above, title and call to action below.
            self.gameplay = (0, 600, 1080, 720)
            self.menu = (0, 656, 1080, 608)
            self.full = self.menu
            self.title_y = 1490
            self.menu_title_y = 1490
            self.title_size = 96
            self.max_width = 980
        else:
            self.gameplay = (0, 0, 1920, 1080)
            self.menu = (192, 24, 1536, 864)
            self.full = (0, 0, 1920, 1080)
            self.title_y = 930
            self.menu_title_y = 984
            self.title_size = 104
            self.max_width = 1760

    def frame(self, framing):
        return {"crop": self.gameplay, "menu": self.menu, "full": self.full}[framing]


# ---------------------------------------------------------------- titles

def font(size):
    return ImageFont.truetype(FONT, size)


def fit(text, size, max_width):
    """Largest font size up to size that keeps the text within max_width."""
    draw = ImageDraw.Draw(Image.new("RGBA", (1, 1)))
    while size > 24:
        box = draw.textbbox((0, 0), text, font=font(size))
        if box[2] - box[0] <= max_width:
            break
        size -= 4
    return size


def glow_text(image, text, size, color, center, glow=18, max_width=None):
    """Neon text: a blurred colored halo, a soft shadow, the colored letters, then a light core."""
    if max_width:
        size = fit(text, size, max_width)
    f = font(size)
    draw = ImageDraw.Draw(image)
    box = draw.textbbox((0, 0), text, font=f)
    x = center[0] - (box[2] - box[0]) / 2 - box[0]
    y = center[1] - (box[3] - box[1]) / 2 - box[1]

    def layer(offset=(0, 0), fill=color + (255,)):
        out = Image.new("RGBA", image.size, (0, 0, 0, 0))
        ImageDraw.Draw(out).text((x + offset[0], y + offset[1]), text, font=f, fill=fill)
        return out

    halo = layer().filter(ImageFilter.GaussianBlur(glow))
    image.alpha_composite(halo)
    image.alpha_composite(halo)
    # The shadow keeps titles readable over busy gameplay.
    image.alpha_composite(layer((4, 5), (0, 0, 0, 200)).filter(ImageFilter.GaussianBlur(3)))
    image.alpha_composite(layer())
    core = tuple(int(c + (255 - c) * 0.55) for c in color)
    image.alpha_composite(layer(fill=core + (255,)).filter(ImageFilter.GaussianBlur(1.2)))


def wrap(text, limit):
    """Splits a long title into lines of about limit characters."""
    lines, line = [], ""
    for word in text.split():
        if line and len(line) + 1 + len(word) > limit:
            lines.append(line)
            line = word
        else:
            line = (line + " " + word).strip()
    lines.append(line)
    return lines


def title_lines(image, layout, text, color, center_y, size):
    lines = wrap(text, 14) if layout.tall else [text]
    step = size * 1.15
    top = center_y - step * (len(lines) - 1) / 2
    for i, line in enumerate(lines):
        glow_text(image, line, size, color, (layout.w / 2, top + i * step), max_width=layout.max_width)


def grid_background(layout):
    w, h = layout.w, layout.h
    image = Image.new("RGBA", (w, h), BACKGROUND + (255,))
    draw = ImageDraw.Draw(image)
    for x in range(0, w, 80):
        draw.line([(x, 0), (x, h)], fill=(40, 30, 80, 255), width=1)
    for y in range(0, h, 80):
        draw.line([(0, y), (w, y)], fill=(40, 30, 80, 255), width=1)
    vignette = Image.new("L", (w, h), 0)
    ImageDraw.Draw(vignette).ellipse([-300, -250, w + 300, h + 250], fill=255)
    vignette = vignette.filter(ImageFilter.GaussianBlur(160))
    dark = Image.new("RGBA", (w, h), BACKGROUND + (255,))
    return Image.composite(image, dark, vignette)


def backdrop(layout):
    """What sits behind the footage: the grid, plus the logo and call to action when tall."""
    image = grid_background(layout)
    if layout.tall:
        glow_text(image, "RICOMET", 170, CYAN, (layout.w / 2, 300), glow=26)
        glow_text(image, TAGLINE, 40, MAGENTA, (layout.w / 2, 440), glow=10)
        glow_text(image, CALL_TO_ACTION, 54, YELLOW, (layout.w / 2, 1720), glow=12)
    return image


def title_overlay(layout, text, color, framing, path):
    image = Image.new("RGBA", (layout.w, layout.h), (0, 0, 0, 0))
    center_y = layout.menu_title_y if framing == "menu" else layout.title_y
    size = layout.menu_title_size if framing == "menu" and not layout.tall else layout.title_size
    title_lines(image, layout, text, color, center_y, size)
    image.save(path)


def title_card(layout, text, color, path):
    image = grid_background(layout)
    title_lines(image, layout, text, color, layout.h / 2, 110)
    image.save(path)


def end_card(layout, path):
    image = grid_background(layout)
    cx, cy = layout.w / 2, layout.h / 2
    glow_text(image, "RICOMET", 230, CYAN, (cx, cy - 130), glow=30, max_width=layout.w - 100)
    glow_text(image, TAGLINE, 52, MAGENTA, (cx, cy + 50), glow=12, max_width=layout.w - 120)
    glow_text(image, CALL_TO_ACTION, 64, YELLOW, (cx, cy + 190), glow=14, max_width=layout.w - 120)
    glow_text(image, "MM'S GAMING CO", 34, SOFT_WHITE, (cx, layout.h - 120), glow=6)
    image.save(path)


# ---------------------------------------------------------------- video

def run(args):
    subprocess.run(args, check=True)


def encode_args(path, layout):
    if layout.fps != FPS:
        # App Previews: Apple asks for H.264 High at level 4.0, about 10-12 Mbps.
        quality = ["-b:v", "11M", "-maxrate", "12M", "-bufsize", "24M", "-profile:v", "high", "-level", "4.0"]
    else:
        quality = ["-crf", "18"]
    return ["-an", "-r", str(layout.fps), "-c:v", "libx264", "-preset", "medium"] + quality + [
        "-pix_fmt", "yuv420p", path]


def footage_filter(layout, framing):
    """Crops and scales a clip into its spot in the frame."""
    x, y, w, h = layout.frame(framing)
    if framing == "crop":
        cx, cy, cw, ch = layout.crop
        return f"crop={cw}:{ch}:{cx}:{cy},scale={w}:{h}:flags=lanczos", (x, y, w, h)
    return f"scale={w}:{h}:flags=lanczos", (x, y, w, h)


def render_shot(layout, index, shot, work):
    clip, start, bars, framing, text, color, _ = shot
    length = bars * BAR
    out = os.path.join(work, f"shot_{index:02d}.mp4")
    loop = ["-loop", "1", "-t", f"{length:.3f}", "-i"]

    if framing in ("card", "end"):
        still = os.path.join(work, f"card_{index:02d}.png")
        if framing == "end":
            end_card(layout, still)
            fade = "fade=in:st=0:d=0.15"
        else:
            title_card(layout, text, color, still)
            fade = f"fade=in:st=0:d=0.25,fade=out:st={length - 0.35:.3f}:d=0.35"
        run(["ffmpeg", "-v", "error", "-y"] + loop + [still, "-vf", f"format=yuv420p,{fade}"] + encode_args(out, layout))
        return out

    source = os.path.join(CLIPS, f"Movie_{clip:03d}.mp4")
    scale, (x, y, w, h) = footage_filter(layout, framing)
    inputs = ["-ss", f"{start:.3f}", "-t", f"{length:.3f}", "-i", source]

    if (w, h) == (layout.w, layout.h):
        graph = f"[0:v]{scale},fps={layout.fps},setsar=1[v]"
    else:
        background = os.path.join(work, "backdrop.png")
        if not os.path.exists(background):
            backdrop(layout).save(background)
        inputs += loop + [background]
        graph = (f"[0:v]{scale},fps={layout.fps},setsar=1[m];[1:v]format=yuv420p,fps={layout.fps}[bg];"
                 f"[bg][m]overlay={x}:{y}:shortest=1[v]")

    if text:
        overlay = os.path.join(work, f"title_{index:02d}.png")
        title_overlay(layout, text, color, framing, overlay)
        n = inputs.count("-i")
        inputs += loop + [overlay]
        graph += (f";[{n}:v]format=rgba,fade=in:st=0:d=0.12:alpha=1,"
                  f"fade=out:st={length - 0.2:.3f}:d=0.2:alpha=1[t];[v][t]overlay=0:0[v]")

    run(["ffmpeg", "-v", "error", "-y"] + inputs + ["-filter_complex", graph, "-map", "[v]",
         "-frames:v", str(int(round(length * layout.fps)))] + encode_args(out, layout))
    return out


# ---------------------------------------------------------------- music

def bars_of(loop, first, count):
    """count bars (halves allowed) of a loop, starting at bar first and wrapping around."""
    size = int(BAR * SR)
    total = len(loop) // size
    whole = int(np.ceil(count))
    out = np.concatenate([loop[((first + i) % total) * size:((first + i) % total + 1) * size] for i in range(whole)])
    return out[:int(count * size)]


def read_sfx(name):
    with wave.open(os.path.join(SFX, name + ".wav")) as w:
        data = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32767
        if w.getframerate() != SR:
            data = np.interp(np.arange(0, len(data), w.getframerate() / SR), np.arange(len(data)), data)
    return data


def riser(seconds):
    t = np.arange(int(seconds * SR)) / SR
    noise = ga.noise(seconds, SR)
    swell = ga.tone(ga.sweep(110, 880, seconds, SR), seconds, "saw", SR)
    return (ga.lowpass(noise, 0.5) * 0.25 + ga.lowpass(swell, 0.6) * 0.2) * (t / seconds) ** 2


def end_hit(seconds):
    t = np.arange(int(seconds * SR)) / SR
    chord = sum(ga.lowpass(ga.tone(ga.note(n), seconds, "saw", SR), 0.5) for n in (45, 57, 60, 64, 69))
    out = chord * np.exp(-t * 1.1) * 0.22
    kick = ga.drum_kick(SR)
    out[:len(kick)] += kick * 1.2
    return out


def music(shots, plan):
    am, f, c, g = (57, 60, 64), (53, 57, 60), (48, 52, 55), (55, 59, 62)
    dm, bb, gm, a = (62, 65, 69), (58, 62, 65), (55, 58, 62), (57, 61, 64)
    loops = {
        "game": ga.track(BPM, [am, f, c, g], 2, [0, 2, 1, 3, 2, 4, 1, 2], "saw", 4, sr=SR),
        "sparse": ga.track(BPM, [am, f, c, g], 2, [0, 2, 1, 3, 2, 4, 1, 2], "saw", 8, hats=False, sr=SR),
        "boss": ga.track(BPM, [dm, bb, gm, a], 1, [0, 1, 2, 3, 0, 2, 4, 2], "square", 4, sr=SR),
    }

    parts = []
    for name, first, count in plan:
        if name == "riser":
            parts.append(riser(count * BAR))
        elif name == "end":
            parts.append(end_hit(count * BAR))
        else:
            parts.append(bars_of(loops[name], first, count))
    song = np.concatenate(parts)
    total = int(sum(s[2] for s in shots) * BAR * SR)
    song = np.pad(song, (0, max(0, total - len(song))))[:total]

    # Sound effects on the cuts.
    at = 0.0
    for shot in shots:
        if shot[6]:
            hit = read_sfx(shot[6]) * 0.55
            i = int(at * SR)
            song[i:i + len(hit)] += hit[:len(song) - i]
        at += shot[2] * BAR

    fade = int(1.5 * SR)
    song[-fade:] *= np.linspace(1, 0, fade)
    return song


# ---------------------------------------------------------------- main

def build(name):
    filename, shots, plan, shape = CUTS[name]
    layout = Layout(shape)
    stem, ext = os.path.splitext(filename)
    output = os.path.join(CLIPS, stem + output_suffix + ext)
    os.makedirs(os.path.dirname(output), exist_ok=True)
    with tempfile.TemporaryDirectory() as work:
        parts = []
        for i, shot in enumerate(shots):
            print(f"{name}: shot {i + 1}/{len(shots)}")
            parts.append(render_shot(layout, i, shot, work))

        listing = os.path.join(work, "shots.txt")
        with open(listing, "w") as f:
            f.writelines(f"file '{p}'\n" for p in parts)
        video = os.path.join(work, "video.mp4")
        run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", listing, "-c", "copy", video])

        audio = os.path.join(work, "music.wav")
        ga.write(audio, music(shots, plan), SR, 0.89)

        run(["ffmpeg", "-v", "error", "-y", "-i", video, "-i", audio, "-map", "0:v", "-map", "1:a",
             "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-ac", "2", "-shortest", "-movflags", "+faststart",
             output])
    print("Wrote " + os.path.relpath(output, ROOT))


def build_clips():
    """Short gameplay clips for posts, keeping the game's music and sound, with a small logo."""
    layout = Layout("wide")
    folder = os.path.join(CLIPS, "X")
    os.makedirs(folder, exist_ok=True)
    with tempfile.TemporaryDirectory() as work:
        badge = os.path.join(work, "badge.png")
        image = Image.new("RGBA", (layout.w, layout.h), (0, 0, 0, 0))
        glow_text(image, "RICOMET", 46, CYAN, (layout.w - 170, layout.h - 52), glow=10)
        image.save(badge)

        for name, clip, start, seconds, framing in X_CLIPS:
            source = os.path.join(CLIPS, f"Movie_{clip:03d}.mp4")
            scale, _ = footage_filter(layout, framing)
            fade = f"fade=in:st=0:d=0.2,fade=out:st={seconds - 0.4:.3f}:d=0.4"
            audio_fade = f"afade=in:st=0:d=0.2,afade=out:st={seconds - 0.4:.3f}:d=0.4"
            output = os.path.join(folder, name + ".mp4")
            run(["ffmpeg", "-v", "error", "-y", "-ss", f"{start:.3f}", "-t", f"{seconds:.3f}", "-i", source,
                 "-loop", "1", "-t", f"{seconds:.3f}", "-i", badge, "-filter_complex",
                 f"[0:v]{scale},fps={FPS},setsar=1[g];[g][1:v]overlay=0:0,{fade}[v];[0:a]{audio_fade}[a]",
                 "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-preset", "medium", "-crf", "19",
                 "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", output])
            print("Wrote " + os.path.relpath(output, ROOT))


# On-screen hooks for the vertical clips (TikTok, YouTube Shorts, Reels), by clip name.
SHORT_HOOKS = {
    "01_mega_kill": ("ONE DASH.", "WHOLE WAVE.", YELLOW),
    "02_bounce_chain": ("WALLS ARE", "YOUR FRIEND", CYAN),
    "03_aim_and_dash": ("TIME SLOWS", "WHILE YOU AIM", MAGENTA),
    "04_prism_boss": ("BOSS 1:", "THE PRISM", CYAN),
    "05_serpent_boss": ("BOSS 2:", "THE SERPENT", MAGENTA),
    "06_the_core": ("BOSS 3:", "THE CORE", ORANGE),
    "07_run_clear": ("FULL RUN", "CLEAR", YELLOW),
    "08_style": ("PICK YOUR", "STYLE", VIOLET),
}


def build_shorts():
    """The post clips at 1080x1920: logo on top, footage in the middle, a hook and call to action
    below. Text stays clear of the bottom and right edge, where TikTok and Shorts put their buttons."""
    layout = Layout("tall")
    folder = os.path.join(CLIPS, "Shorts")
    os.makedirs(folder, exist_ok=True)
    with tempfile.TemporaryDirectory() as work:
        for name, clip, start, seconds, framing in X_CLIPS:
            top, bottom, color = SHORT_HOOKS[name]
            image = grid_background(layout)
            glow_text(image, "RICOMET", 150, CYAN, (layout.w / 2, 330), glow=24)
            glow_text(image, TAGLINE, 36, MAGENTA, (layout.w / 2, 455), glow=8, max_width=860)
            glow_text(image, top, 84, color, (layout.w / 2, 1445), glow=14, max_width=860)
            glow_text(image, bottom, 84, color, (layout.w / 2, 1545), glow=14, max_width=860)
            glow_text(image, CALL_TO_ACTION, 44, SOFT_WHITE, (layout.w / 2, 1660), glow=8, max_width=860)
            background = os.path.join(work, name + ".png")
            image.save(background)

            source = os.path.join(CLIPS, f"Movie_{clip:03d}.mp4")
            scale, (x, y, w, h) = footage_filter(layout, "crop" if framing == "crop" else "full")
            fade = f"fade=in:st=0:d=0.2,fade=out:st={seconds - 0.4:.3f}:d=0.4"
            audio_fade = f"afade=in:st=0:d=0.2,afade=out:st={seconds - 0.4:.3f}:d=0.4"
            output = os.path.join(folder, name + output_suffix + ".mp4")
            run(["ffmpeg", "-v", "error", "-y", "-ss", f"{start:.3f}", "-t", f"{seconds:.3f}", "-i", source,
                 "-loop", "1", "-t", f"{seconds:.3f}", "-i", background, "-filter_complex",
                 f"[0:v]{scale},fps={FPS},setsar=1[g];[1:v]format=yuv420p,fps={FPS}[bg];"
                 f"[bg][g]overlay={x}:{y}:shortest=1,{fade}[v];[0:a]{audio_fade}[a]",
                 "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-preset", "medium", "-crf", "19",
                 "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", output])
            print("Wrote " + os.path.relpath(output, ROOT))


def main():
    global CALL_TO_ACTION, output_suffix
    args = sys.argv[1:]
    if "--launch" in args:
        args.remove("--launch")
        CALL_TO_ACTION = LAUNCH_CALL_TO_ACTION
        output_suffix = "_Launch"
    names = args or list(CUTS) + ["clips", "shorts"]
    for name in names:
        if name == "clips":
            build_clips()
        elif name == "shorts":
            build_shorts()
        elif name in CUTS:
            build(name)
        else:
            sys.exit(f"Unknown cut '{name}'. Choose from: {', '.join(list(CUTS) + ['clips', 'shorts'])}")


if __name__ == "__main__":
    main()
