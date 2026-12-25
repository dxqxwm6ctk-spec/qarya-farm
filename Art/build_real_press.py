"""The olive press, realistic. Run: blender -b --factory-startup -P Art/build_real_press.py -- <repo folder> [photo] [bake]
photo = only render pictures into Logs/art, bake = write textures and models. Same measures as the old press, so donkey, screw and oil still fit."""
import bpy, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import real
from real import Piece, U, R, stone, wood, clay, iron, earth, weave, Mat, fbm
from mathutils import Vector, Matrix, noise

ROOT = sys.argv[sys.argv.index("--") + 1]; DO = sys.argv[sys.argv.index("--") + 2:] or ["photo", "bake"]
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()

# ---------- what it is made of ----------
def juice(low, high, r0, r1):
    """Years of olive juice on the stone: darkest between two radii."""
    def f(m, c, rough):
        rad = m.math("SQRT", m.add(m.mul(m.x, m.x), m.mul(m.y, m.y))); k = m.mul(m.mul(m.step(rad, r1, r0), m.step(m.z, low, high)), m.step(m.noise(5, 6, .65, .5, at=m.pos), .25, .62))
        return m.mix(m.mul(k, .85), c, "2B1720"), m.math("SUBTRACT", rough, m.mul(k, .35))
    return f
def rim(m, c, rough):
    """The rolling edge of the mill stone is soaked with paste."""
    rad = m.math("SQRT", m.add(m.mul(m.b, m.b), m.mul(m.c, m.c))); k = m.mul(m.step(rad, .24, .36), m.step(m.noise(7, 6, .65, .6), .22, .6))
    return m.mix(m.mul(k, .88), c, "2A161D"), m.math("SUBTRACT", rough, m.mul(k, .4))
def drip(m, c, rough):
    k = m.mul(m.step(m.noise(9, 4, .6, .3, at=m.pos, stretch=(1, 1, .12)), .52, .6), m.step(m.a, -.2, .2)); return m.mix(m.mul(k, .7), c, "43200F"), m.math("SUBTRACT", rough, m.mul(k, .45))

stone("wall", "D8C6A2", "BDA57C", "9A8159"); stone("quoin", "E2D3B2", "CDB78F", "A98F67"); stone("paving", "CDBB97", "AE9870", "8B7450", moss=1.2, polish=.28)
stone("basin", "DCCDB0", "CBB892", "A8926C", moss=.7, stain=juice(.55, .74, .82, 1.12)); stone("mill", "D6CAB4", "C6B696", "A3916F", moss=0, stain=rim)
wood("beam", "7A5230", "5B3A20", "2C1809", grey=.55); wood("plank", "8B6239", "6C4826", "38200F", grey=.45); wood("olivewood", "A87440", "7F5228", "3A200E", grey=.15, wet=.12, crack=.7)
clay("tile", "C4683C", "A9512C", "7C3A20", moss=.8); clay("jar", "C98154", "B0683E", "80452A", rings=210, stain=drip); iron("iron", .45); earth("earth", "9A7A52", "6B4E30"); weave("mat", "A98B52", "6D5228"); weave("rope", "C2A66E", "7E6238", turns=60, oily=.1)

def paste():
    m = Mat("paste"); lump = m.cells(26, wobble=.05); fine = m.noise(60, 6, .7); broad = m.noise(5, 5)
    c = m.mix(m.step(broad, .35, .65), "2A141C", "3E2A18"); c = m.mix(m.mul(m.step(lump, .3, .05), .6), c, m.mix(m.step(m.noise(17, 2), .45, .6), "4A1F33", "6B6A2A")); c = m.mix(.5, c, m.ramp(fine, (.3, "5A5050"), (.7, "FFFFFF")), "MULTIPLY")
    m.done(c, m.add(.26, m.mul(fine, .3)), m.add(m.mul(lump, -.03), m.add(m.mul(fine, .008), m.mul(broad, .02))))
def olive():
    """Skin with a waxy bloom, pale freckles, turning from green to black."""
    m = Mat("olive"); turn = m.add(m.mul(m.s1, .75), m.mul(m.noise(14, 3, .5, .4), .5)); fine = m.noise(120, 4)
    c = m.ramp(turn, (.18, "97A53C"), (.40, "7E8034"), (.54, "6A3044"), (.70, "33162B"), (.9, "150B16")); c = m.mix(m.mul(m.step(m.cells(95), .16, .07), .45), c, "B9B08C")
    bloom = m.mul(m.step(m.noise(22, 5, .65, .5), .42, .72), .38); c = m.mix(bloom, c, "8E8AA6"); m.done(c, m.add(.2, m.mul(bloom, .9)), m.add(m.mul(fine, .0007), m.mul(m.noise(20, 3), .0025)))
