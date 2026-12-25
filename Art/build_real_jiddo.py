"""Grandpa for the game: his clothes hang from the cloth simulation (Art/jiddo_clothes.py), get collar, lapels, pockets, buttons, cord and fringe,
are made light enough for a phone, and every place learns which bones carry it.
Run: blender -b --factory-startup -P Art/build_real_jiddo.py -- [look] [export]"""
import bpy, numpy as np, sys, os, math, time
from mathutils import kdtree, Vector
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, ".."); sys.path.insert(0, HERE)
import human_form as H, jiddo_clothes as T, jiddo_hands as HANDS, real
from sculpt import unit, curve
DO = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; T0 = time.time(); TAU = 2 * math.pi
def say(*a): print(f"[{time.time() - T0:5.1f}]", *a, flush=True)
V = H.V; T.fresh(); parts = {}     # name -> places, faces (corners), picture places per corner, material, normals, shade, bone shares
BONES = H.joints(); NAMES = [b[0] for b in BONES]
for k in range(12):
    t = math.radians(k * 30); a = V(.165 * math.sin(t), -.125 * math.cos(t), .93); b = V(.215 * math.sin(t), -.185 * math.cos(t), .50); BONES += [(f"hem{k}a", 0, a), (f"hem{k}b", len(BONES), b)]
for n, at in (("tailL", (.150, -.135, 1.340)), ("tailR", (-.150, -.135, 1.340)), ("tailB", (0, .165, 1.330))): BONES.append((n, NAMES.index("chest"), V(*at)))   # the hanging ends of the scarf
for s in "LR": BONES.append(("cap" + s, NAMES.index("clav" + s), H.J["arm" + s]))   # turns with the arm, but does not twist with it
NAMES = [b[0] for b in BONES]; AT = {b[0]: b[2] for b in BONES}; NUM = {n: i for i, n in enumerate(NAMES)}

# ---------- nets ----------
def tris(F): return np.array([(f[0], f[i], f[i + 1]) for f in F for i in range(1, len(f) - 1)])
def normals(P, F):
    """Smooth directions of a net, large faces count more."""
    F = np.asarray(F); T3 = F if F.shape[1] == 3 else np.concatenate((F[:, :3], F[:, [0, 2, 3]])); n = np.cross(P[T3[:, 1]] - P[T3[:, 0]], P[T3[:, 2]] - P[T3[:, 0]]); N = np.zeros_like(P)
    for i in range(3): np.add.at(N, T3[:, i], n)
    return unit(N)
class Near:
    """Finds the nearest places of a cloud and mixes what they know."""
    def __init__(s, P): s.t = kdtree.KDTree(len(P)); [s.t.insert(p, i) for i, p in enumerate(np.asarray(P, float).tolist())]; s.t.balance()
    def mix(s, Q, *what, k=5, soft=.002):
        I = np.zeros((len(Q), k), int); D = np.zeros((len(Q), k))
        for i, q in enumerate(np.asarray(Q, float).tolist()):
            for j, (_, n, d) in enumerate(s.t.find_n(q, k)): I[i, j], D[i, j] = n, d
        W = 1 / (D + soft) ** 2; W /= W.sum(1, keepdims=True); return [np.einsum("ij,ij...->i...", W, np.asarray(w, float)[I]) for w in what]
def put(name, P, F, uv, mat, N=None, shade=None, corner=False):
    """Remembers a piece. uv per place, or per corner of the faces when corner is set."""
    F = [list(map(int, f)) for f in F]; P = np.asarray(P, float); uv = np.asarray(uv, float); parts[name] = dict(P=P, F=F, uv=uv if corner else uv[np.concatenate(F)], mat=mat, N=N, shade=np.ones((len(P), 3)) if shade is None else np.broadcast_to(np.asarray(shade, float), (len(P), 3)).copy())
def join(name, names):
    """Several pieces become one."""
    P, F, uv, N, S = [], [], [], [], []; n = 0
    for k in names: q = parts.pop(k); P.append(q["P"]); F += [[i + n for i in f] for f in q["F"]]; uv.append(q["uv"]); N.append(q["N"] if q["N"] is not None else normals(q["P"], tris(q["F"]))); S.append(q["shade"]); n += len(q["P"]); mat = q["mat"]
    parts[name] = dict(P=np.concatenate(P), F=F, uv=np.concatenate(uv), mat=mat, N=np.concatenate(N), shade=np.concatenate(S))

# ---------- thobe ----------
def neckline(a, up=0., out=0.):
    """The ring where the collar of the thobe begins; a: angle, 0 in front."""
    return np.stack(np.broadcast_arrays((.0640 + out) * np.sin(a), .014 - (.0720 + out) * np.cos(a), 1.468 + .016 * (1 - np.cos(a)) + up), -1)
