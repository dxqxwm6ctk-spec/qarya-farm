"""The donkey, realistic. The form is clay (Art/donkey_form.py), the coat is painted hair by hair onto the texels (Art/paint.py),
cloth and straps lie on the skin, and every point knows which bones carry it.
Run: blender -b --factory-startup -P Art/build_real_donkey.py -- <repo folder> [size=2048] [look] [pose] [talk] [icon] [export]
It looks towards -Y. export writes Assets/Models/donkey_{body,bells,blanket,crown}.fbx, donkey_rig.txt and Assets/Textures/donkey_*.jpg"""
import bpy, math, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, real, paint, donkey_form as F, donkey_mouth as M
from real import Piece, Mat, U, R
from sculpt import curve, unit
from paint import rgb, mix, step, fbm, noise, streaks
from donkey_form import BIG, on_head

ARG = sys.argv[sys.argv.index("--") + 1:]; ROOT = ARG[0]; DO = ARG[1:] or ["look", "export"]; SIZE = next((int(a[5:]) for a in DO if a.startswith("size=")), 2048); T0 = time.time()
def say(*a): print(f"[{time.time() - T0:5.1f}]", *a, flush=True)
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(); C = F.body(); V3 = lambda *q: np.array(q, float)

# ---------- materials of the gear ----------
def plain(name, low, high, rough, scale=60, bump=.001, stretch=None):
    m = Mat(name); n = m.noise(scale, 5, .6, .3, stretch=stretch); c = m.mix(m.step(n, .3, .7), low, high); c = m.mix(m.mul(m.step(m.corner(.03), .8, .3), .6), c, "140D08"); m.done(c, rough, m.mul(n, bump))
def leather(name, light, dark, seam=False):
    """seam: places are (along, across -0.5..0.5, 0) and both edges are stitched."""
    m = Mat(name); at = m.pos if seam else None; crack = m.cells(70, "DISTANCE_TO_EDGE", wobble=.1, at=at); broad = m.noise(9, 5, at=at); fine = m.noise(60, 4, at=at); worn = m.step(m.corner(.012, True), .85, .45)
    c = m.mix(m.step(broad, .35, .65), light, dark); c = m.mix(m.mul(m.step(fine, .4, .7), .3), c, dark); c = m.mix(m.mul(worn, .5), c, "A87B4E"); h = m.add(m.mul(m.step(crack, .0, .08), .0007), m.mul(broad, .002)); rough = m.add(.44, m.mul(broad, .25))
    if seam:
        b = m.math("ABSOLUTE", m.b); row = m.mul(m.step(m.math("ABSOLUTE", m.math("SUBTRACT", b, .38)), .055, .030), m.math("LESS_THAN", m.math("FRACT", m.mul(m.a, 1 / .0085)), .62)); c = m.mix(m.mul(m.step(m.math("ABSOLUTE", m.math("SUBTRACT", b, .38)), .075, .045), .35), c, "1C0F07"); c = m.mix(m.mul(row, .9), c, "CDB68A"); h = m.add(h, m.mul(row, .0009))
    c = m.mix(m.mul(m.step(m.corner(.03), .8, .3), .7), c, "1A0E07"); m.done(c, rough, h)
def wool():
    """Hand woven stripes: red ground, black, cream and saffron bands with little diamonds."""
    m = Mat("wool"); u, v = m.a, m.b; f = lambda q, k: m.math("SINE", m.mul(q, k)); warp, weft = f(u, 1500), f(v, 1100); knit = m.math("MULTIPLY", warp, weft)
    band = m.math("FRACT", m.mul(m.add(v, 5), 1 / .148)); dia = m.add(m.math("ABSOLUTE", m.math("SUBTRACT", m.math("FRACT", m.mul(m.add(u, 5), 1 / .062)), .5)), m.math("ABSOLUTE", m.mul(m.math("SUBTRACT", band, .5), 2.3)))
    on = lambda a, b: m.mul(m.math("GREATER_THAN", band, a), m.math("LESS_THAN", band, b)); c = m.mix(m.noise(8, 4), "9A281E", "761A16"); c = m.mix(on(.0, .10), c, "17120F"); c = m.mix(on(.10, .15), c, "D8C9AA"); c = m.mix(on(.85, .90), c, "D8C9AA"); c = m.mix(on(.90, 1.), c, "17120F")
    mid = on(.27, .73); c = m.mix(m.mul(mid, m.math("LESS_THAN", dia, .62)), c, "C98F2A"); c = m.mix(m.mul(mid, m.math("LESS_THAN", dia, .30)), c, "173F3C"); fuzz = m.noise(260, 3); c = m.mix(.5, c, m.ramp(fuzz, (.3, "8A8078"), (.7, "FFFFFF")), "MULTIPLY"); c = m.mix(m.mul(m.step(knit, .2, -.9), .35), c, "1A0E0A")
    c = m.mix(m.mul(m.step(m.noise(6, 5, at=m.pos), .5, .7), .22), c, "9A8468"); c = m.mix(m.mul(m.step(m.corner(.05), .8, .3), .5), c, "140A06"); m.done(c, .92, m.add(m.mul(knit, .0011), m.add(m.mul(fuzz, .001), m.mul(m.noise(14, 3), .004))))
def kilim(name, *colours):
    """Zigzags in five colours."""
    m = Mat(name); u, v = m.a, m.b; tri = m.math("ABSOLUTE", m.math("SUBTRACT", m.math("FRACT", m.mul(m.add(u, 5), 1 / .044)), .5)); n = m.node("ShaderNodeValToRGB"); m.put(n.inputs[0], m.math("FRACT", m.mul(m.add(m.add(v, 5), m.mul(tri, .044)), 1 / .125))); e = n.color_ramp.elements; n.color_ramp.interpolation = "CONSTANT"; row = [(0, 0), (.16, 1), (.24, 2), (.44, 3), (.52, 0), (.66, 4), (.86, 1), (.92, 2)]
    while len(e) < len(row): e.new(.5)
    for q, (at, k) in zip(e, row): q.position = at; m.put_color(q, colours[k])
    knit = m.math("MULTIPLY", m.math("SINE", m.mul(u, 1500)), m.math("SINE", m.mul(v, 1100))); fuzz = m.noise(260, 3); c = m.mix(.5, n.outputs[0], m.ramp(fuzz, (.3, "8A8078"), (.7, "FFFFFF")), "MULTIPLY"); c = m.mix(m.mul(m.step(knit, .2, -.9), .35), c, "1A0E0A"); c = m.mix(m.mul(m.step(m.corner(.05), .8, .3), .5), c, "140A06"); m.done(c, .92, m.add(m.mul(knit, .0011), m.add(m.mul(fuzz, .001), m.mul(m.noise(14, 3), .003))))
def petal():
    m = Mat("petal"); c = m.ramp(m.s1, (.0, "B8302C"), (.28, "B8302C"), (.32, "E08A9C"), (.52, "E08A9C"), (.56, "F1EADC"), (.76, "F1EADC"), (.80, "E6B035"), (1., "E6B035")); c = m.mix(m.mul(m.step(m.a, .35, .0), .55), c, "7A2A22"); c = m.mix(m.mul(m.noise(60, 3), .25), c, "FFF6EA"); m.done(c, .6, m.mul(m.noise(90, 3, stretch=(.3, 1, 1)), .0008))
kilim("kilim", "8E2A1C", "E2D3B2", "1F4A6B", "D28A24", "2F5B3A"); petal(); plain("green", "2C4A1E", "5C7F38", .6, 40, .001); plain("yarnY", "B87A18", "DDA63A", .92, 300, .001, (.1, 1, 1)); plain("yarnB", "1B3F5E", "2E6A92", .92, 300, .001, (.1, 1, 1))
plain("skin", "808080", "808080", .8, 10, 0); leather("leather", "6A3F22", "452715"); leather("strap", "5C351C", "3C2212", True); wool(); plain("mane", "1B1410", "4D3F35", .66, 260, .0004, (.08, 1, 1)); plain("cord", "B79A66", "6E5532", .9, 90, .002); plain("yarn", "7C1613", "A82C20", .92, 300, .001, (.1, 1, 1)); plain("brass", "7A5A22", "C09542", .32, 40, .0006); plain("bead", "123F86", "2B6FC4", .12, 30, 0)

# ---------- skin: from millions of points down to what a game can carry ----------
def fast_mesh(name, P, Q):
    me = bpy.data.meshes.new(name); n = Q.shape[1]; me.vertices.add(len(P)); me.vertices.foreach_set("co", np.asarray(P, np.float32).ravel()); me.loops.add(len(Q) * n); me.loops.foreach_set("vertex_index", Q.ravel().astype(np.int32)); me.polygons.add(len(Q)); me.polygons.foreach_set("loop_start", np.arange(0, len(Q) * n, n, dtype=np.int32)); me.update(calc_edges=True)
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o
def only(*obs):
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active = obs[0]
hp, hq = C.skin(); skin = fast_mesh("skin", hp, hq); only(skin); m = skin.modifiers.new("d", "DECIMATE"); m.ratio = 15000 / (2 * len(hq)); bpy.ops.object.modifier_apply(modifier="d")
m = skin.modifiers.new("t", "TRIANGULATE"); bpy.ops.object.modifier_apply(modifier="t"); me = skin.data; n = len(me.vertices); P = np.empty(n * 3, np.float32); me.vertices.foreach_get("co", P); P = P.reshape(-1, 3).astype(float); say("skin", len(me.polygons), "triangles from", len(hq) * 2)
T = np.empty(len(me.polygons) * 3, np.int32); me.loops.foreach_get("vertex_index", T); T = T.reshape(-1, 3)
for _ in range(2):   # smooths out the few places where thinning folded the skin over; they would show as black specks
    fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); bad = np.unique(T[(unit(fn) * unit(C.slope(P[T].mean(1)))).sum(1) < .35]); E = np.concatenate((T, T[:, [1, 2, 0]], T[:, [2, 0, 1]])); m = np.zeros_like(P); np.add.at(m, E[:, 0], P[E[:, 1]]); m /= np.maximum(np.bincount(E[:, 0], minlength=n), 1)[:, None]
    if len(bad): P[bad] = C.onto((P[bad] + m[bad]) / 2, 0, 3)[0]
