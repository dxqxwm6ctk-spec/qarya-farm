"""Sculpting with numbers. A form is a field of distances to its skin: bones and muscles melt into each other like clay,
hollows are pressed in, and at the end the skin is taken out as a mesh. Everything lives on the half x >= 0 and is mirrored.
Used for animals and people, where simple parts would look like toys."""
import numpy as np

def curve(t, v, q):
    """Smooth line through the points (t, v), read at q."""
    t = np.asarray(t, float); v = np.asarray(v, float); flat = v.ndim == 1; v = v[:, None] if flat else v
    h = np.diff(t)[:, None]; d = np.diff(v, axis=0) / h; m = np.empty_like(v); m[0], m[-1] = d[0], d[-1]
    if len(t) > 2: m[1:-1] = (d[:-1] * h[1:] + d[1:] * h[:-1]) / (h[:-1] + h[1:])
    q = np.asarray(q, float); i = np.clip(np.searchsorted(t, q) - 1, 0, len(t) - 2); s = np.clip((q - t[i]) / h[i, 0], 0, 1)[..., None]
    a = (1 + 2 * s) * (1 - s) ** 2 * v[i] + s * (1 - s) ** 2 * h[i] * m[i] + s * s * (3 - 2 * s) * v[i + 1] + s * s * (s - 1) * h[i] * m[i + 1]
    return a[..., 0] if flat else a

def unit(v): v = np.asarray(v, float); return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)

class Spine:
    """A line in the side view with thickness: up and down from it, and to the sides. rows = (y, z, up, down, half width, place sideways, roundness up, roundness down)."""
    def __init__(self, rows, M=220):
        rows = np.array(rows, float); u = np.r_[0, np.cumsum(np.linalg.norm(np.diff(rows[:, :2], axis=0), axis=1))]; self.row_at = u / u[-1]
        q = curve(u, rows, np.linspace(0, u[-1], M)); self.c = q[:, :2]; self.up, self.down, self.w, self.x, self.nu, self.nd = q[:, 2:].T; self.M, self.length = M, u[-1]
        self.t = unit(np.gradient(self.c, axis=0)); self.p = np.c_[-self.t[:, 1], self.t[:, 0]]
    @staticmethod
    def between(rows, M=220):
        """rows = (top y, z, bottom y, z, half width, place sideways, roundness up, down): the line runs in the middle."""
        rows = [tuple(r) + (0., 2., 2.)[len(r) - 5:] for r in rows]; r = np.array(rows, float); top, low = r[:, :2], r[:, 2:4]; c = (top + low) / 2; t = unit(np.gradient(c, axis=0)); p = np.c_[-t[:, 1], t[:, 0]]
        h = np.sum((top - low) * p, axis=1) / 2; s = Spine(np.c_[c, h, h, r[:, 4:]], M)
        if h.mean() < 0: s.p = -s.p; s.up, s.down = -s.up, -s.down
        return s
    @staticmethod
    def level(rows, M=220):
        """A trunk: rows = (y, top, bottom, half width, roundness up, down), cut straight across instead of square to its middle line."""
        r = np.array(rows, float); r = r[np.argsort(r[:, 0])]; y = np.linspace(r[0, 0], r[-1, 0], M); q = curve(r[:, 0], r[:, 1:], y); s = Spine(np.c_[y, (q[:, 0] + q[:, 1]) / 2, (q[:, 0] - q[:, 1]) / 2, (q[:, 0] - q[:, 1]) / 2, q[:, 2], y * 0, q[:, 3:]], M)
        s.c, s.up, s.down, s.w, s.nu, s.nd = np.c_[y, (q[:, 0] + q[:, 1]) / 2], (q[:, 0] - q[:, 1]) / 2, (q[:, 0] - q[:, 1]) / 2, q[:, 2], q[:, 3], q[:, 4]; s.flat = y; return s
    flat = None
    def read(self, Y, Z):
        """For places in the side view: where on the line (0..1), how far off, how far past the end."""
        if self.flat is not None:
            S = np.interp(Y, self.flat, np.arange(self.M)); return S, Z - np.interp(S, np.arange(self.M), self.c[:, 1]), np.maximum(np.maximum(self.flat[0] - Y, Y - self.flat[-1]), 0)
        best = np.full(Y.shape, 1e9); S = np.zeros(Y.shape); V = np.zeros(Y.shape); W = np.zeros(Y.shape)
        for i in range(self.M - 1):
            a, e = self.c[i], self.c[i + 1] - self.c[i]; n = np.hypot(*e); f = ((Y - a[0]) * e[0] + (Z - a[1]) * e[1]) / (n * n); k = np.clip(f, 0, 1)
            oy, oz = Y - a[0] - e[0] * k, Z - a[1] - e[1] * k; d = oy * oy + oz * oz; hit = d < best; best = np.where(hit, d, best); S = np.where(hit, i + k, S)
            p = self.p[i]; V = np.where(hit, (Y - a[0]) * p[0] + (Z - a[1]) * p[1], V)
            W = np.where(hit, np.maximum(-f, 0) * n if i == 0 else np.maximum(f - 1, 0) * n if i == self.M - 2 else 0, W)
        inside = W <= 0; V = np.where(inside, np.sign(V) * np.sqrt(best), V)
        return S, V, W

