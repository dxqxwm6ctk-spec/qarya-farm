"""Grandma for the game, on the same bones as grandpa: a black robe with cross-stitch on breast, cuffs, skirt and hem, a woven belt, and a white cloth over grey hair.
First Art/teta_clothes.py, and Art/jiddo_skin.py with WHO=teta. Run: blender -b --factory-startup -P Art/build_real_teta.py -- [look] [face] [export] [portrait] [mode:frame:side ...]"""
import os; os.environ["WHO"] = "teta"
import bpy, numpy as np, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import build_real_jiddo as B, teta_clothes, jiddo_clothes as T, human_form as H, real
from build_real_jiddo import V, TAU, Near, put, join, parts, normals, tris, say, unit, step, DO, ROOT
STITCH = .0026; RUN = 256 * STITCH; row = lambda r: 1 - np.asarray(r, float) / 256       # the picture of the embroidery: 256 stitches each way (cloth.py, tatreez)
BLACK = V(.024, .024, .038); SIZE = .94                                                # she is a head shorter than he

def outward(F, P, way):
    """Turns faces so that they look along way."""
    F = np.array(F); n = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); bad = (n * way[F].mean(1)).sum(1) < 0; F[bad] = F[bad][:, ::-1]; return F
def cut(name, P, F, uv, mat, N, shade):
    """Only some faces of a net, with their own corners in the picture."""
    use, to = np.unique(F, return_inverse=True); put(name, P[use], to.reshape(F.shape), uv.reshape(-1, 2), mat, N[use], shade, True)
def skirt():
    d = T.load("robe"); n, m = d["shape"].astype(int); Q = d["P"].astype(float).reshape(n, m, 3); uv = d["uv"].reshape(n, m, 2); z = Q[..., 2].mean(1); long = -uv[:, 0, 1]; cols = np.arange(0, m + 1, 2); roll = cols % m
    top, band = int(np.argmin(np.abs(z - 1.066))), int(np.argmin(np.abs(long - (long[-1] - 72 * STITCH)))); rows = np.r_[np.round(np.linspace(top, band, 26)).astype(int), np.round(np.linspace(band, n - 1, 9)).astype(int)[1:]]; G = Q[rows][:, roll]; a, b = G.shape[:2]; F = T.grid(a, b, False); N = normals(G.reshape(-1, 3), F).reshape(a, b, 3); N[:, 0] = N[:, -1] = unit(N[:, 0] + N[:, -1]); L = long[rows]
    w = np.linalg.norm(np.diff(G, axis=1), axis=-1); U = np.concatenate((np.zeros((a, 1)), np.cumsum(w, 1)), 1); share = U[-1] / U[-1, -1]; turns = round(U[-1, -1] / RUN * 4) / 4; i, j = F[:, 0] // b, F[:, 0] % b; c = F % b; r = F // b
    hem = i >= 25; stripe = np.full(len(F), -1)
    for s in (7, 22, 36, 88 - 11, 88 - 26, 88 - 40): stripe[(j >= s) & (j < s + 4) & ~hem] = s
    P, N = G.reshape(-1, 3), N.reshape(-1, 3); wave = np.stack((share[c] * turns, row(200) + (L[-1] - L[r]) / STITCH / 256 - row(0) * 0), -1); wave[..., 1] = np.clip(wave[..., 1], row(199.6), row(128.4)); cut("hem", P, F[hem], wave[hem], "tatreez", N, V(1, 1, 1)); k = stripe >= 0; along = np.stack((L[r] / RUN, row(231.6) + (c - stripe[:, None]) / 4 * (31.2 / 256)), -1); cut("stripes", P, F[k], along[k], "tatreez", N, V(1, 1, 1)); rest = ~hem & ~k
    cut("skirt", P, F[rest], np.stack((U[r, c], -L[r]), -1)[rest] / .04, "cotton", N, BLACK)
    # The hem has a thin inner side.
    e = np.arange((a - 1) * b, a * b); inn = P[e] - N[e] * .003; up = P[e] - N[e] * .003 + (0, 0, .03); R = np.concatenate((P[e], inn, up)); put("hem_in", R, outward(T.grid(3, b, False), R, np.concatenate((-N[e] - (0, 0, 1.5), -N[e] - (0, 0, .4), -N[e]))), np.tile(np.c_[share * 40, share * 0], (3, 1)), "cotton", None, BLACK * .7)
    for q in ("hem", "stripes", "skirt", "hem_in"): parts[q]["W"] = B.body_shares(parts[q]["P"])
    say("skirt", sum(len(parts[q]["F"]) for q in ("hem", "stripes", "skirt", "hem_in")) * 2, "triangles"); return G
