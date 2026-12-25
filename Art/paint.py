"""Painting straight onto the texels of a mesh: every texel knows its place on the body, so hair, stripes and dirt run on over the seams.
texels() finds them, streaks() lays short hair along a direction, save-ready pictures come out of Canvas."""
import numpy as np

TAB = np.random.default_rng(5).random(64 ** 3, dtype=np.float32)
def _cell(i, j, k): return TAB[((i & 63) << 12) | ((j & 63) << 6) | (k & 63)]
def noise(P, f, seed=0):
    """Soft noise 0..1, f = how many lumps in a metre."""
    q = P * np.float32(f) + np.float32(17.3 * seed); i = np.floor(q).astype(np.int32); t = q - i; t = t * t * (3 - 2 * t); x, y, z = i.T; a, b, c = t.T; out = 0
    for p in (0, 1):
        for r in (0, 1):
            for s in (0, 1): out = out + _cell(x + p, y + r, z + s) * (a if p else 1 - a) * (b if r else 1 - b) * (c if s else 1 - c)
    return out.astype(np.float32)
def fbm(P, f, n=4, seed=0): return sum(noise(P, f * 2.03 ** i, seed + i) * .5 ** i for i in range(n)) / sum(.5 ** i for i in range(n))
def step(v, a, b): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, k): return a + (b - a) * np.asarray(k, np.float32)[..., None]
def rgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
def unit(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def streaks(P, F, length, cell, n=14, seed=0, soft=False):
    """Hair: noise smeared along F. Mean 0, most of it between -1 and 1."""
    acc = np.zeros(len(P), np.float32); shift = np.float32(3.7 * seed)
    for s in np.linspace(-.5, .5, n, dtype=np.float32):
        q = (P + F * (s * length)) / np.float32(cell) + shift
        if soft: acc += noise(q, 1.)
        else: i = np.floor(q).astype(np.int32); acc += _cell(*i.T)
    acc /= n; return (acc - acc.mean()) / (acc.std() * 1.6 + 1e-6)

def texels(uv, size):
    """uv = (triangles, 3, 2). For every covered texel: its number in the picture, its triangle, its place in it."""
    px = uv * size - .5; I, T, W = [], [], []; lo = np.ceil(px.min(1) - .6).astype(int).clip(0, size - 1); hi = np.floor(px.max(1) + .6).astype(int).clip(0, size - 1)
    e1, e2 = px[:, 1] - px[:, 0], px[:, 2] - px[:, 0]; det = e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]; longest = np.sqrt(np.maximum((e1 ** 2).sum(1), (e2 ** 2).sum(1)))
    for t in np.nonzero(np.abs(det) > 1e-9)[0]:
        x = np.arange(lo[t, 0], hi[t, 0] + 1); y = np.arange(lo[t, 1], hi[t, 1] + 1)[:, None]; dx, dy = x - px[t, 0, 0], y - px[t, 0, 1]; a = (dx * e2[t, 1] - dy * e2[t, 0]) / det[t]; b = (dy * e1[t, 0] - dx * e1[t, 1]) / det[t]; tol = -.55 * longest[t] / abs(det[t])
        r, c = np.nonzero((a >= tol) & (b >= tol) & (a + b <= 1 - tol))
        if len(r): I.append((r + lo[t, 1]) * size + c + lo[t, 0]); T.append(np.full(len(r), t, np.int32)); W.append(np.stack((a[r, c], b[r, c]), 1).astype(np.float32))
    return np.concatenate(I), np.concatenate(T), np.concatenate(W)
def spread(A, tri, w):
    """Reads values given at the corners, A = (triangles, 3, any), at the texels."""
    return (A[tri, 0] * (1 - w[:, :1] - w[:, 1:]) + A[tri, 1] * w[:, :1] + A[tri, 2] * w[:, 1:]).astype(np.float32)
def grow(pic, full, n=8):
    """Fills the gaps round the islands, so that nothing shines through at the seams from far away."""
    full = full.copy()
    for _ in range(n):
        add = np.zeros_like(pic); cnt = np.zeros(full.shape, np.float32)
        for d, ax in ((1, 0), (-1, 0), (1, 1), (-1, 1)): m = np.roll(full, d, ax); add += np.roll(pic, d, ax) * m[..., None]; cnt += m
        new = ~full & (cnt > 0); pic[new] = add[new] / cnt[new][:, None]; full |= new
    return pic
