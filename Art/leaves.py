"""Sprays of leaves and flowers for cards: bougainvillea, plain green, geranium, vine. Run: python Art/leaves.py [folder]
leaves_color.png  colour with the leaves cut out, leaves_normal.jpg, leaves_mask.jpg. Four tiles of 1024, the stem comes in from below."""
import numpy as np, sys, os, math
from PIL import Image, ImageDraw, ImageFilter
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Textures"); N, S = 2048, 2; W = N * S
rng = np.random.default_rng(5); U = rng.uniform
col = np.zeros((W, W, 3), np.float32); col[:] = (60, 80, 36); alp = np.zeros((W, W), np.float32); hgt = np.zeros((W, W), np.float32)
def shape(kind, n=40):
    """Outline of a leaf, tip at (0, 1), foot at (0, 0)."""
    t = np.linspace(0, 1, n)
    if kind == "oval": w = .36 * np.sin(np.pi * t ** .8) ** .85 * (1 - .25 * t)
    elif kind == "bract": w = .44 * np.sin(np.pi * t ** .72) ** .8 * (1 - .15 * t)
    elif kind == "petal": w = .40 * np.sin(np.pi * t ** 1.5) ** .7
    if kind in ("oval", "bract", "petal"): return np.r_[np.c_[-w, t], np.c_[w, t][::-1]]
    a = np.linspace(-np.pi, np.pi, 90)
    if kind == "round": r = .5 * (1 + .06 * np.cos(9 * a)) * (1 - .35 * np.exp(-((np.abs(a) - np.pi) / .25) ** 2))
    else: r = .55 * (.66 + .34 * np.abs(np.cos(2.5 * a)) ** .8 + .045 * np.sin(23 * a)) * (1 - .5 * np.exp(-((np.abs(a) - np.pi) / .3) ** 2))
    return np.c_[r * np.sin(a), .45 + r * np.cos(a)]
def leaf(kind, at, turn, size, base, vein, tilt=1., layer=1., fold=.25):
    pts = shape(kind) * (tilt, 1); c, s = math.cos(turn), math.sin(turn); M = np.array(((c, -s), (s, c))); P = (pts * size) @ M.T * (1, -1) + at; x0, y0 = np.floor(P.min(0)).astype(int) - 3; x1, y1 = np.ceil(P.max(0)).astype(int) + 3
    if x0 < 0 or y0 < 0 or x1 >= W or y1 >= W: return
    im = Image.new("L", (x1 - x0, y1 - y0)); ImageDraw.Draw(im).polygon([tuple(p) for p in P - (x0, y0)], fill=255); m = np.asarray(im.filter(ImageFilter.GaussianBlur(.8)), np.float32) / 255
    yy, xx = np.mgrid[y0:y1, x0:x1]; q = (np.stack((xx - at[0], -(yy - at[1])), -1) @ M) / size; u, v = q[..., 0] / tilt, q[..., 1]; mid = np.abs(u)
    line = np.exp(-(mid / .022) ** 2); side = np.exp(-(np.abs(((v - mid * .9) * 7) % 1 - .5) / .09) ** 2) * (mid > .02) if kind not in ("round", "vine") else np.exp(-(np.abs(((np.arctan2(u, v - .02) * 2.4) % 1) - .5) / .05) ** 2)
    shade = (.80 + .28 * v + .20 * np.where(u > 0, 1, -1) * fold) * (.93 + .14 * U()); blot = .06 * np.sin(u * 19 + v * 13 + U(0, 9)) + .05 * np.sin(v * 31 + U(0, 9)); C = np.array(base, np.float32) * (shade + blot)[..., None]; k = np.clip(line * .75 + side * .32, 0, 1)[..., None]; C = C * (1 - k) + np.array(vein, np.float32) * k
    edge = np.asarray(im.filter(ImageFilter.GaussianBlur(size * .035)), np.float32) / 255; C *= (.72 + .28 * np.clip(edge * 1.5 - .5, 0, 1))[..., None]; box = np.s_[y0:y1, x0:x1]; lay = np.asarray(im.filter(ImageFilter.GaussianBlur(size * .06)), np.float32)[..., None] / 255
    col[box] = np.where(alp[box][..., None] > .5, col[box] * (1 - .35 * lay * (1 - m[..., None])), col[box]); col[box] = col[box] * (1 - m[..., None]) + C * m[..., None]; alp[box] = np.maximum(alp[box], m); H = layer * .35 + .5 * (1 - np.clip(mid * 2.2, 0, 1)) * .5 - line * .10 - side * .05; hgt[box] = hgt[box] * (1 - m) + H * m
def stem(P, r, c):
    im = Image.new("L", (W, W)); d = ImageDraw.Draw(im)
    for i in range(len(P) - 1): w = r * (1 - .7 * i / len(P)); d.line((*P[i], *P[i + 1]), fill=255, width=max(2, int(w)))
    m = np.asarray(im, np.float32)[..., None] / 255; col[:] = col * (1 - m) + np.array(c, np.float32) * m; np.maximum(alp, m[..., 0], out=alp)