P, T = M.refine(P, T, C); P, T, lip, rim = M.part(P, T); bpy.data.objects.remove(skin); skin = fast_mesh("skin", P, T); me = skin.data; n = len(P); say("mouth parted,", len(rim), "points long,", len(T), "triangles"); c = P[T].mean(1); fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); area = np.linalg.norm(fn, axis=1) / 2; fn = unit(fn)
def head_at(P): y, z = P[:, 1] - F.POLL[0], P[:, 2] - F.POLL[1]; return (y * F.FD[0] + z * F.FD[1]) / BIG, (y * F.FN[0] + z * F.FN[1]) / BIG

# pieces of skin that are spread flat: sides of trunk and head, outer and inner halves of the legs, soles
t, h = head_at(c); left = c[:, 0] > 0; part = np.where((t > .035) & (h > -.235), 2, 0) + left
for k, (rows, top) in enumerate(((F.FORE, .585), (F.HIND, .570))):
    S, D, _ = rows.read(c[:, 1], c[:, 2]); g = lambda a: np.interp(S, np.arange(rows.M), a); X = np.abs(c[:, 0]); rho = np.hypot((X - g(rows.x)) / g(rows.w), D / np.where(D > 0, g(rows.up), g(rows.down))); leg = (rho < 1.45) & (c[:, 2] < top) & (X > .035); part = np.where(leg, 4 + 4 * k + left + 2 * (X > g(rows.x)), part)
part = np.where((fn[:, 2] < -.75) & (c[:, 2] < .012), 12, part)
e = {}
for f, tri in enumerate(T):
    for a, b in ((0, 1), (1, 2), (2, 0)): e.setdefault((min(tri[a], tri[b]), max(tri[a], tri[b])), []).append(f)
near = [[] for _ in T]
for q in e.values():
    if len(q) == 2: near[q[0]].append(q[1]); near[q[1]].append(q[0])
def groups():
    g = np.full(len(T), -1); k = 0
    for f in range(len(T)):
        if g[f] >= 0: continue
        g[f] = k; todo = [f]
        while todo:
            for b in near[todo.pop()]:
                if g[b] < 0 and part[b] == part[f]: g[b] = k; todo.append(b)
        k += 1
    return g
for _ in range(8):
    new = part.copy()
    for f, q in enumerate(near):
        v = [part[b] for b in q]; best = max(set(v), key=v.count) if v else part[f]
        if v.count(part[f]) <= 1 and v.count(best) >= 2: new[f] = best
    part = new
for _ in range(4):
    g = groups(); size = np.bincount(g)
    for k in np.nonzero(size < 60)[0]:
        if part[np.nonzero(g == k)[0][0]] == 12: continue
        v = [part[b] for f in np.nonzero(g == k)[0] for b in near[f] if g[b] != k]
        if v: part[g == k] = max(set(v), key=v.count)
piece = groups()
seam = np.array([len(q) != 2 or part[q[0]] != part[q[1]] for q in (e.get((min(a, b), max(a, b)), ()) for a, b in (ed.vertices for ed in me.edges))]); me.edges.foreach_set("use_seam", seam)
me.uv_layers.new(name="UVMap"); only(skin); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.unwrap(method="ANGLE_BASED", margin=.001); bpy.ops.object.mode_set(mode="OBJECT")
uv = np.empty(len(T) * 6, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 3, 2).astype(float); flat = np.abs((uv[:, 1, 0] - uv[:, 0, 0]) * (uv[:, 2, 1] - uv[:, 0, 1]) - (uv[:, 1, 1] - uv[:, 0, 1]) * (uv[:, 2, 0] - uv[:, 0, 0])) / 2
for q in np.unique(piece): s = piece == q; uv[s] *= math.sqrt(area[s].sum() / max(flat[s].sum(), 1e-9)) * {2: 1.7, 3: 1.7, 12: .5}.get(int(part[s][0]), 1.)
me.uv_layers[0].data.foreach_set("uv", uv.astype(np.float32).ravel()); say("unwrapped,", piece.max() + 1, "pieces")
_, N = C.onto(P, 0, 0); kind = np.zeros(n); loc = np.zeros((n, 3)); loc[:, 0] = lip
SEED = .5
def finish(o, mat, N, kind, loc):
    me = o.data; me.materials.clear(); me.materials.append(bpy.data.materials[mat]); me.shade_smooth()
    for a, v in (("nrm", N), ("loc", loc), ("seed", np.full((len(me.vertices), 3), SEED))): (me.attributes.get(a) or me.attributes.new(a, "FLOAT_VECTOR", "POINT")).data.foreach_set("vector", np.asarray(v, np.float32).ravel())
    (me.attributes.get("kind") or me.attributes.new("kind", "FLOAT", "POINT")).data.foreach_set("value", np.broadcast_to(np.asarray(kind, np.float32), (len(me.vertices),)).copy())
finish(skin, "skin", N, kind, loc); parts = [skin]

def leaf(name, grid, tex, flip, kind, scale, mat="skin", normals=None, extra=None):
    """A sheet given as rows of places."""
    a, b = grid.shape[:2]; i = np.arange(a * b).reshape(a, b); q = np.stack((i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]), -1).reshape(-1, 4); q = q[:, ::-1] if flip else q; tri = np.concatenate((q[:, [0, 1, 2]], q[:, [0, 2, 3]])); G = grid.reshape(-1, 3); keep = np.linalg.norm(np.cross(G[tri[:, 1]] - G[tri[:, 0]], G[tri[:, 2]] - G[tri[:, 0]]), axis=1) > 1e-10; tri = tri[keep]
    o = fast_mesh(name, G, tri); o.data.uv_layers.new(name="UVMap").data.foreach_set("uv", (np.asarray(tex, np.float32).reshape(-1, 2)[tri.ravel()] * scale).ravel())
    if normals is None:
        du, dv = np.gradient(grid, axis=0), np.gradient(grid, axis=1); normals = unit(np.cross(du, dv)); normals = normals if flip else -normals
    finish(o, mat, normals.reshape(-1, 3), kind, np.zeros((a * b, 3)) if extra is None else extra.reshape(-1, 3)); parts.append(o); return o
for side in (-1, 1):   # ears, outside and inside
    rows, a, b, L, w = F.ear(side)
    for k in (0, 1):
        g = np.array([[rows[k, i, j] for j in range(b)] for i in range(a)]); q = np.linspace(-1, 1, b); tex = np.array([[(w[i] * q[j], L * i / (a - 1)) for j in range(b)] for i in range(a)]); info = np.array([[(i / (a - 1), q[j], side) for j in range(b)] for i in range(a)])
        leaf("ear", g, tex, k == 0, 1 + k, 1.35, extra=info)   # both ears are rolled the same way round
    th = np.linspace(.02, 1.25, 8); ph = np.linspace(0, 2 * math.pi, 17); A = V3(side, 0, 0); f, u = V3(0, *F.FD), V3(0, *F.FN); d = np.array([[np.cos(x) * A + np.sin(x) * (np.cos(y) * f + np.sin(y) * u) for y in ph] for x in th])
    leaf("eye", on_head(*F.EYE) * V3(side, 1, 1) + d * F.EYE_R * BIG, np.array([[(x * np.cos(y) * .02, x * np.sin(y) * .02) for y in ph] for x in th]), side < 0, 3, 2.2, normals=d, extra=np.array([[(x, y, side) for y in ph] for x in th]))
def sheet(name, g, tex, kind, scale, info, away, normals=None):
    """A leaf whose outside looks along away."""
    q = np.cross(np.gradient(g, axis=0), np.gradient(g, axis=1)); leaf(name, g, tex, bool((q * away).sum() > 0), kind, scale, normals=normals, extra=info)
for upper in (True, False):   # behind the lips. Kinds: 4 inside of the lips, 5 tongue, 6 teeth, 7 gums, 8 lids, 9 lashes
    g, info, tex, _ = M.lining(P[rim[:, 0]], upper, C); away = -M.UP if upper else M.UP; nn = unit(np.cross(np.gradient(g, axis=0), np.gradient(g, axis=1))); nn = nn if (nn * away).sum() > 0 else -nn; row = rim[:, 0 if upper else 1]; nn[:, 0] = N[row] = unit(N[row] + nn[:, 0]); sheet("palate", g, tex, 4, .9, info, away, nn)   # a lip is round where skin and lining meet
    for g, nn, info, tex in M.teeth(P[rim[:, 0]], upper): sheet("tooth", g, tex, 6, 1.5, info, nn, nn)
    g, nn, info, tex = M.gums(P[rim[:, 0]], upper); sheet("gum", g, tex, 7, .9, info, nn, nn)
skin.data.attributes["nrm"].data.foreach_set("vector", N.astype(np.float32).ravel())
g, nn, info, tex = M.tongue(P[rim[:, 0]]); sheet("tongue", g, tex, 5, 1., info, nn, nn)
for side in (-1, 1): g, nn, info, tex = M.lid(side); sheet("lid", g, tex, 8, 1.6, info, nn, nn)
tight = {}
for o in parts:
    k = o.name.split(".")[0]
    if k in ("palate", "tooth", "gum", "tongue", "lid"): tight[k] = max(tight.get(k, -99.), round(float(C.at(np.array([v.co for v in o.data.vertices])).max()) * 1000, 1))
say("nearest to the skin in mm, below 0 is inside:", tight)

