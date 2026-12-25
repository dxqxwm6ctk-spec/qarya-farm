"""The earlier donkey that the owner liked best before the head was changed (25 December 2026). Kept so that it can come back.
The donkey, realistic: anatomy melted into one skin, short coat, bristly mane, woven saddle cloth and leather.
Run: blender -b --factory-startup -P Art/build_real_donkey_liked.py -- <folder with Assets/Models, Assets/Textures, Logs/art> [photo] [bake]
Same places as before: shoulder height, head and hooves, so walking, the beam and the outfits still fit. It looks towards -Y."""
import bpy, bmesh, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import real
from real import Piece, U, R, Mat, fbm
from mathutils import Vector, noise

ROOT = sys.argv[sys.argv.index("--") + 1]; DO = sys.argv[sys.argv.index("--") + 2:] or ["photo", "bake"]
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()

# ---------- skin ----------
def shape(name, balls, bones, voxel, smooth, faces, dents=(), bend=None):
    """balls = (place, (rx, ry, rz)), bones = (from, to, r0, r1). Everything melts into one surface."""
    bm = bmesh.new()
    def ball(at, size, turn=None):
        q = bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1)
        for v in q["verts"]: c = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])); v.co = (turn @ c if turn else c) + Vector(at)
    for at, size, *turn in balls: ball(at, size, *turn)
    for a, b, r0, r1 in bones:
        a, b = Vector(a), Vector(b); n = max(2, round((b - a).length / (min(r0, r1) * .45)))
        for i in range(n + 1): r = r0 + (r1 - r0) * i / n; ball(a.lerp(b, i / n), (r, r, r))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    def use(kind, **k):
        m = o.modifiers.new("m", kind); [setattr(m, a, b) for a, b in k.items()]; bpy.ops.object.modifier_apply(modifier="m")
    use("REMESH", mode="VOXEL", voxel_size=voxel); use("SMOOTH", factor=.5, iterations=smooth)
    for v in o.data.vertices:
        for at, r, deep in dents:
            d = v.co - Vector(at); k = max(0, 1 - (d.length / r) ** 2); v.co -= v.normal * deep * k * k
        if bend: v.co += v.normal * bend(v.co)
    use("DECIMATE", ratio=min(1, faces / len(o.data.polygons)))
    for p in o.data.polygons: p.use_smooth = True
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.004); bpy.ops.object.mode_set(mode="OBJECT")
    # islands keep their real size, so that skin and cloth get the same sharpness
    lay = o.data.uv_layers[0].data; flat = sum(abs(sum(lay[p.loop_indices[i]].uv.cross(lay[p.loop_indices[(i + 1) % p.loop_total]].uv) for i in range(p.loop_total))) / 2 for p in o.data.polygons); k = math.sqrt(sum(p.area for p in o.data.polygons) / flat)
    for d in lay: d.uv *= k
    for a in ("loc", "seed"): o.data.attributes.new(a, "FLOAT_VECTOR", "POINT").data.foreach_set("vector", [x for v in o.data.vertices for x in (v.co if a == "loc" else (.5, .5, .5))])
    o.data.name = o.name; return o