paste(); olive()

# ---------- the yard and the workshop ----------
def ring(p, radius, a, wide, deep, z, mat="paving"):
    """A paving stone cut to follow the circle."""
    def xf(q): rr = radius + q.y; t = a + q.x / radius; return Vector((rr * math.cos(t), rr * math.sin(t), z + q.z))
    p.block(mat, (wide, deep, .13), r=.028, rough=.012, chip=.035, skip="-z", xf=xf, cell=.12)

def yard(p):
    for radius, count in ((2.45, 31), (2.09, 26), (1.73, 22), (1.38, 17)):
        cuts = [0]
        while len(cuts) <= count: cuts.append(cuts[-1] + U(.78, 1.25))
        k = math.tau / cuts[-1]; off = U(0, 6)
        for a, b in zip(cuts, cuts[1:]):
            wide = (b - a) * k * radius; ring(p, radius + U(-.012, .012), off + (a + b) / 2 * k, wide - U(.022, .04), .335 + U(-.02, .01), .035 + U(-.012, .02))
    p.lathe("earth", [(2.78, -.01), (2.55, .045), (2.2, .055), (1.8, .058), (1.4, .06), (1.0, .062), (.5, .062), (0, .062)], 40, rough=.012, freq=3)

def course(p, mat, x0, x1, y, z, h, deep, low=.3, high=.62, along=0, at=0):
    """One row of a wall: stones of different length. along=1 runs front to back."""
    x = x0
    while x < x1 - .02:
        w = U(low, high)
        if x1 - x - w < low * .75: w = x1 - x
        c = x + w / 2; s = (w - U(.008, .02), deep + U(-.03, .02), h - U(.008, .018)); s = s if not along else (s[1], s[0], s[2])
        p.block(mat, s, (c, y, z) if not along else (y, c, z), U(-.01, .01), r=.028, rough=.016, chip=.03, cell=.135); x += w

def shed(p):
    for i in range(8):   # worn floor
        for k in range(4): p.block("paving", (.49 + U(-.03, 0), .47 + U(-.03, 0), .11), (-1.72 + i * .495, 2.72 + k * .48, .035 + U(-.008, .014)), U(-.02, .02), skip="-z", cell=.15)
    z = .02
    for row in range(11):
        h = U(.235, .3); course(p, "wall", -1.98, 1.98, 4.24, z + h / 2, h, .32); z += h
        if z > 2.86: break
    p.block("earth", (3.9, .2, z - .06), (0, 4.24, z / 2), cell=.4, rough=0, chip=0)
    for s in (-1, 1):
        z = .02
        for row in range(9):
            h = U(.255, .285); w = .40 if row % 2 else .34; p.block("quoin", (w, .74 - w, h - .012), (s * 1.86, 3.06, z + h / 2), U(-.015, .015), r=.03, rough=.016, chip=.04, cell=.13); z += h
        z = .02
        for row in range(9):
            h = U(.25, .29); course(p, "wall", 3.26, 4.08, s * 1.88, z + h / 2, h, .27, .3, .5, along=1); z += h
        p.block("earth", (.16, .9, 2.3), (s * 1.88, 3.66, 1.15), cell=.4, rough=0, chip=0)
    log(p, "beam", (-2.12, 3.02, 2.60), (2.12, 3.02, 2.58), .115)
    def roof(x, y, up): return Vector((x, y, 2.76 + (y - 2.8) * .235 + up))
    for i in range(9): log(p, "beam", tuple(roof(-1.9 + i * .475, 2.72, -.075)), tuple(roof(-1.9 + i * .475 + U(-.02, .02), 4.5, -.075)), .045, 9)
    for k in range(9): p.block("plank", (4.16, .19, .028), xf=lambda q, k=k: roof(q.x, 2.8 + k * .2 + q.y, q.z - .015), cell=.3, r=.006, rough=.003, chip=0)
    def tile(x, y, up, half, over):
        out = [(half * math.cos(t), half * .72 * math.sin(t) * over) for t in (math.pi * j / 6 for j in range(7))]; inn = [(q * (half - .017) / half, w * (half - .02) / half) for q, w in reversed(out)][::1]
        yaw, tip, shift = U(-.03, .03), U(-.012, .012), U(-.012, .012); s = out + inn
        if over < 0: s = s[::-1]
        def xf(q): g = 1 - .16 * (q.y / .46 + .5) * over; return roof(x + shift + q.x * g + yaw * q.y, y + q.y, up + q.z * g + .055 * (.5 - q.y / .46) * .6 + tip)
        p.sweep("tile", s, .46, 3, xf)
    for k in range(5):
        for i in range(14): tile(-2.02 + i * .311, 2.86 + k * .37, .075, .115, -1)
        for i in range(13): tile(-1.865 + i * .311, 2.86 + k * .37, .085, .118, 1)