# ---------- hair that stands off ----------
def blades(name, mat, items, kind=0):
    """items = (root, direction, length, width, fall, normal). One sided strips; the game draws both sides."""
    P, T, UV, N, L = [], [], [], [], []; v = 0.
    for root, d, l, w, fall, nrm in items:
        d = unit(d); side = unit(np.cross(d, nrm)) if np.linalg.norm(np.cross(d, nrm)) > .1 else unit(np.cross(d, V3(.3, .8, .1))); side = unit(side * math.cos(tw := U(-.7, .7)) + np.cross(d, side) * math.sin(tw)); base = len(P); sd = U(0, 9)
        for q, k in ((0, .85), (.35, 1), (.7, .72), (1, .05)):
            c = np.asarray(root) + d * l * q + np.asarray(fall) * l * q * q
            for s in (-1, 1): P.append(c + side * w * k * s); UV.append((v + w * (1 + s), l * q)); N.append(unit(np.asarray(nrm) + side * s * .35 + d * .25)); L.append((l * q + sd, w * s + sd * 3, sd))
        for i in range(3): a = base + i * 2; T += [(a, a + 1, a + 3), (a, a + 3, a + 2)]
        v += w * 2 + .0006
    o = fast_mesh(name, np.array(P), np.array(T)); T = np.array(T); o.data.uv_layers.new(name="UVMap").data.foreach_set("uv", np.array(UV, np.float32)[T.ravel()].ravel()); finish(o, mat, np.array(N), kind, np.array(L)); parts.append(o)
crest = np.array(((-.235, 1.000), (-.285, 1.034), (-.37, 1.140), (-.47, 1.240), (-.56, 1.310), (-.622, 1.352))); cu = np.r_[0, np.cumsum(np.linalg.norm(np.diff(crest, axis=0), axis=1))]; items = []
for i in range(1700):
    q = R.random() ** .92 * cu[-1]; p0, p1 = curve(cu, crest, [max(q - .01, 0), min(q + .01, cu[-1])]); at = (p0 + p1) / 2; d = unit(p1 - p0); out = V3(0, -d[1], d[0]) if d[0] > 0 else V3(0, d[1], -d[0]); out = out if out[2] > 0 else -out; big = i % 7 == 0; s = R.choice((-1, 1))
    root = V3(U(-.0085, .0085), *at) - out * U(.006, .024); long = (.034 + .018 * math.sin(min(q / cu[-1], 1) * math.pi)) * U(.88, 1.08) + .006; lean = root[0] / .0085; items.append((root, out + V3(U(-.10, .10) + .22 * lean, 0, 0) - V3(0, *d) * U(.10, .26), long, U(.0014, .0021) if big else U(.0008, .0014), V3(.20 * lean + .10, U(-.08, .08), -.10), unit(V3(lean * 1.3 + s * .3, 0, 0) + out * .8)))
for i in range(46):   # forelock between the ears
    items.append((on_head(U(-.020, .020), U(.005, .035), U(-.004, .006)), V3(U(-.25, .25), *(F.FD * U(.5, .9) + F.FN * U(.5, .9))), U(.045, .075), U(.0014, .0036), V3(U(-.1, .1), *(F.FD * .3 - F.FN * .55)), unit(V3(0, *F.FN) + V3(U(-.3, .3), 0, 0))))
blades("mane", "mane", items); items = []
tail = np.array(((.531, .660), (.532, .600), (.533, .560)))
for i in range(230):
    q = R.random() ** .8; at = curve((0, .5, 1), tail, [q])[0]; a = U(0, 6.283); r = .0125 * (1 - .3 * q); out = V3(math.cos(a), math.sin(a), 0); items.append((V3(0, *at) + out * r, out * U(.10, .26) + V3(0, .02, -1), U(.17, .27) * (1 - .25 * q), U(.0016, .0036), -out * U(.05, .22) + V3(U(-.05, .05), U(-.02, .06), 0), unit(out + V3(0, 0, .2))))
blades("tail", "mane", items); items = []
for side in (-1, 1):   # lashes
    for k in np.linspace(-.80, .95, 15): lid = F.LID[0] * (1 - k * k) ** .72; q = np.array(F.EYE[1:]) + F.SLIT * k * .0205 + F.OPEN * (lid + .0004); root = on_head(F.EYE[0] + .0180 * (1 - .30 * k * k), *q) * V3(side, 1, 1); items.append((root, V3(side * .95, *(F.SLIT[0] * F.FD + F.SLIT[1] * F.FN) * (k * .35 + .1) + (F.OPEN[0] * F.FD + F.OPEN[1] * F.FN) * .05), U(.011, .016), .00055, V3(0, 0, -.35), V3(0, 0, 1.)))
blades("lash", "mane", items, 9)

# ---------- cloth and leather lie on the skin ----------
def trace(c, d, out=0., start=.5):
    """From outside along d towards c, down to the skin."""
    c, d = np.broadcast_arrays(np.asarray(c, float), unit(d)); r = np.full(len(d), start)
    for _ in range(70): r = np.maximum(r - np.clip((C.at(c + d * r[:, None]) - out) * .85, -.02, .04), .01)
    return c + d * r[:, None]