def coat(name, leg=False):
    """Dun coat: pale belly, muzzle and rings round the eyes, dark stripe along the back and across the shoulders."""
    m = Mat(name); m.x, m.y, m.z, m.pos = m.a, m.b, m.c, m.loc; X = m.math("ABSOLUTE", m.x); shift = m.vec("SCALE", m.vec("SUBTRACT", m.node("ShaderNodeTexNoise").outputs["Color"], (.5, .5, .5)), scale=.05)
    along = (24, 24, 5) if leg else (24, 5, 15); p = m.vec("ADD", m.pos, shift)
    hair = m.noise(7, 4, .6, .25, at=p, stretch=along); fine = m.noise(17, 4, .6, .2, at=p, stretch=along); clump = m.noise(9, 4, .55, .4, at=m.pos, stretch=(1, .5, .8)); broad = m.noise(3, 3, at=m.pos)
    c = m.mix(m.step(broad, .3, .7), "8E8276", "75695E"); c = m.mix(m.mul(m.step(hair, .3, .7), .6), c, "B5A898"); c = m.mix(m.mul(m.step(fine, .66, .36), .55), c, "4B4039"); c = m.mix(m.mul(m.step(clump, .62, .38), .35), c, "5E5249")
    pale = lambda k: m.mix(m.mul(k, .92), c, m.mix(m.step(hair, .3, .7), "CFC5B4", "EFE8DA"))
    if leg:
        c = pale(m.math("MAXIMUM", m.step(m.z, -.24, -.06), m.mul(m.step(m.y, .0, .05), .4))); bars = m.mul(m.step(m.math("SINE", m.mul(m.z, 95)), .55, .95), m.mul(m.step(m.z, -.08, -.16), m.step(m.z, -.42, -.34))); c = m.mix(m.mul(bars, .35), c, "4A3E36")
        c = m.mix(m.step(m.z, -.47, -.52), c, m.mix(m.step(hair, .3, .7), "4A3F38", "6E6156"))
    else:
        belly = m.mul(m.step(m.add(m.z, m.mul(m.math("SUBTRACT", clump, .5), .12)), .70, .58), m.step(m.y, -.55, -.35)); c = pale(belly)
        muzzle = m.step(m.add(m.y, m.mul(m.math("SUBTRACT", clump, .5), .08)), -.955, -1.02); c = pale(muzzle)
        eye = m.math("SQRT", m.add(m.math("POWER", m.add(m.y, .845), 2), m.math("POWER", m.math("SUBTRACT", m.z, 1.225), 2))); c = pale(m.mul(m.mul(m.step(eye, .062, .036), m.step(X, .06, .08)), .6)); c = m.mix(m.mul(m.step(eye, .036, .028), m.step(X, .07, .09)), c, "17100C")
        back = m.mul(m.step(X, .034, .016), m.mul(m.step(m.z, .9, .97), m.step(m.y, -.58, -.5))); cross = m.mul(m.step(m.math("ABSOLUTE", m.add(m.y, .315)), .032, .016), m.step(m.z, .80, .92)); c = m.mix(m.mul(m.math("MAXIMUM", back, cross), .8), c, "2E2520")
        ear = m.mul(m.step(m.z, 1.40, 1.46), m.step(m.y, -.80, -.76)); c = m.mix(m.mul(m.step(m.z, 1.545, 1.62), .85), c, "2A211C"); inner = m.mul(m.mul(ear, m.step(m.y, -.672, -.69)), m.step(m.z, 1.63, 1.58)); c = m.mix(m.mul(inner, .75), c, "D9CDBB")
        nose = m.mul(m.step(m.y, -1.075, -1.095), m.step(m.z, .985, 1.02)); c = m.mix(m.mul(nose, .7), c, "5B4C46"); hole = m.math("SQRT", m.add(m.math("POWER", m.math("SUBTRACT", X, .047), 2), m.math("POWER", m.math("SUBTRACT", m.z, 1.075), 2))); c = m.mix(m.mul(m.step(hole, .021, .011), m.step(m.y, -1.04, -1.07)), c, "150D0B")
        lips = m.mul(m.step(m.math("ABSOLUTE", m.math("SUBTRACT", m.z, m.add(1.012, m.mul(m.add(m.y, 1.1), .28)))), .0065, .002), m.step(m.y, -.93, -.98)); c = m.mix(m.mul(lips, .85), c, "2A1D19")
    c = m.mix(m.mul(m.step(m.corner(.06), .7, .2), .6), c, "2E2520"); h = m.add(m.mul(hair, .010), m.add(m.mul(fine, .005), m.mul(clump, .006))); m.done(c, m.add(.72, m.mul(fine, .22)), h)

def plain(name, low, high, rough, scale=60, bump=.001, stretch=None):
    m = Mat(name); n = m.noise(scale, 5, .6, .3, stretch=stretch); c = m.mix(m.step(n, .3, .7), low, high); c = m.mix(m.mul(m.step(m.corner(.03), .8, .3), .6), c, "140D08"); m.done(c, rough, m.mul(n, bump))
