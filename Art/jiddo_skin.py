"""Grandpa's face, beard and hands for the game, made from the clay of jiddo_head.py: thinned out, the mouth parted, unwrapped and painted texel by texel.
Every shape of the face (speaking, blinking, smiling) is a soft field in space, so skin, beard, brows and lips move together.
Run: blender -b --factory-startup -P Art/jiddo_skin.py -- [size of the picture] [shape:amount ...]
Writes the pictures jiddo_skin_* and Logs/jiddo/skin.npz, which build_real_jiddo.py puts on the man."""
import bpy, numpy as np, sys, os, math, time
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, ".."); sys.path.insert(0, HERE)
import jiddo_head as H, jiddo_hands as HANDS, paint, real
from paint import noise, fbm, step, mix, rgb
from sculpt import curve, unit
from donkey_mouth import edges, split, tube
from human_form import WHO, HER
DO = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; T0 = time.time(); SIZE = next((int(a) for a in DO if a.isdigit()), 1024); TAU = 2 * math.pi
def say(*a): print(f"[{time.time() - T0:5.1f}]", *a, flush=True)
V = H.V; UP = V(0, 0, 1); soft = lambda v, a, b: (lambda q: q * q * (3 - 2 * q))(np.clip((np.asarray(v, float) - a) / (b - a), 0, 1))
EYE, BALL, LID = H.EYE, H.BALL, H.LID; rng = np.random.default_rng(3)
bpy.ops.wm.read_factory_settings(use_empty=True)

# ---------- from the clay to a net a game can carry ----------
def fast(name, P, Q):
    me = bpy.data.meshes.new(name); Q = np.asarray(Q); n = Q.shape[1]; me.vertices.add(len(P)); me.vertices.foreach_set("co", np.asarray(P, np.float32).ravel()); me.loops.add(len(Q) * n); me.loops.foreach_set("vertex_index", Q.ravel().astype(np.int32)); me.polygons.add(len(Q)); me.polygons.foreach_set("loop_start", np.arange(0, len(Q) * n, n, dtype=np.int32)); me.update(calc_edges=True)
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o
def only(o): bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
def net(o): me = o.data; P = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", P); T = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", T); return P.reshape(-1, 3).astype(float), T.reshape(-1, 3)
def tidy(P, T, *more): u, i = np.unique(T, return_inverse=True); return (P[u], i.reshape(-1, 3), *[m[u] for m in more])
def thin(P, Q, n, care, force):
    """Fewer triangles; care 0..1 says where they have to stay small."""
    o = fast("thin", P, Q); g = o.vertex_groups.new(name="w"); k = np.round((1 - care) * 40).astype(int)
    for i in np.unique(k): g.add(np.nonzero(k == i)[0].tolist(), i / 40, "REPLACE")
    only(o); m = o.modifiers.new("d", "DECIMATE"); m.ratio = n / (2 * len(Q)); m.vertex_group = "w"; m.vertex_group_factor = force; bpy.ops.object.modifier_apply(modifier="d"); m = o.modifiers.new("t", "TRIANGULATE"); bpy.ops.object.modifier_apply(modifier="t"); r = net(o); bpy.data.objects.remove(o); return r
def even(P, T, C, some, rounds, k=.5):
    for _ in range(rounds):
        E = edges(T)[0]; E = np.concatenate((E, E[:, ::-1])); m = np.zeros_like(P); np.add.at(m, E[:, 0], P[E[:, 1]]); m /= np.maximum(np.bincount(E[:, 0], minlength=len(P)), 1)[:, None]; P[some] = C.onto(P[some] * (1 - k) + m[some] * k, 0, 3)[0]
    return P
def rim_of(T): key, of = edges(T); once = np.bincount(of.ravel(), minlength=len(key)) == 1; return np.unique(key[once])
def refine(P, T, C, size, rounds=7):
    """Breaks edges that are longer than they may be at their place."""
    for _ in range(rounds):
        key, of = edges(T); a, b = P[key[:, 0]], P[key[:, 1]]; long = np.linalg.norm(a - b, axis=1) > size((a + b) / 2)
        if not long.any(): break
        n = len(P); P, T = split(P, T, long, (a + b) / 2, key, of); P[n:] = C.onto(P[n:], 0, 3)[0]
    return P, T
def part(P, T, line, ok):
    """Opens the skin along line(P) = 0. Returns places, triangles, which lip a point of the rim belongs to (1 upper, -1 lower) and the rim as pairs of points from the left corner to the right one."""
    g = line(P); was = g.copy(); key, of = edges(T); long = np.linalg.norm(P[key[:, 0]] - P[key[:, 1]], axis=1); near = np.full(len(P), 9.); np.minimum.at(near, key[:, 0], long); np.minimum.at(near, key[:, 1], long)
    on = (np.abs(g) < .20 * near) & ok(P); P = P.copy(); P[on] -= np.outer(g[on], UP); g[on] = 0
    a, b = key.T; cross = g[a] * g[b] < 0; f = np.where(cross, g[a] / np.where(cross, g[a] - g[b], 1), 0); at = P[a] + (P[b] - P[a]) * f[:, None]; mark = cross & ok(at)
    n = len(P); P, T = split(P, T, mark, at, key, of); on = np.r_[on, np.ones(len(P) - n, bool)]; g = np.r_[g, np.zeros(len(P) - n)]; was = np.r_[was, np.zeros(len(P) - n)]
    key, _ = edges(T); rim = key[on[key].all(1)]; to = {}
    for a, b in rim.tolist(): to.setdefault(a, []).append(b); to.setdefault(b, []).append(a)
    first, end = max(to, key=lambda v: P[v, 0]), min(to, key=lambda v: P[v, 0]); back = {first: None}; todo = [first]     # the shortest way from corner to corner
    for v in todo:
        for w in to[v]:
            if w not in back: back[w] = v; todo.append(w)
    assert end in back, "the rim is torn"
    row = [end]
    while back[row[-1]] is not None: row.append(back[row[-1]])
    row = row[::-1]; aside = np.ones(len(P), bool); aside[row] = False; aside &= on; on[aside] = False; K = edges(T)[0]
    for v in np.nonzero(aside)[0]:       # points beside the way belong to the side of their neighbours
        q = np.r_[K[K[:, 0] == v, 1], K[K[:, 1] == v, 0]]; q = q[~on[q] & ~aside[q]]; h = .0005 if g[q].sum() > 0 else -.0005; P[v] += UP * (h - g[v]); g[v] = h
    say("rim", len(row), "aside", int(aside.sum()))
    low = {v: len(P) + i for i, v in enumerate(row[1:-1])}; P = np.vstack((P, P[row[1:-1]])); side = np.zeros(len(P)); side[row[1:-1]] = 1; side[len(P) - len(low):] = -1; T = T.copy(); touch = np.isin(T, row[1:-1]).any(1); on = np.r_[on, np.ones(len(low), bool)]
    for i in np.nonzero(touch)[0]:
        free = [g[v] for v in T[i] if not on[v]]; assert free, "a triangle lies flat on the rim"
        if sum(free) < 0: T[i] = [low.get(v, v) for v in T[i]]
    return P, T, side, np.array([(v, low.get(v, v)) for v in row])