def along(P): return np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
def even(P, n): s = along(P); return np.stack([np.interp(np.linspace(0, s[-1], n), s, P[:, i]) for i in range(3)], 1)
def slab(name, mat, top, low, loc, tex_shift=0., under=True, scale=1.):
    """A sheet with thickness: upper side, edges, and the under side if it can be seen."""
    a, b = top.shape[:2]; s = np.sum(np.cross(top[a // 2 + 1, b // 2] - top[a // 2, b // 2], top[a // 2, b // 2 + 1] - top[a // 2, b // 2]) * (top - low)[a // 2, b // 2]); flip = s < 0; tex = loc[..., :2]
    ring = [(i, 0) for i in range(a)] + [(a - 1, j) for j in range(1, b)] + [(i, b - 1) for i in range(a - 2, -1, -1)] + [(0, j) for j in range(b - 2, -1, -1)]; ri = tuple(np.array(ring).T); edge = np.stack((top[ri], low[ri]), 1); u = along(top[ri]); th = np.linalg.norm(edge[:, 0] - edge[:, 1], axis=1).mean()
    leaf(name, top, tex, not flip, 0, scale, mat, extra=loc); leaf(name, edge, np.stack((np.stack((u, u * 0), 1), np.stack((u, u * 0 + th), 1)), 1), flip, 0, scale, mat, extra=np.stack((loc[ri], loc[ri]), 1))
    if under: leaf(name, low, tex, flip, 0, scale * .5, mat, extra=loc)
def over_back(y0, y1, S, nu, nv, wave=0.):
    """Rows of places on the skin from one side over the back to the other: (across, along the back)."""
    g = []
    for y in np.linspace(y0, y1, nv):
        half = []
        for s in (-1, 1):
            a = np.linspace(0, 2.75, 150); p = trace((0, y, .76), np.stack((s * np.sin(a), a * 0, np.cos(a)), 1)); q = along(p); half.append(np.stack([np.interp(np.linspace(0, S, nu + 1), q, p[:, i]) for i in range(3)], 1))
        g.append(np.concatenate((half[0][:0:-1], half[1])))
    g = np.array(g).transpose(1, 0, 2); return g, unit(C.slope(g)), np.stack(np.broadcast_arrays(np.linspace(-S, S, 2 * nu + 1)[:, None], np.linspace(y0, y1, nv)[None]), -1)
lump = lambda P, f, seed: (fbm(P.reshape(-1, 3).astype(np.float32), f, 2, seed).reshape(P.shape[:-1]) - .5)[..., None]
g, gn, st = over_back(-.205, .240, .355, 20, 13); edge = np.abs(st[..., :1]) / .355; ends = np.abs(np.linspace(-1, 1, 13))[None, :, None]; g = g + gn * (.004 + .013 * np.maximum(lump(g, 9, 3) + .1, 0) * (.3 + edge) + .010 * edge ** 6 + .004 * ends ** 6) + V3(0, 1, 0) * lump(g, 6, 8) * .03 * ends
slab("cloth", "wool", g + gn * .0065, g, np.concatenate((st, st[..., :1] * 0), -1)); hem = g
items = []
for i, s in ((0, -1), (-1, 1)):   # fringe of the cloth
    row = even(hem[i] + gn[i] * .003, 34)
    for q in row:
        for _ in range(3): items.append((q + V3(0, U(-.005, .005), .003), V3(s * U(.0, .16), U(-.10, .10), -1), U(.034, .050), .0021, V3(-s * .06, 0, 0), V3(s, 0, .15)))
blades("fringe", "cord", items)
g, gn, st = over_back(-.120, .150, .185, 14, 15); a, b = np.abs(st[..., :1]) / .185, np.linspace(-1, 1, 15)[None, :, None]; puff = (1 - b ** 6) * (1 - a ** 8); low = g + gn * .0125; top = g + gn * (.0165 + .024 * puff * (1 - .35 * np.exp(-(a / .16) ** 2)) + .004 * lump(g, 7, 5)); slab("pad", "leather", top, low, np.concatenate((st, st[..., :1] * 0), -1), under=False)
def band(name, path, w, th, lift=0., mat="strap", cols=4, n=40, soft=3, closed=False):
    """A flat strap that follows the skin along the path. lift = height over the skin along it."""
    p = even(np.asarray(path, float), n); lift = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(np.atleast_1d(lift))), np.atleast_1d(lift)) if np.size(lift) > 1 else np.full(n, float(lift))
    for _ in range(soft): p, _ = C.onto(p, 0, 3); m = (np.roll(p, 1, 0) + np.roll(p, -1, 0) + 2 * p) / 4; p[1:-1] = m[1:-1]; p[[0, -1]] = m[[0, -1]] if closed else p[[0, -1]]
    if closed: p[-1] = p[0]
    d = np.gradient(p, axis=0)
    if closed: d[0] = d[-1] = p[1] - p[-2]
    d = unit(d); nn = unit(C.slope(p)); side = unit(np.cross(d, nn)); q = np.linspace(-.5, .5, cols + 1); g = p[:, None] + side[:, None] * (q[None, :, None] * w); on, gn = C.onto(g, 0, 4); s = along(p)
    # thin leather bridges small hollows instead of sinking into them
    rise = np.maximum(((g - on) * gn).sum(-1), 0) * 0; top = on + gn * (lift[:, None] + th * (1 - .3 * (2 * q) ** 4) + rise)[..., None]; low = on + gn * (lift[:, None] - .003)[..., None]
    loc = np.stack(np.broadcast_arrays(s[:, None], q[None], 0.), -1); tex = np.stack(np.broadcast_arrays(s[:, None], q[None] * w), -1); a, b = top.shape[:2]; flip = np.sum(np.cross(top[1, 0] - top[0, 0], top[0, 1] - top[0, 0]) * gn[0, 0]) < 0
    leaf(name, top, tex, not flip, 0, 1.2, mat, extra=loc)
    for j, f in ((0, flip), (cols, not flip)): leaf(name, np.stack((top[:, j], low[:, j]), 1), np.stack((np.stack((s, s * 0), 1), np.stack((s, s * 0 + th + .003), 1)), 1), not f, 0, 1., mat, extra=np.stack((loc[:, j] * V3(1, 0, 0),) * 2, 1))
    if not closed:
        for i, f in ((0, not flip), (-1, flip)): leaf(name, np.stack((top[i], low[i]), 1), np.stack((np.stack((q * w, q * 0), 1), np.stack((q * w, q * 0 + th + .003), 1)), 1), not f, 0, 1., mat, extra=np.stack((loc[i] * 0,) * 2, 1))
    return p, nn
def ring(at, axis, r, thick, mat="brass", a=20, b=7):
    axis = unit(axis); u = unit(np.cross(axis, V3(.2, .3, .9))); v = np.cross(axis, u); A, B = np.linspace(0, 2 * math.pi, a), np.linspace(0, 2 * math.pi, b); g = np.array([[at + (u * np.cos(x) + v * np.sin(x)) * (r + thick * np.cos(y)) + axis * thick * np.sin(y) for y in B] for x in A]); nn = np.array([[(u * np.cos(x) + v * np.sin(x)) * np.cos(y) + axis * np.sin(y) for y in B] for x in A])
    leaf("ring", g, np.array([[(x * r, y * thick) for y in B] for x in A]), True, 0, 1., mat, normals=nn, extra=g)
def ball(at, r, mat): A, B = np.linspace(0, math.pi, 9), np.linspace(0, 2 * math.pi, 13); d = np.array([[(np.sin(x) * np.cos(y), np.sin(x) * np.sin(y), np.cos(x)) for y in B] for x in A]); leaf("ball", np.asarray(at) + d * r, np.array([[(y * r, x * r) for y in B] for x in A]), True, 0, 1., mat, normals=d, extra=d * r)
def tassel(at, l, n, spread=.25, mat="yarn", nrm=(0, -1, .2)): blades("tassel", mat, [(np.asarray(at) + V3(U(-.002, .002), U(-.002, .002), 0), V3(U(-spread, spread), U(-spread, spread), -1), l * U(.8, 1.1), U(.0011, .0020), V3(0, 0, -.1), unit(V3(*nrm) + V3(U(-.5, .5), U(-.5, .5), 0))) for _ in range(n)]); ball(np.asarray(at) + V3(0, 0, .002), .0052, mat)
a = np.linspace(1.02, 2 * math.pi - 1.02, 90); p = trace((0, -.060, .74), np.stack((np.sin(a), a * 0, np.cos(a)), 1)); s = along(p); far = np.minimum(s, s[-1] - s); band("girth", p, .036, .0045, lift=.0095 * (1 - np.clip((far - .125) / .05, 0, 1)) + .002, n=64)
th = np.radians(np.linspace(-118, 118, 90)); p = trace(np.stack((th * 0, th * 0 - .20, .795 + .085 * np.abs(th / th[-1]) ** 1.6), 1), np.stack((np.sin(th), -np.cos(th), th * 0), 1)); lift = .010 * step(np.abs(th), math.radians(96), math.radians(106)) + .002; bp, bn = band("breast", p, .046, .0065, lift=lift, n=60)
a = np.radians(np.linspace(-118, 118, 80)); w = unit(V3(0, .150, .200)); p = trace(np.repeat(V3(0, -.330, .890)[None], 80, 0), np.sin(a)[:, None] * V3(1, 0, 0) + np.cos(a)[:, None] * w); band("neckstrap", p, .028, .0045, lift=.002, n=48)
for i in (0, -1): q = trace(np.array(((0, -.105, .86),)), np.array(((1. if bp[i, 0] > 0 else -1., 0, .10),)))[0]; nn = unit(C.slope(q)); ring(q + nn * .020, nn, .017, .0030)
for q in (p[4], p[-5]): q, nn = C.onto(q[None]); ring(q[0] + nn[0] * .009, nn[0], .015, .0026)
# headcollar
a = np.linspace(0, 2 * math.pi, 60); p = trace(np.repeat(on_head(0, .272, -.068)[None], 60, 0), np.sin(a)[:, None] * V3(1, 0, 0) + np.cos(a)[:, None] * V3(0, *F.FN), start=.13); band("nose", p, .017, .0036, lift=.0012, n=44, closed=True)
for side in (-1, 1):
    q = [on_head(side * x, tt, hh) for x, tt, hh in ((.056, .272, -.082), (.066, .225, -.100), (.073, .175, -.112), (.074, .125, -.112), (.071, .080, -.092), (.066, .040, -.066), (.056, .004, -.040), (.034, -.022, -.014), (.012, -.034, .000), (0, -.036, .003))]; p = C.onto(np.array(q), 0, 8)[0]; band("cheek", p, .016, .0036, lift=.0012, n=44)
    q = [on_head(side * x, tt, hh) for x, tt, hh in ((.074, .122, -.112), (.066, .118, -.160), (.042, .116, -.205), (0, .116, -.225))]; band("throat", C.onto(np.array(q), 0, 8)[0], .013, .0032, lift=.0010, n=22)
    q = [on_head(side * x, tt, hh) for x, tt, hh in ((.069, .070, -.078), (.064, .066, -.040), (.044, .068, .000), (.020, .072, .014), (0, .073, .018))]; band("brow", C.onto(np.array(q), 0, 8)[0], .016, .0036, lift=.0012, n=26, mat="yarn")
    for at in ((.074, .122, -.112), (.056, .272, -.082)): q, nn = C.onto(on_head(side * at[0], *at[1:])[None]); ring(q[0] + nn[0] * .0065, nn[0], .0115, .0021)
    q, nn = C.onto(on_head(side * .069, .070, -.078)[None]); tassel(q[0] + nn[0] * .009, .055, 16, nrm=nn[0])
for x in (-.030, -.015, .0, .015, .030): q, nn = C.onto(on_head(x, .076, .010)[None]); tassel(q[0] + nn[0] * .007, .026 if x else .034, 9, .16, nrm=nn[0])
q, nn = C.onto(on_head(0, .070, .018)[None]); ball(q[0] + nn[0] * .008, .0088, "bead")
# ---------- things the donkey can be given ----------
pieces = {}; mark = len(parts)
def lathe(prof, at, axis, mat, k=14):
    axis = unit(axis); u = unit(np.cross(axis, V3(.21, .33, .92) if abs(axis[2]) < .9 else V3(.9, .3, .1))); v = np.cross(axis, u); B = np.linspace(0, 2 * math.pi, k); prof = np.asarray(prof, float); d = np.gradient(prof, axis=0); g = np.array([[np.asarray(at) + axis * z + (u * np.cos(b) + v * np.sin(b)) * max(r, 1e-5) for b in B] for r, z in prof]); nn = np.array([[unit((u * np.cos(b) + v * np.sin(b)) * dz - axis * dr) for b in B] for dr, dz in d]); s = along(np.c_[prof, prof[:, 0] * 0])
    leaf("lathe", g, np.array([[(b * prof[:, 0].max(), x) for b in B] for x in s]), True, 0, 1., mat, normals=nn, extra=g)
def bell(at, size): lathe(np.array(((0, .02), (.22, -.02), (.50, -.20), (.62, -.55), (.70, -.92), (.92, -1.16), (.94, -1.22), (.80, -1.20), (.56, -.86), (.2, -.60))) * size, np.asarray(at), (0, 0, 1), "brass", 13); ball(np.asarray(at) - V3(0, 0, size * 1.12), size * .24, "brass")
A = V3(0, -.60, .80); B = V3(0, .80, .60); a = np.linspace(0, 2 * math.pi, 90); p = trace(np.repeat(V3(0, -.408, .985)[None], 90, 0), np.sin(a)[:, None] * V3(1, 0, 0) + np.cos(a)[:, None] * B, start=.30); cp, cn = band("collar", p, .050, .0075, lift=.0035, n=72, mat="kilim", closed=True)
for i in range(1, 72, 4): ball(cp[i] + cn[i] * .0125, .0072, "bead")
for i in range(14, 59, 5): q = cp[i] + cn[i] * .017 - V3(0, 0, .020); bell(q, .034 if abs(i - 36) < 3 else .022)
pieces["donkey_bells"] = parts[mark:]; del parts[mark:]
g, gn, st = over_back(-.232, .300, .410, 22, 17); e1, y = np.abs(st[..., :1]) / .41, st[..., 1:2]; over = step(np.abs(st[..., :1]), .225, .165) * step(y, -.165, -.115) * step(y, .200, .145); lift = .0165 + .031 * over + .010 * np.maximum(lump(g, 8, 12) + .1, 0) * (.3 + e1) + .012 * e1 ** 6; low = g + gn * lift; slab("blanket", "kilim", low + gn * .0075, low, np.concatenate((st, st[..., :1] * 0), -1))
for i, s in ((0, -1), (-1, 1)):
    row = even(low[i] + gn[i] * .004, 23)
    for j, q in enumerate(row): m = ("yarn", "yarnY", "yarnB")[j % 3]; blades("tuft", m, [(q + V3(U(-.002, .002), U(-.0035, .0035), 0), V3(s * U(.0, .20), U(-.13, .13), -1), U(.060, .078), .0016, V3(-s * .06, 0, 0), V3(s, U(-.5, .5), .15)) for _ in range(9)]); ball(q + V3(s * .001, 0, -.010), .0062, m)
pieces["donkey_blanket"] = parts[mark:]; del parts[mark:]
q = np.array([on_head(x, tt, hh) for x, tt, hh in ((0, .052, .028), (.040, .050, .018), (.070, .046, -.018), (.082, .020, -.050), (.066, -.022, -.044), (.034, -.050, -.016), (0, -.060, .002), (-.034, -.050, -.016), (-.066, -.022, -.044), (-.082, .020, -.050), (-.070, .046, -.018), (-.040, .050, .018), (0, .052, .028))]); q = curve(np.arange(13), q, np.linspace(0, 12, 61)); q, qn = C.onto(q, 0, 8); q = q + qn * .013; q[1:-1] = (q[:-2] + q[2:] + 2 * q[1:-1]) / 4
B = np.linspace(0, 2 * math.pi, 7); d = unit(np.gradient(q, axis=0)); w = unit(np.cross(d, qn)); g = q[:, None] + (qn[:, None] * np.cos(B)[None, :, None] + w[:, None] * np.sin(B)[None, :, None]) * .0055; leaf("vine", g, np.stack(np.broadcast_arrays(along(q)[:, None], B[None] * .0055), -1), True, 0, 1., "green", normals=unit(g - q[:, None]), extra=g)
for i in range(0, 60, 2):   # leaves, then flowers
    for _ in range(2): c, t = q[i], unit(qn[i] * U(.2, .9) + w[i] * U(-1, 1) + d[i] * U(-.6, .6)); side = unit(np.cross(t, qn[i])); l = U(.024, .036); g = np.array([[c + t * l * x + side * l * k * .42 * math.sin(math.pi * min(x + .06, 1)) + qn[i] * (.006 * math.sin(x * 3) + .003 * abs(k)) for k in (-1, 0, 1)] for x in (0, .35, .7, 1)]); leaf("leaf", g, np.array([[(k * .01, x * l) for k in (-1, 0, 1)] for x in (0, .35, .7, 1)]), False, 0, 1., "green", normals=np.repeat(unit(qn[i] + t * .2)[None], 12, 0), extra=g)
for i in range(1, 60, 4):
    SEED = R.random(); c = q[i] + qn[i] * .008 + w[i] * U(-.004, .004); ax = unit(qn[i] + V3(U(-.3, .3), U(-.3, .1), U(0, .3))); a1 = unit(np.cross(ax, V3(.3, .2, .9))); b1 = np.cross(ax, a1); size = U(.017, .023)
    for ring_, (k, rise, r0) in enumerate(((7, .25, 1.), (6, .75, .72))):
        for j in range(k):
            f = 2 * math.pi * (j + .5 * ring_) / k; o = a1 * math.cos(f) + b1 * math.sin(f); s = np.cross(ax, o); g = np.array([[c + (o * x + ax * rise * x * x) * size * r0 + s * kk * size * r0 * .50 * math.sin(math.pi * min(.15 + x * .8, .9)) for kk in (-1, 0, 1)] for x in (0, .4, .8, 1)]); leaf("petal", g, np.array([[(kk * .008, x * size) for kk in (-1, 0, 1)] for x in (0, .4, .8, 1)]), False, 0, 1., "petal", normals=np.repeat(unit(ax + o * .3)[None], 12, 0), extra=np.array([[(x, kk, 0) for kk in (-1, 0, 1)] for x in (0, .4, .8, 1)]))
    SEED = .5; ball(c + ax * size * .30, size * .26, "yarnY")
pieces["donkey_crown"] = parts[mark:]; del parts[mark:]
say("gear", len(parts), "parts, gifts", {k: len(v) for k, v in pieces.items()})

# ---------- one mesh, one picture ----------
def weld(obs, name):
    only(*obs); bpy.ops.object.join(); o = obs[0]; o.name = o.data.name = name; o.modifiers.new("t", "TRIANGULATE"); bpy.ops.object.modifier_apply(modifier="t"); q = np.empty(len(o.data.vertices) * 3, np.float32); o.data.attributes["nrm"].data.foreach_get("vector", q); o.data.shade_smooth(); o.data.normals_split_custom_set_from_vertices(unit(q.reshape(-1, 3)).tolist()); return o
body = weld(parts, "donkey_body"); gifts = [weld(v, k) for k, v in pieces.items()]; me = body.data; n = len(me.vertices)
def points(name, k=3): a = np.empty(n * k, np.float32); me.attributes[name].data.foreach_get("vector" if k == 3 else "value", a); return a.reshape(-1, k) if k == 3 else a
P = np.empty(n * 3, np.float32); me.vertices.foreach_get("co", P); P = P.reshape(-1, 3); N = unit(points("nrm")); kind, loc = points("kind", 1), points("loc")
real.pack([body, *gifts], .0012 if SIZE > 2048 else .0020, "CONCAVE" if SIZE >= 2048 else "AABB"); say("joined", len(me.polygons), "triangles,", n, "points, gifts", [len(o.data.polygons) for o in gifts])
T = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", T); T = T.reshape(-1, 3); uv = np.empty(len(T) * 6, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 3, 2).astype(float); names = [m.name for m in me.materials]; mi = np.empty(len(T), np.int32); me.polygons.foreach_get("material_index", mi); is_skin = mi == names.index("skin")

def coat(P, F0, N, kind, loc):
    """Colour, roughness and relief of the skin at every texel."""
    X, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; t, h = head_at(P); xh = X / BIG; nz, ny = N[:, 2], N[:, 1]; one = np.ones(len(P), np.float32); body = kind < .5; head = step(t, .0, .07) * step(h, -.25, -.20) * body
    big = fbm(P, 3.1, 3); mid = fbm(P, 9, 3, 4); fine = fbm(P, 34, 2, 7); L1, L2, L3 = (streaks(P, F0, *a) for a in ((.017, CELL, 14, 1), (.048, .0068, 9, 2, True), (.030, .0030, 12, 3)))
    c = mix(rgb("978A7B"), rgb("7D7164"), step(big, .36, .64)); c = mix(c, rgb("A08B70"), .28 * step(mid, .5, .72)); c = mix(c, rgb("63574C"), .50 * step(nz, .15, .95) * step(z, .82, 1.0) * (1 - head)); c = mix(c, rgb("7C6F62"), .45 * head)
    c = mix(c, rgb("7C6F62"), .25 * step(z, .92, 1.15) * (1 - head)); flat_leg = step(z, .50, .34) * (X > .04)
    pale = np.maximum(step(.665 - z + .11 * (mid - .5), .015, .13) * step(-nz, -.10, .55) * step(z, .40, .47), .85 * step(-np.sign(P[:, 0]) * N[:, 0], .05, .7) * step(z, .20, .34) * step(z, .80, .62)); pale = np.maximum(pale, .55 * step(ny, .35, .9) * step(z, .40, .50) * step(z, .82, .66) * step(X, .03, .06) * step(X, .15, .11)); pale = np.maximum(pale, .50 * step(-nz, .2, .8) * head * (t < .33)) * body
    c = mix(c, mix(rgb("D3C8B5"), rgb("BDB09B"), step(mid, .35, .65)), .90 * pale); c = mix(c, rgb("A99C8B"), .40 * flat_leg * body); bars = step(np.sin(z * 118 + 3.2 * (mid - .5) * 6 + 5 * (big - .5)), .35, .9) * step(z, .15, .22) * step(z, .52, .42) * step(np.abs(N[:, 0]) + np.maximum(-ny, 0), .2, .7); c = mix(c, rgb("5E5146"), .30 * bars * body); c = mix(c, rgb("6E6156"), .45 * np.exp(-((z - .325) / .05) ** 2) * step(-ny, .1, .8) * body)
    # stripe along the back, cross over the shoulders
    line = .0095 + .0045 * (mid - .5); back = step(X, line + .0075, line) * step(nz, -.2, .25) * step(y, -.34, -.27) * step(y, .56, .50); back = np.maximum(back, step(y, .505, .525) * step(z, .93, .87) * step(X, .020, .008) * step(z, .5, .56)); lane = -.292 - .105 * (1.01 - z) / .3 + .012 * (mid - .5); cross = step(np.abs(y - lane), .0150 * step(z, .60, .86) + .0075, .0100 * step(z, .60, .86) + .0015) * step(z, .70, .80) * (1 - head) * (X > .001); c = mix(c, rgb("3A2E27"), .86 * np.maximum(back, cross) * body); c = mix(c, rgb("41352C"), .85 * step(X, .020, .010) * step(y, -.23, -.27) * step(h, -.05, .01) * (nz > -.2) * step(t, .05, .0) * body)
    # face
    muz = head * step(t + .10 * np.maximum(-h - .07, 0) + .035 * (fine - .5) + .03 * (mid - .5), .296, .350); c = mix(c, mix(rgb("DED5C6"), rgb("C9BEAD"), step(fine, .4, .7)), .93 * muz); soft = head * step(t, .405, .455); c = mix(c, mix(rgb("9B8A81"), rgb("837269"), mid), .72 * soft)
    r = lambda a, q: np.sqrt((((xh - a[0]) / q[0]) ** 2 + ((t - a[1]) / q[1]) ** 2 + ((h - a[2]) / q[2]) ** 2)); hole = r((.0445, .4165, -.0255), (.0165, .0115, .0140)); c = mix(c, rgb("6A5850"), .8 * step(hole, 1.9, 1.15) * head); c = mix(c, rgb("150D0B"), .96 * step(hole, 1.12, .82) * head)
    M = np.array(((0, .476, -.076), (.016, .472, -.077), (.030, .458, -.081), (.039, .435, -.087), (.0425, .405, -.092), (.0415, .378, -.095), (.039, .366, -.099))); H = np.stack((xh, t, h), 1); d = np.full(len(P), 9., np.float32)
    for a, b in zip(M[:-1], M[1:]): e = b - a; f = np.clip(((H - a) @ e) / (e @ e), 0, 1); d = np.minimum(d, np.linalg.norm(H - a - f[:, None] * e, axis=1))
    c = mix(c, rgb("5C4A43"), .65 * step(d, .015, .004) * head * step(t, .36, .39)); c = mix(c, rgb("33241E"), .80 * step(d, .0036, .0008) * head)
    u, v = (t - F.EYE[1]) * F.SLIT[0] + (h - F.EYE[2]) * F.SLIT[1], (t - F.EYE[1]) * F.OPEN[0] + (h - F.EYE[2]) * F.OPEN[1]; side = head * (X > .045); lid = np.where(v > 0, *F.LID[:2]) * np.clip(1 - (u / F.LID[2]) ** 2, 0, 1) ** .72; rim = np.maximum(np.abs(v) - lid, np.abs(u) - F.LID[2]); far = np.hypot(u / 1.3, v)
    c = mix(c, rgb("DACEBB"), .78 * step(far, .040, .023) * side); c = mix(c, rgb("7A6A5C"), .55 * np.exp(-((v - .0185 * (1 - .55 * (u / .0275) ** 2)) / .0022) ** 2) * (np.abs(u) < .026) * side); c = mix(c, rgb("1A110E"), .95 * step(rim, .0042, .0016) * side); c = mix(c, rgb("3A2C25"), .6 * step(np.hypot((u - .030) / 2.2, (v + .004)), .0055, .002) * side)
    c = mix(c, rgb("5A4A3E"), .35 * step(np.hypot(t - .100, h + .018), .030, .010) * side)
    # ears: dark rims and tips, long pale hair inside
    s, q = loc[:, 0], np.abs(loc[:, 1]); out, ins = np.abs(kind - 1) < .5, np.abs(kind - 2) < .5; c = np.where(out[:, None], mix(mix(rgb("8E8172"), rgb("766A5D"), mid), rgb("2C221C"), np.maximum(.92 * step(s + .10 * (fine - .5), .72, .90), .80 * step(q + .12 * (fine - .5), .70, .95))), c); c = np.where(out[:, None], mix(c, rgb("3C3028"), .55 * step(s, .22, .06)), c)
    c = np.where(ins[:, None], mix(mix(mix(rgb("6B5648"), rgb("8C7461"), mid), rgb("D8CDBA"), .92 * step(q + .22 * L2 + .10 * L3, .22, .62)), rgb("2A201A"), np.maximum(step(q, .86, .97), step(s, .84, .95))), c); c = np.where(ins[:, None], mix(c, rgb("1C1411"), .75 * step(s, .20, .05)), c)
    hoof = step(z + .0035 * (fine - .5) * 2, .0585, .0555) * body; amp = one * (1 - .72 * muz) * (1 - .5 * soft) * (1 - hoof) * (1 - step(rim, .006, .002) * side) * (1 - .8 * step(hole, 1.5, 1.) * head); furry = amp * (1 + .35 * step(y, -.20, -.40) * (1 - head)) * (1 - .30 * flat_leg)
    c = c * (1 + (.100 * L1 + .060 * L3 + .036 * L2) * furry)[:, None]; c = mix(c, np.minimum(c * 1.18 + .015, 1), .35 * step(L1 + .5 * L3, .55, 1.6) * furry); c = mix(c, c * .66, .32 * step(-L3 - .6 * L2, .7, 1.7) * furry)
    c = mix(c, mix(mix(rgb("564A40"), rgb("352C26"), step(noise(P * np.float32([90, 90, 6]), 1.), .3, .7)), rgb("8D7C67"), .55 * step(z + .02 * (mid - .5), .022, .002)), hoof); c = mix(c, rgb("4B4038"), .5 * step(z, .052, .057) * step(z, .078, .062) * body); c = mix(c, rgb("A88D69"), .30 * step(z, .20, .03) * step(mid, .35, .65) * body)
    rough = .80 - .09 * L1 * furry - .25 * soft - .20 * step(d, .006, .002) * head - .35 * step(hole, 1.1, .8) * head - .45 * step(rim, .0045, .001) * side - .22 * hoof; high = furry * (.00030 * L1 + .00032 * L3 + .00042 * L2) + hoof * .00022 * np.sin(z * 560 + 9 * mid) + .0006 * (fine - .5) * soft
    # the eye itself
    eye = np.abs(kind - 3) < .5; a, b = loc[:, 0], loc[:, 1]; ex, ey = np.sin(a) * np.cos(b), np.sin(a) * np.sin(b); su, sv = ex * F.SLIT[0] + ey * F.SLIT[1], ex * F.OPEN[0] + ey * F.OPEN[1]; rr = np.hypot(su, sv); ang = np.arctan2(sv, su); ray = noise(np.stack((np.cos(ang) * 9, np.sin(ang) * 9, rr * 3), 1).astype(np.float32), 1., 5); iris = mix(rgb("3A2313"), rgb("7A4E2A"), .75 * ray * step(rr, .35, .62)); iris = mix(iris, rgb("120B08"), step(rr, .60, .72)); iris = mix(iris, rgb("0A0808"), step(np.hypot(su / 1.75, sv), .30, .25)); iris = mix(iris, rgb("7E93A6"), .30 * step(sv + .12 * su * su, .14, .30) * step(rr, .98, .80)); iris = mix(iris, rgb("F4F7FA"), .80 * step(np.hypot((su + .20) / .15, (sv - .34) / .105), 1.05, .50));   # sky over the horizon, and the sun
    c = np.where(eye[:, None], iris, c); rough = np.where(eye, .06, rough); high = np.where(eye, 0, high)
    if (kind > 3.5).any():   # inside of the lips and palate, tongue, teeth, gums, lids
        spot, vein, (q, u, w) = fbm(P, 150, 2, 3), fbm(P, 60, 3, 9), loc.T
        flesh = mix(mix(rgb("4A372F"), rgb("7A5B52"), step(q, .0, .06)), rgb("B4736A"), step(q + .05 * (vein - .5), .08, .22)); flesh = mix(flesh, rgb("9C534F"), .55 * step(vein, .4, .65)); flesh = mix(flesh, rgb("5A2826"), .75 * step(q, .50, 1.)); ridge = np.sin(t * 700) * step(q, .30, .5) * (w > 0)
        lick = mix(rgb("C57B7E"), rgb("AD5C63"), step(np.abs(u), .25, .95)); lick = mix(lick, rgb("DBA5A1"), .45 * step(spot, .50, .72)); lick = mix(lick, rgb("73363A"), .75 * step(q, .40, .0)); lick = mix(lick, rgb("8C4A50"), .45 * np.exp(-(u / .07) ** 2) * (w > 0))
        bone = mix(rgb("C8AE79"), rgb("EBE1C8"), step(q + .12 * (vein - .5), .12, .55)); bone = mix(bone, rgb("8B6B3E"), .55 * step(vein, .48, .68) * step(q, .75, .15)); bone = mix(bone, rgb("9A7B4C"), .35 * np.exp(-(u / .16) ** 2) * step(q, .98, .6)); bone = mix(bone, rgb("5C4630"), .5 * step(q, .93, .99))
        gum = mix(rgb("BF7F78"), rgb("A2605B"), step(vein, .35, .65)); gum = mix(gum, rgb("6B4742"), .35 * step(spot, .55, .75))
        crease = sum(np.exp(-((q - f * (1 - .10 * u * u)) / .030) ** 2) for f in (.36, .62, .90)); skin_ = mix(rgb("6B5F54"), rgb("55493F"), step(vein, .35, .65)) * (1 + .06 * L2)[:, None]; skin_ = mix(skin_, rgb("2A2019"), .70 * crease); skin_ = mix(skin_, rgb("2E231C"), np.maximum(.85 * step(q, .98, 1.28), .75 * step(np.abs(u), .95, 1.35))); skin_ = mix(skin_, rgb("1A110E"), .95 * step(q, .11, .03))
        for i, col, r_, h_ in ((4, flesh, .34, .0005 * ridge + .0003 * vein), (5, lick, .30, .0005 * spot + .0003 * vein), (6, bone, .20, .0002 * vein), (7, gum, .28, .0004 * vein), (8, skin_, .74, .0002 * L2 - .0005 * crease)): on = np.abs(kind - i) < .5; c = np.where(on[:, None], col, c); rough = np.where(on, r_, rough); high = np.where(on, h_, high)
    return np.clip(c, 0, 1), np.clip(rough, .05, 1), high
def unlit(kind, loc, P):
    """Light that gets to what the picture takes with a closed mouth: eyes, teeth, tongue. -1 = as measured."""
    q, w = loc[:, 0], loc[:, 2]; t, h = head_at(P); lips = (kind < .5) & (t > F.CORNER[1] - .01) & (np.abs(h - F.gape(t)) < .012)
    return np.select([lips, np.abs(kind - 3) < .5, np.abs(kind - 4) < .5, np.abs(kind - 5) < .5, np.abs(kind - 6) < .5, np.abs(kind - 7) < .5, kind > 7.5], [np.full(len(q), .55), np.ones(len(q)), 1 - .85 * step(q, .06, .85), (.30 + .70 * step(q, .10, .75)) * np.where(w > -.3, 1, .5), .55 + .45 * step(q, .0, .35), np.full(len(q), .72), np.ones(len(q))], -1.)
def flow(P, N, kind, loc):
    """Which way the hair lies."""
    y, z = P[:, 1], P[:, 2]; t, h = head_at(P); head = step(t, -.02, .06) * step(h, -.25, -.20); neck = step(-y, .34, .48) * step(z, .72, .90) * (1 - head); leg = step(z, .62, .48) * (1 - step(np.abs(y + .02), .22, .15)); rump = step(y, .20, .40) * step(z, .50, .60) * (1 - leg)
    d = V3(0, .86, -.42)[None] * (1 - np.maximum.reduce([head, neck, leg, rump]))[:, None] + V3(0, .38, -.86)[None] * neck[:, None] + V3(0, .06, -1)[None] * leg[:, None] + V3(0, .30, -.92)[None] * rump[:, None]; face = V3(0, *(F.FD * .92 - F.FN * .30)); d = d + face[None] * head[:, None]; d = d + V3(1, 0, 0)[None] * (np.sign(P[:, 0]) * (.35 * head * step(-h, .0, .05) + .12))[:, None]
    q = P.astype(np.float32); d = d + 1.0 * (np.stack([fbm(q, 4.5, 2, s) for s in (11, 12, 13)], 1) - .5); ear = (kind > .5) & (kind < 2.5); d[ear] = V3(0, .10, .95); d = d - N * (d * N).sum(1, keepdims=True); return unit(d).astype(np.float32)

def skin_pictures(pics):
    size = pics["color"].shape[0]; tri = np.nonzero(is_skin)[0]; me.calc_tangents(uvmap=me.uv_layers[0].name); tg = np.empty(len(me.loops) * 3, np.float32); me.loops.foreach_get("tangent", tg); sg = np.empty(len(me.loops), np.float32); me.loops.foreach_get("bitangent_sign", sg); tg = tg.reshape(-1, 3, 3); sg = sg.reshape(-1, 3); me.free_tangents()
    idx, tt, w = paint.texels(uv[tri], size); say("skin texels", len(idx)); K = T[tri]; vf = flow(P, N, kind, loc); area2 = np.abs((uv[:, 1, 0] - uv[:, 0, 0]) * (uv[:, 2, 1] - uv[:, 0, 1]) - (uv[:, 1, 1] - uv[:, 0, 1]) * (uv[:, 2, 0] - uv[:, 0, 0])); area3 = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1); metre = np.sqrt(area3 / np.maximum(area2, 1e-12)) / size
    global CELL; CELL = max(.0011, 1.5 * float(np.median(metre[tri]))); say("hair", round(CELL * 1000, 2), "mm"); high = np.zeros(size * size, np.float32); full = np.zeros(size * size, bool); full[idx] = True; nt = np.empty((len(idx), 3), np.float32); col = pics["color"].reshape(-1, 4); msk = pics["mask"].reshape(-1, 4)
    for a in range(0, len(idx), 1500000):
        s = slice(a, a + 1500000); g = lambda A: paint.spread(A[K], tt[s], w[s]); p, n0, k, l, f0 = g(P), unit(g(N)), g(kind[:, None])[:, 0], g(loc), unit(g(vf)); body = k < .5; nn = n0.copy(); nn[body] = unit(C.slope(p[body], .0024)); bad = (nn * n0).sum(1) < .15; nn[bad] = n0[bad]; tl, hl = head_at(p); lap = (body * (tl > F.CORNER[1] - .004) * np.exp(-((hl - F.gape(tl)) / .0042) ** 2))[:, None]; nn = unit(nn * (1 - lap) + n0 * lap)
        c, r, hh = coat(p, f0, nn, k, l); col[idx[s], :3] = c; msk[idx[s], 1] = r; msk[idx[s], 2] = 0; lit = unlit(k, l, p); msk[idx[s], 0] = np.maximum(msk[idx[s], 0], lit) if (lit < 0).all() else np.where(lit < 0, msk[idx[s], 0], np.where(k < .5, np.maximum(msk[idx[s], 0], lit), lit)); high[idx[s]] = hh; tx = unit(paint.spread(tg[tri], tt[s], w[s])); sb = np.sign(sg[tri][tt[s], 0])[:, None]; by = np.cross(n0, tx) * sb; nt[s] = np.stack(((nn * tx).sum(1), (nn * by).sum(1), np.maximum((nn * n0).sum(1), .2)), 1)
    H = high.reshape(size, size); full = full.reshape(size, size); m = metre[tri][tt]; y, x = np.divmod(idx, size)
    def slope(dy, dx): a, b = (np.clip(y + dy, 0, size - 1), np.clip(x + dx, 0, size - 1)), (np.clip(y - dy, 0, size - 1), np.clip(x - dx, 0, size - 1)); ok = full[a] & full[b]; return np.where(ok, (H[a] - H[b]) / (2 * m), 0)
    nt[:, 0] = nt[:, 0] / nt[:, 2] - slope(0, 1); nt[:, 1] = nt[:, 1] / nt[:, 2] - slope(1, 0); nt[:, 2] = 1; pics["normal"].reshape(-1, 4)[idx, :3] = unit(nt) * .5 + .5
    others = [np.empty(len(o.data.polygons) * 6, np.float32) for o in gifts]; [o.data.uv_layers[0].data.foreach_get("uv", q) for o, q in zip(gifts, others)]; ii, _, _ = paint.texels(np.concatenate([uv] + [q.reshape(-1, 3, 2) for q in others]), size); every = np.zeros(size * size, bool); every[ii] = True; every = every.reshape(size, size); say("texels in use", round(every.mean() * 100), "%")
    for k in pics: pics[k][..., :3] = paint.grow(pics[k][..., :3].copy(), every, 10 if size > 2048 else 6)
    say("painted")