def leather():
    m = Mat("leather"); crack = m.cells(60, "DISTANCE_TO_EDGE", wobble=.1); broad = m.noise(9, 5); worn = m.step(m.corner(.02, True), .8, .4); c = m.mix(m.step(broad, .35, .65), "5A341C", "3A2012"); c = m.mix(m.mul(worn, .6), c, "9A6A40"); c = m.mix(m.mul(m.step(m.corner(.04), .8, .3), .7), c, "1A0E07"); m.done(c, m.add(.42, m.mul(broad, .25)), m.add(m.mul(m.step(crack, .0, .08), .0012), m.mul(broad, .003)))
def wool():
    """Hand woven stripes: red ground, black, cream and saffron bands with little diamonds."""
    m = Mat("wool"); u, v = m.a, m.b; f = lambda q, k: m.math("SINE", m.mul(q, k)); warp, weft = f(u, 1500), f(v, 1100); knit = m.math("MULTIPLY", warp, weft)
    band = m.math("FRACT", m.mul(m.add(v, 5), 1 / .155)); dia = m.add(m.math("ABSOLUTE", m.math("SUBTRACT", m.math("FRACT", m.mul(m.add(u, 5), 1 / .062)), .5)), m.math("ABSOLUTE", m.mul(m.math("SUBTRACT", band, .5), 2.3)))
    on = lambda a, b: m.mul(m.math("GREATER_THAN", band, a), m.math("LESS_THAN", band, b)); c = m.mix(m.noise(8, 4), "9E2A20", "7A1C18"); c = m.mix(on(.0, .10), c, "17120F"); c = m.mix(on(.10, .15), c, "E0D2B4"); c = m.mix(on(.85, .90), c, "E0D2B4"); c = m.mix(on(.90, 1.), c, "17120F")
    mid = on(.27, .73); c = m.mix(m.mul(mid, m.math("LESS_THAN", dia, .62)), c, "D79A2B"); c = m.mix(m.mul(mid, m.math("LESS_THAN", dia, .30)), c, "173F3C"); fuzz = m.noise(260, 3); c = m.mix(.5, c, m.ramp(fuzz, (.3, "8A8078"), (.7, "FFFFFF")), "MULTIPLY"); c = m.mix(m.mul(m.step(knit, .2, -.9), .35), c, "1A0E0A"); c = m.mix(m.mul(m.step(m.noise(6, 5, at=m.pos), .5, .7), .25), c, "9A8468")
    m.done(c, .92, m.add(m.mul(knit, .0011), m.add(m.mul(fuzz, .001), m.mul(m.noise(14, 3), .006))))
coat("coat"); coat("shank", True); leather(); wool(); plain("hoof", "2B221D", "4C4037", .5, 40, .002, (.3, 1, 1)); plain("mane", "1C1512", "4A3C33", .62, 300, .0005, (.1, 1, 1)); plain("eye", "0C0705", "2B150B", .06, 20, 0); plain("lid", "43362F", "75675B", .6, 90, .002); plain("cord", "B79A66", "6E5532", .9, 90, .003); plain("brass", "8A6426", "C9983F", .3, 40, .0008)

