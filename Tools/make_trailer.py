"""
Builds Ricomet's release trailer from the clips in Marketing/ (Unity Recorder, 1920x1080 60 fps).

Cuts land on the beat of a 120 BPM synthwave track made with the same synth as the game's
music (Tools/generate_audio.py), with neon title cards in Orbitron and a few game sound
effects on the hits. Clip audio is dropped so the music stays clean.

To re-cut with new footage, record the clips again under the same names (or edit SHOTS below)
and re-run.

Usage (from the repository root; needs ffmpeg, numpy and Pillow):
    python3 Tools/make_trailer.py
Writes Marketing/Ricomet_Trailer.mp4.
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
OUTPUT = os.path.join(CLIPS, "Ricomet_Trailer.mp4")
FONT = os.path.join(ROOT, "Assets", "Resources", "Fonts", "Orbitron-Bold.ttf")
SFX = os.path.join(ROOT, "Assets", "Resources", "Audio", "Sfx")

W, H, FPS = 1920, 1080, 60
BPM = 120
BAR = 4 * 60.0 / BPM  # 2 seconds: every cut is a whole or half bar.
SR = 44100

# Game colors (UITheme).
CYAN = (0, 242, 255)
MAGENTA = (255, 46, 196)
YELLOW = (255, 230, 46)
ORANGE = (255, 140, 26)
VIOLET = (158, 128, 255)
BACKGROUND = (7, 6, 15)

# The game window leaves margins around the arena; this crop fills the frame with it and
# leaves out the HUD.
GAMEPLAY_CROP = "crop=1480:832:220:144,scale=1920:1080:flags=lanczos"
# Menus are shown smaller on the grid, with the title underneath.
MENU_SCALE = 0.8

# (clip number, start seconds, length in bars, framing, title, title color, sound on the cut)
# Framing: "crop" for gameplay, "full" for the whole screen, "menu" for menus with the title
# below, "card" for a title card on the grid.
SHOTS = [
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


# ---------------------------------------------------------------- titles

def font(size):
    return ImageFont.truetype(FONT, size)


def glow_text(image, text, size, color, center, glow=18):
    """Neon text: a blurred colored halo, the colored letters, then a light core."""
    layer = Image.new("RGBA", image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(layer)
    f = font(size)
    box = draw.textbbox((0, 0), text, font=f)
    x = center[0] - (box[2] - box[0]) / 2 - box[0]
    y = center[1] - (box[3] - box[1]) / 2 - box[1]

    halo = Image.new("RGBA", image.size, (0, 0, 0, 0))
    ImageDraw.Draw(halo).text((x, y), text, font=f, fill=color + (255,))
    halo = halo.filter(ImageFilter.GaussianBlur(glow))
    image.alpha_composite(halo)
    image.alpha_composite(halo)

    # A dark shadow keeps titles readable over busy gameplay.
    shadow = Image.new("RGBA", image.size, (0, 0, 0, 0))
    ImageDraw.Draw(shadow).text((x + 4, y + 5), text, font=f, fill=(0, 0, 0, 200))
    image.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(3)))

    draw.text((x, y), text, font=f, fill=color + (255,))
    image.alpha_composite(layer)
    core = tuple(int(c + (255 - c) * 0.55) for c in color)
    inner = Image.new("RGBA", image.size, (0, 0, 0, 0))
    ImageDraw.Draw(inner).text((x, y), text, font=f, fill=core + (255,), stroke_width=0)
    inner = inner.filter(ImageFilter.GaussianBlur(1.2))
    image.alpha_composite(inner)


def grid_background():
    image = Image.new("RGBA", (W, H), BACKGROUND + (255,))
    draw = ImageDraw.Draw(image)
    for x in range(0, W, 80):
        draw.line([(x, 0), (x, H)], fill=(40, 30, 80, 255), width=1)
    for y in range(0, H, 80):
        draw.line([(0, y), (W, y)], fill=(40, 30, 80, 255), width=1)
    vignette = Image.new("L", (W, H), 0)
    ImageDraw.Draw(vignette).ellipse([-300, -250, W + 300, H + 250], fill=255)
    vignette = vignette.filter(ImageFilter.GaussianBlur(160))
    dark = Image.new("RGBA", (W, H), BACKGROUND + (255,))
    return Image.composite(image, dark, vignette)


def title_overlay(text, color, path, menu=False):
    image = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    if menu:
        glow_text(image, text, 84, color, (W / 2, H - (H * (1 - MENU_SCALE) - 24) / 2))
    else:
        glow_text(image, text, 104, color, (W / 2, H - 150))
    image.save(path)


def title_card(text, color, path):
    image = grid_background()
    glow_text(image, text, 110, color, (W / 2, H / 2), glow=24)
    image.save(path)


def end_card(path):
    image = grid_background()
    glow_text(image, "RICOMET", 230, CYAN, (W / 2, 410), glow=30)
    glow_text(image, "DRAG.  RELEASE.  RICOCHET.", 52, MAGENTA, (W / 2, 590), glow=12)
    glow_text(image, "COMING SOON TO iOS", 64, YELLOW, (W / 2, 730), glow=14)
    glow_text(image, "MM'S GAMING CO", 34, (190, 190, 210), (W / 2, 960), glow=6)
    image.save(path)


# ---------------------------------------------------------------- video

def run(args):
    subprocess.run(args, check=True)


def encode_args(path):
    return ["-an", "-r", str(FPS), "-c:v", "libx264", "-preset", "medium", "-crf", "18",
            "-pix_fmt", "yuv420p", path]


def render_shot(index, shot, work):
    clip, start, bars, framing, text, color, _ = shot
    length = bars * BAR
    out = os.path.join(work, f"shot_{index:02d}.mp4")
    fade = f"fade=in:st=0:d=0.25,fade=out:st={length - 0.35:.3f}:d=0.35"

    if framing in ("card", "end"):
        still = os.path.join(work, f"card_{index:02d}.png")
        if framing == "end":
            end_card(still)
            fade = "fade=in:st=0:d=0.15"
        else:
            title_card(text, color, still)
        run(["ffmpeg", "-v", "error", "-y", "-loop", "1", "-t", f"{length:.3f}", "-i", still,
             "-vf", f"format=yuv420p,{fade}"] + encode_args(out))
        return out

    source = os.path.join(CLIPS, f"Movie_{clip:03d}.mp4")
    inputs = ["-ss", f"{start:.3f}", "-t", f"{length:.3f}", "-i", source]
    if framing == "menu":
        background = os.path.join(work, "grid.png")
        if not os.path.exists(background):
            grid_background().save(background)
        mw, mh = int(W * MENU_SCALE), int(H * MENU_SCALE)
        inputs += ["-loop", "1", "-t", f"{length:.3f}", "-i", background]
        graph = (f"[0:v]scale={mw}:{mh}:flags=lanczos,fps={FPS},setsar=1[m];"
                 f"[1:v]format=yuv420p,fps={FPS}[bg];[bg][m]overlay=(W-w)/2:24:shortest=1[v]")
    else:
        frame = GAMEPLAY_CROP if framing == "crop" else "scale=1920:1080"
        graph = f"[0:v]{frame},fps={FPS},setsar=1[v]"

    if text:
        overlay = os.path.join(work, f"title_{index:02d}.png")
        title_overlay(text, color, overlay, framing == "menu")
        n = len([a for a in inputs if a == "-i"])
        inputs += ["-loop", "1", "-t", f"{length:.3f}", "-i", overlay]
        graph += (f";[{n}:v]format=rgba,fade=in:st=0:d=0.12:alpha=1,"
                  f"fade=out:st={length - 0.2:.3f}:d=0.2:alpha=1[t];[v][t]overlay=0:0[v]")

    run(["ffmpeg", "-v", "error", "-y"] + inputs + ["-filter_complex", graph, "-map", "[v]",
         "-frames:v", str(int(round(length * FPS)))] + encode_args(out))
    return out


# ---------------------------------------------------------------- music

def bars_of(loop, first, count):
    size = int(BAR * SR)
    total = len(loop) // size
    return np.concatenate([loop[((first + i) % total) * size:((first + i) % total + 1) * size] for i in range(count)])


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


def music(shots):
    am, f, c, g = (57, 60, 64), (53, 57, 60), (48, 52, 55), (55, 59, 62)
    dm, bb, gm, a = (62, 65, 69), (58, 62, 65), (55, 58, 62), (57, 61, 64)
    game = ga.track(BPM, [am, f, c, g], 2, [0, 2, 1, 3, 2, 4, 1, 2], "saw", 4, sr=SR)
    sparse = ga.track(BPM, [am, f, c, g], 2, [0, 2, 1, 3, 2, 4, 1, 2], "saw", 8, hats=False, sr=SR)
    boss = ga.track(BPM, [dm, bb, gm, a], 1, [0, 1, 2, 3, 0, 2, 4, 2], "square", 4, sr=SR)

    parts = [
        bars_of(game, 0, 2),     # hook
        bars_of(sparse, 2, 4),   # drag, release, ricochet
        bars_of(game, 6, 8),     # momentum and builds
        riser(BAR),              # boss card
        bars_of(boss, 0, 10),    # bosses
        bars_of(game, 0, 5),     # meta
        end_hit(2 * BAR),        # end card
    ]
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

def main():
    with tempfile.TemporaryDirectory() as work:
        parts = []
        for i, shot in enumerate(SHOTS):
            print(f"Shot {i + 1}/{len(SHOTS)}")
            parts.append(render_shot(i, shot, work))

        listing = os.path.join(work, "shots.txt")
        with open(listing, "w") as f:
            f.writelines(f"file '{p}'\n" for p in parts)
        video = os.path.join(work, "video.mp4")
        run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", listing, "-c", "copy", video])

        audio = os.path.join(work, "music.wav")
        ga.write(audio, music(SHOTS), SR, 0.89)

        run(["ffmpeg", "-v", "error", "-y", "-i", video, "-i", audio, "-map", "0:v", "-map", "1:a",
             "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", OUTPUT])
    print("Wrote " + os.path.relpath(OUTPUT, ROOT))


if __name__ == "__main__":
    main()