OUT = os.path.join(ROOT, "Assets/Textures" if "export" in DO else "Logs/art/donkey"); real.bake([body, *gifts], "donkey", SIZE, OUT, ao=.30, ground=False, alone=True, after=skin_pictures); body.hide_render = False; [setattr(o, "hide_render", "gifts" not in DO) for o in gifts]; say("baked")

# ---------- who carries what ----------
lip = np.where(kind < .5, loc[:, 0], 0) * np.isin(np.arange(n), np.unique(T[is_skin])); W = F.carry(P, lip)
# shares run softly from point to point over the skin, so that no fold opens when a leg swings
sk = np.unique(T[is_skin]); sk = sk[kind[sk] < .5]; inside = np.zeros(n, bool); inside[sk] = True; E = np.concatenate((T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]])); E = E[inside[E].all(1)]; E = np.concatenate((E, E[:, ::-1])); count = np.bincount(E[:, 0], minlength=n)[:, None]; soft = (.5 * step(P[:, 2], .34, .52) + .12)[:, None]
for _ in range(16):
    A = np.zeros_like(W); np.add.at(A, E[:, 0], W[E[:, 1]]); W[sk] = (W + (A / np.maximum(count, 1) - W) * soft)[sk]
ear = (kind > .5) & (kind < 2.5); grip = step(loc[:, 0], .0, .16) * ear; L = loc[:, 2] > 0
for name, on in (("earL", L), ("earR", ~L)): q = grip * on; W *= (1 - q)[:, None]; W[:, F.NUM[name]] += q
W[sk] = F.lips(P[sk], W[sk], lip[sk])
def ride(on, **share):
    W[on] = 0
    for k, v in share.items(): W[on, F.NUM[k]] = v[on] if np.ndim(v) else v