# ---------- body ----------
barrel = [((0, .02, .775), (.232, .36, .238)), ((0, -.27, .80), (.205, .19, .232)), ((0, .30, .815), (.218, .215, .225)), ((0, .06, .69), (.20, .28, .18)), ((0, -.02, .95), (.09, .42, .075)), ((0, .40, .84), (.15, .16, .17)), ((0, -.40, .77), (.14, .12, .17))]
for s in (-1, 1): barrel += [((s * .13, -.30, .70), (.088, .12, .19)), ((s * .13, .30, .72), (.098, .155, .20)), ((s * .13, -.30, .56), (.062, .07, .10)), ((s * .13, .30, .56), (.066, .08, .10))]
barrel += [((s * .060, -.852, 1.195), (.045, .085, .062)) for s in (-1, 1)] + [((s * .070, -.843, 1.243), (.034, .048, .020)) for s in (-1, 1)]   # cheeks and brow
barrel += [((0, -1.045, 1.045), (.071, .062, .06)), ((0, -1.03, .985), (.05, .055, .035)), ((0, -.79, 1.13), (.075, .10, .085))]   # nose, chin, jaw
bones = [((0, -.33, .88), (0, -.56, 1.06), .17, .125), ((0, -.44, .82), (0, -.60, 1.02), .13, .105), ((0, -.56, 1.07), (0, -.71, 1.23), .122, .098), ((0, -.72, 1.225), (0, -.86, 1.185), .105, .092), ((0, -.86, 1.185), (0, -1.04, 1.05), .088, .066), ((0, -.84, 1.13), (0, -1.02, 1.02), .066, .048), ((0, .50, .93), (0, .555, .80), .032, .024), ((0, .555, .80), (0, .585, .52), .022, .013)]
from mathutils import Matrix
for s in (-1, 1): barrel += [((s * (.066 + .010 * i), -.665 + .003 * i, 1.29 + .0325 * i), (w, .017, .032), Matrix.Rotation(s * .28, 3, "Y")) for i, w in enumerate((.026, .038, .047, .052, .053, .050, .044, .035, .024, .012))]
dents = [((s * .047, -1.10, 1.075), .021, .014) for s in (-1, 1)] + [((s * .10, -.76, 1.30), .03, .004) for s in (-1, 1)]
def muscle(c): return .0045 * noise.noise(c * 7) + (.006 * noise.noise(Vector((c.x * 3, c.y * 14, c.z * 2))) if .55 < c.z < .95 and -.25 < c.y < .2 else 0)
body = shape("skin", barrel, bones, .0105, 7, 9500, dents, muscle); body.data.materials.append(bpy.data.materials["coat"])

def strands(p, mat, roots, seed=0):
    """Single hairs as thin curved blades, seen from both sides. roots = (place, direction, length, width)."""
    for at, d, L, w in roots:
        m, sd = p._begin(mat); p.flip = False; d = Vector(d).normalized(); side = d.cross(Vector((U(-1, 1), U(-1, 1), U(-.4, .4)))).normalized(); fall = Vector((U(-.12, .12), U(-.12, .12), -.10)); rows = []
        for t, k in ((0, 1), (.4, .9), (.75, .6), (1, .06)):
            c = Vector(at) + d * L * t + fall * L * t * t; rows.append([p._vert(c + side * w * k * q, (L * t, w * q, 0), sd) for q in (-1, 1)])
        for flip in (False, True):
            for i in range(3):
                ids = [rows[i][0], rows[i][1], rows[i + 1][1], rows[i + 1][0]]; q = [(0, i * L / 3), (w * 2, i * L / 3), (w * 2, (i + 1) * L / 3), (0, (i + 1) * L / 3)]
                if flip: ids = [p._vert(p.v[j], p.loc[j], sd) for j in ids][::-1]; q = q[::-1]
                p._face(ids, q, m)

gear = Piece()
crest = [Vector(q) for q in ((0, -.42, 1.045), (0, -.52, 1.145), (0, -.60, 1.235), (0, -.68, 1.315), (0, -.755, 1.325), (0, -.80, 1.295))]
def on_crest(t): i = min(int(t * 5), 4); return crest[i].lerp(crest[i + 1], t * 5 - i), (crest[i + 1] - crest[i]).normalized()
roots = []
for _ in range(620):
    t = R.random(); at, d = on_crest(t); out = Vector((0, -d.z, d.y)); out = -out if out.z < 0 else out
    roots.append((at - out * .012 + Vector((U(-.016, .016), 0, 0)), out + d * U(-.15, .45) + Vector((U(-.22, .22), 0, 0)), U(.055, .085) * (1.15 if t > .8 else 1), U(.0014, .0028)))
roots += [((U(-.014, .014), .583 + U(-.012, .012), U(.49, .62)), (U(-.12, .12), U(-.02, .2), -1), U(.13, .22), U(.002, .0036)) for _ in range(170)]
strands(gear, "mane", roots)
for s in (-1, 1): gear.lathe("eye", [(0, -.026), (.014, -.022), (.023, -.012), (.026, 0), (.023, .012), (.014, .022), (0, .026)], 14, (s * .084, -.845, 1.222))

