"""Woven cloth for clothes, thread by thread: colour, surface and mask pictures that repeat without a seam.
Run with the system Python (needs PIL):  python Art/cloth.py [out folder] [names]      -> cloth_<name>_color.jpg, _normal.jpg, _mask.jpg
Every thread is round, dips under the ones that cross it, is spun a little unevenly, and has its own shade."""
import numpy as np, sys, os
from PIL import Image

def lattice(n, seed, cells): r = np.random.default_rng(seed).random((cells, cells)); return r
def smooth(n, cells, seed):
    """Soft noise that repeats: cells lumps along the picture of n texels, 0..1."""
    r = np.random.default_rng(seed).random((cells, cells)); t = np.arange(n) * cells / n; i = t.astype(int); f = t - i; f = f * f * (3 - 2 * f); a, b = i % cells, (i + 1) % cells
    top = r[a][:, a] * (1 - f)[None] + r[a][:, b] * f[None]; low = r[b][:, a] * (1 - f)[None] + r[b][:, b] * f[None]; return top * (1 - f)[:, None] + low * f[:, None]
def cloud(n, cells, seed, k=4): return sum(smooth(n, cells * 2 ** i, seed + i) * .5 ** i for i in range(k)) / sum(.5 ** i for i in range(k))
def rgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])