class Clay:
    def __init__(self, xs, ys, zs):
        self.x, self.y, self.z = (np.asarray(a, np.float32) for a in (xs, ys, zs)); self.d = np.full((len(xs), len(ys), len(zs)), .4, np.float32)
    def box(self, lo, hi):
        r = tuple(slice(max(0, int(np.searchsorted(a, l)) - 1), min(len(a), int(np.searchsorted(a, h)) + 1)) for a, l, h in zip((self.x, self.y, self.z), lo, hi))
        return r, self.x[r[0]][:, None, None], self.y[r[1]][None, :, None], self.z[r[2]][None, None, :]
    def melt(self, r, d, k):
        a = self.d[r]; h = np.maximum(k - np.abs(a - d), 0) / k; self.d[r] = np.minimum(a, d) - h * h * k * .25
    def carve(self, r, d, k):
        a = self.d[r]; h = np.maximum(k - np.abs(a + d), 0) / k; self.d[r] = np.maximum(a, -d) + h * h * k * .25
    def loft(self, s, k=.03, cap=(.02, .02), pad=.09):
        """Adds a Spine."""
        big = max(s.up.max(), s.down.max()) + pad; lo, hi = s.c.min(0) - big, s.c.max(0) + big
        r, x, y, z = self.box((s.x.min() - s.w.max() - pad, *lo), (s.x.max() + s.w.max() + pad, *hi)); Y, Z = np.broadcast_arrays(y[0], z[0]); S, V, W = s.read(Y.astype(float), Z.astype(float))
        g = lambda a: np.interp(S, np.arange(s.M), a).astype(np.float32); A, X0, B = g(s.w), g(s.x), np.where(V >= 0, g(s.up), g(s.down)).astype(np.float32); N = np.where(V >= 0, g(s.nu), g(s.nd)).astype(np.float32)
        C = np.where(S < s.M / 2, cap[0], cap[1]).astype(np.float32); X = np.abs(x - X0) / A; v = (np.abs(V) / B).astype(np.float32); w = (W / C).astype(np.float32)
        if np.abs(N - 2).max() < .01:
            K = np.sqrt(X * X + v * v + w * w) + 1e-6; G = np.sqrt((X / A) ** 2 + (v / B) ** 2 + (w / C) ** 2) / K
        else:
            K = (X ** N + v ** N + w ** N) ** (1 / N) + 1e-6; e = N - 1; G = np.sqrt(((X / K) ** e / A) ** 2 + ((v / K) ** e / B) ** 2 + ((w / K) ** e / C) ** 2)
        self.melt(r, (K - 1) / np.maximum(G, 1e-3), k)
    def local(self, c, reach, axes):
        r, x, y, z = self.box(np.array(c) - reach, np.array(c) + reach); axes = np.eye(3) if axes is None else np.asarray(axes, float)
        return r, [(a[0] * (x - c[0]) + a[1] * (y - c[1]) + a[2] * (z - c[2])).astype(np.float32) for a in axes]
    def ball(self, c, size, axes=None, k=.02, cut=False, pad=.07):
        """Egg with three half sizes; axes = its three directions as rows."""
        r, q = self.local(c, max(size) + pad, axes); K = np.sqrt(sum((a / s) ** 2 for a, s in zip(q, size))) + 1e-6; G = np.sqrt(sum((a / (s * s)) ** 2 for a, s in zip(q, size))) / K
        (self.carve if cut else self.melt)(r, (K - 1) / np.maximum(G, 1e-3), k)
    def push(self, c, size, high, axes=None):
        """Soft swelling, or a hollow when high < 0."""
        size = (size,) * 3 if np.isscalar(size) else size; r, q = self.local(c, max(size) * 2.4, axes); self.d[r] -= high * np.exp(-sum((a / s) ** 2 for a, s in zip(q, size)))
    def line(self, points, size, high):
        """Soft ridge or groove along a line in space."""
        P = np.array(points, float); r, x, y, z = self.box(P.min(0) - size * 2.4, P.max(0) + size * 2.4); best = None
        for a, b in zip(P[:-1], P[1:]):
            e = b - a; f = np.clip(((x - a[0]) * e[0] + (y - a[1]) * e[1] + (z - a[2]) * e[2]) / (e @ e), 0, 1); d = (x - a[0] - e[0] * f) ** 2 + (y - a[1] - e[1] * f) ** 2 + (z - a[2] - e[2] * f) ** 2; best = d if best is None else np.minimum(best, d)
        self.d[r] -= (high * np.exp(-best / (size * size))).astype(np.float32)

    # ---------- reading the form ----------
    def at(self, P):
        P = np.asarray(P, float); q = [np.abs(P[..., 0]), P[..., 1], P[..., 2]]; i, f = [], []
        for a, v in zip((self.x, self.y, self.z), q):
            k = np.clip(np.searchsorted(a, v) - 1, 0, len(a) - 2); i.append(k); f.append(np.clip((v - a[k]) / (a[k + 1] - a[k]), 0, 1))
        out = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): out = out + self.d[i[0] + a, i[1] + b, i[2] + c] * (f[0] if a else 1 - f[0]) * (f[1] if b else 1 - f[1]) * (f[2] if c else 1 - f[2])
        return out
    def slope(self, P, e=.003):
        P = np.asarray(P, float); g = np.stack([self.at(P + d) - self.at(P - d) for d in np.eye(3) * e], -1) / (2 * e); return g
    def onto(self, P, out=0., turns=6):
        """The nearest place on the skin, or a little above it. Returns places and directions outwards."""
        P = np.array(P, float); out = np.asarray(out, float)
        for _ in range(turns): g = self.slope(P); n = np.linalg.norm(g, axis=-1, keepdims=True); P -= g / np.maximum(n, .2) ** 2 * np.clip(self.at(P) - out, -.03, .03)[..., None]
        return P, unit(self.slope(P))
    def skin(self):
        """The surface as places and four-cornered faces, both sides."""
        X = np.r_[-self.x[:0:-1], self.x]; D = np.concatenate((self.d[:0:-1], self.d)); S = D < 0; n = D.shape; co = (X, self.y, self.z); c = np.zeros([q - 1 for q in n], np.uint8); cut = lambda i, m: slice(i, m - 1 + i)
        for i in (0, 1):
            for j in (0, 1):
                for k in (0, 1): c += S[cut(i, n[0]), cut(j, n[1]), cut(k, n[2])]
        act = (c > 0) & (c < 8); ids = np.full(act.shape, -1, np.int32); cells = np.argwhere(act); ids[act] = np.arange(len(cells)); P = np.zeros((len(cells), 3)); W = np.zeros(len(cells))
        for ax in range(3):
            o1, o2 = [q for q in range(3) if q != ax]
            for p in (0, 1):
                for q in (0, 1):
                    a = cells.copy(); a[:, o1] += p; a[:, o2] += q; b = a.copy(); b[:, ax] += 1; da, db = D[tuple(a.T)], D[tuple(b.T)]; hit = (da < 0) != (db < 0); t = np.where(hit, da / np.where(hit, da - db, 1), 0)
                    for m in range(3): v = co[m][a[:, m]]; v = v + t * (co[m][b[:, m]] - v) if m == ax else v; P[:, m] += v * hit
                    W += hit
        P /= W[:, None]; faces = []
        for ax in range(3):
            o1, o2 = [q for q in range(3) if q != ax]; lo = [slice(1, -1)] * 3; lo[ax] = slice(0, -1); hi = [slice(1, -1)] * 3; hi[ax] = slice(1, None); A = S[tuple(lo)]; e = np.argwhere(A != S[tuple(hi)]); inside = A[tuple(e.T)]; e[:, o1] += 1; e[:, o2] += 1; q = []
            for p1, p2 in ((-1, -1), (0, -1), (0, 0), (-1, 0)): c4 = e.copy(); c4[:, o1] += p1; c4[:, o2] += p2; q.append(ids[tuple(c4.T)])
            q = np.stack(q, 1); flip = inside if ax == 1 else ~inside; q[flip] = q[flip][:, ::-1]; faces.append(q)
        return P, np.concatenate(faces)