def bodice():
    d = T.load("jacket"); P0, Q, F = d["start"].astype(float), d["P"].astype(float), d["F"]; sleeve = d["sleeve"] > .5; C = T.coat_clay(.008); Q = T.calm(Q, F, 10); N = normals(Q, F); near = Near(P0); u1 = d["uv"].astype(float); L, G = B.lighter(Q, F, .34)
    on = Near(Q); LP0, LN, LU1 = on.mix(L, P0, N, u1, k=3, soft=.0005); LN = unit(LN); LS = on.mix(L, sleeve * 1., k=1)[0] > .5; T1, _, A1 = T.arm_way(LP0); corner = np.zeros((len(G), 3, 2)); arm = LS[G].sum(1) >= 2; a = A1[G]; a = a[:, :1] + (a - a[:, :1] + math.pi) % TAU - math.pi; s = np.sign(LP0[G][:, :, 0].mean(1))[:, None]; corner[arm] = np.stack((s * (a * .062 + 1.2), -T1[G]), -1)[arm]
    c = LU1[G]; flip = (np.sign(c[..., 0]) != s) & (np.abs(c[..., 0]) > .2); wide = np.abs(c[..., 0]).max(1, keepdims=True) + .004; c = np.stack((np.where(flip, s * (2 * wide - np.abs(c[..., 0])), c[..., 0]), c[..., 1]), -1); corner[~arm] = c[~arm]; put("coat", L, G, corner.reshape(-1, 2) / .04, "cotton", LN, BLACK, True)
    B.turned("coat_rim", L, LN, G, LU1 / .04, .0030, .035, "cotton", on, Q, N, u1 / .04); parts["coat_rim"]["shade"] = parts["coat_rim"]["shade"] * BLACK; rp = parts["coat_rim"]["P"]; rs, rl = on.mix(rp, P0, sleeve * 1., k=1); start, own = np.concatenate((LP0, rs)), np.concatenate((LS, rl > .5)); join("jacket", ["coat", "coat_rim"]); q = parts["jacket"]
    W = B.sleeve_shares(start, B.body_shares(q["P"], False), own); t, dd, _ = T.arm_way(start); q["W"] = W = B.softer(W, tris(q["F"]), (t < .20) & (dd < .16) & (start[:, 2] > 1.10), 14); base = Near(start)
    def sewn(name, S, off, faces, uv, way):
        S, _ = C.onto(np.asarray(S, float).reshape(-1, 3), 0, 8); b0, q_, n = near.mix(S, P0, Q, N, k=6, soft=.004); n = unit(n); P = q_ + (S - b0) + n * np.asarray(off, float).reshape(-1)[:, None]; put(name, P, outward(faces, P, way), uv, "tatreez", None, V(1, 1, 1)); parts[name]["W"] = base.mix(S, W, k=5, soft=.004)[0]
    X, Z = np.linspace(-56 * STITCH * .94, 56 * STITCH * .94, 17), np.linspace(1.424, 1.128, 20); x, z = np.meshgrid(X, Z); y = np.linspace(-.26, .02, 141); D = C.at(np.stack([np.stack((x, np.full(x.shape, q_), z), -1) for q_ in y])); y = y[np.argmax(D < 0, 0)]; off = np.full(x.shape, .0030); off[0] = off[-1] = off[:, 0] = off[:, -1] = .0012; dist = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.stack((y[:, 8], Z), 1), axis=0), axis=1))]
    sewn("breast", np.stack((x, y, z), -1), off, T.grid(20, 17, False), np.stack((.6 / 256 + (x - X[0]) / (X[-1] - X[0]) * (110.8 / 256), np.repeat(row(.6 + dist / dist[-1] * 126.8)[:, None], 17, 1)), -1).reshape(-1, 2), np.tile(V(0, -1, 0), (x.size, 1)))
    A0, E, W_ = V(.150, .021, 1.385), H.J["foreL"], H.J["handL"]; e = unit(W_ - E); far = np.linalg.norm(W_ - E); t = np.linspace(far * .97 - .0015 - 77 * STITCH, far * .97 - .0015, 15); an = np.linspace(0, TAU, 25); side = unit(np.cross(e, (0, 1, 0))); up = np.cross(side, e); ring = side * np.cos(an)[:, None] + up * np.sin(an)[:, None]; S = E + e * t[:, None, None] + ring[None] * .068; off = np.full((15, 25), .0028); off[0] = .0010
    for k in (1, -1): sewn("cuff" + "rl"[k > 0], S * (k, 1, 1), off, T.grid(15, 25, False), np.stack(np.broadcast_arrays((112.3 + 143.4 * an / TAU)[None] / 256, row(np.linspace(47.3, 124, 15))[:, None]), -1).reshape(-1, 2), np.broadcast_to(ring[None] * (k, 1, 1), S.shape).reshape(-1, 3))
    say("bodice", len(G), "triangles"); return Q[~sleeve]