FINE = .0007 if SIZE >= 2048 else .0008
C = H.clay(FINE); hp, hq = C.skin(); c = hp[hq].mean(1); hq = hq[(c[:, 1] < .016) & (c[:, 2] < 1.686) & (c[:, 2] > 1.4465)]; u, i = np.unique(hq, return_inverse=True); hp, hq = hp[u], i.reshape(-1, 4)
def to_eye(P): return np.linalg.norm(np.c_[np.abs(P[:, 0]), P[:, 1:]] - EYE, axis=1)
def to_lips(P): return np.linalg.norm(np.c_[np.maximum(np.abs(P[:, 0]) - .024, 0), P[:, 1] + .095, P[:, 2] - 1.531] * (1, .6, 1), axis=1)
care = np.maximum(.93 * np.exp(-(to_eye(hp) / .021) ** 4), .80 * np.exp(-(to_lips(hp) / .012) ** 2)); care = np.maximum(care, .6 * np.exp(-(np.linalg.norm((hp - (0, -.106, 1.560)) * (1, 1, .8), axis=1) / .024) ** 4))
P, T = thin(hp, hq, 9800, care, 2.2); say("thinned", len(hq) * 2, "to", len(T))
FOLD = V((.0262, -.0925, 1.5640), (.0302, -.0900, 1.5555), (.0352, -.0840, 1.5430), (.0378, -.0780, 1.5310), (.0378, -.0735, 1.5180))
def to_fold(P): return np.min([np.linalg.norm(np.c_[np.abs(P[:, 0]), P[:, 1:]] - f, axis=1) for f in curve(np.linspace(0, 1, 5), FOLD, np.linspace(0, 1, 15))], axis=0)
P, T = refine(P, T, C, lambda q: np.minimum(np.interp(to_fold(q), (.004, .010, .020), (.0034, .0050, .0075)), np.minimum(np.interp(to_eye(q), (.013, .018, .026, .040), (.0019, .0030, .0050, .0075)), np.interp(to_lips(q), (.002, .010, .024), (.0026, .0040, .0075)))) + .012 * soft(q[:, 1], -.055, -.02))
far = np.nonzero((to_eye(P) > .0185) & ~np.isin(np.arange(len(P)), rim_of(T)))[0]; P = even(P, T, C, far, 3)
for _ in range(3):   # smooths out the few places where thinning folded the skin over
    fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); bad = np.unique(T[(unit(fn) * unit(C.slope(P[T].mean(1)))).sum(1) < .25])
    if len(bad): P = even(P, T, C, bad, 1)
hole = to_eye(P[T].mean(1)) < .01205; T = T[~hole]; P, T = tidy(P, T)
P, T, lip, rim = part(P, T, lambda P: P[:, 2] - H.mouth(np.minimum(np.abs(P[:, 0]), .0268)), lambda P: (np.abs(P[:, 0]) < .0262) & (P[:, 1] < -.080)); say("face", len(T), "triangles, lips", len(rim), "points long")
N = unit(C.slope(P, .0014))

# ---------- how the face moves ----------
HINGE = V(0, .003, 1.567)     # the joint of the jaw, in front of the ears
NAMES = ("jaw", "lift", "drop", "wide", "pout", "tongue", "blink", "smile", "brows", "squint")
def jaw_share(P, lip=0.):
    """1 where the skin goes along with the lower jaw. Between the lips it changes at once, round the corners softly."""
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; g = z - H.mouth(np.minimum(x, .0268)); c = soft(x, .010, .0268) ** 1.5; above = np.where(lip > 0, True, np.where(lip < 0, False, g > 0))
    slit = np.where(above, .47 * c * (1 - soft(g, 0, .018)), 1 - .53 * c * (1 - soft(-g, 0, .016))); cheek = 1 - soft(g, -.021, .021); w = slit + (cheek - slit) * soft(x, .0240, .0315)
    w = w * soft(-y, .000, .055); return w * (1 - (1 - soft(-y, .034, .074)) * soft(1.504 - z, 0, .022))
def turn(P, w, a): y, z = P[:, 1] - HINGE[1], P[:, 2] - HINGE[2]; c, s = math.cos(a), math.sin(a); return np.c_[np.zeros(len(P)), (c * y - s * z - y) * w, (c * z + s * y - z) * w]
def lids(P, down, up):
    """Turns the lids over the eyeball: down is how far the upper one comes, up how far the lower one, both of the opening."""
    x = np.abs(P[:, 0]); q = np.c_[x, P[:, 1:]] - EYE; far = np.linalg.norm(q, axis=1); rho = np.hypot(q[:, 1], q[:, 2]); th = np.arctan2(q[:, 2], -q[:, 1]); t = (x - H.INNER[0]) / (H.OUTER[0] - H.INNER[0]); e = np.clip(t, .004, .996); ex = H.INNER[0] + e * (H.OUTER[0] - H.INNER[0]); r = .0131
    ang = lambda h: np.arcsin(np.clip((h - EYE[2]) / np.sqrt(np.maximum(r * r - (ex - EYE[0]) ** 2, .0066 ** 2)), -1, 1)); a, b = ang(H.upper(ex)), ang(H.lower(ex)); ends = soft(t, -.03, .12) * soft(1.03 - t, 0, .15) * (1 - soft(far, .0170, .0225)) * (1 - soft(rho, .0156, .0192)) * (q[:, 1] < .004); high = th > (a + b) / 2; k = .30 + .70 * soft(t, .02, .32) * soft(.98 - t, 0, .30)
    dt = np.where(high, -down * (a - b) * (1 - soft(th, a + .05, a + .05 + .57 * k)), up * (a - b) * (1 - soft(-th, -b + .05, -b + .05 + .45 * k))) * ends; out = np.c_[np.zeros(len(P)), -rho * np.cos(th + dt) - q[:, 1], rho * np.sin(th + dt) - q[:, 2]]; out[rho < 1e-5] = 0; return out
def shapes(P, lip=0., kind=0., root=None):
    """How every place moves in every shape. root: hairs move with the skin they grow from."""
    R = P if root is None else root; s, x, y, z = np.sign(R[:, 0]), np.abs(R[:, 0]), R[:, 1], R[:, 2]; g = z - H.mouth(np.minimum(x, .0268)); lip = np.broadcast_to(np.asarray(lip, float), (len(P),)); front = soft(-y, .045, .070); above = np.where(lip > 0, 1., np.where(lip < 0, 0., soft(g, -.0003, .0003))); bump = lambda *q: np.exp(-sum(((a - b) / c) ** 2 for a, b, c in q)); v = lambda w, *d: np.stack([np.broadcast_to(k, w.shape) for k in d], 1) * w[:, None]; o = {}
    o["jaw"] = turn(P, jaw_share(R, lip), .175)
    o["lift"] = v(bump((x, 0, .019)) * above * (1 - soft(g, .007, .024)) * front, 0, -.0006, .0042)
    o["drop"] = v(bump((x, 0, .018)) * (1 - above) * (1 - soft(-g, .007, .024)) * front, 0, -.0012, -.0048)
    o["wide"] = v(bump((x, .028, .014), (g, 0, .014)) * front, s * .0060, .0030, .0004)
    o["pout"] = v(bump((x, 0, .034), (g, 0, .013)) * front, -s * .0085 * soft(x, 0, .026), -.0060 * (1 - .5 * soft(x, .012, .028)), 0)
    o["tongue"] = np.zeros_like(P)
    o["blink"] = lids(R, .87, .15) + v(bump((x, EYE[0], .020), (z, 1.6165, .0060)) * front, 0, 0, -.0010)
    o["smile"] = v(bump((x, .029, .013), (g, 0, .013)) * front, s * .0042, .0020, .0052) + v(bump((x, .038, .014), (z, 1.5640, .013)) * front, s * .0010, -.0017, .0032)
    o["brows"] = v(soft(z, 1.6070, 1.6180) * (1 - soft(z, 1.630, 1.662)) * np.exp(-((x - .028) / .030) ** 4) * front, 0, -.0003, .0052)
    o["squint"] = lids(R, .26, .30) + v(bump((x, .041, .014), (z, 1.5800, .010)) * front, 0, -.0008, .0018) + v(bump((x, .030, .024), (z, 1.6190, .0070)) * front, 0, 0, -.0016)
    return o