def is_(*i): return np.isin(np.round(kind), i)
q, u, w = loc.T; left = (P[:, 0] > 0) * 1.; a, b = step(q, .08, .36), step(q, .42, .76)
ride(is_(3), head=1); ride(is_(6, 7), head=(w > 0) * 1., jaw=(w < 0) * 1.); ride(is_(5), jaw=1 - a, tongue1=a - b, tongue2=b); ride(is_(8, 9), lidL=left, lidR=1 - left)
# the inside of a lip starts with the shares of its rim and then keeps to its jaw
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree
for side in (1, -1):
    grid = np.nonzero(is_(4) & (w == side))[0].reshape(-1, len(M.Q)); mine = sk[(lip[sk] == side) | (lip[sk] == 0)]; find = KDTree(len(mine)); [find.insert(P[i], j) for j, i in enumerate(mine)]; find.balance(); hit = [find.find(P[i]) for i in grid[:, 0]]; assert max(x[2] for x in hit) < 1e-5, "lip and lining do not meet"
    start = W[mine[[x[1] for x in hit]]]; half = .5 * (1 - M.soft(M.rows_of(P[grid[:, 0]])[3], 0, .034)); goal = np.zeros_like(start); goal[:, F.NUM["jaw"]] = half if side > 0 else 1 - half; goal[:, F.NUM["head"]] = 1 - goal[:, F.NUM["jaw"]]
    for j, k in enumerate(step(M.Q, 0, .30)): W[grid[:, j]] = start * (1 - k) + goal * k