T = W // 2
def spray(tx, ty, twigs, lean=.5):
    ox, oy = tx * T + T / 2, ty * T + T * .97; out = []
    for i in range(twigs):
        a = (i / max(1, twigs - 1) - .5) * 2 * lean + U(-.08, .08); L = T * U(.62, .84) * (1 - .22 * abs(a)); t = np.linspace(0, 1, 24); bend = U(-.35, .35); P = np.c_[ox + L * (np.sin(a) * t + bend * t ** 2 * .3), oy - L * np.cos(a) * t]; stem(P, 11 * S / 2, (96, 78, 48)); out += [(P[int(k * 23)], a + bend * k * .5, k) for k in np.linspace(.12, 1, 11)]
    return out
G = [(74, 104, 42), (92, 122, 50), (58, 86, 36), (112, 134, 62)]; pick = lambda c: c[rng.integers(len(c))]
at = spray(0, 0, 7, .85)      # bougainvillea
for p, a, k in at: [leaf("oval", p, -a + sd * U(.7, 1.3), T * U(.075, .105), pick(G), (150, 170, 100), .9) for sd in (-1, 1)]
MAG = [(206, 34, 118), (222, 52, 138), (184, 24, 104), (232, 84, 156)]
for p, a, k in sorted(at, key=lambda q: rng.random()):
    if k < .30: continue
    for _ in range(3):
        q = p + rng.normal(0, T * .035, 2); t0 = U(0, 6.28); c = pick(MAG); [leaf("bract", q, t0 + i * 2.09 + U(-.2, .2), T * U(.058, .078), c, tuple(v * .72 for v in c), U(.8, 1), 1.4) for i in range(3)]; [leaf("petal", q, t0 + 1 + i * 2.09, T * .018, (246, 236, 196), (220, 200, 140), 1, 1.7) for i in range(3)]
for p, a, k in sorted(spray(1, 0, 9, .95), key=lambda q: rng.random()): [leaf("oval", p, -a + sd * U(.4, 1.4), T * U(.085, .13), pick(G), (156, 176, 106), U(.7, 1)) for sd in (-1, 1)]
at = spray(0, 1, 6, .80)      # geranium
for p, a, k in at: [leaf("round", p + rng.normal(0, T * .03, 2), U(0, 6.28), T * U(.10, .15), pick(G), (150, 176, 104), U(.7, 1)) for _ in range(2 if k < .75 else 0)]
RED = [(206, 34, 36), (222, 60, 52), (216, 70, 104)]
for p, a, k in at:
    if k < .74: continue
    c = pick(RED)
    for _ in range(15): q = p + rng.normal(0, T * .032, 2); t0 = U(0, 6.28); [leaf("petal", q, t0 + i * 1.257, T * U(.026, .034), c, tuple(v * .75 for v in c), 1.1, 1.5) for i in range(5)]
at = spray(1, 1, 5, .80)      # vine
for p, a, k in sorted(at, key=lambda q: rng.random()): leaf("vine", p + rng.normal(0, T * .03, 2), -a + U(-1.1, 1.1), T * U(.15, .22), pick([(96, 128, 48), (118, 146, 60), (78, 108, 40)]), (170, 190, 110), U(.75, 1))
small = lambda A: np.asarray(Image.fromarray(np.clip(A, 0, 255).astype(np.uint8)).resize((N, N), Image.LANCZOS), np.float32)
a, h, rgb = small(alp * 255) / 255, small(hgt * 200) / 200, small(col); fill, k = rgb.copy(), (a > .5).astype(np.float32)
for r in (2, 4, 8, 16, 32):
    b = lambda v: np.asarray(Image.fromarray(np.clip(v, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), np.float32); ww = b(k * 255) / 255; hit = (k < .5) & (ww > .02); new = np.stack([b(fill[..., i] * k) for i in range(3)], -1) / np.maximum(ww, 1e-3)[..., None]; fill[hit] = new[hit]; k[hit] = 1
Image.fromarray(np.dstack([fill, a * 255]).clip(0, 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "leaves_color.png")); gy, gx = np.gradient(np.asarray(Image.fromarray((h * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5)), np.float32) / 255 * 9); n = np.dstack([-gx, gy, np.ones_like(gx)]); n /= np.linalg.norm(n, axis=-1, keepdims=True); Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)).save(os.path.join(OUT, "leaves_normal.jpg"), quality=92)
Image.fromarray((np.dstack([np.clip(.55 + h * .6, .3, 1), np.full_like(h, .5), np.zeros_like(h)]) * 255).astype(np.uint8)).save(os.path.join(OUT, "leaves_mask.jpg"), quality=92); print("LEAVES", OUT)