# ---------- inside of the mouth ----------
def grid(a, b): i = np.arange(a * b).reshape(a, b); q = np.stack((i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]), -1).reshape(-1, 4); return np.concatenate((q[:, [0, 1, 2]], q[:, [0, 2, 3]]))
def facing(P, T, N):
    """Turns the triangles so that they look where N looks."""
    n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); T = T.copy(); f = (n * N[T].mean(1)).sum(1) < 0; T[f] = T[f][:, ::-1]; return T[np.linalg.norm(n, axis=1) > 1e-11]
pieces = [dict(P=P, T=T, N=N, kind=np.zeros(len(P)), loc=np.zeros((len(P), 3)), lip=lip, scale=1., S=shapes(P, lip))]
def add(G, N, kind, loc, tex, scale, lip=0., share=None):
    """A sheet given as rows of places."""
    a, b = G.shape[:2]; P, N = G.reshape(-1, 3), unit(np.asarray(N, float).reshape(-1, 3)); T = facing(P, grid(a, b), N); lip = np.broadcast_to(np.asarray(lip, float), (len(P),)); S = shapes(P, lip)
    if share is not None: S = {k: np.zeros_like(P) for k in NAMES}; S["jaw"] = turn(P, np.broadcast_to(share, (len(P),)), .175)
    pieces.append(dict(P=P, T=T, N=N, kind=np.full(len(P), float(kind)), loc=np.broadcast_to(loc, G.shape).reshape(-1, 3).astype(float), lip=lip, scale=scale, tex=np.broadcast_to(tex, (*G.shape[:2], 2)).reshape(-1, 2).astype(float), S=S)); return pieces[-1]
r = P[rim[:, 0]]; way = np.r_[0, np.cumsum(np.linalg.norm(np.diff(r, axis=0), axis=1))]; e = soft(np.minimum(way, way[-1] - way), 0, .011); inward = unit(np.c_[-r[:, 0] * .8, -.050 - r[:, 1], np.zeros(len(r))]); pick = np.unique(np.r_[np.arange(0, len(r), 2), len(r) - 1])
for k, rows in ((1, ((0, 0), (.0022, .0016), (.0052, .0050), (.0075, .0100), (.0160, .0150), (.0300, .0120), (.0430, .0000))), (-1, ((0, 0), (.0024, -.0014), (.0056, -.0050), (.0080, -.0105), (.0160, -.0160), (.0300, -.0140), (.0430, .0000)))):
    q = np.array(rows); D = np.minimum(q[None, :, 0] * (.35 + .65 * e[:, None]), 1); G = r[:, None] + inward[:, None] * D[..., None] + UP * (q[None, :, 1] * e[:, None])[..., None]; share = np.where(k > 0, 0., 1.) * (1 - soft(q[:, 0], .020, .043)) + .5 * soft(q[:, 0], .020, .043)
    p = add(G, np.gradient(G, axis=1)[..., [0, 1, 2]] * 0 + UP * -k + np.array((0, -.6, 0)), 1, np.stack(np.broadcast_arrays(q[None, :, 0] / .043, way[:, None] / way[-1], float(k)), -1), np.stack(np.broadcast_arrays(way[:, None], np.linalg.norm(q, axis=1)[None]), -1), .5, float(k))
    first = np.arange(len(r)) * len(q); w0 = jaw_share(p["P"], p["lip"]); inner = np.tile(np.arange(len(q)), len(r)); rowshare = jaw_share(np.repeat(r, len(q), 0), p["lip"]); blend = soft(q[inner, 0], .004, .030); deep = .5 + (share[inner] - .5) * np.repeat(e, len(q)); p["S"]["jaw"] = turn(p["P"], rowshare * (1 - blend) + deep * blend, .175)
    for s in NAMES[1:]: p["S"][s] = (shapes(np.repeat(r, len(q), 0), p["lip"])[s] * (1 - soft(q[inner, 0], .003, .012))[:, None])
a = np.linspace(-.026, .026, 53); bow = lambda f: np.stack((a, f + 27 * a * a, a * 0), 1)
for k in (1, -1):   # a row of teeth above and one below
    h = np.array((.0095, .0060, .0025, .0004, 0)) if k > 0 else np.array((.0085, .0055, .0022, .0004, 0)); out = np.array((.0016, .0010, .0004, .0004, -.0016)); gap = np.abs(np.sin(np.pi * a / .0072)) ** .35; b = bow(-.0935 if k > 0 else -.0915); n = unit(np.c_[a * 54, a * 0 - 1, a * 0]); G = b[:, None] + n[:, None] * (out[None] - .0011 * (1 - gap[:, None]))[..., None] + UP * ((1.5280 if k > 0 else 1.5312) + k * h)[None, :, None]
    add(G, np.repeat(n[:, None], 5, 1), 2, np.stack(np.broadcast_arrays(1 - h[None] / h[0], (a / .0072)[:, None], float(k)), -1), np.stack(np.broadcast_arrays(a[:, None], h[None]), -1), .7, share=0. if k > 0 else 1.)
q = np.array((0, .2, .4, .6, .8, .93, 1.)); y = -.045 - .0400 * q; wide, thick = curve((0, .5, .8, .93, 1), (.017, .018, .0145, .0085, .0004), q), curve((0, .5, .93, 1), (.0055, .0050, .0024, .0002), q); g, n, w = tube(np.c_[np.zeros(7), y, 1.5235 - .0020 * q], V(1, 0, 0), UP, wide, thick, 13, 2.2)
p = add(g, n, 3, np.stack(np.broadcast_arrays(q[:, None], np.cos(w)[None], np.sin(w)[None]), -1), np.stack(np.broadcast_arrays(w[None] * .016, q[:, None] * .05), -1), .6, share=1.); p["S"]["tongue"] = np.c_[np.zeros(len(p["P"])), np.zeros(len(p["P"])), .0085 * p["loc"][:, 0] ** 2]

# ---------- eyeballs ----------
th = np.radians((0, 7, 11, 16, 22, 27, 31, 38, 50, 68, 92)); ph = np.linspace(0, TAU, 21); bulge = .00075 * np.clip(1 - (th / math.radians(31)) ** 2, 0, 1)
for s in (1, -1):
    d = np.stack((np.sin(th)[:, None] * np.cos(ph), -np.cos(th)[:, None] * np.ones(21), np.sin(th)[:, None] * np.sin(ph)), -1); n = unit(d + np.array((0, 0, 0))); cn = n.copy(); cn[:7] = unit(n[:7] * np.array((1.45, 1, 1.45)))
    p = add(EYE * (s, 1, 1) + d * (BALL + bulge)[:, None, None], cn, 4, np.stack(np.broadcast_arrays(th[:, None], ph[None], float(s)), -1), np.stack((th[:, None] * np.cos(ph) * .0125, th[:, None] * np.sin(ph) * .0125), -1), 1.6); p["S"] = {k: np.zeros_like(p["P"]) for k in NAMES}
say("pieces", [len(p["T"]) for p in pieces])