for s in (-1, 1):   # eyelids, half closed: a donkey is never in a hurry
    for tip, open_, r in ((Vector((s * .30, -.05, .95)), .80, .0295), (Vector((s * .35, 0, -.93)), .55, .0285)):
        zed = tip.normalized(); ex = zed.cross(Vector((0, 1, 0))).normalized(); wy = zed.cross(ex)
        prof = [(r * math.sin(open_ * k / 6), r * math.cos(open_ * k / 6)) for k in range(6, -1, -1)]; inner = r - .004; prof = [(inner * math.sin(open_), inner * math.cos(open_))] + prof
        gear.lathe("lid", prof, 18, xf=lambda q, s=s, ex=ex, wy=wy, zed=zed: Vector((s * .084, -.845, 1.222)) + ex * q.x + wy * q.y + zed * q.z)

def arch(p, mat, y0, y1, r, reach, thick, low=0., wave=.006, up=.785):
    """Cloth lying over the back. reach = how far it hangs down on both sides, as an angle."""
    m, sd = p._begin(mat); nu, nv = 34, 10; off = U(0, 30)
    def spot(i, j, k):
        a = (i / nu * 2 - 1) * reach; y = y0 + (y1 - y0) * j / nv; q = r + k + wave * noise.noise(Vector((a * 4 + off, y * 9, 0))) + .010 * abs(a) ** 3
        return Vector((q * 1.0 * math.sin(a), y + .008 * noise.noise(Vector((a * 3, off, 1))), up + q * 1.05 * math.cos(a) - low * abs(a) ** 2)), (a * r, y, k)
    g = {}
    for k in (0, thick):
        for i in range(nu + 1):
            for j in range(nv + 1): w, l = spot(i, j, k); g[i, j, k] = p._vert(w, l, sd)
    uv = lambda i, j: ((i / nu * 2 - 1) * reach * r, y0 + (y1 - y0) * j / nv)
    for i in range(nu):
        for j in range(nv):
            q = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)); p._face([g[a, b, thick] for a, b in q], [uv(a, b) for a, b in q], m); q = q[::-1]; p._face([g[a, b, 0] for a, b in q], [(uv(a, b)[0] + 40, uv(a, b)[1]) for a, b in q], m)
    def rim(a, b, n): p._face([g[(*a, 0)], g[(*b, 0)], g[(*b, thick)], g[(*a, thick)]], [(n, 0), (n + .03, 0), (n + .03, thick), (n, thick)], m)
    for i in range(nu): rim((i, 0), (i + 1, 0), 60 + i); rim((i + 1, nv), (i, nv), 100 + i)
    for j in range(nv): rim((nu, j), (nu, j + 1), 140 + j); rim((0, j + 1), (0, j), 180 + j)
arch(gear, "wool", -.21, .27, .262, 1.62, .012); arch(gear, "leather", -.11, .15, .277, .78, .016, wave=.002)
for s in (-1, 1):   # tassels along the hem
    for i in range(12):
        a = s * 1.62; q = .262 + .010 * abs(a) ** 3; at = Vector((q * math.sin(a), -.20 + i * .0425, .785 + q * 1.05 * math.cos(a) + .012)); strands(gear, "cord", [(at + Vector((s * U(0, .008), U(-.007, .007), 0)), (s * U(-.05, .15), U(-.08, .08), -1), U(.045, .06), .0026) for _ in range(7)])