# all that lies on the skin goes with the skin under it; hairs, beads, rings and bells stay whole
tree = KDTree(len(sk)); [tree.insert(P[i], j) for j, i in enumerate(sk)]; tree.balance()
def follow(q): near = tree.find_n(q, 5); d = np.array([1 / (h[2] + .003) for h in near]); return d @ W[sk[[h[1] for h in near]]] / d.sum()
def clumps(d):
    e = np.empty(len(d.edges) * 2, np.int32); d.edges.foreach_get("vertices", e); e = e.reshape(-1, 2); g = np.arange(len(d.vertices))
    while True:
        new = g.copy(); np.minimum.at(new, e[:, 0], g[e[:, 1]]); np.minimum.at(new, e[:, 1], g[e[:, 0]]); new = new[new]
        if (new == g).all(): return g
        g = new
def best(W): order = np.argsort(-W, 1)[:, :4]; share = np.take_along_axis(W, order, 1); return order, share / share.sum(1, keepdims=True)
def bind(o):
    """The places, normals and bone shares of a mesh."""
    d = o.data; k = len(d.vertices); q = np.empty(k * 3, np.float32); d.vertices.foreach_get("co", q); q = q.reshape(-1, 3).astype(float); v = np.empty(k * 3, np.float32); d.attributes["nrm"].data.foreach_get("vector", v); S = np.zeros((k, len(F.BONES))); own = np.zeros(k, bool)
    if o is body: own[np.unique(T[is_skin])] = True; own |= kind > .5; S[own] = W[own]
    m = np.empty(len(d.polygons), np.int32); d.polygons.foreach_get("material_index", m); li = np.empty(len(d.loops), np.int32); d.loops.foreach_get("vertex_index", li); hair = np.zeros(k, bool); hair[li.reshape(-1, 3)[m == next((i for i, x in enumerate(d.materials) if x.name == "mane"), -1)].ravel()] = True; g = clumps(d); idx = np.argsort(g, kind="stable"); idx = idx[~own[idx]]; cut = np.nonzero(np.diff(g[idx]))[0] + 1
    for c in np.split(idx, cut):
        if o.name == "donkey_crown": S[c, F.NUM["head"]] = 1
        elif hair[c[0]]: S[c] = follow(q[c[0]])
        elif np.ptp(q[c], axis=0).max() < .09: S[c] = follow(q[c[np.argmin([tree.find(x)[2] for x in q[c]])]])
        else: S[c] = [follow(x) for x in q[c]]
    order, share = best(S); say(o.name, "shares, biggest loss", round(float(1 - np.take_along_axis(S, order, 1).sum(1).min()), 3)); return q, unit(v.reshape(-1, 3).astype(float)), order, share