# ---------- the left hand; the right one is its mirror image and shares the picture ----------
HAND = HANDS.clay(.0008 if SIZE < 2048 else .0007); hp, hq = HAND.skin(); c = hp[hq].mean(1); hq = hq[(c[:, 0] > 0) & (c[:, 2] > -.049)]; hp, hq = tidy(hp, np.concatenate((hq[:, [0, 1, 2]], hq[:, [0, 2, 3]])))
def joints_near(L): return np.min([np.linalg.norm(L - q, axis=1) for F in (*HANDS.FINGERS, HANDS.THUMB) for q in F[1:3]] + [np.linalg.norm(L - F[0], axis=1) for F in HANDS.FINGERS], axis=0)
hP, hT = thin(hp, hq, 4600, .55 * np.exp(-(joints_near(hp) / .012) ** 2) + .25 * soft(hp[:, 2], .120, .150), 2.); hP = even(hP, hT, HAND, np.nonzero(~np.isin(np.arange(len(hP)), rim_of(hT)))[0], 2, .35); hN = unit(HAND.slope(hP, .0012))
def halves(P, T):
    """Back and palm of the hand as two clean pieces."""
    key, of = edges(T); to = [[] for _ in key]; [to[e].append(i) for i, r in enumerate(of.tolist()) for e in r]; near = [[] for _ in T]
    for q in to:
        if len(q) == 2: near[q[0]].append(q[1]); near[q[1]].append(q[0])
    n = unit(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])); v = n[:, 1] * .9 + .1; v = np.where(P[T].mean(1)[:, 0] > HANDS.OFF + .036, (n @ unit(V(-.72, .62, .10))) * .6 + v * .4, v)
    for _ in range(8): v = np.array([v[i] * .4 + .6 * np.mean([v[j] for j in near[i]]) if near[i] else v[i] for i in range(len(T))])
    side = v > 0
    for want in (True, False, True, False):      # islands go to the other side
        left = set(np.nonzero(side == want)[0].tolist()); comps = []
        while left:
            todo = [left.pop()]; comp = []
            while todo:
                i = todo.pop(); comp.append(i)
                for j in near[i]:
                    if j in left: left.remove(j); todo.append(j)
            comps.append(comp)
        for comp in sorted(comps, key=len)[:-1]: side[comp] = ~want
    return side
palm = halves(hP, hT); hands = []
for side in (False, True):
    P1, T1, N1 = tidy(hP, hT[palm == side], hN); hands.append(dict(P=P1, T=T1, N=N1, kind=np.full(len(P1), 5.), loc=np.zeros((len(P1), 3)), lip=np.zeros(len(P1)), scale=.62, S={k: np.zeros_like(P1) for k in NAMES}, hand=True)); pieces.append(hands[-1])
say("hand", len(hT), "triangles, back and palm", [len(h["T"]) for h in hands])

# ---------- everything on one picture ----------
def corners(o): me = o.data; q = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", q); return q.reshape(-1, 3, 2).astype(float)
def unfold(P, T):
    """The skin of the face as one piece, its corners in metres."""
    o = fast("unfold", P, T); o.data.uv_layers.new(name="UVMap"); only(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.unwrap(method="MINIMUM_STRETCH", iterations=30, margin=0); bpy.ops.object.mode_set(mode="OBJECT"); q = corners(o); bpy.data.objects.remove(o)
    a3 = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1).sum(); e, f = q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]; a2 = (e[:, 0] * f[:, 1] - e[:, 1] * f[:, 0]); say("unfolded, turned over:", int((np.sign(a2) != np.sign(np.median(a2))).sum())); return (q - q.min((0, 1))) * math.sqrt(a3 / np.abs(a2).sum())
def pack(items, margin):
    """items: (corners in metres, scale). Lays them side by side on one square."""
    n = np.cumsum([0] + [len(q) for q, _ in items]); all_ = np.concatenate([q * s + (i * 9, 0) for i, (q, s) in enumerate(items)]); m = len(all_); o = fast("pack", np.zeros((m * 3, 3)) + rng.random((m * 3, 3)), np.arange(m * 3).reshape(-1, 3))
    # corners that lie on each other in the picture have to be one point, so that every sheet stays whole
    key = np.round(all_.reshape(-1, 2) * 2e6).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); bpy.data.objects.remove(o); o = fast("pack", np.c_[all_.reshape(-1, 2)[first], np.zeros(len(first))], inv.reshape(-1, 3)); o.data.uv_layers.new(name="UVMap").data.foreach_set("uv", (all_ / 20).astype(np.float32).ravel()); real.pack([o], margin, "CONCAVE"); q = corners(o); bpy.data.objects.remove(o); return [q[a:b] for a, b in zip(n[:-1], n[1:])]
pieces[0]["uv"] = unfold(pieces[0]["P"], pieces[0]["T"])
for p in pieces[1:]: p["uv"] = unfold(p["P"], p["T"]) if "hand" in p else p["tex"][p["T"]]
for p, q in zip(pieces, pack([(p["uv"], p["scale"]) for p in pieces], .0025)): p["uv"] = q
say("packed")

# ---------- skin, texel by texel ----------
def occluded(P, N, C):
    """How much of the sky a place of the clay sees."""
    a = np.ones(len(P), np.float32)
    for h, w in ((.0015, .16), (.004, .20), (.010, .20), (.022, .16), (.040, .12)): a -= np.clip(h - C.at(P + N * h), 0, h) / h * w
    return np.clip(a, .06, 1)
def beard_at(P):
    if HER: return np.zeros(len(P))
    """0 bare skin .. 1 full beard. Cheek, moustache, chin, and down to the throat."""
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; phi = np.degrees(np.arctan2(x, -(y - H.AXIS))); top = np.interp(phi, (0, 16, 22, 30, 40, 52, 66, 80), (1.5500, 1.5495, 1.5480, 1.5440, 1.5450, 1.5530, 1.5720, 1.5950)); low = np.interp(y, (-.100, -.070, -.045, 0), (1.470, 1.470, 1.474, 1.486)); g = z - H.mouth(np.minimum(x, .0268)); rag = .0030 * (fbm(P.astype(np.float32), 330, 2, 5) - .5) * 2
    m = soft(top - z + rag, -.0012, .0042) * soft(z - low + rag, -.0010, .0060); lips = np.where(g > 0, np.hypot(x / .0305, g / .0058), np.hypot(x / .0290, g / .0100)); m = np.where(y < -.072, m * soft(lips + rag * 60, .86, 1.22), m); bare = np.exp(-((x - .0150) / .0065) ** 2 - ((z - 1.5180) / .0045) ** 2); return m * (1 - .85 * bare)
def lay(P, N):
    """Which way the beard lies."""
    s, x, y, z = np.sign(P[:, 0]), np.abs(P[:, 0]), P[:, 1], P[:, 2]; g = z - H.mouth(np.minimum(x, .0268)); m = soft(g, -.001, .003) * (1 - soft(x, .026, .038)) * soft(-y, .070, .085); d = np.stack((s * (.05 - .35 * soft(-z, -1.505, -1.480)), np.full(len(P), -.28), np.full(len(P), -1.)), 1); mo = np.stack((s * (.45 + .55 * soft(x, 0, .012)), np.full(len(P), -.10), -.62 - .5 * soft(x, .012, .028)), 1); d = d * (1 - m[:, None]) + mo * m[:, None]; d = d - N * (d * N).sum(1, keepdims=True); return unit(d)
def her_skin(c, P, x, y, z, far, red, b0, b1, b2):
    """Paler and warmer than his, with rosy cheeks."""
    c = np.clip(c, 0, 1) ** .84 * V(1.30, 1.22, 1.18); cheek = np.exp(-((x - .044) / .015) ** 2 - ((z - 1.572) / .014) ** 2) * step(-y, .05, .07); c = mix(c, rgb("C77C68"), .34 * cheek * (.7 + .3 * b1))
    return c