def log(p, mat, a, b, r, n=14, bumps=.09):
    """A trunk that is not quite straight."""
    a, b = Vector(a), Vector(b); L = (b - a).length; d = (b - a).normalized(); side = d.cross(Vector((0, .1, 1))).normalized(); up = side.cross(d); off = U(0, 50); steps = max(3, round(L / .22))
    def xf(q): t = q.z / L; bow = noise.noise(Vector((t * 2.2 + off, 0, 0))) * r * .5; return a + d * q.z + side * (q.x + bow) + up * (q.y + bow * .6)
    prof = [(0, 0), (r * .8, 0), (r, r * .18)] + [(r * (1 + bumps * noise.noise(Vector((i * .9 + off, 3, 0)))), L * i / steps) for i in range(1, steps)] + [(r, L - r * .18), (r * .8, L), (0, L)]
    p.lathe(mat, prof, n, xf=xf, wave=lambda t, z: r * bumps * noise.noise(Vector((math.cos(t) * 1.4, math.sin(t) * 1.4, z * 2 + off))))

def jar(p, x, y, s=1.0, lean=0):
    prof = [(0, 0), (.075, 0), (.09, .02), (.15, .12), (.215, .27), (.235, .4), (.215, .52), (.15, .62), (.09, .675), (.075, .72), (.08, .765), (.105, .785), (.108, .81), (.088, .818), (.07, .79), (.062, .72), (.06, .6), (0, .58)]
    def xf(q): return Vector((x + q.x * s + q.z * s * lean, y + q.y * s, .085 + q.z * s))
    p.lathe("jar", [(a, b) for a, b in prof], 26, xf=xf, rough=.004)
    for t in (.5, .5 + math.pi):
        d = Vector((math.cos(t), math.sin(t), 0)); p.tube("jar", [xf(d * a + Vector((0, 0, b))) for a, b in ((.07, .74), (.13, .755), (.185, .72), (.205, .64), (.19, .54))], .017 * s, 8)

base = Piece(); yard(base); shed(base)
# basin: one hollowed block with a worn lip
base.lathe("basin", [(1.0, 0), (.985, .06), (.955, .14), (.945, .3), (.955, .45), (.985, .56), (1.03, .63), (1.055, .68), (1.055, .745), (1.03, .775), (.97, .785), (.91, .77), (.875, .735), (.86, .70)], 56, rough=.022, freq=3.2)
base.lathe("paste", [(.90, .735), (.8, .752), (.66, .772), (.5, .76), (.34, .768), (.2, .785), (.07, .79)], 44, rough=.022, freq=6)
log(base, "beam", (0, 0, .7), (0, 0, 1.98), .088, 16); base.lathe("iron", [(.092, 1.02), (.108, 1.022), (.108, 1.20), (.092, 1.202)], 20, wave=lambda t, z: .003 * math.sin(t * 5)); base.lathe("beam", [(.07, 1.94), (.12, 1.95), (.135, 1.99), (.125, 2.05), (.08, 2.09), (0, 2.10)], 16, rough=.008)
# screw press
base.block("quoin", (1.52, .86, .46), (0, 3.52, .29), r=.05, rough=.02, chip=.05, cell=.1, skip="-z"); base.lathe("basin", [(.46, .5), (.47, .56), (.455, .585), (.41, .59), (.39, .575), (0, .575)], 34, (0, 3.5, 0), rough=.008)
for x in (-.58, .58): base.block("beam", (.18, .21, 1.86), (x, 3.55, 1.40), r=.018, rough=.01, chip=.02, cell=.12)
base.block("beam", (1.62, .30, .25), (0, 3.55, 2.06), r=.022, rough=.012, chip=.025, cell=.1)
for x in (-.58, .58): base.block("iron", (.06, .34, .30), (x, 3.55, 2.06), r=.008, rough=.003, chip=0, cell=.1); base.lathe("iron", [(.03, 0), (.03, .02), (.018, .03), (0, .032)], 10, xf=lambda q, x=x: Vector((x + q.x, 3.37 - q.z, 2.06 + q.y)))
for k in range(6):
    r = .335 + U(-.014, .014); z = .592 + k * .071; ox, oy = U(-.012, .012), 3.5 + U(-.012, .012)
    base.lathe("mat", [(0, z), (r - .03, z), (r, z + .014), (r + .006, z + .034), (r, z + .054), (r - .03, z + .067), (.12, z + .069), (0, z + .068)], 36, (ox, oy, 0), rough=.007, freq=9)
