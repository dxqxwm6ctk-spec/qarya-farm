"""Hair of old people as cards: strands drawn one by one, gathered in tufts. Run: python Art/hair.py [folder]
hair_color.png  colour with the strands cut out, hair_normal.jpg  their roundness, hair_mask.jpg  shadow between them (R) and gloss (G).
Places in the picture (x, y, width, height of 1024, root above): see CARDS."""
import numpy as np, sys, os
from PIL import Image, ImageDraw, ImageFilter
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Textures"); N = 1024; S = 4
rng = np.random.default_rng(7)
#        x    y    w    h    kind
CARDS = [(0 + i * 192, 0, 192, 640, "beard") for i in range(4)] + [(0 + i * 192, 640, 192, 384, "short") for i in range(4)] + [(768, i * 208, 256, 200, "brow") for i in range(3)] + [(768, 640, 256, 184, "lash"), (768, 832, 256, 192, "wisp")]
KIND = {  # strands, tufts, how long (least, most), waves, how wavy, thickness in pixels of the picture, how far they spread, how strongly a tuft gathers
    "beard": (400, 17, (.50, .98), 2.4, .050, (.8, 1.7), .94, .36), "short": (300, 15, (.35, .97), 1.2, .045, (.8, 1.7), .95, .26), "brow": (74, 9, (.45, .97), .8, .06, (1.0, 1.9), .90, .22),
    "lash": (34, 11, (.55, .95), .3, .02, (1.3, 2.4), .92, .75), "wisp": (46, 5, (.5, .97), 1.6, .07, (.9, 1.7), .8, .55)}
def strand(kind, tufts):
    n, _, (short, long), waves, bend, thick, spread, gather = KIND[kind]; t = np.linspace(0, 1, 26); k = rng.integers(len(tufts)); c, lean, ph, a, L = tufts[k]
    x0 = c + rng.normal(0, .5 / len(tufts)) ; x0 = np.clip(x0, .5 - spread / 2, .5 + spread / 2); l = L * rng.uniform(short / long, 1)
    pull = gather * np.clip(t * 1.15, 0, 1) ** 1.3; own = rng.normal(0, .35); x = x0 + (c - x0) * pull + lean * t ** 1.6 + a * np.sin(ph + t * waves * 6.283 + own) * t ** .8 * bend / .05 * .05 + rng.normal(0, .012) * t * 2
    x = x + bend * .35 * np.sin(rng.uniform(0, 6.283) + t * waves * 9) * t; return np.clip(x, .015, .985), t * l, rng.uniform(*thick)
def tone(kind):
    """White, grey and a few that are still dark."""
    r = rng.random(); v = rng.normal(.86, .05) if r < .62 else rng.normal(.66, .06) if r < .9 else rng.normal(.40, .07)
    if kind == "brow": v = v * .84 - (.22 if rng.random() < .40 else 0)
    if kind == "lash": v = rng.uniform(.16, .30)
    v = float(np.clip(v, .1, .97)); return np.array([v, v * .975, v * .93]) if v > .5 else np.array([v, v * .93, v * .84])
W = N * S; color = Image.new("RGB", (W, W), (206, 200, 190)); alpha = Image.new("L", (W, W), 0); high = Image.new("L", (W, W), 0); C, A, H = (ImageDraw.Draw(i) for i in (color, alpha, high))
for x, y, w, h, kind in CARDS:
    n, m, (short, long), waves, bend, thick, spread, gather = KIND[kind]; E = np.linspace(.5 - spread / 2, .5 + spread / 2, m + 1)
    tufts = [((E[i] + E[i + 1]) / 2 + rng.normal(0, .02), rng.normal(0, .07), rng.uniform(0, 6.283), rng.uniform(.4, 1) * bend, long * rng.uniform(.8, 1)) for i in range(m)]
    for q in range(n):
        f = q / n; sx, sy, r = strand(kind, tufts); c = tone(kind) * (.60 + .40 * f ** .8)   # the ones below lie in the shade
        px, py = (x + 3 + sx * (w - 6)) * S, (y + 3 + sy * (h - 6)) * S; top = 40 + 200 * f
        for i in range(len(px) - 1):
            t = i / (len(px) - 1); d = max(1.2, r * S * (1 - .72 * t ** 1.7) * min(1, .55 + t * 5)); k = (.80 + .20 * min(1, t * 4)) * (1 + .06 * np.sin(t * 9 + q)); p = (px[i], py[i], px[i + 1], py[i + 1]); col = tuple(int(255 * min(1, v * k)) for v in c)
            C.line(p, fill=col, width=int(d + 1.6)); A.line(p, fill=255, width=int(round(d)))
            H.line(p, fill=int(top * .72), width=int(round(d))); H.line(p, fill=int(top), width=max(1, int(round(d * .45))))
small = lambda im: im.resize((N, N), Image.LANCZOS)
a = np.asarray(small(alpha), float) / 255; hh = np.asarray(small(high.filter(ImageFilter.GaussianBlur(1.6))), float) / 255; rgb = np.asarray(small(color), float)
# The colour runs on beyond the edges, so that no pale rim appears when the picture gets small.
know = a > .3; fill = rgb.copy(); k = know.astype(float)
for r in (1, 2, 4, 8, 16):
    b = lambda v: np.asarray(Image.fromarray(np.clip(v, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), float)
    ww = b(k * 255) / 255; new = np.stack([b(fill[..., i] * k) for i in range(3)], -1) / np.maximum(ww, 1e-3)[..., None]; hit = (k < .5) & (ww > .02); fill[hit] = new[hit]; k[hit] = 1
Image.fromarray(np.dstack([np.clip(fill, 0, 255), a * 255]).astype(np.uint8), "RGBA").save(os.path.join(OUT, "hair_color.png"))
gy, gx = np.gradient(hh * 5.5); n = np.dstack([-gx, gy, np.ones_like(gx)]); n /= np.linalg.norm(n, axis=-1, keepdims=True); Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)).save(os.path.join(OUT, "hair_normal.jpg"), quality=93)
low = np.asarray(Image.fromarray((hh * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)), float) / 255; ao = np.clip(.62 + (hh - low) * 1.6 + .2 * hh, .3, 1); Image.fromarray((np.dstack([ao, np.full_like(ao, .46), np.zeros_like(ao)]) * 255).astype(np.uint8)).save(os.path.join(OUT, "hair_mask.jpg"), quality=92)
print("HAIR", OUT, "covered %.0f%%" % (100 * (a > .42).mean()))