def coat(P, N, NF, kind, loc):
    """Colour, roughness and fine relief of every texel. N is the surface of the clay, NF that of the net."""
    p = P.astype(np.float32); s, x, y, z = np.sign(P[:, 0]), np.abs(P[:, 0]), P[:, 1], P[:, 2]; b0, b1, b2, b3 = fbm(p, 14, 3, 1), fbm(p, 60, 3, 4), fbm(p, 260, 2, 7), noise(p, 900, 9); dent = np.clip(.5 - C.at(P + N * .0016) / .0032, 0, 1); hill = np.clip(.5 + C.at(P - N * .0016) / .0032, 0, 1); g = z - H.mouth(np.minimum(x, .0268)); far = to_eye(P)
    blob = lambda c, r: np.exp(-(((np.c_[x, y, z] - c) / r) ** 2).sum(1))
    c = mix(rgb("B2825F"), rgb("9C6C4C"), step(b0, .32, .68)); c = mix(c, rgb("8F6043"), .35 * step(z, 1.612, 1.650)); red = np.maximum(.75 * blob((.040, -.080, 1.574), (.020, .02, .013)), .85 * blob((0, -.118, 1.563), (.017, .02, .014))); c = mix(c, rgb("AE6A50"), red * (.6 + .4 * b1)); c = mix(c, rgb("8E5A43"), .5 * step(b1, .52, .74) * (1 - red))
    c = mix(c, rgb("7F5140"), (.30 if HER else .62) * np.exp(-((far - .0160) / .0075) ** 2)); c = mix(c, rgb("84584A"), (.18 if HER else .45) * blob((.030, -.086, 1.5870), (.015, .02, .0055))); c = mix(c, rgb("A56F59"), .55 * (1 - step(far, .0128, .0146)))                                           # sockets, bags, rims of the lids
    spots = step(fbm(p, 120, 2, 21), .66, .72) * step(noise(p, 40, 22), .45, .60) * step(z, 1.555, 1.570); c = mix(c, rgb("74492F"), (.22 if HER else .55) * spots); vein = step(np.abs(noise(p, 210, 31) - .5), .035, .008) * red; c = mix(c, rgb("8E3B33"), .40 * vein)
    lips = (1 - step(np.abs(g + .0006), .0052, .0074)) * step(x, .0290, .0250) * step(-y, .080, .090); c = mix(c, mix(rgb("9A5B50"), rgb("80463F"), b1), .80 * lips); c = mix(c, rgb("3A1C18"), .75 * np.exp(-(g / .0009) ** 2) * (x < .0285) * step(-y, .078, .084)); throat = step(1.492 - z, 0, .012); c = mix(c, rgb("A06B52"), .5 * throat * step(b2, .35, .65))
    c = c * (1 + .10 * (b1 - .5) + .16 * (b2 - .5) + .10 * (b3 - .5))[:, None]; c = mix(c, c * V(.50, .38, .34), (.40 if HER else .85) * step(dent, .52, .74)); c = mix(c, np.minimum(c * 1.10 + .012, 1), .5 * step(hill, .52, .66)); hole = blob((.0078, -.1060, 1.5510), (.0036, .0060, .0050)); c = mix(c, rgb("1D0E0B"), .92 * step(hole, .45, .8))
    # relief: pores, a net of fine lines, and lines where the skin folds a lot
    net_ = np.maximum(1 - np.abs(noise(p * V(1, 1, 1.6).astype(np.float32), 620, 41) - .5) * 5, 0) + np.maximum(1 - np.abs(noise(p * V(1.7, 1, 1).astype(np.float32), 560, 42) - .5) * 5, 0); pore = step(noise(p, 1150, 43), .70, .84) * (.35 + .65 * np.maximum(red, blob((.028, -.090, 1.570), (.014, .02, .016)))); eyes = np.exp(-((far - .0185) / .0070) ** 2); lines = np.maximum(1 - np.abs(noise(p * V(.35, .6, 1.7).astype(np.float32), 520, 44) - .5) * 4.5, 0)
    high = -.000045 * net_ * (1 - .6 * lips) - .00007 * pore - .00010 * lines * (.35 + eyes) + .00012 * (b2 - .5); high -= .00016 * lips * np.maximum(1 - np.abs(noise(p * V(2.2, 1, .25).astype(np.float32), 640, 45) - .5) * 4, 0); c = c * (1 - .16 * pore - .05 * net_)[:, None]; rough = .56 - .10 * blob((0, -.115, 1.570), (.016, .02, .030)) - .06 * step(z, 1.615, 1.640) + .10 * (b1 - .5) - .16 * lips - .18 * (1 - step(far, .0122, .0136)); shade = np.ones(len(P))
    if HER: c = her_skin(c, P, x, y, z, far, red, b0, b1, b2)
    c = np.minimum(c * 1.14, .97)
    if HER: shade = np.full(len(P), 1.12)      # the cloth already keeps the sun away
    # roots of the beard
    m = beard_at(P); d = lay(P, N).astype(np.float32); st = paint.streaks(p, d, .0060, .00036, 12, 3); st2 = paint.streaks(p, d, .0085, .0011, 10, 5); hair = mix(rgb("A39D95"), rgb("DAD6CF"), step(st + .6 * st2, -.9, .9)); hair = mix(hair, rgb("7A746D"), .5 * step(-st - .4 * st2, .55, 1.2)); cover = step(m + .30 * st * (m < .97), .25, .72); c = mix(c, hair, .93 * cover); rough = np.where(cover > .5, .70, rough); high = high * (1 - cover) + cover * (.00022 * st + .00030 * st2); shade = shade * (1 - .30 * m)
    # moist and hard things
    on = lambda i: np.abs(kind - i) < .5; q, u, w = loc.T; spot = fbm(p, 420, 2, 3)
    flesh = mix(mix(rgb("8A4C42"), rgb("A2564E"), step(q, 0, .10)), rgb("3A1614"), step(q, .18, .60)); bone = mix(rgb("D9C9A0"), rgb("B99A62"), step(q, .45, .95)); bone = mix(bone, rgb("8E6F40"), .5 * step(spot, .5, .7)); gap = np.abs((u + .5) % 1 - .5) if False else np.abs(np.sin(np.pi * u)); bone = mix(bone, rgb("2B1710"), .85 * step(gap, .22, .04)); lick = mix(rgb("B0605E"), rgb("8C4346"), step(spot, .35, .65)); lick = mix(lick, rgb("4A1E20"), .8 * step(q, .45, 0))
    # the eye: white with veins, brown iris with rays, a dark rim, an old man's pale ring, the sky in it
    a, b = loc[:, 0], loc[:, 1]; dg = np.degrees(a); ang = np.stack((np.cos(b), np.sin(b)), 1); ray = noise(np.c_[ang * 11, dg * .22].astype(np.float32), 1., 5) * .6 + noise(np.c_[ang * 26, dg * .10].astype(np.float32), 1., 6) * .4; white = mix(rgb("E2D8CC"), rgb("CDB3A2"), step(dg, 38, 66)); white = mix(white, rgb("B4604F"), .45 * step(np.abs(noise(np.c_[ang * 6, dg * .12].astype(np.float32), 1., 8) - .5), .05, .01) * step(dg, 34, 50)); iris = mix(rgb("2C190D"), rgb("6E4522"), step(ray, .30, .72) * step(dg, 11, 20)); iris = mix(iris, rgb("A5835C"), .30 * step(dg, 13, 11)); iris = mix(iris, rgb("1B100A"), .85 * step(dg, 24.5, 28.0)); iris = mix(iris, rgb("B9B3A8"), .28 * np.exp(-((dg - 26.0) / 1.3) ** 2)); iris = mix(iris, rgb("060404"), step(dg, 11.2, 10.0)); eye = mix(iris, white, step(dg, 27.8, 30.0)); eye = mix(eye, eye * .52, .75 * step(np.sin(b) * dg, 6, 24))
    for i, col, r_, h_ in ((1, flesh, .32, .0002 * spot), (2, bone, .18, -.0004 * step(gap, .22, .04)), (3, lick, .34, .0004 * spot), (4, eye, .07, 0 * q)): k = on(i); c = np.where(k[:, None], col, c); rough = np.where(k, r_, rough); high = np.where(k, h_, high); shade = np.where(k, 1, shade)
    shade = np.where(on(1), 1 - .9 * step(q, .06, .5), shade); shade = np.where(on(2), .75, shade); shade = np.where(on(3), .35 + .5 * step(q, .5, 1), shade); return np.clip(c, 0, 1), np.clip(rough, .05, 1), high, shade