def belt(G, Q):
    """A woven band wound round her waist, with one end hanging at her left side."""
    prof = V((1.000, .0010), (1.002, .0058), (1.012, .0084), (1.022, .0074), (1.026, .0062), (1.036, .0092), (1.046, .0080), (1.050, .0064), (1.060, .0088), (1.070, .0056), (1.072, .0010)); P = np.concatenate((G.reshape(-1, 3), Q)); a = np.linspace(0, TAU, 73); th = np.arctan2(P[:, 0], -P[:, 1]); R = np.hypot(P[:, 0], P[:, 1]); out = []
    for h in (1.004, 1.036, 1.068): out.append([R[(np.abs((th - b + math.pi) % TAU - math.pi) < .07) & (np.abs(P[:, 2] - h) < .016)].max() for b in a[:-1]])
    k = np.exp(-np.arange(-4, 5) ** 2 / 6.); k /= k.sum(); out = np.array([np.convolve(np.r_[o[-4:], o, o[:4]], k, "valid") for o in np.array(out)]);  rad = np.stack([np.interp(h, (1.004, 1.036, 1.068), out[:, j]) for h, _ in prof for j in range(72)]).reshape(len(prof), 72); rad = np.c_[rad, rad[:, :1]] + prof[:, 1:] * 1.1; rad[0] -= .010; rad[-1] -= .030; tilt_ = .006 * np.cos(a) - .004 * np.sin(a)
    S = np.stack((rad * np.sin(a), -rad * np.cos(a), prof[:, :1] - tilt_ + .0025 * np.sin(3 * a + prof[:, :1] * 60)), -1); arc = np.r_[0, np.cumsum(np.hypot(np.diff(rad[5] * np.sin(a)), np.diff(rad[5] * np.cos(a))))]; turns = round(arc[-1] / RUN * 16) / 16; put("belt", S.reshape(-1, 3), outward(T.grid(len(prof), 73, False), S.reshape(-1, 3), unit(S * (1, 1, 0)).reshape(-1, 3)), np.stack(np.broadcast_arrays((arc / arc[-1] * turns)[None], row(np.linspace(255.6, 232.4, len(prof)))[:, None]), -1).reshape(-1, 2), "tatreez", None, V(1, 1, 1))
    # the hanging end and the knot
    g = Near(G.reshape(-1, 3)); GN = normals(G.reshape(-1, 3), T.grid(*G.shape[:2], False)); parts["belt"]["W"] = B.body_shares(parts["belt"]["P"], False); z = np.linspace(1.030, .700, 16); b0 = .66; x = np.linspace(-1, 1, 5); rr = np.interp(b0, a, rad[5]); C0 = []
    for i, h in enumerate(z):
        t = i / 15; at = V(math.sin(b0) * rr, -math.cos(b0) * rr, h); p, n = g.mix(at[None], G.reshape(-1, 3), GN, k=8, soft=.01); n = unit(n[0] * (1, 1, 0)); base = V(p[0, 0], p[0, 1], h) + n * (.012 - .004 * t); s = unit(np.cross(V(0, 0, 1), n)); half = np.interp(t, (0, .08, .25, 1), (.012, .015, .024, .027)); C0.append([base + s * (q * half + .006 * math.sin(t * 5)) + n * (.0035 * math.cos(q * 4 + t * 6) + .004 * (1 - min(t * 6, 1))) for q in x])
    C0 = np.array(C0); n = np.broadcast_to(unit(V(math.sin(b0), -math.cos(b0), 0)), (80, 3)); put("end", C0.reshape(-1, 3), outward(T.grid(16, 5, False), C0.reshape(-1, 3), n), np.stack(np.broadcast_arrays((1.030 - z)[:, None] / RUN, row(244 - x * 11.4)[None]), -1).reshape(-1, 2), "tatreez", None, V(1, 1, 1))
    u, v = np.linspace(0, TAU, 13), np.linspace(-1, 1, 7); c = V(math.sin(b0) * (rr + .006), -math.cos(b0) * (rr + .006), 1.034); n = unit(V(math.sin(b0), -math.cos(b0), 0)); s = np.cross(V(0, 0, 1), n); sph = np.array([[s * math.cos(p) * math.sqrt(1 - q * q * .98) * .019 + V(0, 0, 1) * q * .023 + n * math.sin(p) * math.sqrt(1 - q * q * .98) * .012 for p in u] for q in v]); put("knot", (c + sph).reshape(-1, 3), outward(T.grid(7, 13, False), (c + sph).reshape(-1, 3), sph.reshape(-1, 3)), np.stack(np.broadcast_arrays((u / TAU * .12)[None], row(244 + v * 5)[:, None]), -1).reshape(-1, 2), "tatreez", None, V(1, .95, .95))
    for q in ("end", "knot"): parts[q]["W"] = B.body_shares(parts[q]["P"], q == "end")
