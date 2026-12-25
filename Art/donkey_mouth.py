"""The mouth of the donkey, made to open: the skin is parted along the line between the lips, and behind it lie palate, gums, teeth and a tongue.
Also the lids over its eyes. Used by build_real_donkey.py; places on the head are (x, t, h) as in donkey_form.py."""
import math
import numpy as np
import donkey_form as F
from donkey_form import BIG, on_head
from sculpt import curve, unit

UP, DOWN_FACE = np.array((0, *F.FN)), np.array((0, *F.FD))
soft = lambda v, a, b: (lambda q: q * q * (3 - 2 * q))(np.clip((np.asarray(v, float) - a) / (b - a), 0, 1))
def head_at(P): y, z = P[..., 1] - F.POLL[0], P[..., 2] - F.POLL[1]; return (y * F.FD[0] + z * F.FD[1]) / BIG, (y * F.FN[0] + z * F.FN[1]) / BIG
def place(x, t, h): return np.stack(np.broadcast_arrays(x * BIG, F.POLL[0] + (F.FD[0] * t + F.FN[0] * h) * BIG, F.POLL[1] + (F.FD[1] * t + F.FN[1] * h) * BIG), -1)

# ---------- cutting the skin ----------
def edges(T):
    """All edges once, and for each triangle the numbers of its edges ab, bc, ca."""
    E = np.sort(np.concatenate((T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]])), axis=1); key, of = np.unique(E, axis=0, return_inverse=True); return key, of.reshape(3, -1).T
def split(P, T, mark, at, key, of):
    """Breaks the marked edges at the given places. Neighbours stay joined."""
    new = np.full(len(key), -1); new[mark] = len(P) + np.arange(int(mark.sum())); P = np.vstack((P, at[mark])); out = []; far = lambda i, j: np.sum((P[i] - P[j]) ** 2)
    for (a, b, c), (x, y, z) in zip(T.tolist(), new[of].tolist()):
        n = (x >= 0) + (y >= 0) + (z >= 0)
        if n == 0: out.append((a, b, c)); continue
        if n == 3: out += [(a, x, z), (x, b, y), (z, y, c), (x, y, z)]; continue
        while (x < 0) if n == 1 else (y >= 0): a, b, c, x, y, z = b, c, a, y, z, x
        if n == 1: out += [(a, x, c), (x, b, c)]
        elif far(x, c) < far(b, z): out += [(a, x, z), (x, b, c), (x, c, z)]
        else: out += [(a, x, z), (x, b, z), (b, c, z)]
    return P, np.array(out)
def refine(P, T, C, rounds=9):
    """More points where the lips and cheeks have to bend."""
    def size(q): t, h = head_at(q); v = np.abs(h - F.gape(t)) * BIG; return np.where((t > .30) & (h < -.02) & (h > -.17), np.interp(v, (.004, .012, .035, .06), (.0042, .0062, .0105, .016)) + .03 * soft(.335 - t, 0, .035), 9.)
    for _ in range(rounds):
        key, of = edges(T); a, b = P[key[:, 0]], P[key[:, 1]]; long = np.linalg.norm(a - b, axis=1) > size((a + b) / 2)
        if not long.any(): break
        n = len(P); P, T = split(P, T, long, (a + b) / 2, key, of); P[n:] = C.onto(P[n:], 0, 3)[0]
    # even out what the splitting left behind
    t, h = head_at(P); some = np.nonzero((t > .30) & (h < -.02) & (h > -.17))[0]
    for _ in range(3):
        E = edges(T)[0]; E = np.concatenate((E, E[:, ::-1])); m = np.zeros_like(P); np.add.at(m, E[:, 0], P[E[:, 1]]); m /= np.maximum(np.bincount(E[:, 0], minlength=len(P)), 1)[:, None]; P[some] = C.onto(P[some] * .6 + m[some] * .4, 0, 3)[0]
    return P, T