# ---------- hair: beard, moustache, brows, lashes ----------
TILE = dict(beard=[(i * 192, 0, 192, 640) for i in range(4)], short=[(i * 192, 640, 192, 384) for i in range(4)], brow=[(768, i * 208, 256, 200) for i in range(3)], lash=[(768, 640, 256, 184)], wisp=[(768, 832, 256, 192)])
hair = dict(P=[], T=[], N=[], uv=[], R=[], lip=[]); count = 0
def tuft(root, first, bend, long, wide, look, n, rows=3, twist=0., back=.0010, arch_=0.):
    """One card of strands. It starts under the skin along first and turns towards bend."""
    global count
    x, y, w, h = TILE[look][rng.integers(len(TILE[look]))]; t = np.linspace(0, 1, rows + 1)[:, None]; first, bend = unit(first), np.asarray(bend, float); mid = root - first * back + long * (first * t * (1 - .35 * t) + bend * t * t); d = unit(np.gradient(mid, axis=0)); side = unit(np.cross(d, np.broadcast_to(n, d.shape))); side = unit(side + n * twist); up = unit(np.cross(side, d)); half = wide / 2 * (1 - .12 * t); flip = rng.random() < .5
    P = np.stack((mid - side * half, mid + side * half), 1) - up[:, None] * arch_; u = np.array((x + 3, x + w - 3)) / 1024; u = u[::-1] if flip else u; v = 1 - (y + 3 + t[:, 0] * (h - 6)) / 1024; Q = np.stack(np.broadcast_arrays(u[None], v[:, None]), -1); T = grid(rows + 1, 2); N_ = np.repeat(unit(up * .55 + n * .75)[:, None], 2, 1).reshape(-1, 3); P = P.reshape(-1, 3); T = facing(P, T, N_)
    hair["P"].append(P); hair["T"].append(T + count); hair["N"].append(N_); hair["uv"].append(Q.reshape(-1, 2)); hair["R"].append(np.repeat(np.asarray(root)[None], len(P), 0)); hair["lip"].append(np.zeros(len(P))); count += len(P)
def scatter(share, apart, tries):
    """Places on the skin, denser where share is high, none nearer to each other than apart."""
    P, T = pieces[0]["P"], pieces[0]["T"]; c = P[T].mean(1); a = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1); w = a * share(c); t = rng.choice(len(T), tries, p=w / w.sum()); r = np.sqrt(rng.random((tries, 1))); k = rng.random((tries, 1)); q = P[T[t, 0]] * (1 - r) + P[T[t, 1]] * r * (1 - k) + P[T[t, 2]] * r * k; q = C.onto(q, 0, 3)[0]; q = q[share(q) > .45]; d = apart(q); keep = []
    for i in range(len(q)):
        if not keep or np.min(np.linalg.norm(q[keep] - q[i], axis=1)) > d[i]: keep.append(i)
    return q[keep], unit(C.slope(q[keep], .004))
def grow():
    U = lambda a, b: rng.uniform(a, b)
    q, n = (np.zeros((0, 3)), np.zeros((0, 3))) if HER else scatter(beard_at, lambda q: np.where(np.abs(q[:, 2] - 1.5405) < .010, np.where(np.abs(q[:, 0]) < .03, .0040, .0052), .0054), 5200); d = q if HER else lay(q, n); m = len(q)
    order = np.argsort(q[:, 2])            # from below upwards, as the upper hair lies on the lower
    for i in order:
        x, y, z = abs(q[i, 0]), q[i, 1], q[i, 2]; g = z - float(H.mouth(min(x, .0268))); lip = g > .001 and x < .031 and y < -.078; edge = float(beard_at(q[i:i + 1] + V(0, 0, .0055))[0])
        if lip: long = U(.0125, .0170) * (1 - .25 * soft(.006 - x, 0, .006)); tuft(q[i], d[i] * .80 + n[i] * .55, d[i] * .10 - n[i] * .26 - UP * .16, long, long * U(.52, .66), "short", n[i], 3, U(-.35, .35))
        else:
            chin = float(np.exp(-(x / .030) ** 2) * soft(1.520 - z, 0, .020)); long = (.0125 + .0060 * float(soft(1.545 - z, 0, .04)) + .0110 * chin) * U(.85, 1.15) * (.55 + .45 * edge); tuft(q[i], d[i] * .78 + n[i] * (.50 + .12 * chin), d[i] * .16 - n[i] * .24 - UP * (.10 + .10 * chin) - V(np.sign(q[i, 0]) * .10 * chin, 0, 0), long, long * U(.42, .56) + .0014, "beard" if long > .0165 else "short", n[i], 3, U(-.35, .35))
    say("beard", m, "tufts")
    if HER:      # grey hair, parted in the middle, looks out under the white cloth
        where = lambda q: soft(q[:, 2] + 6 * q[:, 0] ** 2, 1.653, 1.657) * (1 - soft(q[:, 2], 1.6795, 1.6835)) * soft(-q[:, 1], -.004, .004); q, n = scatter(where, lambda q: np.full(len(q), .0046), 3000)
        for i in np.argsort(q[:, 2]):
            s, x = math.copysign(1, q[i, 0]), abs(q[i, 0]); d = V(s * 1., .15 + 5 * x, .04 - 4 * x); d = unit(d - n[i] * (d @ n[i])); long = U(.026, .038); tuft(q[i], d + n[i] * .20, -n[i] * .30 - UP * .02, long, long * .40, "beard", n[i], 3, U(-.12, .12))
    for s in (1, -1):
        way = np.array(((.0095, -.0985, 1.6185), (.018, -.0985, 1.6215), (.029, -.0935, 1.6240), (.040, -.0850, 1.6225), (.050, -.0700, 1.6165)))
        for k in range(30 if HER else 40):
            t = (k + .5) / (30 if HER else 40); c = curve(np.linspace(0, 1, 5), way, np.array([t]))[0]; h = U(-1, 1); c = c + UP * h * (.0019 if HER else .0030) * (1 - .60 * t) * min(.45 + t * 4, 1); r, nn = C.onto(c[None], 0, 6); r, nn = r[0], nn[0]; along = V(.55 + .45 * min(t * 2.5, 1), .30 * t, .95 - 1.45 * min(t * 1.25, 1) - .25 * h * (t > .2)); along = unit(along - nn * (along @ nn)); sg = V(s, 1, 1); long = U(.0080, .0135) * (1 - .25 * t) * (.78 if HER else 1); tuft(r * sg, (along * .88 + nn * U(.18, .50)) * sg, (along * .10 - nn * .10 - UP * .08) * sg, long, long * U(.55, .75), "brow", nn * sg, 2, U(-.4, .4))
        t = np.linspace(.10, .97, 8)
        for a, b in zip(t[:-1], t[1:]):    # lashes of the upper lid
            x0, x1 = (H.INNER[0] + k * (H.OUTER[0] - H.INNER[0]) for k in (a, b)); e = [np.array((xx, 0, float(H.upper(np.array(xx))) + .0003)) for xx in (x0, x1)]
            for v in e: rr = LID - .0004; v[1] = EYE[1] - math.sqrt(max(rr * rr - (v[0] - EYE[0]) ** 2 - (v[2] - EYE[2]) ** 2, .0045 ** 2))
            m_ = (e[0] + e[1]) / 2; o = unit(m_ - EYE); tuft(m_ * V(s, 1, 1), (o * .95 + V(.25 * (a - .4), 0, -.10)) * V(s, 1, 1), V(0, -.05, .32), .0050, (x1 - x0) * 1.25, "lash", V(0, -.35, .95), 2, 0., .0002)
