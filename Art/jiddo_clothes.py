"""Grandpa's clothes, cut to his body and then let hang: real cloth falls into its own folds.
Run: blender -b --factory-startup -P Art/jiddo_clothes.py -- <robe jacket shemagh ...>     -> Logs/jiddo/<piece>.npz (places, faces, cloth coordinates in metres)"""
import bpy, numpy as np, sys, os, math, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); import human_form as H
from sculpt import curve, unit
OUT = os.path.join(HERE, "..", "Logs", H.WHO); os.makedirs(OUT, exist_ok=True)
TAU = 2 * math.pi

# ---------- Blender as a tailor's dummy ----------
def fresh():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
def thing(name, P, F):
    m = bpy.data.meshes.new(name); m.from_pydata(np.asarray(P, float).tolist(), [], F.tolist() if isinstance(F, np.ndarray) else [list(map(int, f)) for f in F]); m.update(); o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); return o
def solid(name, P, F, thick=.004, grip=8):
    o = thing(name, P, F); o.modifiers.new("solid", "COLLISION"); c = o.collision; c.thickness_outer = thick; c.thickness_inner = .02; c.cloth_friction = grip; c.damping = .2; return o
def hang(name, P, F, pins, frames, stiff=15, bend=.5, mass=.2, air=1.5, quality=8, gap=.003, own=.0025, selfish=True, rest=None, shrink=0., pull=None, still=.0, shear=5.):
    """Lets the cloth fall for some frames. pins: 0..1 how firmly each place is held. rest: the shape in which it would be without tension.
    pull: places to which the held ones are drawn, and in how many frames."""
    o = thing(name, P, F); g = o.vertex_groups.new(name="pin")
    for w in np.unique(np.round(pins, 2)):
        if w > 0: g.add(np.where(np.round(pins, 2) == w)[0].tolist(), float(w), "REPLACE")
    if rest is not None:
        o.shape_key_add(name="Basis"); k = o.shape_key_add(name="rest"); k.data.foreach_set("co", np.asarray(rest, np.float32).ravel()); k.value = 0
    if pull is not None:
        if rest is None: o.shape_key_add(name="Basis")
        k = o.shape_key_add(name="pull"); k.data.foreach_set("co", np.asarray(pull[0], np.float32).ravel()); k.value = 0; k.keyframe_insert("value", frame=1); k.value = 1; k.keyframe_insert("value", frame=1 + pull[1])
    m = o.modifiers.new("cloth", "CLOTH"); s = m.settings; s.quality = quality; s.mass = mass; s.air_damping = air; s.tension_stiffness = s.compression_stiffness = stiff; s.shear_stiffness = shear; s.bending_stiffness = bend; s.bending_model = "ANGULAR"
    s.tension_damping = s.compression_damping = 5; s.shear_damping = 5; s.bending_damping = .5; s.vertex_group_mass = "pin"; s.pin_stiffness = 1; s.shrink_min = shrink
    if rest is not None: s.rest_shape_key = o.data.shape_keys.key_blocks["rest"]
    c = m.collision_settings; c.use_collision = True; c.distance_min = gap; c.collision_quality = 3; c.use_self_collision = selfish; c.self_distance_min = own; c.self_friction = 5
    m.point_cache.frame_start = 1; m.point_cache.frame_end = frames + 1; sc = bpy.context.scene; sc.frame_start = 1; sc.frame_end = frames + 1; t = time.time(); last = np.asarray(P, float)
    for f in range(1, frames + 2):
        sc.frame_set(f); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = np.empty(len(e.data.vertices) * 3, np.float32); e.data.vertices.foreach_get("co", q); q = q.reshape(-1, 3)
        if f % 10 == 0: print(f"{name} frame {f}: moves {np.abs(q - last).max() * 1000:.1f} mm, {time.time() - t:.0f} s", flush=True)
        if still and f > 20 + (pull[1] if pull else 0) and np.abs(q - last).max() < still: break
        last = q.astype(float)
    return last