def dark_shoes(): B.shoes(); parts["shoes"]["shade"] *= V(.16, .22, .34); parts["trousers"]["shade"] *= BLACK * 1.6
B.GROUPS = {"teta_robe": ("skirt", "hem_in", "jacket", "trousers"), "teta_stitch": ("hem", "stripes", "breast", "cuffl", "cuffr", "belt", "end", "knot"), "teta_scarf": ("shemagh",), "teta_parts": ("shoes",), "teta_skin": ("skin",), "teta_hair": ("hair",)}
if __name__ == "__main__":
    G = skirt(); Q = bodice(); belt(G, Q); B.shemagh(24, "veil"); dark_shoes(); B.skin(); B.bind(); [B.tuck(n) for n in ("jacket", "breast", "cuffl", "cuffr")]; B.shadows(); say("triangles:", {n: sum(len(f) - 2 for f in q["F"]) for n, q in parts.items()}, "together", sum(sum(len(f) - 2 for f in q["F"]) for q in parts.values()))
    if "face" in DO: B.look("dressed", [((-.55, -1.75, 1.66), (0, 0, 1.52), 105, (760, 1150)), ((-.05, -1.9, 1.62), (0, 0, 1.56), 135, (760, 1150)), ((.75, -1.6, 1.60), (0, 0, 1.52), 105, (760, 1150))], sun=(38, 322))
    if "look" in DO: B.look("dressed", [((-1.3, -4.2, 1.35), (0, 0, .88), 62, (760, 1150)), ((-.55, -1.75, 1.60), (0, 0, 1.33), 60, (900, 1150)), ((3.4, 2.6, 1.5), (0, 0, .88), 62, (760, 1150))])
    if "portrait" in DO:
        keep = {n: parts[n]["P"].copy() for n in ("skin", "hair")}
        for n in keep: q = parts[n]; q["P"] = q["P"] + .60 * q["S"]["smile"] + .35 * q["S"]["squint"] + .15 * q["S"]["brows"] + .12 * q["S"]["blink"]
        B.stand(None, ()); bpy.context.scene.render.film_transparent = True; real.photo(os.path.join(ROOT, "Logs/teta/portrait.png"), (-.42, -2.3, 1.60), (0, 0, 1.560), 185, (1024, 1024), 128, sun=(38, 322), f=16, exposure=.42); T.fresh()
        for n, p in keep.items(): parts[n]["P"] = p
    for i, w in enumerate([w for w in DO if ":" in w]):
        mode, frame, side = (w + ":front").split(":")[:3]; R, at = B.recorded(mode, int(frame)); at = at / SIZE; mid = at[B.NUM["hips"]] * (1, 1, 0) + (0, 0, .90); eye = dict(front=(-3.0, -3.2, .75), side=(-4.3, .2, .45), back=(2.6, 3.4, .75), left=(3.0, -3.2, .75))[side]
        B.look("still", [(tuple(mid + eye), tuple(mid), 58, (760, 1150))], (R, at)); os.replace(os.path.join(ROOT, "Logs/teta/still_0.jpg"), os.path.join(ROOT, f"Logs/teta/dressed_{i}.jpg"))
    if "export" in DO:
        for q in parts.values():
            q["P"] = q["P"] * SIZE
            if "S" in q: q["S"] = {k: v * SIZE for k, v in q["S"].items()}
        B.BONES[:] = [(n, up, at * SIZE) for n, up, at in B.BONES]; B.export()