grow(); hair = {k: np.concatenate(v) for k, v in hair.items()}; hair["S"] = shapes(hair["P"], hair["lip"], root=hair["R"]); say("hair", len(hair["T"]), "triangles")

NAILS = [HANDS.nail(k) for k in range(5)]
def coat_hand(L, N):
    """The same for the hand, in the space of its clay."""
    p = L.astype(np.float32); b0, b1, b2, b3 = fbm(p, 24, 3, 11), fbm(p, 75, 3, 14), fbm(p, 280, 2, 17), noise(p, 900, 19); dent = np.clip(.5 - HAND.at(L + N * .0014) / .0028, 0, 1); hill = np.clip(.5 + HAND.at(L - N * .0022) / .0044, 0, 1); back = step(-N[:, 1], -.30, .35); back = np.where(L[:, 0] > HANDS.OFF + .036, step(-(N @ unit(V(-.72, .62, .10))), -.30, .35), back)
    joint = np.max([np.exp(-(np.linalg.norm(L - q, axis=1) / r) ** 2) for F in (*HANDS.FINGERS, HANDS.THUMB) for q, r in zip(F[:3], (.015, .0125, .0115))], axis=0)
    c = mix(mix(rgb("C08B74"), rgb("AE7460"), step(b0, .35, .65)), mix(rgb("AD7B58"), rgb("936347"), step(b0, .32, .68)), back); c = mix(c, rgb("8C5745"), .55 * joint * back * (.6 + .4 * b1)); c = mix(c, rgb("B8705F"), .35 * (1 - back) * step(L[:, 2], .150, .175))
    vein = back * step(hill, .515, .56) * (1 - joint) * step(L[:, 2], .098, .080); c = mix(c, rgb("7D675B"), .42 * vein); spots = step(fbm(p, 150, 2, 31), .64, .70) * step(noise(p, 52, 32), .42, .58) * back; c = mix(c, rgb("70462D"), .55 * spots)
    c = c * (1 + .10 * (b1 - .5) + .16 * (b2 - .5) + .10 * (b3 - .5))[:, None]; c = mix(c, c * V(.52, .40, .36), .8 * step(dent, .52, .70)); net_ = np.maximum(1 - np.abs(noise(p * V(1, 1, 1.8).astype(np.float32), 560, 41) - .5) * 5, 0) + np.maximum(1 - np.abs(noise(p * V(1.8, 1, 1).astype(np.float32), 520, 42) - .5) * 5, 0); fold = np.maximum(1 - np.abs(noise(p * V(.5, .5, 2.2).astype(np.float32), 420, 44) - .5) * 4.5, 0) * joint * back
    high = -.000055 * net_ * (.4 + .6 * back) - .00016 * fold + .00010 * (b2 - .5); c = c * (1 - .06 * net_ - .10 * fold)[:, None]; rough = .58 + .08 * (b1 - .5) - .06 * (1 - back)
    for m, A, s in NAILS:
        q = (L - m) @ A.T; on = (np.abs(q[:, 2]) < .0032) * (1 - step(np.sqrt((q[:, 0] / s[0]) ** 2 + (q[:, 1] / s[1]) ** 2), .90, 1.02)); rim = (np.abs(q[:, 2]) < .0040) * step(np.sqrt((q[:, 0] / s[0]) ** 2 + (q[:, 1] / s[1]) ** 2), .84, .98) * (1 - step(np.sqrt((q[:, 0] / s[0]) ** 2 + (q[:, 1] / s[1]) ** 2), 1.02, 1.22)); n = mix(rgb("C2957F"), rgb("D2B49C"), step(q[:, 1], -.0035, -.0062)); n = mix(n, rgb("D9CBB2"), step(q[:, 1] + 30 * q[:, 0] ** 2 * -1, s[1] * .52, s[1] * .66)); n = n * (1 + .06 * np.sin(q[:, 0] * 5200) * .5)[:, None]; c = mix(c, n, .92 * on); c = mix(c, rgb("6A3F30"), .60 * rim * (1 - on)); rough = np.where(on > .5, .34, rough); high = high * (1 - on)
    if HER: c = np.clip(c, 0, 1) ** .84 * V(1.30, 1.22, 1.18)
    return np.clip(c * 1.12, 0, 1), np.clip(rough, .05, 1), high, np.ones(len(L))