def calm(P, F, turns, keep_=None, up=.5, back=-.52):
    """Takes the zigzag of the net out of a hanging cloth without making it smaller. keep_: 0..1, how much a place stays as it is."""
    e = np.unique(np.sort(np.concatenate([np.array([(f[i], f[(i + 1) % len(f)]) for i in range(len(f))]) for f in F]) if not isinstance(F, np.ndarray) else np.concatenate([F[:, [i, (i + 1) % F.shape[1]]] for i in range(F.shape[1])]), 1), axis=0)
    e = e[e[:, 0] != e[:, 1]]; P = np.array(P, float); r, u = rim_of(F, len(P)); e = np.concatenate((np.repeat(e[~(r[e[:, 0]] | r[e[:, 1]])], 1, 0), e[r[e[:, 0]] ^ r[e[:, 1]]], u)); a, b = np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]]
    ok = ~r[a] | np.isin(np.sort(np.c_[a, b], 1) @ (len(P), 1), np.sort(u, 1) @ (len(P), 1)); a, b = a[ok], b[ok]; n = np.bincount(a, minlength=len(P)).astype(float)   # an edge follows only itself
    for t in range(turns):
        for k in (up, back):
            S = np.zeros_like(P); np.add.at(S, a, P[b]); d = (S / np.maximum(n, 1)[:, None] - P) * k; P += d if keep_ is None else d * (1 - keep_)[:, None]
    return P
def rim_of(F, n):
    """Places on the edge of a net, and its open edges."""
    e = np.sort(np.concatenate([np.array([(f[i], f[(i + 1) % len(f)]) for i in range(len(f))]) for f in F]), 1); u, c = np.unique(e, axis=0, return_counts=True); u = u[(c == 1) & (u[:, 0] != u[:, 1])]; r = np.zeros(n, bool); r[np.unique(u)] = True; return r, u
def grid(rows, cols, closed=True):
    """Faces of a net of places numbered row by row; closed: the last column meets the first."""
    n = cols if closed else cols - 1; i, j = np.mgrid[0:rows - 1, 0:n]; a, b = i * cols + j, i * cols + (j + 1) % cols; return np.stack((a, a + cols, b + cols, b), -1).reshape(-1, 4)
def keep(name, P, F, **more): np.savez_compressed(os.path.join(OUT, name + ".npz"), P=np.asarray(P, np.float32), F=np.asarray(F, np.int32), **{k: np.asarray(v, np.float32) for k, v in more.items()}); print("KEPT", name, len(P), "places,", len(F), "faces", flush=True)
def load(name): d = np.load(os.path.join(OUT, name + ".npz")); return {k: d[k] for k in d.files}
def outline(C, z, cols, off, inside=(0, .0)):
    """How far the body reaches in every direction from its middle at one height, plus off: a string pulled round it."""
    th = np.linspace(0, TAU, cols, endpoint=False); d = np.stack((np.sin(th), -np.cos(th)), 1); r = np.linspace(.02, .40, 200); Q = np.zeros((cols, len(r), 3)); Q[..., :2] = np.array(inside) + d[:, None] * r[None, :, None]; Q[..., 2] = z
    v = C.at(Q); hit = np.array([r[np.where(v[i] < 0)[0].max()] if (v[i] < 0).any() else .05 for i in range(cols)]) + off
    # The hull, so that the string does not dip between the legs.
    pts = np.array(inside) + d * hit[:, None]; s = np.max(np.einsum("ij,kj->ki", pts - np.array(inside), d), axis=1); near = (d @ d.T); wide = np.where(near > .02, s[None] / np.maximum(near, .02), 9); return th, wide.min(1)