def thobe():
    d = T.load("robe"); n, m = d["shape"].astype(int); Q = d["P"].astype(float).reshape(n, m, 3); uv = d["uv"].reshape(n, m, 2); z = Q[..., 2].mean(1)
    # Quiet on the chest: it is ironed there, and the small folds begin lower down.
    quiet = np.clip((z - 1.20) / .12, 0, 1)[:, None, None]; S = Q.copy()
    for _ in range(60): S = (np.roll(S, 1, 1) + np.roll(S, -1, 1) + 2 * S) / 4
    Q = Q * (1 - quiet * .85) + S * quiet * .85
    # From the breast to the collar it lies on the man. Every second column is enough. From the back round to the back, 0 in front.
    C = H.body(.006, arms=False, head=False); r0 = int(np.argmin(np.abs(z - 1.350))); cols = np.arange(0, m + 1, 2) + m // 2; roll = cols % m; th = (cols - m) * TAU / m; low = Q[r0][roll]; far = C.at(low); t = np.linspace(0, 1, 12)[1:, None]; k = t * t * (3 - 2 * t)
    Y = low[None] * (1 - t[..., None]) + neckline(th)[None] * t[..., None]; on = C.onto(Y.reshape(-1, 3), (far[None] * (1 - k) + .0050 * k).ravel(), 10)[0].reshape(Y.shape); s = np.clip((t[..., None] - .5) / .5, 0, 1); s = s * s * (3 - 2 * s); Y = on * (1 - s) + Y * s
    rows = np.unique(np.round(np.linspace(r0, n - 1, 50)).astype(int)); new = len(Y); G = np.concatenate((Y[::-1], Q[rows][:, roll])); a, b = G.shape[:2]; F = T.grid(a, b, False); side = np.abs(th) > 1.35
    keep = np.ones((a, b)); keep[2:new + 6] = 0; keep[:, side] = 1; G = T.calm(G.reshape(-1, 3), F, 8, keep.ravel()); N = normals(G, F).reshape(a, b, 3); N[:, 0] = N[:, -1] = unit(N[:, 0] + N[:, -1]); G = G.reshape(a, b, 3)
    wide = (uv[:, -1, 0] - uv[:, 0, 0]) * m / (m - 1); u = uv[rows][:, roll, 0] + (cols >= m)[None] * wide[rows][:, None] - wide[rows][:, None] / 2; v = uv[rows][:, roll, 1]; up = np.cumsum(np.linalg.norm(np.diff(G[:new + 1], axis=0), axis=-1)[::-1], axis=0)[::-1]; u = np.concatenate((np.repeat(u[:1], new, 0), u)); v = np.concatenate((v[0] + up, v))
    F = F[~(side[F % b].any(1) & (F // b < new).any(1))]; hidden = (G[..., 2] > .845) & (np.abs(th)[None] > np.interp(G[..., 2], (.84, .95, 1.30), (1.15, 1.02, 1.05))); F = F[~hidden.reshape(-1)[F].all(1)]; use = np.unique(F); to = np.zeros(a * b, int); to[use] = np.arange(len(use)); put("robe", G.reshape(-1, 3)[use], to[F], np.stack((u, v), -1).reshape(-1, 2)[use] / .04, "cotton", N.reshape(-1, 3)[use]); mid = int(np.argmin(np.abs(th)))
    # A standing collar, 3 cm high; its left end lies over the right one.
    q = np.linspace(-.15, TAU + .15, 57); over = np.interp(q, (TAU - .35, TAU + .05), (0, .0030)); end = np.clip(np.minimum(q - q[0], q[-1] - q) / .04, 0, 1); prof = [(-.006, .0024), (.003, .0056), (.017, .0062), (.028, .0056), (.0310, .0038), (.0295, .0016), (.012, .0008)]; K = np.stack([neckline(q, h, .0030 + (o - .0030) * end + over) for h, o in prof]); arc = np.r_[0, np.cumsum(np.linalg.norm(np.diff(K[2], axis=0), axis=1))]
    put("collar", K.reshape(-1, 3), T.grid(len(prof), 57, False)[:, ::-1], np.stack(np.broadcast_arrays(arc[None], np.cumsum([0, .009, .014, .011, .003, .003, .017])[:, None]), -1).reshape(-1, 2) / .04, "cotton")
    # The strip with the buttons, from the collar down to the breastbone.
    top = G[:new + 24].reshape(-1, 3); near = Near(top); tn = N[:new + 24].reshape(-1, 3); y0 = lambda h: np.interp(h, G[:, mid, 2][::-1], G[:, mid, 1][::-1])
    zz = np.r_[np.linspace(1.466, 1.190, 24), 1.1885]; across = V(-.0172, -.0162, -.006, .006, .0162, .0172); out = np.tile(V(.0004, .0022, .0026, .0026, .0022, .0004), (len(zz), 1)); out[-1] = .0004; A = np.stack(np.meshgrid(across, zz), -1).reshape(-1, 2); y, nn = near.mix(np.c_[A[:, 0], y0(A[:, 1]), A[:, 1]], top[:, 1], tn); nn = unit(nn); put("placket", np.c_[A[:, 0], y, A[:, 1]] + nn * out.reshape(-1, 1), T.grid(len(zz), 6, False), A / .04, "cotton")
    for i, h in enumerate((1.438, 1.374, 1.310, 1.246)): p, w = near.mix(V(0, y0(h), h)[None], top, tn); button(f"b{i}", V(0, p[0, 1], h) + unit(w[0]) * .0034, unit(w[0]), .0055, (.93, .90, .84))
    button("b4", neckline(np.array(.0), .0145, .0094), V(0, -1, .02), .0050, (.93, .90, .84)); join("thobe", ["robe", "collar", "placket"]); join("buttons", [f"b{i}" for i in range(5)]); say("thobe", len(parts["thobe"]["P"]))
def button(name, at, n, r, tone, mat="leather"):
    """A round button with a rim and four holes that are only dark spots."""
    u = unit(np.cross(n, V(.1, .2, 1))); v = np.cross(n, u); prof = [(0, .0003), (.45, .0002), (.70, .0009), (.92, .0008), (1.0, 0), (.96, -.0012)]; a = np.linspace(0, TAU, 13); P = np.array([at + (u * math.cos(b) + v * math.sin(b)) * r * q + n * h * r / .0055 for q, h in prof for b in a]); put(name, P, T.grid(len(prof), 13, False), np.tile((.5, .5), (len(P), 1)), mat, shade=np.repeat(np.array([.75, .9, 1, 1, .9, .7])[:, None], 13, 1).reshape(-1, 1) * np.array(tone))

# ---------- jacket ----------
def jacket():
    d = T.load("jacket"); P0, Q, F = d["start"].astype(float), d["P"].astype(float), d["F"]; sleeve = d["sleeve"] > .5; C = T.coat_clay(.008)
    Q = T.calm(Q, F, 3); N = normals(Q, F); near = Near(P0); u1, u2 = d["uv"].astype(float), d["us"].astype(float)
    # Lighter: the flat places keep few corners.
    o = T.thing("jacket_fine", Q, F); mod = o.modifiers.new("less", "DECIMATE"); mod.ratio = .36; mod.use_collapse_triangulate = True; e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); L = np.empty(len(e.data.vertices) * 3, np.float32); e.data.vertices.foreach_get("co", L); L = L.reshape(-1, 3).astype(float); G = np.array([list(p.vertices) for p in e.data.polygons if len(p.vertices) == 3]); bpy.data.objects.remove(o)
    on = Near(Q); LP0, LN, LU1 = on.mix(L, P0, N, u1, k=3, soft=.0005); LN = unit(LN); LS = on.mix(L, sleeve * 1., k=1)[0] > .5; T1, _, A1 = T.arm_way(LP0)
    # The seam round the shoulder parts the cloth; round the sleeve and down the back the pattern must not jump.
    corner = np.zeros((len(G), 3, 2)); arm = LS[G].sum(1) >= 2; a = A1[G]; a = a[:, :1] + (a - a[:, :1] + math.pi) % TAU - math.pi; s = np.sign(LP0[G][:, :, 0].mean(1))[:, None]; corner[arm] = np.stack((s * (a * .062 + 1.2), -T1[G]), -1)[arm]
    c = LU1[G]; flip = (np.sign(c[..., 0]) != s) & (np.abs(c[..., 0]) > .2); wide = np.abs(c[..., 0]).max(1, keepdims=True) + .004; c = np.stack((np.where(flip, s * (2 * wide - np.abs(c[..., 0])), c[..., 0]), c[..., 1]), -1); corner[~arm] = c[~arm]
    put("coat", L, G, corner.reshape(-1, 2) / .06, "tweed", LN, corner=True); parts["coat"]["start"] = LP0
    # Thickness: every open edge is turned in, with some lining behind it.
    rim, edges = T.rim_of(G, len(L)); order = {}; tri = {}
    for f in G:
        for i in range(3): tri[(f[i], f[(i + 1) % 3])] = 1
    ids = np.unique(edges); new = np.full(len(L), -1); new[ids] = np.arange(len(ids)); inward = np.zeros_like(L)
    for a_, b_ in edges:   # away from the edge, into the cloth
        m = (L[a_] + L[b_]) / 2; k = [f for f in G[np.any(G == a_, 1) & np.any(G == b_, 1)]]; w = L[k[0]].mean(0) - m; e_ = unit(L[b_] - L[a_]); w -= e_ * (w @ e_); inward[a_] += unit(w); inward[b_] += unit(w)
    inward = unit(inward[ids]); E, EN = L[ids], LN[ids]; k = len(ids); I, IN = on.mix(E + inward * .030, Q, N, k=4); I = I - unit(IN) * .0056; R = np.concatenate([E, E - EN * .0022 - inward * .0006, E - EN * .0046 + inward * .001, I]); RF = []
    for a_, b_ in edges:
        if (b_, a_) in tri: a_, b_ = b_, a_   # so that it goes on over the edge
        for r in range(3): RF.append((new[b_] + r * k, new[a_] + r * k, new[a_] + (r + 1) * k, new[b_] + (r + 1) * k))
    RF = np.array(RF); along = LU1[ids]; along = np.where(LS[ids][:, None], np.c_[np.sign(LP0[ids, 0]) * (A1[ids] * .062 + 1.2), -T1[ids]], along); ruv = np.concatenate([along + (0, h) for h in (0, .002, .005, .03)]); put("coat_rim", R, RF, ruv / .06, "tweed", None, np.repeat(V(1, .9, .55, .35), k)[:, None])
    parts["coat_rim"]["start"] = np.concatenate([LP0[ids]] * 4)
    # ---- what is sewn on: made on the unwrinkled jacket, then taken along with the cloth ----
    def sewn(name, S, off, faces, uv, shade=1., soft=6):
        """S: places on the unwrinkled jacket (they are laid on it), off: how high above it."""
        S, SN = C.onto(np.asarray(S, float).reshape(-1, 3), 0, 6); base, q, n = near.mix(S, P0, Q, N, k=soft, soft=.004); n = unit(n); put(name, q + (S - base) + n * np.asarray(off, float).reshape(-1)[:, None], faces, uv, "tweed", None, shade); parts[name]["start"] = S
    def before(x, h):
        """How far forward the unwrinkled jacket reaches at these places of the front."""
        x, h = np.broadcast_arrays(np.asarray(x, float), np.asarray(h, float)); y = np.linspace(-.24, .02, 131); D = C.at(np.stack([np.stack((x, np.full(x.shape, q), h), -1) for q in y])); i = np.argmax(D < 0, 0); d1, d0 = np.take_along_axis(D, i[None], 0)[0], np.take_along_axis(D, np.maximum(i - 1, 0)[None], 0)[0]; return y[i] - .002 * np.clip(-d1 / np.maximum(d0 - d1, 1e-6), 0, 1)
    def laid(lines, at, cols, close=()):
        """Rows of places between two or three curves, laid on the jacket; close: rows which are drawn once more, where the edge goes down."""
        t = np.linspace(0, 1, cols); S = np.stack([np.stack([np.interp(t, at, [l[i][c] for l in lines]) for c in range(3)], 1) for i in range(len(lines[0]))]); S = C.onto(S.reshape(-1, 3), 0, 14)[0].reshape(S.shape); S = np.concatenate((S[:, :1], S, S[:, -1:]), 1); return np.concatenate(([S[:1]] if 0 in close else []) + [S] + ([S[-1:]] if 1 in close else []))
    G_ = np.array(T.GAP); pieces = ["coat", "coat_rim"]; gap = lambda h: np.interp(h, *G_.T) - .001
    for k, n in ((1, "l"), (-1, "r")):
        # Collar and lapel are one roll of cloth from the nape down to the buttons; the seam between them runs from the edge outwards and opens in a notch.
        top, tip = V(gap(1.405), 1.405), V(.134, 1.388); notch = (top + tip) / 2; peak = notch + .036 * unit(V(.45, .89)); at3 = lambda q: V(k * q[0], before(k * q[0], q[1]), q[1])
        s = np.linspace(0, 1, 26); zi, zo = 1.405 - .360 * s, 1.388 - .343 * s; xo = curve(V(1.045, 1.10, 1.20, 1.30, 1.36, 1.388), V(.043, .064, .097, .121, .131, .134)[:, None], zo)[:, 0]; inner = np.stack((k * gap(zi), before(k * gap(zi), zi), zi), 1); outer = np.stack((k * xo, before(k * xo, zo), zo), 1); M = laid((inner, outer), (0, 1), 9, (0,))
        lift = np.tile(V(-.0042, -.0012, .0052, .0082, .0078, .0068, .0060, .0054, .0050, .0046, .0004), (27, 1)) * np.interp(np.r_[0, s], (.86, 1), (1, .30))[:, None]; lift[0] = .0002; f = T.grid(27, 11, False); f = f if k > 0 else f[:, ::-1]; w = np.r_[0, np.linalg.norm(outer - inner, axis=1)]; w[0] = w[1]; dist = np.c_[-np.full(27, .003), np.linspace(0, 1, 9)[None] * w[:, None], w + .004]; zz = np.r_[zi[0] + .004, zi]
        sewn("lapel" + n, M, lift, f, np.stack((k * dist, zz[:, None] + dist * .12), -1).reshape(-1, 2) / .06); pieces.append("lapel" + n)
        keys = V(0, .18, .36, .54, .70, .84, 1); t = np.linspace(0, 1, 32); a = np.array([(0, .110, 1.4985), (.042, .099, 1.495), (.070, .068, 1.4855), (.0815, .015, 1.4695), (.075, -.038, 1.4535), (.061, -.078, 1.4415), (0, 0, 0)]) * (k, 1, 1); o = np.array([(0, .135, 1.443), (.062, .124, 1.445), (.112, .078, 1.458), (.130, .014, 1.466), (.128, -.030, 1.458), (.121, -.062, 1.443), (0, 0, 0)]) * (k, 1, 1); a[-1], o[-1] = at3(top), at3(peak); a, o = curve(keys, a, t), curve(keys, o, t); w = np.clip((t - .82) / .18, 0, 1)[:, None]; w = w * w * (3 - 2 * w); c = (a + o) / 2 * (1 - w) + at3(notch) * w; M = laid((a, c, o), (0, .5, 1), 9, (1,))
        lift = np.tile(V(.0008, .0085, .0130, .0128, .0110, .0092, .0078, .0068, .0062, .0058, .0004), (33, 1)); lift *= np.interp(np.r_[t, 1], (.8, 1), (1, .72))[:, None]; lift[-1] = .0002; f = T.grid(33, 11, False); f = f if k > 0 else f[:, ::-1]; ln = np.r_[0, np.cumsum(np.linalg.norm(np.diff((a + o) / 2, axis=0), axis=1))]; ln = np.r_[ln, ln[-1] + .006]; w = np.linalg.norm(o - a, axis=1); w = np.r_[w, w[-1]]; dist = np.c_[-np.full(33, .008), np.linspace(0, 1, 9)[None] * w[:, None], w + .005]
        sewn("collar_" + n, M, lift, f, np.stack((k * np.repeat(ln[:, None], 11, 1), dist), -1).reshape(-1, 2) / .06); pieces.append("collar_" + n)
        # A flap over each pocket.
        a0, a1 = .108, .232; X = np.linspace(a0, a1, 12); hgt = V(.899, .898, .893, .871, .853, .847, .8465); lift = V(.0005, .0036, .0044, .0046, .0050, .0046, .0008); f = T.grid(len(hgt), 12, False); f = f if k > 0 else f[:, ::-1]; ang = np.linspace(-.55, .95, 12); S = np.array([(k * (.205 * math.sin(.62 + .52 * q) + .0), -.200 * math.cos(.62 + .52 * q), h - .010 * (q + .5) * 0) for h in hgt for q in np.linspace(-.5, .95, 12)]); off = np.repeat(lift[:, None], 12, 1); off[:, 0] = off[:, -1] = .0008
        sewn("flap" + n, S, off, f, np.stack((k * np.arctan2(np.abs(S[:, 0]), -S[:, 1]) * .21, S[:, 2]), 1) / .06); pieces.append("flap" + n)
    # A small pocket on the left breast, and three brown buttons beside the left edge.
    X = np.linspace(.098, .178, 9); hgt = V(1.262, 1.261, 1.244, 1.243); S = np.array([(x, -.17, h + (x - .13) * .14) for h in hgt for x in X]); sewn("welt", S, np.repeat(V(.0005, .0034, .0034, .0005)[:, None], 9, 1), T.grid(4, 9, False)[:, ::-1] if False else T.grid(4, 9, False), np.stack((S[:, 0] * 1. + .3, S[:, 2]), 1) / .06); pieces.append("welt"); S0 = {q: parts[q]["start"] for q in pieces}
    for i, zb in enumerate((1.02, .935, .85)):
        s = C.onto(V(np.interp(zb, *G_.T) + .022, -.18, zb)[None], 0, 8)[0]; b0, q, n = near.mix(s, P0, Q, N, k=6, soft=.004); button(f"j{i}", (q + s - b0)[0] + unit(n[0]) * .0030, unit(n[0]), .0105, (.115, .075, .050))
    for k, n in ((1, "l"), (-1, "r")):
        for i in range(3):
            way = unit(H.J["handL"] - H.J["foreL"]); s = H.J["handL"] - way * (.030 + .017 * i) + V(.012, .040, 0); s = C.onto((s * (k, 1, 1))[None], 0, 8)[0]; b0, q, nn = near.mix(s, P0, Q, N, k=6, soft=.004); button(f"c{n}{i}", (q + s - b0)[0] + unit(nn[0]) * .0030, unit(nn[0]), .0070, (.115, .075, .050))
    start = np.concatenate([S0[q] for q in pieces]); own = np.concatenate([LS, LS[ids], LS[ids], LS[ids], LS[ids]]); join("jacket", pieces); parts["jacket"]["start"] = start; parts["jacket"]["sleeve"] = np.r_[own, np.zeros(len(start) - len(own), bool)]; join("buttons", ["buttons"] + [f"j{i}" for i in range(3)] + [f"c{n}{i}" for n in "lr" for i in range(3)]); say("jacket", len(parts["jacket"]["P"]))

# ---------- shemagh, cord and fringe ----------
CLOTH = 1.24   # metres of cloth in the picture
def turned(name, L, LN, G, uv, thick, deep, mat, on, Q, N, quv):
    """A thin inner side along every open edge of a net. on, Q, N, quv: the finer cloth from which the net was made."""
    rim, edges = T.rim_of(G, len(L)); ids = np.unique(edges); new = np.full(len(L), -1); new[ids] = np.arange(len(ids)); inward = np.zeros_like(L); tri = {(f[i], f[(i + 1) % 3]) for f in G for i in range(3)}; k = len(ids); RF = []; by = {}
    for n, f in enumerate(G):
        for i in range(3): by[tuple(sorted((f[i], f[(i + 1) % 3])))] = n
    for a, b in edges: w = L[G[by[(min(a, b), max(a, b))]]].mean(0) - (L[a] + L[b]) / 2; e = unit(L[b] - L[a]); w -= e * (w @ e); inward[a] += unit(w); inward[b] += unit(w)
    inward = unit(inward[ids]); E, EN = L[ids], LN[ids]; I, IN, IU = on.mix(E + inward * deep, Q, N, quv, k=4, soft=.0005); R = np.concatenate([E, E - EN * thick * .5 - inward * thick * .3, E - EN * thick + inward * thick * .3, I - unit(IN) * thick])
    for a, b in edges:
        if (b, a) in tri: a, b = b, a
        for r in range(3): RF.append((new[b] + r * k, new[a] + r * k, new[a] + (r + 1) * k, new[b] + (r + 1) * k))
    put(name, R, RF, np.concatenate([uv[ids]] * 3 + [IU]), mat, None, np.repeat(V(1, .95, .85, .75), k)[:, None])
def lighter(P, F, ratio):
    o = T.thing("fine", P, F); mod = o.modifiers.new("less", "DECIMATE"); mod.ratio = ratio; mod.use_collapse_triangulate = True; e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); L = np.empty(len(e.data.vertices) * 3, np.float32); e.data.vertices.foreach_get("co", L); G = np.array([list(p.vertices) for p in e.data.polygons if len(p.vertices) == 3]); bpy.data.objects.remove(o); return L.reshape(-1, 3).astype(float), G
def shemagh(turns=4, mat="shemagh"):
    d = T.load("shemagh"); F = [list(dict.fromkeys(f.tolist())) for f in d["F"]]; Q = T.calm(d["P"], F, turns); F3 = tris(F); N = normals(Q, F3); A = d["flat"].astype(float); q = math.sqrt(.5); H_ = T.HALF; uv = np.c_[H_ - A[:, 0] - A[:, 1], H_ + A[:, 0] - A[:, 1]] * q / CLOTH; on = Near(Q)
    L, G = lighter(Q, F, .42); LN, LU, LA = on.mix(L, N, uv, A, k=3, soft=.0004); LN = unit(LN); put("scarf", L, G, LU, mat, LN); turned("scarf_rim", L, LN, G, LU, .0018, .006, mat, on, Q, N, uv)
    # Fringe along both hems: every thread leaves the cloth in its direction and then hangs.
    flat = Near(np.c_[A, np.zeros(len(A))]); P, FF, U = [], [], []; rng = np.random.default_rng(3); length = H_ / q
    for side in (0, 1):
        for i, s in enumerate(np.arange(.008, length - .004, .0128)):
            a = lambda back: (H_ - s * q - back * q, s * q - back * q) if side == 0 else (-H_ + s * q + back * q, s * q - back * q); e0, e1 = a(.001), a(.022); (p0, p1), (n0, _) = (flat.mix(np.array([[*e0, 0], [*e1, 0]]), Q, N, k=4, soft=.0005)); way = unit(p0 - p1); n0 = unit(n0); x = unit(np.cross(n0, way)); base = len(P); col = .75 + .25 * (rng.integers(26) + .5) / 26; long = rng.uniform(.036, .050); p = p0 - way * .002; w = way
            for r in range(5):
                t = r / 4; rad = .0021 * (1 - .25 * t) * (1.35 if r == 4 else 1); w = unit(w * (1 - .30 * t) + V(rng.normal(0, .10), rng.normal(0, .10), -.55 * t)); y = np.cross(w, x)
                for c in range(3): P.append(p + n0 * .0012 + (x * math.cos(c * TAU / 3) + y * math.sin(c * TAU / 3)) * rad); U.append((col + (c - 1) * .003, .995 - t * .22))
                p = p + w * long / 4
            for r in range(4):
                for c in range(3): FF.append((base + r * 3 + c, base + r * 3 + (c + 1) % 3, base + r * 3 + 3 + (c + 1) % 3, base + r * 3 + 3 + c))
    P = np.array(P); put("fringe", P, FF, U, mat); c = P.reshape(-1, 5, 3, 3).mean(2, keepdims=True); parts["fringe"]["N"] = unit(P.reshape(-1, 5, 3, 3) - c).reshape(-1, 3); join("shemagh", ["scarf", "scarf_rim", "fringe"]); say("shemagh", len(parts["shemagh"]["P"])); return Q
def cord(Q):
    """Two turns of black cord which hold it."""
    line = T.ring_line(72); rings = []; r = .0082
    for up in (0, .0150):
        a = np.arctan2(line[:, 0], -line[:, 1]); z = line[:, 2] + up; out = []
        th = np.arctan2(Q[:, 0], -Q[:, 1]); R = np.hypot(Q[:, 0], Q[:, 1])
        for b, h in zip(a, z): w = np.abs((th - b + math.pi) % TAU - math.pi) < .09; w &= np.abs(Q[:, 2] - h) < .007; out.append(np.percentile(R[w], 80) if w.any() else np.nan)
        out = np.array(out); ok = ~np.isnan(out); out = np.interp(np.arange(72), np.where(ok)[0], out[ok], period=72); k = np.exp(-np.arange(-6, 7) ** 2 / 14.); k /= k.sum(); out = np.convolve(np.r_[out[-6:], out, out[:6]], k, "valid") + r * .62; rings.append(np.stack((out * np.sin(a), -out * np.cos(a), z), 1))
    for i, c in enumerate(rings):
        c = np.r_[c, c[:1]]; d = unit(np.gradient(np.r_[c[-2:-1], c, c[1:2]], axis=0)[1:-1]); u = unit(np.c_[c[:, :2], np.zeros(73)]); v = np.cross(d, u); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; b = np.linspace(0, TAU, 9); P = c[:, None] + (u[:, None] * np.cos(b)[None, :, None] + v[:, None] * np.sin(b)[None, :, None]) * r; n = (P - c[:, None]) / r
        put(f"cord{i}", P.reshape(-1, 3), T.grid(73, 9, False)[:, ::-1], np.stack(np.broadcast_arrays(np.linspace(0, 1, 9)[None], s[:, None] / .03), -1).reshape(-1, 2), "rope", n.reshape(-1, 3), (.052, .056, .074))
    join("agal", ["cord0", "cord1"])

# ---------- walking stick ----------
def cane():
    """A shepherd's stick with a crook. The hand lies on top of the crook, which is the origin; the tip is 92 cm below."""
    a = np.linspace(0, math.pi * 1.08, 15); arc = np.stack((np.zeros(15), -.038 * np.cos(a), -.040 + .040 * np.sin(a)), 1); L = np.concatenate((np.array([(0, 0, -.920), (0, -.004, -.80), (0, -.010, -.62), (0, -.019, -.42), (0, -.028, -.24), (0, -.0365, -.10)]), arc)); at = np.r_[0, np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]; s = np.r_[np.linspace(0, at[5], 26), np.linspace(at[5], at[-1], 22)[1:]]; c = curve(at, L, s); d = unit(np.gradient(c, axis=0)); u = np.tile(V(1, 0, 0), (len(s), 1)); v = np.cross(d, u)
    r = np.interp(s, (0, .02, .5, at[5], at[-1] - .012, at[-1]), (.0088, .0090, .0100, .0118, .0122, .0085)); r = r * (1 + .10 * sum(np.exp(-((s - k) / .012) ** 2) for k in (.16, .37, .55, .73))); b = np.linspace(0, TAU, 11); P = c[:, None] + (u[:, None] * np.cos(b)[None, :, None] + v[:, None] * np.sin(b)[None, :, None]) * r[:, None, None]; P = np.concatenate((np.repeat(c[:1, None], 11, 1), P, np.repeat(c[-1:, None], 11, 1))); ss = np.r_[s[0], s, s[-1]]; f = T.grid(len(ss), 11, False)
    put("cane", P.reshape(-1, 3), f[:, ::-1], np.stack(np.broadcast_arrays(np.linspace(0, 1, 11)[None], ss[:, None] / .25), -1).reshape(-1, 2), "wood", None, np.interp(ss, (0, .03, .05), (.35, .5, 1)).repeat(11)[:, None] * V(1, 1, 1))

def umbrella():
    """A black umbrella on eight ribs. The hand is at the origin, the roof above the head."""
    dark = V(.030, .032, .040); t = np.linspace(0, 1, 9); a = np.linspace(0, TAU, 65); rib = np.abs((a / (TAU / 8)) % 1 - .5) * 2; dip = (1 - rib ** 2)[None] * t[:, None] ** 2; R = .58 * np.sin(t * 1.35) / math.sin(1.35); Z = .72 + .20 * (np.cos(t * 1.35) - math.cos(1.35)) / (1 - math.cos(1.35)); R = R[:, None] * (1 - .085 * dip); P = np.stack((R * np.sin(a), -R * np.cos(a), Z[:, None] - .010 * dip), -1); put("roof", P.reshape(-1, 3), T.grid(9, 65, False), np.stack((R * np.sin(a), -R * np.cos(a)), -1).reshape(-1, 2) / .04, "cotton", None, dark)
    def rod(name, L, r, tone, n=7): L = np.asarray(L, float); d = unit(np.gradient(L, axis=0)); u = unit(np.cross(d, V(.3, 1, .1))); v = np.cross(d, u); b = np.linspace(0, TAU, n); P = L[:, None] + (u[:, None] * np.cos(b)[None, :, None] + v[:, None] * np.sin(b)[None, :, None]) * np.broadcast_to(r, len(L))[:, None, None]; put(name, P.reshape(-1, 3), T.grid(len(L), n, False), np.tile((.5, .5), (len(L) * n, 1)), "cotton", None, tone); return name
    names = ["roof"] + [rod(f"rib{k}", np.stack(((R[:, 0] * .985) * math.sin(k * TAU / 8), -(R[:, 0] * .985) * math.cos(k * TAU / 8), Z - .005), 1), .0022, (.25, .25, .27), 5) for k in range(8)] + [rod("shaft", [(0, 0, z) for z in (-.06, .2, .5, .8, .955)], V(.006, .006, .006, .006, .003), (.22, .22, .24)), rod("grip", [(0, .030 * (1 - math.cos(q)), -.10 - .030 * math.sin(q)) if q > 0 else (0, 0, -.10 - q * .05) for q in np.linspace(-2.6, 3.3, 20)], .0105, (.20, .10, .045), 9)]; join("umbrella", names)

# ---------- feet ----------
def shoes():
    for k, n in ((1, "l"), (-1, "r")):
        y = V(.078, .070, .050, .015, -.020, -.055, -.090, -.125, -.155, -.180, -.198, -.206); w = V(.018, .030, .036, .036, .035, .040, .046, .048, .045, .037, .024, .008); h = V(.066, .080, .090, .096, .098, .086, .068, .056, .048, .042, .034, .022); mid = V(.105, .105, .106, .107, .109, .112, .115, .117, .118, .117, .115, .113); a = np.linspace(-.18, math.pi + .18, 15); rows = []
        for i in range(12): c, s = np.cos(a), np.sin(a); rows.append(np.stack((k * (mid[i] + np.sign(c) * np.abs(c) ** .78 * w[i]), np.full(15, y[i]), np.where(s > 0, .020 + np.abs(s) ** .72 * (h[i] - .020), .020 + s * .02)), 1))
        P = np.array(rows).reshape(-1, 3); f = T.grid(12, 15, False); put("upper" + n, P, f if k < 0 else f[:, ::-1], np.stack((np.tile(np.linspace(-.09, .09, 15), 12), P[:, 1]), 1) / .05, "leather", None, (.190, .105, .062))
        # Sole and heel.
        prof = [(1.0, .022), (1.10, .021), (1.12, .012), (1.09, .0015), (0, .0015)]; t = np.linspace(0, TAU, 29); ys = np.interp(np.cos(t), (-1, 1), (-.212, .084)); ws = np.interp(ys, y[::-1], w[::-1]) + .003; ms = np.interp(ys, y[::-1], mid[::-1]); S = np.array([(k * (m + math.copysign(1, math.sin(q)) * wd * f_ * min(1, abs(math.sin(q)) * 2.2)), -.064 + (yy + .064) * (f_ if f_ < 1 else 1 + (f_ - 1) * .3), z) for f_, z in prof for q, yy, wd, m in zip(t, ys, ws, ms)]); f = T.grid(5, 29, False); put("sole" + n, S, f if k > 0 else f[:, ::-1], S[:, 1:] / .05, "leather", None, (.070, .052, .042))
        # White trousers, seen when he rides.
        z = np.linspace(.860, .070, 24); b = np.linspace(0, TAU, 17); rng = np.random.default_rng(11 + k); r = np.interp(z, (.07, .12, .30, .54, .70, .86), (.043, .052, .060, .067, .065, .064)); cx, cy = np.interp(z, (.085, .485, .860), (.108, .102, .092)), np.interp(z, (.085, .485, .860), (.025, -.010, .002)); wave = .65 * np.array([[.004 * math.sin(3 * q + v * 11) + .004 * math.sin(5 * q - v * 17 + 1) + .003 * math.sin(v * 60 + 2 * q) * (v < .22) for q in b] for v in z]); P = np.stack((k * (cx[:, None] + (r[:, None] + wave) * np.sin(b)), cy[:, None] - (r[:, None] + wave) * np.cos(b), np.repeat(z[:, None], 17, 1)), -1).reshape(-1, 3); f = T.grid(24, 17, False); put("leg" + n, P, f if k > 0 else f[:, ::-1], np.stack((np.tile(b * .06, 24), np.repeat(z, 17)), 1) / .04, "cotton", None, (1.05, 1.04, 1.02))
    join("shoes", ["upperl", "solel", "upperr", "soler"]); join("trousers", ["legl", "legr"])

# ---------- face, hands and hair ----------
SHAPES = ("jaw", "lift", "drop", "wide", "pout", "tongue", "blink", "smile", "brows", "squint")
def skin():
    """Comes ready from Art/jiddo_skin.py."""
    z = np.load(os.path.join(ROOT, f"Logs/{H.WHO}/skin.npz")); put("skin", z["P"], z["T"], z["uv"].reshape(-1, 2), "skin", z["N"], None, True); q = parts["skin"]; q["kind"], q["loc"] = z["kind"], z["loc"]; q["S"] = {k: z["S_" + k] for k in SHAPES}; put("hair", z["hair_P"], z["hair_T"], z["hair_uv"], "hair", z["hair_N"]); parts["hair"]["S"] = {k: z["hairS_" + k] for k in SHAPES}
def hand_shares(L, s):
    """Fingers bend at two joints; ring and little finger go with the middle one. L: places in the space of the hand (Art/jiddo_hands.py)."""
    W = np.zeros((len(L), len(BONES))); near, way = [], []; chains = [("index", HANDS.FINGERS[0]), ("middle", HANDS.FINGERS[1]), ("middle", HANDS.FINGERS[2]), ("middle", HANDS.FINGERS[3]), ("thumb", HANDS.THUMB[1:])]
    for _, F in chains:
        best, at, n = np.full(len(L), 9.), np.zeros(len(L)), 0.
        for j, (a, b) in enumerate(zip(F[:-1], F[1:])): e = b - a; l = np.linalg.norm(e); t = np.clip((L - a) @ e / l ** 2, -9 if j == 0 else 0, 9 if j == len(F) - 2 else 1); d = np.linalg.norm(L - a - t[:, None] * e, axis=1); d = np.where((j == 0) & (t < 0), np.linalg.norm(L - a, axis=1) * .5 + d * .5, d); hit = d < best; best = np.where(hit, d, best); at = np.where(hit, n + t * l, at); n += l
        near.append(best); way.append(at)
    A = 1 / (np.array(near) + .002) ** 5; A /= A.sum(0)
    for (name, F), a, t in zip(chains, A, way): l = np.linalg.norm(F[1] - F[0]); one, two = step(t, -.016 if name == "thumb" else -.010, .012), step(t, l - .009, l + .009); W[:, NUM[f"{name}{s}1"]] += a * one * (1 - two); W[:, NUM[f"{name}{s}2"]] += a * one * two
    rest = 1 - W.sum(1); fore = 1 - step(L[:, 2], -.042, .004); W[:, NUM["hand" + s]] = rest * (1 - fore); W[:, NUM["fore" + s]] = rest * fore; return W
def skin_shares(q):
    P, kind = q["P"], np.round(q["kind"]); x, y, z = P.T; h = step(z + .35 * np.clip(-y - .045, 0, .06), 1.452, 1.502); W = np.zeros((len(P), len(BONES))); W[:, NUM["head"]] = h; W[:, NUM["neck"]] = (1 - h) * step(z, 1.440, 1.458); W[:, NUM["chest"]] = (1 - h) * (1 - step(z, 1.440, 1.458))
    for s, on in (("L", x > 0), ("R", x <= 0)): e, f = on & (kind == 4), on & (kind == 5); W[e] = 0; W[e, NUM["eye" + s]] = 1; W[f] = hand_shares(q["loc"][f], s)
    return W

# ---------- who carries what ----------
def step(v, a, b): t = np.clip((np.asarray(v, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def body_shares(P, skirt=True):
    """Trunk by height; below the belt the cloth hangs on the twelve strips of the robe (Assets/Scripts/HumanRobe.cs)."""
    W = np.zeros((len(P), len(BONES)))
    for i, b in enumerate(("hips", "belly", "ribs", "chest")): W[:, NUM[b]] = np.interp(P[:, 2], (.960, 1.070, 1.200, 1.335), np.eye(4)[i])
    if not skirt: return W
    a = (np.arctan2(P[:, 0], -P[:, 1]) % TAU) / (TAU / 12); i = np.floor(a).astype(int); f = a - i; down = 1 - step(P[:, 2], .80, .955); knee = 1 - step(P[:, 2], .40, .60); W *= (1 - down)[:, None]; r = np.arange(len(P))
    for k, w in ((i % 12, 1 - f), ((i + 1) % 12, f)):
        for part, h in (("a", 1 - knee), ("b", knee)): np.add.at(W, (r, np.array([NUM[f"hem{j}{part}"] for j in range(12)])[k]), w * h * down)
    return W
def softer(W, F, on, turns):
    """Shares run softly from place to place, so that no fold tears open."""
    F = np.asarray(F); e = np.concatenate([F[:, [i, (i + 1) % F.shape[1]]] for i in range(F.shape[1])]); e = np.unique(np.sort(e, 1), axis=0); e = np.concatenate((e, e[:, ::-1])); n = np.bincount(e[:, 0], minlength=len(W))[:, None]
    for _ in range(turns): A = np.zeros_like(W); np.add.at(A, e[:, 0], W[e[:, 1]]); W = W + (A / np.maximum(n, 1) - W) * (.6 * on)[:, None]
    return W
def sleeve_shares(P, W, sleeve):
    """The arms take the sleeves along; the armpit is shared."""
    t, d, _ = T.arm_way(P); elbow = np.linalg.norm(H.J["foreL"] - V(.150, .021, 1.385)); A = np.where(sleeve, step(t, -.02, .085), (1 - step(d, .080, .120)) * step(t, -.02, .085) * (1 - step(t, .04, .11))); E = step(t, elbow - .05, elbow + .05); W = W * (1 - A)[:, None]; free = 1 - np.clip((t - .06) / .17, 0, 1)
    for s, on in (("L", P[:, 0] > 0), ("R", P[:, 0] <= 0)): W[:, NUM["cap" + s]] += A * free * on; W[:, NUM["arm" + s]] += A * (1 - E) * (1 - free) * on; W[:, NUM["fore" + s]] += A * E * on
    return W
def scarf_shares(P, jacket):
    """The crown goes with the head, the fall over the shoulders with the chest; what lies on a sleeve goes with that arm, and the ends hang free."""
    x, y, z = P.T; W = np.zeros((len(P), len(BONES))); head = step(z, 1.470, 1.610); left = x > 0; near = Near(jacket["P"]); JW, at = near.mix(P, jacket["W"], jacket["P"], k=4, soft=.004); of = [NUM[b + s] for b in ("cap", "arm", "fore") for s in "LR"]; lies = 1 - step(np.linalg.norm(at - P, axis=1), .018, .060); arm = JW[:, of].sum(1) * lies * (1 - head)
    front, behind = 1 - step(y, -.06, .02), step(y, .04, .11) * (1 - step(np.abs(x), .10, .20)); low = (1 - head) * (1 - arm) * np.maximum(front * step(1.350 - z, 0, .20), behind * step(1.335 - z, 0, .16))
    W[:, NUM["head"]] = head; W[:, of] += JW[:, of] * (lies * (1 - head))[:, None]; W[:, NUM["chest"]] = 1 - head - arm - low
    for b, on in (("tailL", (y < .03) & left), ("tailR", (y < .03) & ~left), ("tailB", y >= .03)): W[:, NUM[b]] += low * on
    return W
def leg_shares(P):
    W = np.zeros((len(P), len(BONES)))
    for s, on in (("L", P[:, 0] > 0), ("R", P[:, 0] <= 0)):
        z = P[:, 2]; knee, ankle, toe = 1 - step(z, .435, .535), 1 - step(z, .085, .150), (1 - step(P[:, 1], -.150, -.085)) * (z < .12)
        up = step(z, .78, .90); W[:, NUM["hips"]] += on * up; W[:, NUM["thigh" + s]] = on * (1 - knee) * (1 - up); W[:, NUM["shin" + s]] = on * knee * (1 - ankle); W[:, NUM["foot" + s]] = on * ankle * (1 - toe); W[:, NUM["toe" + s]] = on * ankle * toe
    return W
def bind():
    for n, q in parts.items():
        P = q["P"]
        if "W" in q: continue
        if n == "thobe": W = body_shares(P)
        elif n == "jacket": st = q["start"]; W = sleeve_shares(st, body_shares(P), q["sleeve"]); t, d, _ = T.arm_way(st); W = softer(W, tris(q["F"]), (t < .20) & (d < .16) & (st[:, 2] > 1.10), 14)
        elif n == "shemagh": W = scarf_shares(P, parts["jacket"]); W = softer(W, tris(q["F"]), np.ones(len(P)) > 0, 16)
        elif n == "agal": W = np.zeros((len(P), len(BONES))); W[:, NUM["head"]] = 1
        elif n in ("shoes", "trousers"): W = leg_shares(P)
        elif n == "skin": W = skin_shares(q)
        elif n == "hair": W = np.zeros((len(P), len(BONES))); W[:, NUM["head"]] = 1
        else: continue
        q["W"] = W
    if "buttons" in parts:   # a button goes with the cloth under it, all of it in one way
        P = parts["buttons"]["P"]; C = P.reshape(-1, 78, 3).mean(1); k = [min(((np.linalg.norm(parts[n]["P"] - c, axis=1).min(), n) for n in ("thobe", "jacket"))) for c in C]; parts["buttons"]["W"] = np.repeat(np.array([parts[n]["W"][np.argmin(np.linalg.norm(parts[n]["P"] - c, axis=1))] for (_, n), c in zip(k, C)]), 78, 0)
    for n, q in parts.items(): o = np.argsort(-q["W"], 1)[:, :4]; w = np.take_along_axis(q["W"], o, 1); q["loss"] = float((1 - w.sum(1)).max()); q["order"], q["share"] = o, w / w.sum(1, keepdims=True)
    say("shares, biggest loss:", {n: round(q["loss"], 3) for n, q in parts.items()})
def tuck(name="jacket"):
    """The jacket lies a little deeper where the scarf covers it, so that it never comes through when an arm moves."""
    s, j = parts["shemagh"], parts[name]; F = tris(s["F"]); N = normals(s["P"], F); e = np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1); u, c = np.unique(e, axis=0, return_counts=True); rim = s["P"][np.unique(u[c == 1])]
    near = Near(s["P"]); at, n = near.mix(j["P"], s["P"], N, k=4, soft=.004); far = Near(rim).mix(j["P"], rim, k=1)[0]; gap = at - j["P"]; d = np.linalg.norm(gap, axis=1); n = unit(n); out = unit(j["P"] * (1, 1, 0) - (0, .02, 0)) + (0, 0, .6); n = n * np.sign((n * out).sum(1))[:, None]
    deep = .018 * step(np.abs(j["P"][:, 0]), .115, .155) * step(np.linalg.norm(far - j["P"], axis=1), .012, .055) * (1 - step(d, .035, .075)); j["P"] = j["P"] - n * deep[:, None]; say("jacket tucked under the scarf at", int((deep > .001).sum()), "places")
def rig(path): open(path, "w", newline="\n").write("".join(f"{n} {up} {-at[0] + 0.:.4f} {at[2]:.4f} {-at[1] + 0.:.4f}\n" for n, up, at in BONES))
TURN = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float)     # from the game's axes to these
def recorded(mode, frame):
    """Where the bones were at one moment of a recorded movement (Logs/walk/human.sh): turning and place of every bone."""
    v = np.array(open(os.path.join(ROOT, f"Logs/walk/h_{mode}.txt")).read().splitlines()[frame].split(), float); n = len(BONES); B = v[:n * 7].reshape(-1, 7); at = B[:, :3] @ TURN.T
    x, y, z, w = B[:, 3:].T; M = np.stack((1 - 2 * (y * y + z * z), 2 * (x * y - w * z), 2 * (x * z + w * y), 2 * (x * y + w * z), 1 - 2 * (x * x + z * z), 2 * (y * z - w * x), 2 * (x * z - w * y), 2 * (y * z + w * x), 1 - 2 * (x * x + y * y)), 1).reshape(-1, 3, 3); return TURN @ M @ TURN.T, at
def posed(q, R, at, shape=None):
    """A piece as the game bends it."""
    rest = np.array([b[2] for b in BONES]); P = q["P"] if shape is None else q["P"] + shape; o, w = q["order"], q["share"]; N = q["N"] if q["N"] is not None else normals(q["P"], tris(q["F"]))
    return np.einsum("nk,nkij,nkj->ni", w, R[o], P[:, None] - rest[o]) + np.einsum("nk,nki->ni", w, at[o]), unit(np.einsum("nk,nkij,nj->ni", w, R[o], N))

# ---------- shadow in the folds ----------
def shadows():
    """How much of the sky each place sees, kept in the colour of the corners."""
    real.gpu(); sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 64; w = sc.world or bpy.data.worlds.new("w"); sc.world = w; w.light_settings.distance = .30; bp, bf = H.body(.010, head="skin" not in parts).skin(); bf = bf[np.abs(bp[bf].mean(1)[:, 0]) < .400]; T.thing("dummy", bp, bf); obs = {}
    for n, q in parts.items():
        o = T.thing(n, q["P"], q["F"]); o.data.materials.append(bpy.data.materials.new(n)); ca = o.data.color_attributes.new("AO", "FLOAT_COLOR", "POINT"); o.data.color_attributes.active_color = ca; obs[n] = o
        for f in o.data.polygons: f.use_smooth = True
    for n, o in obs.items():
        if "hair" in obs: obs["hair"].hide_render = n == "skin"      # cards would count as boards
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type="AO", target="VERTEX_COLORS"); c = np.empty(len(o.data.vertices) * 4, np.float32); o.data.color_attributes["AO"].data.foreach_get("color", c); a = np.clip(c.reshape(-1, 4)[:, 0].astype(float), 0, 1); q = parts[n]; a = np.maximum(a, (dict(trousers=.62, hair=.86, skin=.90, shemagh=.84) if H.HER else dict(trousers=.62, hair=.75, skin=.72)).get(n, 0)); q["ao"] = a; q["shade"] = q["shade"] * (.40 + .60 * a[:, None] ** V(.95, 1.02, 1.10))
    T.fresh(); say("shadows")

# ---------- into the game ----------
GROUPS = {"jiddo_robe": ("thobe", "trousers"), "jiddo_jacket": ("jacket",), "jiddo_scarf": ("shemagh",), "jiddo_agal": ("agal",), "jiddo_parts": ("buttons", "shoes"), "jiddo_cane": ("cane",), "jiddo_umbrella": ("umbrella",), "jiddo_skin": ("skin",), "jiddo_hair": ("hair",)}
def export():
    """One file for each cloth. The shares of the bones travel in four more sets of picture places (Assets/Editor/ModelImport.cs)."""
    folder = os.path.join(ROOT, "Assets/Models"); rig(os.path.join(folder, H.WHO + "_rig.txt")); real_srgb = lambda c: np.where(c < .0031308, c * 12.92, 1.055 * np.clip(c, 1e-6, 1) ** (1 / 2.4) - .055)
    for name, names in GROUPS.items():
        T.fresh(); F, n = [], 0
        for k in names: F += [[i + n for i in f] for f in parts[k]["F"]]; n += len(parts[k]["P"])
        all_ = lambda key: np.concatenate([parts[k][key] for k in names]); N = np.concatenate([parts[k]["N"] if parts[k]["N"] is not None else normals(parts[k]["P"], tris(parts[k]["F"])) for k in names]); o = T.thing(name, all_("P"), F); me = o.data; li = np.concatenate(F); me.uv_layers.new(name="UVMap").data.foreach_set("uv", all_("uv").astype(np.float32).ravel())
        if "order" in parts[names[0]]:
            O, W = all_("order"), all_("share")
            for i, v in enumerate((O[:, :2], W[:, :2], O[:, 2:], W[:, 2:])): me.uv_layers.new(name=f"bones{i}").data.foreach_set("uv", v.astype(np.float32)[li].ravel())
        me.uv_layers.active_index = 0; col = me.color_attributes.new("Color", "BYTE_COLOR", "CORNER"); col.data.foreach_set("color_srgb", np.c_[real_srgb(np.clip(all_("shade"), 0, 1))[li], np.ones(len(li))].astype(np.float32).ravel()); me.color_attributes.active_color = col; me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool)); me.normals_split_custom_set_from_vertices(N.tolist())
        if "S" in parts[names[0]]:
            o.shape_key_add(name="Basis")
            for s in SHAPES: o.shape_key_add(name=s).data.foreach_set("co", (all_("P") + parts[names[0]]["S"][s]).astype(np.float32).ravel())
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + ".fbx"), use_selection=True, object_types={"MESH"}, bake_space_transform=True, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", add_leaf_bones=False, colors_type="SRGB")
    T.fresh(); say("written:", ", ".join(GROUPS))