def hoop(mat, y, z, rx, rz, r, tilt=0, n=30, ry=0): gear.tube(mat, [(rx * math.sin(t), y + rz * math.cos(t) * math.sin(tilt) + ry * math.sin(t) ** 2, z + rz * math.cos(t) * math.cos(tilt)) for t in (math.tau * k / n for k in range(n + 1))], r, 8)
hoop("leather", .02, .78, .253, .272, .013)   # girth
hoop("leather", -.445, .925, .168, .200, .032, .75, 34); hoop("cord", -.470, .925, .172, .208, .011, .75, 40)   # padded collar
for s in (-1, 1):   # traces to the saddle, headcollar
    gear.tube("leather", [(s * .172, -.455, .915), (s * .205, -.36, .88), (s * .242, -.25, .87), (s * .262, -.10, .87), (s * .272, .02, .88)], .011, 6)
    gear.tube("leather", [(s * .079, -.985, 1.075), (s * .092, -.93, 1.13), (s * .108, -.85, 1.165), (s * .112, -.775, 1.20), (s * .09, -.725, 1.285), (0, -.715, 1.335)], .0075, 6)
    gear.lathe("brass", [(0, -.008), (.014, -.008), (.017, 0), (.014, .008), (0, .008)], 12, xf=lambda q, s=s: Vector((s * (.115 + q.z), -.80 + q.x, 1.185 + q.y)))
gear.tube("leather", [(.082 * math.cos(t), -.98 - .045 * math.sin(t) * .6, 1.075 + .078 * math.sin(t)) for t in (math.tau * k / 22 for k in range(23))], .0075, 6)
gear_o = gear.mesh("gear")
bpy.ops.object.select_all(action="DESELECT"); body.select_set(True); gear_o.select_set(True); bpy.context.view_layer.objects.active = body; bpy.ops.object.join(); body.name = body.data.name = "donkey_body"

# ---------- leg, hung from its hip ----------
leg = shape("donkey_leg", [((0, .004, -.02), (.062, .078, .09)), ((0, -.006, -.262), (.037, .042, .044)), ((0, .002, -.475), (.031, .037, .032)), ((0, .024, -.478), (.018, .02, .03))], [((0, 0, -.02), (0, 0, -.24), .062, .036), ((0, -.002, -.27), (0, .003, -.46), .029, .0245), ((0, .002, -.47), (0, -.018, -.535), .029, .036)], .008, 5, 1500)
leg.data.materials.append(bpy.data.materials["shank"]); hoof = Piece()
hoof.lathe("hoof", [(0, -.6), (.052, -.6), (.054, -.592), (.049, -.56), (.043, -.53), (.038, -.522), (0, -.52)], 20, (0, -.018, 0), wave=lambda t, z: .003 * math.cos(t + math.pi / 2) - .0008 * math.sin(z * 700)); hoof_o = hoof.mesh("hoof_o")
bpy.ops.object.select_all(action="DESELECT"); leg.select_set(True); hoof_o.select_set(True); bpy.context.view_layer.objects.active = leg; bpy.ops.object.join(); leg.data.name = "donkey_leg"
print("BUILT", len(body.data.polygons), len(leg.data.polygons), flush=True)

if "photo" in DO:
    legs = []
    for x, y in ((-.13, -.3), (.13, -.3), (-.13, .3), (.13, .3)): o = leg.copy(); bpy.context.collection.objects.link(o); o.location = (x, y, .6); legs.append(o)
    leg.hide_render = True; bpy.ops.mesh.primitive_plane_add(size=60); g = bpy.context.object; real.earth("earth", "9A7A52", "6B4E30"); g.data.materials.append(bpy.data.materials["earth"])
    real.photo(os.path.join(ROOT, "Logs/art/donkey_photo.jpg"), (-2.7, -2.5, 1.5), (0, -.2, .82), 50); real.photo(os.path.join(ROOT, "Logs/art/donkey_head.jpg"), (-1.1, -1.9, 1.45), (0, -.75, 1.18), 60)
    for o in legs + [g]: bpy.data.objects.remove(o)
    leg.hide_render = False
if "bake" in DO:
    leg.location.x = 0; body.hide_render = False; real.pack([body, leg], .002)
    # The coat reads its place in the world, so each is baked where it stands, alone.
    leg.hide_render = True; body_only = [body]; real.bake([body, leg], "donkey", 2048, os.path.join(ROOT, "Assets/Textures"), ao=.35, ground=False, alone=True)
    for o in (body, leg): real.export(o, os.path.join(ROOT, "Assets/Models"))
print("DONE", flush=True)
