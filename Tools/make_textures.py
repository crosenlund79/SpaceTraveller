"""Generates the project's original textures (tileable noise, normal map, sprites, hull decals). Needs NumPy and Pillow.
Usage: python Tools/make_textures.py"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "HumanityScattered")
OUT = os.path.join(ROOT, "Textures")
rng = np.random.default_rng(1187)


def spectral(n, lo, hi, slope, aniso=(1, 1)):
    """Tileable noise with energy between lo and hi cycles per tile, normalised to 0..1 by rank-ish stretch."""
    f = np.fft.fftfreq(n) * n
    fx, fy = np.meshgrid(f * aniso[0], f * aniso[1])
    r = np.hypot(fx, fy)
    amp = np.where((r >= lo) & (r <= hi), 1 / np.maximum(r, 1) ** slope, 0)
    x = np.fft.ifft2(np.fft.fft2(rng.standard_normal((n, n))) * amp).real
    x = (x - x.mean()) / x.std()
    return np.clip(x / 5 + 0.5, 0, 1)


def scratches(n, count):
    s = 2
    im = Image.new("L", (n * s, n * s), 0)
    d = ImageDraw.Draw(im)
    for _ in range(count):
        x, y = rng.uniform(0, n * s, 2)
        a = rng.normal(0.35, 0.5) + (np.pi / 2 if rng.random() < 0.3 else 0)
        l = rng.gamma(2, 45) * s
        dx, dy = np.cos(a) * l, np.sin(a) * l
        v = int(rng.uniform(50, 230))
        for ox in (-n * s, 0, n * s):
            for oy in (-n * s, 0, n * s):
                d.line((x + ox, y + oy, x + dx + ox, y + dy + oy), fill=v, width=int(rng.choice([1, 2, 2, 3])))
    return np.asarray(im.resize((n, n), Image.LANCZOS), float) / 255


def save(name, arr):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name), optimize=True)


def main():
    os.makedirs(OUT, exist_ok=True)
    n = 1024
    fine = spectral(n, 24, 400, 0.8)
    mid = spectral(n, 6, 200, 1.3)
    grunge = spectral(n, 2, 260, 1.75)
    save("Detail.png", np.dstack([fine, scratches(n, 700), grunge, mid]))
    h = spectral(n, 5, 260, 1.55)
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 14
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 14
    save("DetailNormal.png", np.dstack([np.clip(gx * .5 + .5, 0, 1), np.clip(gy * .5 + .5, 0, 1), np.ones_like(h)]))

    # Sprites
    m = 256
    y, x = np.mgrid[0:m, 0:m]
    r = np.hypot(x - m / 2 + .5, y - m / 2 + .5) / (m / 2)
    glow = np.clip(1 - r, 0, 1) ** 2.4
    save("Glow.png", np.dstack([np.ones_like(glow)] * 3 + [glow]))
    puff = np.clip(1 - r * 1.05, 0, 1) ** 1.1 * (0.35 + 1.1 * spectral(m, 2, 40, 1.5))
    save("Puff.png", np.dstack([np.ones_like(puff)] * 3 + [np.clip(puff, 0, 1)]))

    # Hull markings: one atlas, white ink with worn alpha. Row layout matches Decals.cs
    W, H = 1024, 1024
    im = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(im)
    bold = lambda s: ImageFont.truetype(os.path.join(ROOT, "Fonts", "Rajdhani-Bold.ttf"), s)
    mono = lambda s: ImageFont.truetype(os.path.join(ROOT, "Fonts", "ShareTechMono-Regular.ttf"), s)

    def text(box, s, font, anchor="lm"):
        x0, y0, x1, y1 = box
        px = x0 + 8 if anchor[0] == "l" else (x0 + x1) // 2
        d.text((px, (y0 + y1) // 2), s, font=font, fill=255, anchor=anchor)
    text((0, 0, 1024, 192), "WAYFARER", bold(210))
    text((0, 192, 512, 320), "BN-1187", bold(150))
    text((512, 192, 1024, 256), "INDEPENDENT CONTRACTOR", mono(38))
    text((512, 256, 1024, 320), "REG. BARNARD / 0417-C", mono(38))
    text((0, 320, 512, 384), "DOCKING HATCH", mono(52))
    text((512, 320, 1024, 384), "NO STEP", mono(52))
    text((0, 384, 512, 448), "CAUTION HOT EXHAUST", mono(44))
    text((512, 384, 1024, 448), "FUEL / COOLANT", mono(52))
    # arrow, triangle, crosshair, chevrons
    d.polygon([(20, 512), (90, 462), (90, 494), (236, 494), (236, 530), (90, 530), (90, 562)], fill=255)
    d.polygon([(384, 462), (456, 574), (312, 574)], outline=255, width=10); d.text((384, 540), "!", font=bold(84), fill=255, anchor="mm")
    d.ellipse((590, 462, 700, 572), outline=255, width=8); d.line((645, 456, 645, 578), fill=255, width=6); d.line((584, 517, 706, 517), fill=255, width=6)
    for i in range(4):
        cx = 780 + i * 58
        d.line([(cx, 466), (cx + 40, 517), (cx, 568)], fill=255, width=16)
    text((0, 576, 1024, 768), "KESSLER 7", bold(230), "mm")
    text((0, 768, 512, 832), "PRESSURE WALL / DO NOT CUT", mono(36))
    text((512, 768, 1024, 832), "PAD 01", bold(84))
    text((0, 832, 256, 1024), "01", bold(230), "mm")
    text((256, 832, 512, 1024), "02", bold(230), "mm")
    text((512, 832, 1024, 928), "ORE STORAGE", bold(88), "mm")
    text((512, 928, 1024, 1024), "SECTOR 3", bold(100), "mm")
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(0.6)), float) / 255
    worn = np.clip((spectral(n, 6, 300, 1.2) - 0.33) * 9, 0, 1) * np.clip((grunge - 0.2) * 7, 0, 1)
    save("Decals.png", np.dstack([np.ones_like(a)] * 3 + [a * (0.25 + 0.75 * worn)]))


if __name__ == "__main__":
    main()