def weave(size, warp, weft, over, seed=1, slub=.18, fuzz=.10):
    """warp and weft: colours (threads, 3) of the threads that run up and across; over[row, column] = the warp lies on top there.
    Returns colour, height and a shade for the gaps."""
    n, m = over.shape; px = size / m; y, x = np.mgrid[0:size, 0:size] + .5; rng = np.random.default_rng(seed)
    wobble = (cloud(size, max(4, m // 6), seed + 5, 3) - .5) * px * .5; wobble2 = (cloud(size, max(4, m // 6), seed + 9, 3) - .5) * px * .5
    u, v = (x + wobble) / px, (y + wobble2) / px; j, i = np.floor(u).astype(int) % m, np.floor(v).astype(int) % n; fu, fv = u % 1 - .5, v % 1 - .5
    thickU = 1 + slub * (smooth(size, max(6, m // 3), seed + 13) - .5) * 2; thickV = 1 + slub * (smooth(size, max(6, m // 3), seed + 17) - .5) * 2
    ov = over[i, j]
    def bend(k_prev, k_here, k_next, f):   # height of a thread along its way: up where it lies on top, smooth between
        a = np.where(f < 0, k_prev, k_next); t = np.abs(f); return k_here * (1 - t) + a * t if False else k_here + (a - k_here) * np.clip((t - .18) / .64, 0, .5)
    U = over.astype(float); wa = bend(U[(i - 1) % n, j], U[i, j], U[(i + 1) % n, j], fv); we = 1 - bend(U[i, (j - 1) % m], U[i, j], U[i, (j + 1) % m], fu)
    roundA = np.sqrt(np.clip(1 - (fu / (.52 * thickU)) ** 2, 0, 1)); roundB = np.sqrt(np.clip(1 - (fv / (.52 * thickV)) ** 2, 0, 1))
    ha = wa * .62 + roundA * .5 - (roundA <= 0) * 2; hb = we * .62 + roundB * .5 - (roundB <= 0) * 2; top = ha > hb; h = np.maximum(np.maximum(ha, hb), 0)
    ply = np.where(top, np.sin((fv * 1.0 + fu * 1.6) * 2 * np.pi * 1.0), np.sin((fu * 1.0 + fv * 1.6) * 2 * np.pi * 1.0)); h = h + ply * .05
    fibre = (rng.random((size, size)) - .5); fibre = (fibre + np.roll(fibre, 1, 0) + np.roll(fibre, 1, 1) + np.roll(fibre, (1, 1), (0, 1))) / 2; h = h + fibre * fuzz
    col = np.where(top[..., None], warp[j], weft[i]); shade = rng.normal(0, 1, (n + m,)); tone = np.where(top, shade[j], shade[n + i - n if False else m + i - n if False else (i + m) % (n + m)])
    col = col * (1 + tone[..., None] * .045) * (1 + ply[..., None] * .05) * (1 + fibre[..., None] * .16)
    return col, h
def pictures(name, col, h, folder, depth, rough=.86, gap=.62):
    n = len(h); lo, hi = np.percentile(h, 2), np.percentile(h, 98); t = np.clip((h - lo) / (hi - lo), 0, 1); ao = gap + (1 - gap) * t ** .7; col = np.clip(col * (.72 + .28 * ao)[..., None], 0, 1)
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * depth; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * depth; N = np.stack((-dx, dy, np.ones_like(h)), -1); N /= np.linalg.norm(N, axis=-1, keepdims=True)
    save = lambda a, s: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(folder, f"cloth_{name}_{s}.jpg"), quality=94, subsampling=0)
    save(col, "color"); save(N * .5 + .5, "normal"); save(np.stack((ao, np.full_like(h, rough) - .05 * (1 - t), np.zeros_like(h)), -1), "mask")

def shemagh(folder, size=2048):
    """The whole folded cloth, 1.24 m along each hem: checks in the middle, bands of leaves and lines along both hems (left and lower side of the picture).
    Above the fold, where no cloth is, lie the white and red cotton threads of the fringe: they hang from the lower edge of the picture upwards."""
    k = 2; n = size * k; metres = 1.24; y, x = np.mgrid[0:n, 0:n].astype(np.float32); y = (n - 1 - y) / n * metres * 1000; x = x / n * metres * 1000   # millimetres from the hems
    def checks(u, v, w):   # hooked checks: squares whose corners reach over to each other
        a, b = (u / w) % 1, (v / w) % 1; s = (a < .5) & (b < .5); d = ((a - b) * 2) % 1 < .5; return s | ((a < .5) != (b < .5)) & d & ~((a >= .5) & (b >= .5))
    def hem(d, l):   # d millimetres from the hem, l along it
        line = ((d > 8) & (d < 12)) | ((d > 56) & (d < 60)) | ((d > 64) & (d < 66.5)) | ((d > 15) & (d < 16.5)); m = (l / 26) % 1; e = (d - 36) / 18; leaf = (np.abs(e) < 1) & (np.abs(((m - .5 + e * .42 + 1.5) % 1) - .5) < .30 * np.sqrt(np.clip(1 - e * e, 0, 1))); vein = np.abs(((m - .5 + e * .42 + 1.5) % 1) - .5) < .035; return line | (leaf & ~vein)
    near, far = np.minimum(x, y), np.where(x < y, y, x); R = np.where(near < 68, hem(near, far), checks(x - 68, y - 68, 11.5)); R = R.astype(np.float32).reshape(size, k, size, k).mean((1, 3)); y, x = y[::k, ::k], x[::k, ::k]
    R = np.clip((R + (cloud(size, 256, 21, 2) - .5) * .5 - .22) / .5, 0, 1); white, crim = rgb("EDE7DB"), rgb("A9121B"); rng = np.random.default_rng(4); thread = (rng.random((size, size)) - .5); fine = (np.roll(thread, 1, 1) + thread + np.roll(thread, 2, 1)) * .5; fine2 = (np.roll(thread, 1, 0) + thread + np.roll(thread, 2, 0)) * .5
    wear = cloud(size, 7, 31, 5); col = white * (1 + fine * .05 + (wear - .5) * .10)[..., None] * (1 - R[..., None]) + (crim * (1 + fine2 * .22 + (wear - .5) * .30)[..., None] + (1 - wear[..., None]) * .05) * R[..., None]; h = R * 1.1 + fine * .35 + fine2 * .35
    # Fringe: threads side by side, 60 mm long, in the empty corner.
    c = size // 4; g = np.zeros((c, c)); shade = np.zeros((c, c)); red = np.zeros((c, c)); xx, yy = np.meshgrid(np.arange(c), np.arange(c))
    for i in range(26):
        mid = (i + .5) * c / 26; w = np.sin(yy / c * rng.uniform(4, 9) + rng.uniform(0, 6)) * rng.uniform(1, 5) * (yy / c); d = np.abs(xx - mid - w); r = 5.6 * (1 - .3 * yy / c); v = np.sqrt(np.clip(1 - (d / r) ** 2, 0, 1)) * (yy < c * rng.uniform(.82, .99)); hit = v > g; g = np.where(hit, v, g); red = np.where(hit, i % 4 == 0, red)
    tw = .5 + .5 * np.sin((xx * .9 + yy * .45)); part = (np.where(red[..., None] > 0, crim, white) * (.62 + .36 * g + .10 * tw)[..., None]); col[:c, size - c:] = part; h[:c, size - c:] = g * 2.2 + tw * .3; pictures("shemagh", col, h, folder, .9, .88, .74)
    a = np.ones((size, size)); a[:c, size - c:] = g > .12; img = Image.open(os.path.join(folder, "cloth_shemagh_color.jpg")).convert("RGB"); print("fringe in the corner", c)
def veil(folder, size=2048):
    """Grandma's white cloth: thin cotton with a woven border along both hems; the fringe lies where it does in the red one."""
    n = size; metres = 1.24; y, x = np.mgrid[0:n, 0:n].astype(np.float32); y = (n - 1 - y) / n * metres * 1000; x = x / n * metres * 1000; near, far = np.minimum(x, y), np.where(x < y, y, x); rng = np.random.default_rng(14)
    m = (far / 15) % 1; e = (near - 21) / 6; dia = np.abs(m - .5) * 2 + np.abs(e) < 1; line = sum(np.exp(-((near - q) / w) ** 2) for q, w in ((9, .9), (12, .7), (30, .7), (33, .9))); R = np.clip(line + dia * (np.abs(np.abs(m - .5) * 2 + np.abs(e) - .5) > .16) * .8, 0, 1)
    thread = rng.random((n, n)) - .5; up = (np.roll(thread, 1, 0) + thread + np.roll(thread, 2, 0)) * .5; side = (np.roll(thread, 1, 1) + thread + np.roll(thread, 2, 1)) * .5; wear = cloud(n, 7, 33, 5); col = rgb("F1EDE4") * (1 + (up + side) * .035 + (wear - .5) * .07)[..., None]; col = col * (1 - .22 * R[..., None]) + rgb("BFB49C") * .22 * R[..., None]; h = (up + side) * .30 + R * .9
    c = n // 4; g = np.zeros((c, c)); xx, yy = np.meshgrid(np.arange(c), np.arange(c))
    for i in range(26):
        mid = (i + .5) * c / 26; w = np.sin(yy / c * rng.uniform(4, 9) + rng.uniform(0, 6)) * rng.uniform(1, 5) * (yy / c); d = np.abs(xx - mid - w); g = np.maximum(g, np.sqrt(np.clip(1 - (d / (5.6 * (1 - .3 * yy / c))) ** 2, 0, 1)) * (yy < c * rng.uniform(.82, .99)))
    tw = .5 + .5 * np.sin(xx * .9 + yy * .45); col[:c, n - c:] = rgb("F1EDE4") * (.62 + .36 * g + .10 * tw)[..., None]; h[:c, n - c:] = g * 2.2 + tw * .3; pictures("veil", col, h, folder, .9, .88, .80)
# ---------- cross-stitch ----------
def symmetric(q):
    """A quarter of a pattern becomes the whole of it."""
    return np.vstack((np.hstack((q, q[:, -2::-1])), np.hstack((q, q[:, -2::-1]))[-2::-1]))
def star(r, a=1, b=2, c=3):
    """An eight-pointed star with a flower in it, 2 r + 1 stitches wide."""
    y, x = np.mgrid[-r:r + 1, -r:r + 1]; ax, ay = np.abs(x), np.abs(y); hi, lo = np.maximum(ax, ay), np.minimum(ax, ay); S = np.zeros((2 * r + 1,) * 2, int); body = (hi + lo <= r) | ((hi <= r * .72) & (lo <= r * .72) & (hi - lo <= r * .72) & (np.abs(hi - lo) < r * .36 + .5)) ; S[body] = a; S[(hi + lo <= r * .62)] = c; S[(hi + lo <= r * .40)] = b; S[(lo == 0) & (hi <= r * .62)] = a; S[(hi == lo) & (hi <= r * .55) & (hi > r * .2)] = 4; S[hi == 0] = 5; return S
def cypress(h, a=1, b=4):
    """A tree of small branches."""
    w = h // 3; S = np.zeros((h, 2 * w + 1), int); y, x = np.mgrid[0:h, -w:w + 1]; reach = np.minimum((y * .55).astype(int) % 5 + y * .22, w); S[(np.abs(x) <= reach) & (y < h - 4)] = a; S[(np.abs(x) <= reach - 2) & (y < h - 4) & ((y + np.abs(x)) % 4 < 2)] = b; S[(np.abs(x) <= 1) & (y >= h - 4)] = 6; S[(x == 0) & (y < h - 4)] = 2; return S
def put_(M, S, y, x):
    for i, j in zip(*np.nonzero(S)): 
        if 0 <= y + i < M.shape[0]: M[y + i, (x + j) % M.shape[1]] = S[i, j]
def border(h, n, a=1, b=2):
    """A narrow band: lines on both sides, a zigzag with a flower in every bay."""
    M = np.zeros((h, n), int); y, x = np.mgrid[0:h, 0:n]; M[[0, h - 1]] = a; M[[1, h - 2]] = np.where(x[0] % 4 < 2, b, a); p = 16; z = np.abs((x % p) - p // 2); k = (h - 7) / (p // 2); on = np.abs(y - 3 - z * k) < 1.1; M[(y > 2) & (y < h - 3) & on] = a
    for c, up in ((0, 0), (p // 2, 1)):
        d = np.abs(((x - c + p // 2) % p) - p // 2) + np.abs(y - (h - 6 if not up else 5) + 0 * x); M[(d <= 2) & (M == 0) & (y > 2) & (y < h - 3)] = 3 if up else 4; M[d == 0] = 5
    return M
def tatreez(folder, size=2048):
    """Cross-stitch on black cloth, 256 stitches each way (2.6 mm each). From above: rows 0-127 the breast panel (112 wide) and the cuff (144 wide, meets itself);
    128-199 the hem, 200-231 the bands down the skirt, 232-255 the belt: these three go on without end."""
    N = 256; k = size // N; M = np.zeros((N, N), int); C = np.zeros((128, 112), int)
    C[:] = 0; inner = np.zeros((128 - 20, 92), int)
    for r in range(4):
        for c in range(3): s = star(12, *((1, 2, 3) if (r + c) % 2 == 0 else (6, 3, 1))); put_(inner, s, 2 + r * 26, 3 + c * 30)
        for c in range(2):
            d = np.abs(np.arange(-4, 5)[:, None]) + np.abs(np.arange(-4, 5)[None]); q = np.where(d <= 4, np.where(d == 4, 1, np.where(d >= 2, 4, 5)), 0)
            for dy in (0, 13): put_(inner, q if dy == 0 else (d <= 2) * 3 + (d == 0) * 2, 10 + r * 26 + dy, 26 + c * 30)
    C[10:118, 10:102] = inner; b = border(9, 128)[:, :]; C[:9] = np.tile(b, (1, 1))[:, :112]; C[-9:] = b[::-1, :112]; side_ = border(9, 128).T; C[:, :9] = side_[:128]; C[:, -9:] = side_[:128, ::-1]; C[9, 9:103] = C[118, 9:103] = 6; C[9:119, 9] = C[9:119, 102] = 6; M[:128, :112] = C
    U = np.zeros((128, 144), int); U[4:13] = border(9, 144); U[-13:-4] = border(9, 144)[::-1]; [put_(U, star(14, *((1, 2, 3) if i % 2 else (6, 3, 1))), 50, i * 36 + 4) for i in range(4)]; [put_(U, cypress(28), 18, i * 18) for i in range(8)]; [put_(U, cypress(28)[::-1], 82, i * 18) for i in range(8)]; U[15] = U[112] = 6; U[47] = U[80] = 1; M[:128, 112:] = U
    B = np.zeros((72, N), int); B[1:10] = border(9, N); B[-10:-1] = border(9, N)[::-1]; [put_(B, star(13, *((1, 2, 3) if i % 2 else (6, 3, 1))), 36, i * 32 + 3) for i in range(8)]; [put_(B, cypress(23), 12, i * 16) for i in range(16)]; B[11] = 6; B[60] = 6; M[128:200] = B
    S = np.zeros((32, N), int); S[0:5] = border(9, N)[:5]; S[-5:] = border(9, N)[:5][::-1]; [put_(S, star(10, *((1, 2, 3) if i % 2 else (6, 3, 1))), 6, i * 32 + 6) for i in range(8)]; [put_(S, np.array([[0, 1, 0], [1, 4, 1], [0, 1, 0]]), 14, i * 32 + 31) for i in range(8)]; M[200:232] = S
    L = np.zeros((24, N), int); L[:] = 1; L[[2, 3, 20, 21]] = 3; L[[5, 18]] = 6; y, x = np.mgrid[0:24, 0:N]; d = np.abs((x % 16) - 8) + np.abs(y - 11.5); L[(d < 6.6)] = 0; L[d < 5] = 2; L[d < 2.6] = 4; M[232:] = L
    tones = np.array([rgb(q) for q in ("201E25", "A3131F", "C8761F", "D9A441", "2F6B45", "E9DFC8", "6E1230")]); y, x = np.mgrid[0:size, 0:size]; i, j = y // k, x // k; u, v = (x % k + .5) / k - .5, (y % k + .5) / k - .5; on = M[i, j] > 0; rng = np.random.default_rng(6)
    lane = lambda t, l: np.sqrt(np.clip(1 - (t / .27) ** 2, 0, 1)) * (np.abs(l) < .70); a, b_ = lane((u - v) * .7071, (u + v) * .7071), lane((u + v) * .7071, (u - v) * .7071); top = np.maximum(a, 0) * 1.0 + (a > 0) * .35; low = b_; hgt = np.maximum(top, low); ply = np.where(a > 0, np.sin((u + v) * 22 + (u - v) * 9), np.sin((u - v) * 22 + (u + v) * 9)); each = 1 + rng.normal(0, .07, (N, N))[i, j]
    gx, gy = np.sin(x * np.pi / 2), np.sin(y * np.pi / 2); fine = rng.random((size, size)) - .5; ground = tones[0] * (1 + .30 * ((x // 2 + y // 2) % 2) - .15 + fine * .4)[..., None]; col = tones[M[i, j]] * (each * (.58 + .42 * np.clip(hgt, 0, 1)) * (1 + .09 * ply) + fine * .08)[..., None]; cover = on & (hgt > .05); col = np.where(cover[..., None], col, ground); h = np.where(cover, .8 + hgt * 1.5 + ply * .10, ((x // 2 + y // 2) % 2) * .25) + fine * .1
    pictures("tatreez", col, h, folder, .8, .74, .55)
def tweed(folder, size=1024):
    """Brown wool in a fishbone twill, flecked. 6 cm of cloth."""
    m = 96; i, j = np.mgrid[0:m, 0:m]; band = 12; zig = np.where((j // band) % 2 == 0, j % band, band - 1 - j % band); over = (i + zig) % 4 < 2; rng = np.random.default_rng(8)
    def yarn(base, n): c = np.array([rgb(b) for b in base]); return c[rng.integers(0, len(c), n)]
    warp, weft = yarn(["8C7459", "90785D", "9C8367", "806950"], m), yarn(["5B4A3B", "63513F", "554538", "6B5746"], m); col, h = weave(size, warp, weft, over, 12, .35, .34)
    for q, (c, amount) in enumerate((("8E7A5E", .015), ("3E4A52", .013), ("7A3E28", .008))):   # small flecks of other wool
        s = smooth(size, 180, 40 + q) * smooth(size, 90, 50 + q); s = np.clip((s - np.quantile(s, 1 - amount)) / .06, 0, 1)[..., None]; col = col * (1 - s) + rgb(c) * s
    pictures("tweed", col * (1 + (cloud(size, 6, 60, 4) - .5) * .22)[..., None], h, folder, 1.7, .93)
def cotton(folder, size=1024):
    """The cloth of the thobe: fine plain weave, washed many times. 4 cm of cloth."""
    m = 96; i, j = np.mgrid[0:m, 0:m]; rng = np.random.default_rng(15); yarn = lambda: np.clip(np.tile(rgb("D9CDB6"), (m, 1)) * (1 + rng.normal(0, .035, (m, 1))), 0, 1)
    col, h = weave(size, yarn(), yarn(), (i + j) % 2 == 0, 18, .32, .16); pictures("cotton", col * (1 + (cloud(size, 5, 70, 4) - .5) * .10)[..., None], h, folder, 1.0, .82)
def rope(folder, size=256):
    """Hemp, three strands twisted round each other: once round the rope, and 5 cm of it."""
    y, x = (np.mgrid[0:size, 0:size] + .5) / size; s = (x * 3 + y * 3) % 1 - .5; n = np.random.default_rng(23).random((size, size)) - .5; fibre = sum(np.roll(n, (k, k // 4), (0, 1)) for k in range(22)) / 6; which = np.floor(x * 3 + y * 3).astype(int) % 3
    h = np.sqrt(np.clip(1 - (s / .53) ** 2, 0, 1)) * 2.6 + fibre * .5; col = (rgb("C2A36C") * np.array([.94, 1.04, 1.])[which][..., None]) * (.62 + .42 * np.sqrt(np.clip(1 - (s / .53) ** 2, 0, 1)) + fibre * .34)[..., None]; pictures("rope", col, h, folder, 1.6, .92, .5)
def stretched(n, cx, cy, seed):
    """Soft noise that repeats, with other lumps across than along."""
    r = np.random.default_rng(seed).random((cy, cx)); go = lambda c: (lambda t: (t.astype(int) % c, (t.astype(int) + 1) % c, (t % 1) ** 2 * (3 - 2 * (t % 1))))(np.arange(n) * c / n); a, b, f = go(cx); p, q, g = go(cy); top, low = r[p][:, a] * (1 - f) + r[p][:, b] * f, r[q][:, a] * (1 - f) + r[q][:, b] * f; return top * (1 - g)[:, None] + low * g[:, None]
def leather(folder, size=512):
    """Worn leather, nearly white: shoes and buttons bring their colours themselves. 5 cm of it."""
    crease = sum(np.abs(smooth(size, c, 80 + c) - .5) ** .6 * w for c, w in ((26, .5), (54, .8), (90, .5))); crease = crease / crease.max(); wear = cloud(size, 5, 91, 4); fine = np.random.default_rng(6).random((size, size)) - .5; h = crease * 2.2 + fine * .12; col = np.array([.90, .88, .86]) * (.70 + .34 * crease + (wear - .5) * .34 + fine * .05)[..., None]; pictures("leather", col, h, folder, .9, .50, .80)
def wood(folder, size=512):
    """An old polished stick of oak: the grain runs up the picture. Once round the stick, and 25 cm of it."""
    line = stretched(size, 64, 3, 5) * .5 + stretched(size, 150, 5, 6) * .3 + stretched(size, 22, 2, 7) * .5; line = (line - line.min()) / np.ptp(line); pore = np.clip((stretched(size, 200, 16, 8) - .74) / .2, 0, 1); y, x = (np.mgrid[0:size, 0:size] + .5) / size; knot = sum(np.exp(-(((x - a + .5) % 1 - .5) / .07) ** 2 - (((y - b + .5) % 1 - .5) / .035) ** 2) for a, b in ((.3, .22), (.74, .61), (.12, .83))); wear = cloud(size, 3, 12, 4)
    col = rgb("6B4526") * (1 - line[..., None]) + rgb("A97B4A") * line[..., None]; col = col * (1 - .5 * pore - .55 * knot + (wear - .5) * .35)[..., None]; pictures("wood", col, line * .5 - pore * .8 + knot * 2.5, folder, .9, .42, .75)
if __name__ == "__main__":
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Textures"); names = [a for a in sys.argv[1:] if a in globals()]; out = next((a for a in sys.argv[1:] if a not in globals()), out); os.makedirs(out, exist_ok=True)
    for f in names or ("shemagh", "tweed", "cotton", "rope", "leather", "wood"): globals()[f](out)