# spout and the vat that catches the oil
base.block("basin", (.2, .56, .08), xf=lambda q: Vector((q.x, 2.92 + q.y, .52 + q.y * .2 + q.z - (.035 * max(0, 1 - (q.x / .07) ** 2) if q.z > 0 else 0))), r=.02, rough=.008, chip=.02, cell=.045)
base.lathe("basin", [(.31, .05), (.315, .1), (.33, .3), (.352, .45), (.352, .485), (.33, .5), (.302, .49), (.29, .46), (.28, .3), (0, .29)], 34, (0, 2.52, 0), rough=.012); base.lathe("paste", [(.286, .47), (.2, .474), (0, .474)], 24, (0, 2.52, 0), rough=.003)
jar(base, -1.42, 3.82, 1.0); jar(base, -1.08, 3.52, .84); jar(base, -1.5, 3.36, .7, .04)
for i in range(7): t = i * 1.1; base.tube("rope", [(1.32 + .17 * math.cos(t + j * .5), 3.62 + .17 * math.sin(t + j * .5), .115 + i * .026) for j in range(13)], .017, 7)
log(base, "plank", (1.62, 3.98, .1), (1.44, 4.04, 1.75), .024, 8); base.block("plank", (.3, .04, .36), (1.44, 4.02, 1.72), r=.01, cell=.09)   # paddle for the paste

# ---------- moving parts ----------
screw = Piece()   # hangs over the mats, origin at its wooden plate
def thread(t, z): return .009 * math.sin(t - z * math.tau / .055) if -.02 < z < .66 else 0
screw.lathe("iron", [(.05, z / 60) for z in range(-1, 42)] + [(.03, .70), (0, .705)], 20, wave=thread)
screw.lathe("olivewood", [(0, -.052), (.34, -.052), (.362, -.035), (.362, .03), (.345, .05), (.13, .052), (.12, .095), (.09, .11), (0, .11)], 36, rough=.006)
log(screw, "olivewood", (-.5, -.22, .5), (.5, .22, .5), .038, 12); screw.lathe("iron", [(.062, .45), (.075, .455), (.075, .545), (.062, .55)], 16)

side = lambda q: Vector((q.z, q.x, 1.12 + q.y))
wheel = Piece()
wheel.lathe("mill", [(.1, .405), (.2, .405), (.27, .412), (.325, .425), (.352, .445), (.362, .48), (.364, .55), (.362, .62), (.35, .655), (.322, .675), (.27, .688), (.2, .695), (.1, .695)], 48, xf=side, rough=.009, freq=5)
wheel.lathe("iron", [(.0, .385), (.09, .385), (.115, .395), (.115, .42), (.1, .425)], 20, xf=side); wheel.lathe("iron", [(.1, .675), (.115, .68), (.115, .705), (.09, .715), (0, .715)], 20, xf=side)

beam = Piece()
log(beam, "olivewood", (-.2, 0, 1.12), (1.92, 0, 1.115), .056, 14, .12)
for x in (.115, .80, 1.74): [beam.tube("rope", [(x + (k - 1.5) * .027 + .004 * math.sin(j), .064 * math.cos(j / 12 * math.tau), 1.118 + .064 * math.sin(j / 12 * math.tau)) for j in range(13)], .0125, 7) for k in range(4)]
log(beam, "beam", (1.85, -.38, 1.02), (1.85, .34, 1.03), .043, 12); [beam.tube("rope", [(1.85 + .052 * math.cos(j / 10 * math.tau), y + k * .024, 1.03 + .052 * math.sin(j / 10 * math.tau)) for j in range(11)], .011, 6) for y in (-.33, -.03, .27) for k in range(3)]

def heap():
    """Olives and leaves lying in the basin. They share the pictures of nine of them."""
    kinds = Piece(); sort = []
    for i in range(9):
        a = len(kinds.f); w = .92 + .1 * R.random(); prof = [(0, -.5)] + [(.36 * w * math.sin(t), -.5 * math.cos(t)) for t in (math.pi * j / 7 for j in range(1, 7))] + [(0, .49)]
        kinds.lathe("olive", prof, 10, (i * 2, 0, 0)); sort.append((a, len(kinds.f)))
        s = ((i + .3) / 9, R.random(), R.random()); first = min(v for f in kinds.f[a:] for v in f)
        for v in range(first, len(kinds.v)): kinds.seed[v] = s
    kinds.v = [tuple(x * .115 for x in v) for v in kinds.v]; kinds.loc = [tuple(x * .115 for x in v) for v in kinds.loc]; kinds.uv = [(a * .115, b * .115) for a, b in kinds.uv]
    return kinds, sort