def pictures(size):
    """Colour, surface and mask of all pieces."""
    n = np.cumsum([0] + [len(p["P"]) for p in pieces]); P = np.concatenate([p["P"] for p in pieces]); N = np.concatenate([p["N"] for p in pieces]); T = np.concatenate([p["T"] + k for p, k in zip(pieces, n)]); uv = np.concatenate([p["uv"] for p in pieces]); kind = np.concatenate([p["kind"] for p in pieces]); loc = np.concatenate([p["loc"] for p in pieces])
    o = fast("all", P, T); o.data.uv_layers.new(name="UVMap").data.foreach_set("uv", uv.astype(np.float32).ravel()); me = o.data; me.polygons.foreach_set("use_smooth", np.ones(len(T), bool)); me.normals_split_custom_set_from_vertices(N.tolist()); me.calc_tangents(uvmap="UVMap"); tg = np.empty(len(me.loops) * 3, np.float32); me.loops.foreach_get("tangent", tg); sg = np.empty(len(me.loops), np.float32); me.loops.foreach_get("bitangent_sign", sg); me.free_tangents(); tg, sg = tg.reshape(-1, 3, 3), sg.reshape(-1, 3); bpy.data.objects.remove(o)
    idx, tt, w = paint.texels(uv, size); say("texels", len(idx)); a2 = np.abs((uv[:, 1, 0] - uv[:, 0, 0]) * (uv[:, 2, 1] - uv[:, 0, 1]) - (uv[:, 1, 1] - uv[:, 0, 1]) * (uv[:, 2, 0] - uv[:, 0, 0])); a3 = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1); metre = np.sqrt(a3 / np.maximum(a2, 1e-12)) / size; say("a texel is", round(float(np.median(metre[:len(pieces[0]["T"])])) * 1000, 3), "mm")
    col = np.full((size * size, 3), .3, np.float32); msk = np.tile(np.float32((1, .6, 0)), (size * size, 1)); nt = np.zeros((len(idx), 3), np.float32); high = np.zeros(size * size, np.float32); full = np.zeros(size * size, bool); full[idx] = True
    for a in range(0, len(idx), 400000):
        s = slice(a, a + 400000); g = lambda A: paint.spread(A[T], tt[s], w[s]); p, n0, k, l = g(P), unit(g(N)), g(kind[:, None])[:, 0], g(loc); skin, hand = k < .5, k > 4.5; q = p.astype(float); nn = n0.astype(float).copy(); ao = np.ones(len(p)); c, r, h, sh = np.zeros((len(p), 3)), np.zeros(len(p)), np.zeros(len(p)), np.ones(len(p))
        for on, clay_ in ((skin, C), (hand, HAND)):
            if on.any(): q[on] = clay_.onto(q[on], 0, 2)[0]; nn[on] = unit(clay_.slope(q[on], FINE * 1.3)); bad = on & ((nn * n0).sum(1) < .2); nn[bad] = n0[bad]; ao[on] = occluded(q[on], nn[on], clay_)
        if hand.any(): c[hand], r[hand], h[hand], sh[hand] = coat_hand(q[hand], nn[hand])
        if (~hand).any(): f = ~hand; c[f], r[f], h[f], sh[f] = coat(q[f], nn[f], n0[f], k[f], l[f])
        col[idx[s]] = c; msk[idx[s], 0] = np.minimum((ao ** .6 if HER else ao) * sh, 1); msk[idx[s], 1] = r; high[idx[s]] = h; tx = unit(paint.spread(tg, tt[s], w[s])); by = np.cross(n0, tx) * np.sign(sg[tt[s], 0])[:, None]; nt[s] = np.stack(((nn * tx).sum(1), (nn * by).sum(1), np.maximum((nn * n0).sum(1), .2)), 1)
    high = high.reshape(size, size); F2 = full.reshape(size, size); m = metre[tt]; y, x = np.divmod(idx, size)
    def slope(dy, dx): a, b = (np.clip(y + dy, 0, size - 1), np.clip(x + dx, 0, size - 1)), (np.clip(y - dy, 0, size - 1), np.clip(x - dx, 0, size - 1)); ok = F2[a] & F2[b]; return np.where(ok, (high[a] - high[b]) / (2 * m), 0)
    nt[:, 0] = nt[:, 0] / nt[:, 2] - slope(0, 1); nt[:, 1] = nt[:, 1] / nt[:, 2] - slope(1, 0); nt[:, 2] = 1; nrm = np.tile(np.float32((.5, .5, 1)), (size * size, 1)); nrm[idx] = unit(nt) * .5 + .5; out = dict(color=col, normal=nrm, mask=msk); say("painted, in use", round(full.mean() * 100), "%")
    return {k: paint.grow(v.reshape(size, size, 3), F2, 8) for k, v in out.items()}
def save(pics, folder, name):
    for k, v in pics.items():
        size = len(v); img = bpy.data.images.new("save_" + k, size, size, is_data=k != "color"); img.pixels.foreach_set(np.dstack((v, np.ones((size, size), np.float32))).astype(np.float32).ravel()); img.filepath_raw = os.path.join(folder, f"{name}_{k}.jpg"); img.file_format = "JPEG"; img.save(quality=93); bpy.data.images.remove(img)
def softer(P):
    """Her proportions, given to the finished face: a shorter chin, a smaller mouth and nose, larger eyes, round cheeks and a narrow jaw."""
    s = np.where(P[:, 0] < 0, -1., 1.); x, y, z = np.abs(P[:, 0]), P[:, 1].copy(), P[:, 2].copy(); g = lambda v, c, r: np.exp(-((v - c) / r) ** 2); front = soft(-y, .020, .060)
    k = 1 + .13 * (1 - soft(to_eye(P), .0165, .034)); x, y, z = EYE[0] + (x - EYE[0]) * k, EYE[1] + (y - EYE[1]) * k, EYE[2] + (z - EYE[2]) * k
    nose = g(x, 0, .017) * soft(-y, .080, .098) * g(z, 1.566, .022); x = x * (1 - .10 * nose); y = y + .0045 * nose * soft(-y, .090, .110); z = z + .0030 * nose * soft(1.590 - z, 0, .02)
    mouth = g(z, 1.530, .017) * front; x = x * (1 - .13 * mouth * (1 - soft(x, .030, .052)))
    x = x * (1 - .16 * g(z, 1.494, .017) * front * (1 - .3 * soft(x, .03, .05))); r = g(x, .045, .017) * g(z, 1.553, .020) * front; x = x + .0050 * r; y = y - .0060 * r
    side = g(z, 1.553, .030) * soft(x, .035, .060) * (1 - soft(-y, .075, .10)); x = x + .0035 * side
    y = y + .0045 * g(x, 0, .05) * front * g(z, 1.497, .017); y = y + .0035 * front * g(z, 1.622, .010) * g(x, .012, .030)
    z = curve((1.40, 1.4465, 1.490, 1.530, 1.556, 1.60, 1.75), (1.40, 1.4465, 1.5010, 1.5360, 1.5585, 1.60, 1.75), z); return np.c_[s * x, y, z]
def soften(P, N, S):
    """Places, directions and shapes after that change."""
    Q = softer(P); e = .0004; a = unit(np.cross(N, np.where(np.abs(N[:, :1]) < .7, V(1, 0, 0)[None], V(0, 1, 0)[None]))); b = np.cross(N, a); n = unit(np.cross(softer(P + a * e) - Q, softer(P + b * e) - Q)); return Q, n, {k: softer(P + v) - Q for k, v in S.items()}
def keep():
    """Two nets for the game: skin with mouth, eyes and both hands, and hair."""
    def turned(P, T, uv, N): n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); f = (n * N[T].mean(1)).sum(1) < 0; T, uv = T.copy(), uv.copy(); T[f], uv[f] = T[f][:, ::-1], uv[f][:, ::-1]; return T, uv
    rows = dict(P=[], N=[], T=[], uv=[], kind=[], loc=[], S={k: [] for k in NAMES}); n = 0
    if HER:
        for p in pieces:
            if "hand" not in p: p["P"], p["N"], p["S"] = soften(p["P"], p["N"], p["S"])
        hair["P"], hair["N"], hair["S"] = soften(hair["P"], hair["N"], hair["S"])
    for p in pieces:
        for s in (1, -1) if "hand" in p else (1,):
            P, N, loc = (HANDS.world(p["P"]) * (s, 1, 1), HANDS.spin(p["N"]) * (s, 1, 1), p["P"]) if "hand" in p else (p["P"], p["N"], p["loc"]); T, uv = turned(P, p["T"], p["uv"], N)
            rows["P"].append(P); rows["N"].append(N); rows["T"].append(T + n); rows["uv"].append(uv); rows["kind"].append(p["kind"]); rows["loc"].append(loc); n += len(P); [rows["S"][k].append(p["S"][k]) for k in NAMES]
    out = {k: np.concatenate(v) for k, v in rows.items() if k != "S"}; out.update({"S_" + k: np.concatenate(v) for k, v in rows["S"].items()}); out.update({"hair_" + k: hair[k] for k in ("P", "N", "T", "uv")}); out.update({"hairS_" + k: hair["S"][k] for k in NAMES}); np.savez_compressed(os.path.join(ROOT, f"Logs/{WHO}/skin.npz"), **out); say("kept: skin", len(out["T"]), "triangles, hair", len(out["hair_T"]))
if "mesh" not in DO:
    OUT = os.path.join(ROOT, "Assets/Textures" if "export" in DO else f"Logs/{WHO}"); save(pictures(SIZE), OUT, WHO + "_skin"); say("pictures written")
keep()