# ---------- pictures ----------
def stuff(kind):
    m = bpy.data.materials.get("look_" + kind)
    if m: return m
    m = bpy.data.materials.new("look_" + kind); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; col = t.nodes.new("ShaderNodeVertexColor"); col.layer_name = "Color"; b.inputs["Roughness"].default_value = .85
    if kind == "hair":
        n = t.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(os.path.join(ROOT, "Logs/hair/hair_color.png")); g = t.nodes.new("ShaderNodeMath"); g.operation = "GREATER_THAN"; g.inputs[1].default_value = .4; t.links.new(n.outputs[1], g.inputs[0]); t.links.new(g.outputs[0], b.inputs["Alpha"]); t.links.new(n.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .5; return m
    if kind == "skin":
        im = {}
        for k in ("color", "normal", "mask"): n = t.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(os.path.join(ROOT, f"Logs/{H.WHO}/{H.WHO}_skin_{k}.jpg")); n.image.colorspace_settings.name = "sRGB" if k == "color" else "Non-Color"; im[k] = n
        sp = t.nodes.new("ShaderNodeSeparateColor"); t.links.new(im["mask"].outputs[0], sp.inputs[0]); mr = t.nodes.new("ShaderNodeMapRange"); mr.inputs[3].default_value = .45; t.links.new(sp.outputs[0], mr.inputs[0]); a = t.nodes.new("ShaderNodeVectorMath"); a.operation = "SCALE"; t.links.new(im["color"].outputs[0], a.inputs[0]); t.links.new(mr.outputs[0], a.inputs["Scale"]); a2 = t.nodes.new("ShaderNodeVectorMath"); a2.operation = "MULTIPLY"; t.links.new(a.outputs[0], a2.inputs[0]); t.links.new(col.outputs[0], a2.inputs[1]); t.links.new(a2.outputs[0], b.inputs["Base Color"]); t.links.new(sp.outputs[1], b.inputs["Roughness"])
        nm = t.nodes.new("ShaderNodeNormalMap"); nm.inputs[0].default_value = 1.25; t.links.new(im["normal"].outputs[0], nm.inputs["Color"]); t.links.new(nm.outputs[0], b.inputs["Normal"]); b.inputs["Subsurface Weight"].default_value = .12; b.inputs["Subsurface Radius"].default_value = (.010, .004, .002); b.inputs["Subsurface Scale"].default_value = .6; return m
    if kind == "plain": t.links.new(col.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .45; return m
    img = lambda s: bpy.data.images.load(os.path.join(ROOT, "Logs/cloth", f"cloth_{kind}_{s}.jpg")); c = t.nodes.new("ShaderNodeTexImage"); c.image = img("color"); mul = t.nodes.new("ShaderNodeVectorMath"); mul.operation = "MULTIPLY"; t.links.new(c.outputs[0], mul.inputs[0]); t.links.new(col.outputs[0], mul.inputs[1]); t.links.new(mul.outputs[0], b.inputs["Base Color"])
    n = t.nodes.new("ShaderNodeTexImage"); n.image = img("normal"); n.image.colorspace_settings.name = "Non-Color"; nm = t.nodes.new("ShaderNodeNormalMap"); t.links.new(n.outputs[0], nm.inputs["Color"]); t.links.new(nm.outputs[0], b.inputs["Normal"])
    try: b.inputs["Sheen Weight"].default_value = .25
    except KeyError: pass
    return m
def stand(pose=None, without=()):
    """All pieces as objects of the scene."""
    out = []
    for n, q in parts.items():
        if n in without or n in ("cane", "umbrella") and pose: continue
        P, N = posed(q, *pose) if pose else (q["P"], q["N"]); o = T.thing(n, P, q["F"]); me = o.data; me.materials.append(stuff(q["mat"])); li = np.concatenate(q["F"]); me.uv_layers.new(name="UVMap").data.foreach_set("uv", q["uv"].astype(np.float32).ravel()); ca = me.color_attributes.new("Color", "FLOAT_COLOR", "CORNER"); ca.data.foreach_set("color", np.c_[q["shade"][li], np.ones(len(li))].astype(np.float32).ravel())
        for f in me.polygons: f.use_smooth = True
        if N is not None: me.normals_split_custom_set_from_vertices(np.asarray(N, float).tolist())
        out.append(o)
    return out
def dummy(pose=None):
    """The tailor's dummy inside."""
    B = H.body(.006); B.d += .006; P, F = B.skin()
    if pose:
        W = sleeve_shares(P, body_shares(P, False), P[:, 0] ** 2 > .02); low = P[:, 2] < .86; W[low] = leg_shares(P)[low]; W[P[:, 2] > 1.50] = np.eye(len(BONES))[NUM["head"]]; hand = np.abs(P[:, 0]) > .405; W[hand] = 0; W[hand & (P[:, 0] > 0), NUM["handL"]] = 1; W[hand & (P[:, 0] < 0), NUM["handR"]] = 1; o = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, o, 1); P = posed(dict(P=P, F=F, N=P, order=o, share=w / w.sum(1, keepdims=True)), *pose)[0]
    q = B.skin()[0]; seen = (q[:, 2] > 1.47) | (np.abs(q[:, 0]) > .39); F = [f for f in F if seen[list(f)].all()]
    o = T.thing("man", P, F); m = bpy.data.materials.new("man"); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.46, .43, .38, 1); o.data.materials.append(m); [setattr(f, "use_smooth", True) for f in o.data.polygons]