def part(P, T):
    """Opens the skin between the lips. Returns places, triangles, which lip a point of the rim belongs to (1 upper, -1 lower), and the rim itself
    from the left corner to the right one as pairs of points."""
    t, h = head_at(P); g = h - F.gape(t); key, of = edges(T); long = np.linalg.norm(P[key[:, 0]] - P[key[:, 1]], axis=1); near = np.full(len(P), 9.); np.minimum.at(near, key[:, 0], long); np.minimum.at(near, key[:, 1], long)
    on = (np.abs(g) * BIG < .25 * near) & (t > F.CORNER[1]); P = P.copy(); P[on] -= np.outer(g[on] * BIG, UP); g[on] = 0
    a, b = key.T; cross = g[a] * g[b] < 0; f = np.where(cross, g[a] / np.where(cross, g[a] - g[b], 1), 0); at = P[a] + (P[b] - P[a]) * f[:, None]; mark = cross & (head_at(at)[0] > F.CORNER[1])
    n = len(P); P, T = split(P, T, mark, at, key, of); on = np.r_[on, np.ones(len(P) - n, bool)]; g = np.r_[g, np.zeros(len(P) - n)]
    key, _ = edges(T); rim = key[on[key].all(1)]; to = {}
    for a, b in rim.tolist(): to.setdefault(a, []).append(b); to.setdefault(b, []).append(a)
    ends = [v for v, q in to.items() if len(q) == 1]; assert len(ends) == 2 and max(len(q) for q in to.values()) == 2, ("the rim is not one line", len(ends), max(len(q) for q in to.values()))
    row = [max(ends, key=lambda v: P[v, 0])]; last = -1
    while True:
        go = [v for v in to[row[-1]] if v != last]
        if not go: break
        last = row[-1]; row.append(go[0])
    assert len(row) == len(to), "the rim has a loose piece"
    low = {v: len(P) + i for i, v in enumerate(row[1:-1])}; P = np.vstack((P, P[row[1:-1]])); side = np.zeros(len(P)); side[row[1:-1]] = 1; side[len(P) - len(low):] = -1; T = T.copy(); touch = np.isin(T, row[1:-1]).any(1); on = np.r_[on, np.ones(len(low), bool)]
    for i in np.nonzero(touch)[0]:
        free = [g[v] for v in T[i] if not on[v]]; assert free, "a triangle lies flat on the rim"
        if sum(free) < 0: T[i] = [low.get(v, v) for v in T[i]]
    return P, T, side, np.array([(v, low.get(v, v)) for v in row])

# ---------- what lies behind the lips ----------
def rows_of(rim):
    """Along the rim: place on the head, way from the nearer corner (metres) and 0 at the front .. 1 at the corners."""
    t, h = head_at(rim); x = rim[:, 0] / BIG; s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(rim, axis=0), axis=1))]; return x, t, h, np.minimum(s, s[-1] - s), np.abs(2 * s / s[-1] - 1), s
Q = np.array((0, .05, .13, .23, .36, .50, .66, .83, 1))
def lining(rim, upper, C):
    """Inside of a lip, then palate or floor of the mouth. Both meet at the corners, so no light comes in from behind. A lip is 6 mm thick at least."""
    x, t, h, way, u, s = rows_of(rim); e = soft(way, 0, .034); back = .440 + (.325 - .440) * u ** 1.1; f = np.interp(Q, (0, .05, .13, .23, .36, .5, 1), (0, .10, .34, .74, 1, 1, .93)); q = Q[None]
    H = (.0205 if upper else -.0185) * e[:, None] * f[None]; g = place(x[:, None] * (1 - q), t[:, None] + (back - t)[:, None] * q, h[:, None] + (F.gape(back) - h)[:, None] * q + H); need = np.broadcast_to(.0065 * soft(q, 0, .15), g.shape[:2]); thin = C.at(g) > -need; thin[:, 0] = False; g[thin] = C.onto(g[thin], -need[thin], 8)[0]   # the first row is the rim itself
    return g, np.stack(np.broadcast_arrays(q, u[:, None], 1. if upper else -1.), -1), np.stack(np.broadcast_arrays(s[:, None], q * .042), -1), e
def arch(rim, inward, reach, n):
    """A row of places behind the lips, reach metres to both sides of the middle, with the direction out of the mouth."""
    x, t, _, _, _, s = rows_of(rim); p = np.stack([np.interp(np.linspace(0, s[-1], 161), s, q) for q in (x, t)], 1); p = (p + p[::-1] * (-1, 1)) / 2
    for _ in range(12): p[1:-1] = (p[:-2] + p[2:] + 2 * p[1:-1]) / 4
    d = unit(np.gradient(p, axis=0)); o = np.c_[-d[:, 1], d[:, 0]]; o = o if o[80, 1] > 0 else -o; p = p - o * inward / BIG; s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))] * BIG; s -= s[80]; q = np.linspace(-reach, reach, n)
    return np.stack([np.interp(q, s, p[:, i]) for i in (0, 1)], 1), unit(np.stack([np.interp(q, s, o[:, i]) for i in (0, 1)], 1))
def tube(axis, a, b, half_a, half_b, n, power=2.):
    """Round or squarish skin about a row of places; a and b are the two directions across. Returns places and directions outwards."""
    w = np.linspace(0, 2 * math.pi, n); c, s = np.cos(w), np.sin(w); r = (np.abs(c) ** power + np.abs(s) ** power) ** (-1 / power); half_a, half_b = np.asarray(half_a, float)[:, None], np.asarray(half_b, float)[:, None]; a, b = (np.broadcast_to(k, axis.shape)[:, None] for k in (a, b))
    k = lambda v, h: np.sign(v) * np.abs(v * r) ** (power - 1) / np.maximum(h, 1e-4); g = axis[:, None] + a * (c * r * half_a)[..., None] + b * (s * r * half_b)[..., None]; return g, unit(a * k(c, half_a)[..., None] + b * k(s, half_b)[..., None] + 1e-9), w