HEM = .092
def robe():
    """The thobe, one piece from the chest to the ankles, cut straight and a little wider below. It hangs from chest, belly and seat in a few long folds."""
    C = H.body(.008, arms=False, head=False); cols, top = 176, 1.425; rows = 150; rng = np.random.default_rng(7); z = np.linspace(top, HEM, rows); th = np.linspace(0, TAU, cols, endpoint=False)
    zs = np.linspace(top, .30, 40); base = np.maximum.accumulate(np.stack([outline(C, q, cols, .007, (0, .01))[1] for q in zs]), axis=0); R = np.stack([np.interp(-z, -zs, base[:, j]) for j in range(cols)], 1)
    soft = lambda A, n, ax: np.apply_along_axis(lambda r: np.convolve(np.pad(r, n, mode="wrap" if ax else "edge"), (lambda k: k / k.sum())(np.exp(-np.arange(-n, n + 1) ** 2 / (n * n * .18))), "valid"), ax, A)
    R = np.maximum(soft(soft(R, 9, 1), 9, 0), R - .003); down = np.clip((1.16 - z) / (1.16 - HEM), 0, 1)[:, None]; R = R + .004 + .040 * down ** 1.3
    wob = lambda n, a: sum(rng.normal(0, a) * np.sin(q * th + rng.uniform(0, TAU)) for q in range(1, n)); p1, p2 = wob(4, .7), wob(4, .6); a1 = 1 + .5 * np.clip(wob(5, .5), -1, 1); start = np.clip((1.16 + .10 * np.clip(wob(6, .6), -1, 1)[None] - z[:, None]) / .8, 0, 1)
    R = R + start ** .8 * (.020 * a1 * np.cos(7 * th + p1) + .008 * np.cos(12 * th + p2)); P = np.stack((R * np.sin(th), .01 - R * np.cos(th), np.repeat(z[:, None], cols, 1)), -1).reshape(-1, 3); F = grid(rows, cols)
    bp, bf = C.skin(); solid("body", bp, bf, .003, 6); pins = np.repeat(np.clip((z - 1.385) / .02, 0, 1), cols); G = P.reshape(rows, cols, 3); long = np.r_[0, np.cumsum(np.linalg.norm(np.diff(G, axis=0), axis=-1).mean(1))]; wide = np.linalg.norm(np.roll(G, -1, 1) - G, axis=-1)
    print("round the chest %.2f m, at the hem %.2f m" % (wide[8].sum(), wide[-1].sum())); Q = hang("robe", P, F, pins, 75, stiff=22, bend=.30, mass=.28, air=2.2, quality=6, still=.0005)
    u = np.cumsum(wide, 1) - wide; u = u - u[:, [cols // 2]] ; keep("robe", Q, F, uv=np.stack((u, np.repeat(-long[:, None], cols, 1)), -1).reshape(-1, 2), shape=(rows, cols))

# ---------- jacket ----------
COAT = [(.690, -.186, .190, .240), (.780, -.182, .188, .234), (.880, -.176, .184, .226), (.960, -.172, .172, .214), (1.040, -.172, .152, .204), (1.120, -.168, .142, .198), (1.200, -.158, .142, .198), (1.280, -.144, .150, .202), (1.340, -.130, .154, .200), (1.390, -.108, .150, .176), (1.430, -.082, .136, .130), (1.470, -.066, .112, .090), (1.510, -.066, .096, .078)]
GAP = [(.735, .080), (.775, .062), (.84, .051), (.95, .044), (1.10, .040), (1.25, .043), (1.38, .050), (1.44, .058), (1.52, .072)]   # half the opening in front
HIP = .755   # height of its hem
SLEEVE = .0165
def coat_clay(fine=.0105):
    C = H.Clay(H.run(0, .56, fine), H.run(-.26, .26, fine), H.run(.60, 1.62, fine)); C.loft(H.Spine.between([(f, z, b, z, w, 0, 2.2, 2.2) for z, f, b, w in COAT]), .02, (.05, .03)); H.limb(C, H.NECK, .05, .016); H.limb(C, H.ARM, .035, SLEEVE); return C
def arm_way(P):
    """How far along the arm, how far from its middle, and the angle round it."""
    L = [H.V(.150, .021, 1.385), H.J["foreL"], H.J["handL"], H.V(.455, -.010, .87)]; X = np.c_[np.abs(P[:, 0]), P[:, 1:]]; best = np.full(len(P), 9.); T = np.zeros(len(P)); A = np.zeros(len(P)); run = 0
    for a, b in zip(L[:-1], L[1:]):
        e = b - a; n = np.linalg.norm(e); e = e / n; t = np.clip((X - a) @ e, 0 if a is not L[0] else -.2, n if b is not L[-1] else 9); q = X - a - t[:, None] * e; d = np.linalg.norm(q, axis=1); side = unit(np.cross(e, (0, 1, 0))); up = np.cross(side, e); hit = d < best; best = np.where(hit, d, best); T = np.where(hit, run + t, T); A = np.where(hit, np.arctan2(q @ up, q @ side), A); run += n
    return T, best, A
def jacket():
    C = coat_clay(); P, F = C.skin(); T, D, A = arm_way(P); ax = np.abs(P[:, 0]); sleeve = np.where(P[:, 2] > 1.30, ax > .168, (D < .083) & (ax > .150) & (T > .08))
    gap = np.interp(P[:, 2], *np.array(GAP).T); fine = .0105; hand = unit(H.J["handL"] - H.J["foreL"]); X = np.c_[ax, P[:, 1:]]; end = (X - H.J["foreL"]) @ hand - np.linalg.norm(H.J["handL"] - H.J["foreL"]) * .97
    neck = P[:, 2] - (1.462 + .30 * (P[:, 1] + .01)); out = (~sleeve & (P[:, 1] < -.03) & (ax < gap)) | (~sleeve & (P[:, 2] < HIP)) | (sleeve & (end > 0)) | (~sleeve & (neck > 0))
    F = F[~out[F].any(1)]; used = np.unique(F); new = np.full(len(P), -1); new[used] = np.arange(len(used)); P, F = P[used], new[F]; T, D, A, sleeve, gap, end, neck = (q[used] for q in (T, D, A, sleeve, gap, end, neck))
    # Clean edges: every place on the rim slides onto the line of the cut.
    e = np.sort(np.concatenate([F[:, [i, (i + 1) % 4]] for i in range(4)]), 1); u, n = np.unique(e, axis=0, return_counts=True); rim = np.zeros(len(P), bool); rim[np.unique(u[n == 1])] = True
    front = rim & ~sleeve & (P[:, 1] < -.03) & (np.abs(np.abs(P[:, 0]) - gap) < fine * 1.7); P[front, 0] = np.sign(P[front, 0]) * gap[front]; hem = rim & ~sleeve & (P[:, 2] < HIP + .015); P[hem, 2] = HIP
    cuff = rim & sleeve & (np.abs(end) < fine * 2); s = np.sign(P[cuff, 0]); P[cuff] -= end[cuff][:, None] * np.c_[s * hand[0], np.full(cuff.sum(), hand[1]), np.full(cuff.sum(), hand[2])]; top = rim & ~sleeve & (np.abs(neck) < fine * 2) & ~front; P[top, 2] -= neck[top]
    # Metres of cloth. Round the trunk: along the outline at each height; on the sleeve: round and along the arm.
    cols = 256; zs = np.linspace(.70, 1.50, 40); arcs = []
    for q in zs: th, r = outline(C, q, cols, 0, (0, .015)); p = np.stack((r * np.sin(th), .015 - r * np.cos(th)), 1); l = np.linalg.norm(np.roll(p, -1, 0) - p, axis=1); arcs.append(np.r_[0, np.cumsum(l)])
    arcs = np.array(arcs); a = np.arctan2(np.abs(P[:, 0]), -(P[:, 1] - .015)) / TAU * cols; i = np.clip(np.interp(P[:, 2], zs, np.arange(40)), 0, 38.999); i0 = i.astype(int); f = i - i0; j0 = np.clip(a.astype(int), 0, cols - 1); g = a - j0
    side = lambda k: arcs[k, j0] * (1 - g) + arcs[k, j0 + 1] * g; uv = np.c_[np.sign(P[:, 0]) * (side(i0) * (1 - f) + side(i0 + 1) * f), P[:, 2]]; us = np.c_[np.sign(P[:, 0]) * (A * .062 + 1.2), -T]
    # Sleeves are cut longer than the arm, and the back a little longer than the man: that is where folds come from.
    rest = P.copy(); s = np.sign(P[:, 0]); L = np.clip(T - .10, 0, None) * sleeve; w = unit(H.J["foreL"] - H.J["armL"]); w2 = hand; t1 = np.minimum(L, .17); t2 = np.clip(L - .17, 0, None); more = .065 * t1[:, None] * w + .085 * t2[:, None] * w2; rest += np.c_[more[:, 0] * s, more[:, 1:]]; rest[:, 2] -= np.where(sleeve, 0, (1.40 - P[:, 2]) * .012)
    B = H.body(.010); B.d -= .004; bp, bf = B.skin(); solid("body", bp, bf, .003, 12)
    if not H.HER: r = load("robe"); n, m = r["shape"].astype(int); G = r["P"].reshape(n, m, 3)[::2, ::2]; solid("robe", G.reshape(-1, 3), grid(*G.shape[:2]), .004, 6)
    pins = np.where(~sleeve & (P[:, 2] > 1.405), 1., 0); pins = np.maximum(pins, np.where(cuff, .4, 0)); pins = np.maximum(pins, np.where(front, np.interp(P[:, 2], (1.05, 1.40), (0, .6)), 0))
    if H.HER: pins = np.maximum(pins, hem * 1.)      # held by the belt
    print(len(P), "places"); Q = hang("jacket", P, F, pins, 60, stiff=40, bend=5, mass=.45, air=2.5, quality=6, gap=.004, selfish=False, rest=rest, still=.0005, shear=20)
    keep("jacket", Q, F, uv=uv, us=us, sleeve=sleeve, front=front, rim=rim, start=P)

# ---------- shemagh ----------
HALF, CROWN = .86, .112     # half the long side of the folded cloth, and how far its front edge lies before the crown of the head
def ring_line(k=96):
    """Where the black cord lies: a slanting ring round the head, high on the forehead and lower at the back."""
    a = np.linspace(0, TAU, k, endpoint=False); return np.stack((np.sin(a) * .09, -np.cos(a) * .11, 1.668 + .012 * np.cos(a) - .010 * np.sin(a) ** 2), 1)
def triangle(step):
    """The folded cloth, lying flat: a runs along its front edge, b to the back tip."""
    n = int(round(HALF / step)); ids = {}; P = []; F = []
    for j in range(n + 1):
        for i in range(-(n - j), n - j + 1): ids[i, j] = len(P); P.append((i * step, j * step))
    for (i, j) in list(ids):
        q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; have = [p for p in q if p in ids]
        if len(have) == 4: F.append([ids[p] for p in q])
        elif len(have) == 3: F.append([ids[p] for p in have])
    return np.array(P), F
def shemagh():
    C = H.body(.007); A, F = triangle(.0088); F = [f if len(f) == 4 else f for f in F]; turn = math.radians(-1.2); a, b = A[:, 0] + .010, A[:, 1] - CROWN; P = np.c_[a * math.cos(turn) - b * math.sin(turn), a * math.sin(turn) + b * math.cos(turn), np.full(len(A), 1.728)]
    r = np.linalg.norm(np.c_[a, b], axis=1); P[:, 2] -= .10 * np.clip(r - .06, 0, None) ** 2; bp, bf = C.skin()
    solid("body", bp, bf, .003, 40)
    if os.path.exists(os.path.join(OUT, "jacket.npz")): j = load("jacket"); solid("jacket", j["P"], j["F"], .004, 14)
    pins = np.where(r < .022, .8, 0); flat = np.c_[a, b, np.zeros(len(a))]
    print(len(P), "places"); S = hang("shemagh", P, F, pins, 60, stiff=18, bend=.6, mass=.22, air=2.0, quality=5, gap=.003, own=.004, rest=flat, shear=2.5, still=.0015)
    # The cord presses it to the head all round.
    L = ring_line(180); th = np.arctan2(S[:, 0], -S[:, 1]); want = np.interp(th % TAU, np.linspace(0, TAU, 181), np.r_[L[:, 2], L[0, 2]]); near = (np.abs(S[:, 2] - want) < .012) & (S[:, 2] > 1.60) & (np.hypot(S[:, 0], S[:, 1]) < .19); T = S.copy(); T[near] = C.onto(S[near], .0035, 12)[0]; hold = np.where(near, 1., 0)
    # Pushed back from the face at the temples, behind which it hangs down free.
    rim = (A[:, 1] < .075) & (S[:, 2] < 1.662) & (S[:, 2] > 1.47) & (np.abs(S[:, 0]) > .02); w = np.clip(1 - A[:, 1] / .075, 0, 1) * np.interp(S[:, 2], (1.47, 1.53, 1.64, 1.662), (0, 1, 1, .6)); side = np.sign(S[:, 0]); edge = np.interp(S[:, 2], (1.47, 1.54, 1.60, 1.66), (-.058, -.046, -.040, -.052)); wide = np.interp(S[:, 2], (1.47, 1.54, 1.60, 1.66), (.092, .092, .088, .074))
    go = np.c_[side * wide - S[:, 0], edge + A[:, 1] * .8 - S[:, 1], np.zeros(len(S))] * w[:, None]; T[rim & ~near] = (S + go)[rim & ~near]; hold[rim & ~near] = np.where(w[rim & ~near] > .25, .45, 0)
    print("under the cord:", near.sum(), "places, pulled in by", np.round(np.linalg.norm(T - S, axis=1)[near].max() * 1000), "mm")
    for o in list(bpy.data.objects):
        if o.name == "shemagh": bpy.data.objects.remove(o, do_unlink=True)
    Q = hang("shemagh", S, F, hold, 45, stiff=18, bend=.6, mass=.22, air=2.5, quality=5, gap=.003, own=.004, rest=flat, shear=2.5, pull=(T, 12), still=.0008)
    q = math.sqrt(.5); keep("shemagh", Q, [f if len(f) == 4 else [*f, f[-1]] for f in F], uv=np.c_[(A[:, 0] + A[:, 1]) * q, (A[:, 1] - A[:, 0]) * q], flat=A, under=near)

VIEWS = {"all": [(-20, (0, 0, .85), 4.2), (65, (0, 0, .85), 4.2), (160, (0, 0, .85), 4.2)], "top": [(-15, (0, 0, 1.45), 1.9), (50, (0, 0, 1.45), 1.9), (165, (0, 0, 1.45), 1.9)]}
def shot(names, path, eyes, size=900):
    """A plain picture of some pieces, to judge the folds."""
    sc = bpy.context.scene; fresh(); tone = {"robe": (.80, .74, .62), "jacket": (.20, .14, .10), "shemagh": (.72, .16, .14), "chest": (.80, .74, .62)}
    for n in names:
        if n == "body": P, F = H.body(.008).skin()
        else: d = load(n); P, F = d["P"], [list(dict.fromkeys(f.tolist())) for f in d["F"]]
        o = thing(n, P, F); m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*tone.get(n, (.45, .29, .20)), 1); b.inputs["Roughness"].default_value = .85; o.data.materials.append(m)
        for f in o.data.polygons: f.use_smooth = True
        if n != "body": s = o.modifiers.new("thick", "SOLIDIFY"); s.thickness = .0016
    w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.55, .62, .72, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .28; sc.world = w
    l = bpy.data.lights.new("sun", "SUN"); l.energy = 2.6; l.angle = .03; lo = bpy.data.objects.new("sun", l); lo.rotation_euler = (math.radians(52), 0, math.radians(-62)); sc.collection.objects.link(lo)
    fl = thing("floor", [(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [(0, 1, 2, 3)]); cam = bpy.data.cameras.new("c"); cam.lens = 70; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    from mathutils import Vector
    sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = int(size * .72), size; sc.view_settings.view_transform = "AgX"
    p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices(); [setattr(d, "use", d.type == "OPTIX") for d in p.devices]; sc.cycles.device = "GPU"
    for i, (eye, at, far) in enumerate(eyes):
        a = math.radians(eye); at = Vector(at); co.location = at + Vector((math.sin(a) * far, -math.cos(a) * far, far * .12)); co.rotation_euler = (at - co.location).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = f"{path}_{i}.png"; bpy.ops.render.render(write_still=True)

if __name__ == "__main__":
    for w in sys.argv[sys.argv.index("--") + 1:]:
        fresh(); t = time.time()
        if w.startswith("shot:"): names = w[5:].split("@")[0].split("+"); shot(names, os.path.join(OUT, "look"), VIEWS.get(w[5:].split("@")[-1], VIEWS["all"]))
        else: globals()[w]()
        print(f"DONE {w} {time.time() - t:.0f} s", flush=True)