def pour(o, sort, name):
    """Copies the baked olives into a heap that the mill stone has already rolled through."""
    me = o.data; uv = [tuple(d.uv) for d in me.uv_layers[0].data]; vs, fs, uvs, tint, ns = [], [], [], [], []
    for n in range(235):
        layer = n > 165; q, d = U(0, math.tau), math.sqrt(U(.03, .50 if layer else .58)); path = abs(d - .55) < .15
        if path and R.random() < .55: continue
        i = R.randrange(9); a, b = sort[i]; turn = Matrix.Rotation(U(0, 6.28), 3, "Z") @ Matrix.Rotation(U(1.1, 2.0), 3, "X") @ Matrix.Rotation(U(0, 6.28), 3, "Z"); s = U(.8, 1.12); at = Vector((d * math.cos(q), d * math.sin(q), .797 + (.045 if layer else 0) - (.022 if path else 0) + U(0, .012)))
        new = {}; centre = Vector((i * .23, 0, 0)); shade = (.8 if not layer else 1) * U(.85, 1)
        for p in me.polygons[a:b]:
            ids = []
            for li in p.loop_indices:
                v = me.loops[li].vertex_index
                if v not in new: new[v] = len(vs); w = turn @ ((me.vertices[v].co - centre) * s) + at; vs.append(tuple(w)); e = me.vertices[v].co - centre; ns.append(tuple((turn @ Vector((e.x / .13, e.y / .13, e.z / .25))).normalized())); k = shade * min(1, .55 + (w.z - .775) * 7); tint.append((k, k, k))
                ids.append(new[v]); uvs.append(uv[li])
            fs.append(ids)
    me2 = bpy.data.meshes.new(name); me2.from_pydata(vs, [], fs); me2.uv_layers.new(name="UVMap").data.foreach_set("uv", [x for q in uvs for x in q]); me2.polygons.foreach_set("use_smooth", [True] * len(fs)); me2.update(); me2.normals_split_custom_set_from_vertices(ns); out = bpy.data.objects.new(name, me2); bpy.context.collection.objects.link(out)
    return out, tint

base_o = base.mesh("press_base"); move = [screw.mesh("press_plate"), wheel.mesh("press_stone"), beam.mesh("press_beam")]
kinds, sort = heap(); kind_o = kinds.mesh("olive_kinds")
print("BUILT", len(base_o.data.polygons), "faces", flush=True)
if "photo" in DO:
    move[0].location = (0, 3.5, 1.42); kind_o.hide_render = True; heap_o, _ = pour(kind_o, sort, "heap"); heap_o.data.materials.append(bpy.data.materials["olive"])
    for a in ("loc", "seed"):   # the heap is not textured yet, so give it its own shading for the picture
        heap_o.data.attributes.new(a, "FLOAT_VECTOR", "POINT").data.foreach_set("vector", [x for v in heap_o.data.vertices for x in ((v.co * 1.0) if a == "loc" else (noise.random(),) * 3)])
    bpy.ops.mesh.primitive_plane_add(size=60); ground = bpy.context.object; ground.data.materials.append(bpy.data.materials["earth"])
    real.photo(os.path.join(ROOT, "Logs/art/press_photo.jpg"), (-3.6, -5.6, 3.6), (0, .9, .9), 38)
    real.photo(os.path.join(ROOT, "Logs/art/press_close.jpg"), (-1.5, -2.3, 1.75), (.1, .2, .85), 45)
    bpy.data.objects.remove(heap_o); bpy.data.objects.remove(ground); kind_o.hide_render = False; move[0].location = (0, 0, 0)
if "bake" in DO:
    art, models = os.path.join(ROOT, "Assets/Textures"), os.path.join(ROOT, "Assets/Models")
    for o in move + [kind_o]: o.hide_render = True
    real.pack([base_o]); real.bake([base_o], "press_base", 4096, art); base_o.hide_render = True; real.export(base_o, models)
    for i, o in enumerate(move + [kind_o]): o.hide_render = False; o.location.x = 20 * i
    # each part is baked alone in the air, away from the others
    real.pack(move + [kind_o], .002); real.bake(move + [kind_o], "press_parts", 2048, art, ao=.25, ground=False)
    for o in move: o.location.x = 0; real.export(o, models)
    kind_o.location.x = 0; o, tint = pour(kind_o, sort, "press_olives"); real.export(o, models, tint=lambda v: tint[v.index])
print("DONE", flush=True)