def teeth(rim, upper):
    """Six front teeth in a bow, as (places, directions, (height 0 root .. 1 edge, place across, upper or lower))."""
    out = []; at, o = arch(rim, .0118, .0305 if upper else .0290, 6); sign = 1 if upper else -1; long = .0205 if upper else .0145; lean = .0016 if upper else .0120   # the lower ones reach forward
    for i in range(6):
        z = np.array((0, .30, .62, .84, .94, .985, 1.)); wide = np.array((.0046, .0053, .0057, .0056, .0051, .0038, .0001)); deep = np.array((.0050, .0045, .0037, .0030, .0025, .0017, .0001)); big = (1, .97, .88)[int(abs(i - 2.5))]
        h = F.gape(at[i, 1]) + sign * (.0012 + (1 - z) * long) / BIG; axis = place(at[i, 0] - o[i, 0] * lean * (1 - z), at[i, 1] - o[i, 1] * lean * (1 - z), h); out3 = unit(np.array((o[i, 0], *(F.FD * o[i, 1])))); across = np.cross(UP, out3)
        g, n, w = tube(axis, across, out3, wide * big, deep, 11, 3.2); out.append((g, n, np.stack(np.broadcast_arrays(z[:, None], np.cos(w)[None], sign * 1.), -1), np.stack(np.broadcast_arrays(w[None] * .005, z[:, None] * long), -1)))
    return out
def gums(rim, upper):
    at, o = arch(rim, .0125 if upper else .0245, .0440 if upper else .0340, 25); q = np.linspace(-1, 1, 25); fade = np.sqrt(np.clip(1 - np.abs(q) ** 7, 0, 1)) + .02; sign = 1 if upper else -1; h = F.gape(at[:, 1]) + sign * ((.0205 if upper else .0142) + .0008 * np.cos(q * 2.5 * 2 * math.pi)) / BIG
    out3 = unit(np.c_[o[:, 0], o[:, 1:] * F.FD]); g, n, w = tube(place(at[:, 0], at[:, 1], h), out3, UP, (.0072 if upper else .0060) * fade, (.0058 if upper else .0048) * fade, 10); return g, n, np.stack(np.broadcast_arrays(np.abs(q)[:, None], np.cos(w)[None], sign * 1.), -1), np.stack(np.broadcast_arrays(q[:, None] * .044, w[None] * .0065), -1)
def tongue(rim):
    """From the throat to just behind the lower teeth."""
    q = np.array((0, .12, .25, .38, .5, .62, .73, .83, .91, .97, 1.)); t = .333 + (.4375 - .333) * q; wide = curve((0, .3, .6, .8, .91, .97, 1), (.0165, .0195, .0205, .0190, .0148, .0088, .0004), q); thick = curve((0, .4, .8, .97, 1), (.0066, .0062, .0046, .0024, .0002), q); top = np.interp(q, (0, .4, .8, 1), (-.0005, -.0012, -.0030, -.0050))
    g, n, w = tube(place(np.zeros(11), t, F.gape(t) + top - thick), np.array((1., 0, 0)), UP, wide * BIG, thick * BIG, 15, 2.4); s, c = np.sin(w), np.cos(w); g = g - UP * (.0022 * np.exp(-(c / .22) ** 2) * (s > 0) * (1 - q[:, None] ** 4))[..., None]
    return g, n, np.stack(np.broadcast_arrays(q[:, None], c[None], s[None]), -1), np.stack(np.broadcast_arrays(w[None] * .018, q[:, None] * .105), -1)

# ---------- lids ----------
OPEN_AT, SHUT_AT = math.radians(43), math.radians(-22)
def lid(side, n=13, m=9):
    """The upper lid as a piece of a shell round the eye, drawn back under the brow. Turned by SHUT_AT - OPEN_AT about lid_axis it closes the eye."""
    out, along, up = np.array((side, 0., 0)), lid_axis(), np.array((0, *(F.OPEN[0] * F.FD + F.OPEN[1] * F.FN))); a = np.radians(np.linspace(-80, 80, n))[:, None, None]; b = (OPEN_AT + np.radians(np.array((-1.5, 0, 6, 15, 28, 42, 57, 72, 86))[:m]))[None, :, None]
    d = np.sin(a) * along + np.cos(a) * (np.cos(b) * out + np.sin(b) * up); r = F.EYE_R * BIG * np.array((1.004, 1.045, *[1.05] * (m - 2)))[None, :, None]; at = on_head(*F.EYE) * (side, 1, 1)
    return at + d * r, d, np.stack(np.broadcast_arrays((b - OPEN_AT)[..., 0], a[..., 0], side * 1.), -1), np.stack(np.broadcast_arrays(a[..., 0] * .022, b[..., 0] * .022), -1)
def lid_axis(): return np.array((0, *(F.SLIT[0] * F.FD + F.SLIT[1] * F.FN)))