def donkey():
    """The donkey of the game, standing."""
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, "Assets/Models/donkey_body.fbx")); o = next(x for x in bpy.data.objects if x not in old); m = bpy.data.materials.new("donkey"); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = .8; c = t.nodes.new("ShaderNodeTexImage"); c.image = bpy.data.images.load(os.path.join(ROOT, "Assets/Textures/donkey_color.jpg")); t.links.new(c.outputs[0], b.inputs["Base Color"]); o.data.materials.clear(); o.data.materials.append(m); return o
def look(tag, views, pose=None, beast=False, man=True, sun=(46, 205), without=()):
    stand(pose, without)
    if man and "skin" not in parts: dummy(pose)
    if beast: donkey()
    fl = T.thing("floor", [(-6, -6, 0), (6, -6, 0), (6, 6, 0), (-6, 6, 0)], [(0, 1, 2, 3)]); g = bpy.data.materials.new("ground"); g.use_nodes = True; g.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.20, .17, .11, 1); fl.data.materials.append(g)
    for i, (eye, to, lens, size) in enumerate(views): real.photo(os.path.join(ROOT, f"Logs/{H.WHO}/{tag}_{i}.jpg"), eye, to, lens, size, 40, sun=sun, f=8, exposure=.35)
    T.fresh()
if __name__ == "__main__":
    if "rig" in DO: rig(os.path.join(ROOT, "Logs/walk/human.txt")); sys.exit()
    thobe(); jacket(); cord(shemagh()); shoes(); skin() if os.path.exists(os.path.join(ROOT, f"Logs/{H.WHO}/skin.npz")) else None; bind(); tuck(); shadows(); cane(); umbrella(); say("triangles:", {n: sum(len(f) - 2 for f in q["F"]) for n, q in parts.items()}, "together", sum(sum(len(f) - 2 for f in q["F"]) for q in parts.values()))
    if "export" in DO: export()
    if "portrait" in DO:       # for the talk window: he smiles (Art/jiddo_portrait.py puts him into the ring)
        for n in ("skin", "hair"): q = parts[n]; q["P"] = q["P"] + .55 * q["S"]["smile"] + .45 * q["S"]["squint"] + .15 * q["S"]["brows"]
        stand(None, ()); bpy.context.scene.render.film_transparent = True; real.photo(os.path.join(ROOT, f"Logs/{H.WHO}/portrait.png"), (-.42, -2.3, 1.60), (0, 0, 1.560), 185, (1024, 1024), 128, sun=(38, 322), f=16, exposure=1.0); T.fresh(); sys.exit()
    if "face" in DO: look("dressed", [((-.55, -1.75, 1.66), (0, 0, 1.52), 105, (760, 1150)), ((-.05, -1.9, 1.62), (0, 0, 1.56), 135, (760, 1150)), ((.75, -1.6, 1.60), (0, 0, 1.52), 105, (760, 1150))], sun=(38, 322))
    if "look" in DO: look("dressed", [((-1.3, -4.2, 1.35), (0, 0, .88), 62, (760, 1150)), ((-.55, -1.75, 1.60), (0, 0, 1.38), 60, (900, 900)), ((3.4, 2.6, 1.5), (0, 0, .88), 62, (760, 1150))])
    if "rides" in DO: look("dressed", [((-3.6, -4.0, 1.9), (0, -.1, 1.15), 70, (900, 1150)), ((-4.8, .3, 1.7), (0, 0, 1.15), 70, (900, 1150)), ((1.2, -4.9, 1.9), (0, 0, 1.15), 70, (900, 1150))], recorded("mount", 255), True)
    if "arms" in DO: look("dressed", [((-3.6, -4.0, 1.9), (0, -.1, 1.35), 110, (900, 1150)), ((-4.8, .3, 1.7), (0, 0, 1.35), 110, (900, 1150)), ((1.2, -4.9, 1.9), (0, 0, 1.35), 110, (900, 1150))], recorded("mount", 255), False, False, without=("shemagh", "agal"))
    shown = [w for w in DO if ":" in w]   # any recorded moments, each with the side from which it is seen: walk:200:front mount:120:side wave:90:back
    for i, w in enumerate(shown):
        mode, frame, side = (w + ":front").split(":")[:3]; pose = recorded(mode, int(frame)); mid = pose[1][NUM["hips"]] * (1, 1, 0) + (0, 0, 1.05 if mode in ("mount", "ride", "off") else .90); eye = dict(front=(-3.0, -3.2, .75), side=(-4.3, .2, .45), back=(2.6, 3.4, .75), left=(3.0, -3.2, .75), far=(4.3, -.6, .6))[side]
        look("still", [(tuple(mid + eye), tuple(mid), 50 if mid[2] > 1 else 58, (760, 1150))], pose, mode in ("mount", "off")); os.replace(os.path.join(ROOT, f"Logs/{H.WHO}/still_0.jpg"), os.path.join(ROOT, f"Logs/{H.WHO}/dressed_{i}.jpg"))