held = {o.name: bind(o) for o in (body, *gifts)}

def move(o, turns, shift=None):
    """The mesh with some bones turned, as the game does it: turns = {bone: degrees about the side axis (+ = nose down, leg backwards), or (axis, degrees, way)}."""
    B = []
    for i, (name, up, at) in enumerate(F.BONES):
        t = turns.get(name, 0); axis, a, by = t if isinstance(t, tuple) else ((1, 0, 0), t, (0, 0, 0)); r = np.array(Matrix.Rotation(math.radians(a), 3, Vector(axis))); at = np.array(at); m = np.eye(4); m[:3, :3] = r; m[:3, 3] = at - r @ at + np.asarray(by) + (np.asarray(shift or (0, 0, 0)) if i == 0 else 0); B.append(m if up is None else B[up] @ m)
    P, N, order, share = held[o.name]; B = np.array(B); r = lambda A, v: np.einsum("nk,nkij,nj->ni", share, A[order], v); P, N = r(B, np.c_[P, np.ones(len(P))])[:, :3], unit(r(B[:, :3, :3], N)); o.data.vertices.foreach_set("co", P.astype(np.float32).ravel()); o.data.normals_split_custom_set_from_vertices(N.tolist()); o.data.update()
def speak(jaw=0., lift=0., drop=0., wide=0., tip=0., shut=0.):
    """How the mouth stands, as DonkeyRig.Mouth does it. jaw in degrees; wide < 0 = lips pushed forward; tip = tongue up; shut = lids."""
    up, on = V3(0, *F.FN), V3(0, *F.FD); pout, back = max(-wide, 0), max(wide, 0); o = {"jaw": jaw, "lipUp": ((1, 0, 0), -22 * lift, up * .013 * lift + on * (.020 * pout - .004 * lift)), "lipLow": ((1, 0, 0), 7 * drop, up * -.007 * drop + on * .020 * pout), "tongue1": -10 * tip, "tongue2": -24 * tip}
    pivot, turn = V3(*F.BONES[F.NUM["jaw"]][2]), np.array(Matrix.Rotation(math.radians(jaw / 2), 3, "X"))
    for s, n in ((1, "lipL"), (-1, "lipR")): at = V3(*F.BONES[F.NUM[n]][2]); o[n] = ((1, 0, 0), jaw / 2, pivot + turn @ (at - pivot) - at + (on * -.014 + V3(s * .003, 0, 0) + up * .004) * back + (on * .017 - V3(s * .004, 0, 0)) * pout)
    for s, n in ((1, "lidL"), (-1, "lidR")): o[n] = (tuple(M.lid_axis()), math.degrees(M.SHUT_AT - M.OPEN_AT) * s * shut, (0, 0, 0))
    return o
def dressed(where, tag):
    """Shows exactly what the game gets: this mesh with these pictures."""
    m = bpy.data.materials.new("shown"); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; tex = {}
    for k in ("color", "normal", "mask"): x = t.nodes.new("ShaderNodeTexImage"); x.image = bpy.data.images.load(os.path.join(OUT, f"donkey_{k}.jpg"), check_existing=False); x.image.colorspace_settings.name = "sRGB" if k == "color" else "Non-Color"; tex[k] = x
    s = t.nodes.new("ShaderNodeSeparateColor"); t.links.new(tex["mask"].outputs[0], s.inputs[0]); q = t.nodes.new("ShaderNodeNormalMap"); t.links.new(tex["normal"].outputs[0], q.inputs["Color"]); t.links.new(tex["color"].outputs[0], b.inputs["Base Color"]); t.links.new(s.outputs[1], b.inputs["Roughness"]); t.links.new(s.outputs[2], b.inputs["Metallic"]); t.links.new(q.outputs[0], b.inputs["Normal"]); return m
def picture(items, name, eye, to, lens, sun=(50, 235), size=(1200, 900)): real.photo(os.path.join(ROOT, f"Logs/art/donkey_{name}.jpg"), eye, to, lens, size, 48, sun=sun, f=11, exposure=.45)
if {"look", "pose", "talk", "icon"} & set(DO):
    shown = dressed(OUT, "")
    for o in (body, *gifts): o.data.materials.clear(); o.data.materials.append(shown); o.data.polygons.foreach_set("material_index", np.zeros(len(o.data.polygons), np.int32))
    bpy.ops.mesh.primitive_plane_add(size=60); floor = bpy.context.object; real.earth("earth", "9A7A52", "6B4E30"); floor.data.materials.append(bpy.data.materials["earth"])
    CAM = {"side": ((-5.6, -.17, .95), (0, -.17, .77), 90), "quarter": ((-3.6, -4.0, 1.55), (0, -.20, .74), 88), "front": ((-.35, -6.0, 1.25), (0, -.3, .80), 92), "back": ((-3.0, 4.2, 1.55), (0, .0, .78), 92), "head": ((-2.4, -.98, 1.30), (0, -.72, 1.22), 92), "face": ((-1.35, -2.5, 1.40), (0, -.74, 1.20), 96)}
    if "look" in DO:
        for k in [d for d in DO if d in CAM] or CAM: picture(None, k, *CAM[k], sun=(50, 235 if k != "back" else 300))
    if "talk" in DO:
        for k, (eye, to, lens) in {"side": ((-1.9, -1.55, 1.12), (0, -.72, 1.10), 92), "front": ((-.75, -2.55, 1.08), (0, -.74, 1.08), 100)}.items():
            for tag, m in {"shut": {}, "a": dict(jaw=6, lift=.7, drop=.8), "o": dict(jaw=3.6, lift=.2, drop=.3, wide=-1), "i": dict(jaw=1.6, lift=.9, drop=.7, wide=1, tip=.6), "bray": dict(jaw=11, lift=1.2, drop=1, wide=.4, tip=.3, shut=.45), "blink": dict(shut=1)}.items(): [move(o, speak(**m)) for o in (body, *gifts)]; picture(None, f"talk_{k}_{tag}", eye, to, lens, size=(800, 600))
        [move(o, {}) for o in (body, *gifts)]
    if "pose" in DO:
        for k, (tr, sh) in {"graze": (dict(body=6, neck1=50, neck2=52, neck3=6, neck4=-33, head=-48, armL=-17, armR=5, thighL=-5, thighR=-5, tail1=-6), None), "step": (dict(armL=-20, kneeL=46, footL=34, armR=16, footR=-16, thighR=-22, shinR=26, hockR=-28, toeR=24, thighL=16, shinL=-8, hockL=4, neck1=4, neck2=3), None)}.items():
            [move(o, tr, sh) for o in (body, *gifts)]; picture(None, "pose_" + k, (-5.4, -1.6, 1.05), (0, -.25, .68), 86)
        [move(o, {}) for o in (body, *gifts)]
    bpy.data.objects.remove(floor)
    if "icon" in DO:   # the small picture in the game's windows
        i = bpy.context.scene.render; i.film_transparent = True; i.image_settings.file_format = "PNG"; i.image_settings.color_mode = "RGBA"; path = os.path.join(ROOT, "Assets/UI/icon_donkey.png"); real.photo(path, (-1.75, -2.75, 1.42), (-.02, -.57, 1.185), 96, (576, 576), 96, sun=(48, 225), f=16, exposure=.85)
        im = bpy.data.images.load(path); im.scale(192, 192); im.filepath_raw = path; im.file_format = "PNG"; im.save()
    say("pictures")
if "export" in DO:
    for o in (body, *gifts):
        d = o.data; _, _, od, sh = held[o.name]
        li = np.empty(len(d.loops), np.int32); d.loops.foreach_get("vertex_index", li)
        for i, v in enumerate((od[:, :2], sh[:, :2], od[:, 2:], sh[:, 2:])): d.uv_layers.new(name=f"bones{i}").data.foreach_set("uv", v.astype(np.float32)[li].ravel())
        d.uv_layers.active_index = 0; o.hide_render = False; real.export(o, os.path.join(ROOT, "Assets/Models"))
    open(os.path.join(ROOT, "Assets/Models/donkey_rig.txt"), "w", newline="\n").write("".join(f"{nm} {-1 if up is None else up} {-x:.4f} {z:.4f} {-y:.4f}\n" for nm, up, (x, y, z) in F.BONES))
say("DONE")
