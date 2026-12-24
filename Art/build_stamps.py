"""Ink stamps for the achievements, made from the game's own icons, and the ruled page of the notebooks.
Run: python Art/build_stamps.py Assets/UI"""
import math, os, random, sys, zlib
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

OUT = sys.argv[1]; N = 256
INK = ((178, 52, 42), (44, 86, 160), (40, 116, 74), (112, 62, 140), (168, 92, 24))
OF = dict(harvest="storage", plant="thyme", wheat="wheat", tomato="tomato", olive="olive", oil="oil", egg="egg", bread="bread", mint="mint", milk="milk", cheese="cheese",
          jameed="jameed", water="can", land="sky_spring", upgrade="hammer", deliver="orders", earn="coin", sell="market", level="star", gold="gold_wheat", heart="heart",
          repair="decor_fountain", decor="decor_arch", photo="album", house="decor_dovecote", golden="gold_tomato", pet="dog", honey="honey", cook="mansaf", pantry="rasees",
          bus="bus", rain="sky_rain", market="decor_lantern", game="hand", feast="sky_feast", rug="rug", fish="fish", skip="sky_wind")

def noise(rnd, cells, soft):
    small = Image.new("L", (cells, cells)); small.putdata([rnd.randrange(256) for _ in range(cells * cells)])
    return small.resize((N, N), Image.BICUBIC).filter(ImageFilter.GaussianBlur(soft))

def stamp(name, icon):
    rnd = random.Random(zlib.crc32(name.encode())); im = Image.open(os.path.join(OUT, f"icon_{icon}.png")).convert("RGBA"); im = im.crop(im.getchannel("A").getbbox())
    k = 146 / max(im.size); im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    pic = Image.new("RGBA", (N, N)); pic.alpha_composite(im, ((N - im.width) // 2, (N - im.height) // 2)); a = pic.getchannel("A").point(lambda v: 255 if v > 110 else 0)
    # The drawing: a firm outline, inner edges, and the darker half of the tones.
    grey = Image.new("L", (N, N), 255); grey.paste(ImageOps.autocontrast(im.convert("L"), cutoff=4, mask=im.getchannel("A").point(lambda v: 255 if v > 110 else 0)), ((N - im.width) // 2, (N - im.height) // 2)); grey = grey.filter(ImageFilter.GaussianBlur(1.6))
    dark = ImageChops.multiply(grey.point(lambda v: 255 if v < 118 else 0), a)
    lines = grey.filter(ImageFilter.FIND_EDGES).point(lambda v: min(255, v * 7)).point(lambda v: 255 if v > 118 else 0)
    outline = ImageChops.subtract(a.filter(ImageFilter.MaxFilter(7)), a.filter(ImageFilter.MinFilter(3)))
    ink = ImageChops.lighter(ImageChops.lighter(dark, ImageChops.multiply(lines, a)), outline)
    ring = Image.new("L", (N * 3, N * 3)); d = ImageDraw.Draw(ring); c = N * 1.5
    def circle(r, w): d.ellipse([c - r * 3, c - r * 3, c + r * 3, c + r * 3], outline=255, width=round(w * 3))
    circle(119, 7); circle(94, 2.6)
    for i in range(28):
        q = i / 28 * math.tau; x, y = c + math.cos(q) * 105 * 3, c + math.sin(q) * 105 * 3; s = 11 if i % 2 else 6
        d.polygon([(x, y - s), (x + s, y), (x, y + s), (x - s, y)], fill=255)
    ink = ImageChops.lighter(ink, ring.resize((N, N), Image.LANCZOS))
    # Ink never covers evenly: blotches, specks and one side pressed less.
    patchy = noise(rnd, 22, 2).point(lambda v: max(60, min(255, (v - 18) * 6))); specks = noise(rnd, 128, .3).point(lambda v: max(70, min(255, (v - 12) * 9)))
    q = rnd.uniform(0, math.tau); press = Image.new("L", (N, N)); press.putdata([round(max(150, min(255, 245 + 60 * ((x - N / 2) * math.cos(q) + (y - N / 2) * math.sin(q)) / (N / 2)))) for y in range(N) for x in range(N)])
    ink = ImageChops.multiply(ImageChops.multiply(ImageChops.multiply(ink, patchy), specks), press).rotate(rnd.uniform(-16, 16), Image.BICUBIC)
    out = Image.new("RGBA", (N, N), INK[zlib.crc32(name.encode()) % len(INK)] + (0,)); out.putalpha(ink); out.save(os.path.join(OUT, f"stamp_{name}.png"))

def page():
    """Ruled paper that repeats downwards."""
    rnd = random.Random(5); w, h = 1024, 384; im = Image.new("RGB", (w, h), (253, 245, 222)); px = im.load()
    for y in range(h):
        for x in range(w):
            v = rnd.gauss(0, 1.6); px[x, y] = tuple(round(max(0, min(255, k + v))) for k in px[x, y])
    d = ImageDraw.Draw(im, "RGBA")
    for y in range(24, h, 48): d.line([(0, y), (w, y)], fill=(96, 140, 190, 74), width=2)
    for x in (w - 66, w - 60): d.line([(x, 0), (x, h)], fill=(206, 74, 60, 96), width=2)
    im.save(os.path.join(OUT, "page.png"))

if __name__ == "__main__":
    for name, icon in OF.items(): stamp(name, icon)
    page(); print("STAMPS", len(OF))
