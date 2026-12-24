"""Generates every model. Run: blender -b --factory-startup -P Art/build_models.py -- <output folder>
All models share one Unity material. Vertex colour = colour x baked occlusion, UV.x = wind weight, UV.y = night glow."""
import bpy, bmesh, math, os, random, sys
from mathutils import Vector
from mathutils.bvhtree import BVHTree

OUT = sys.argv[sys.argv.index("--") + 1]
ONLY = sys.argv[sys.argv.index("--") + 2:]   # optional name prefixes: export just these
COLORS = dict(soil="8A5632", furrow="6B4226", green="7CC042", green2="5FA63A", stem="C9A840", gold="F7BE3A", gold2="E8A527",
              trunk="7B5B3E", trunk2="6A4C34", olive="75934C", olive2="93AE64", olive3="5E7E41", cypress="3F6B43", cypress2="4F7F4C",
              stone="E9D6AE", stone2="D2B888", stone3="C4A878", dome="F7ECD2", door="2A8291", frame="1F6472", wood="B0773F",
              wood2="8A5830", red="D9483A", cream="FFF3DC", clay="C06D3E", clay2="A85A32", dark="33231A", fire="FF9A3A",
              window="FFD27A", iron="3B3A3F", white="FFFDF5", comb="E03A2E", beak="F2A02E", hen="C97B3C", rock="C9BFA8",
              poppy="E8342A", yellow="FFD63D", water="4FB3C9", rope="C9A86A", purple="8E5BB5", pink="E85C97", magenta="D42C86", magenta2="F065AC", skin="D9A070", thobe="F4EBDA", black="2B2730",
              vest="6B4A35", hair="E9E6E0", hay="E3BC58", hay2="C99B3C", blue="4C8FC0",
              ripe="F0AE3C", ripe2="D98A26", straw="D2A548", unripe="A9BF55", blush="E08262", smile="B5483C", fruit="4B2B4F", fruit2="7A8F35", oil="F0B414", net="5E8C6A", donkey="9A8F88", muzzle="E9E2D6", tomato="E2412B", tomato2="F0703A", egg="FBF0DC", vineleaf="6DAF45", tomatoleaf="58963C", crust="D9964A", crust2="B96F2E", dough="F6E6C4", mint="6FBFA0", navy="3D4F7A", plum="7A4467", brown="8A5A3C", grey="B8B2A8", sand="DCC79C", teal="3F8F8C", rust="B5552E", lash="4A3527", roof="C4553A", fire2="FF7A1E", onion="C98BB0", onion2="F0E2EC", cuke="4E9A3A", cuke2="8CC465", lentil="C9864A", melon="3F8F3E", melon2="A9D479", mintl="3FA35B", mintl2="6CC878", wool="FBF4E4", wool2="EFE4CC", face="4A3B36", milk="FFFFFA", cheese="FFE08A", mud="4F2F1E", mud2="3E2417", hide="A8744A", steel="B4C2CC", hide2="8B5A38", bunt1="E2412B", bunt2="F7BE3A", bunt3="3F8F8C")
WIND = {"green", "green2", "stem", "gold", "gold2", "olive", "olive2", "olive3", "cypress", "cypress2", "poppy", "yellow", "purple", "pink", "magenta", "magenta2", "ripe", "ripe2", "straw", "unripe", "vineleaf", "tomatoleaf", "mintl", "mintl2"}
GLOW = {"window": 1.0, "fire": 1.6}
parts = []
R = random.Random(7)
U = R.uniform

def mat(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)

def add(color, rot=(0, 0, 0), scale=(1, 1, 1), smooth=False, bevel=0):
    o = bpy.context.object
    o.rotation_euler, o.scale = rot, scale
    o.data.materials.clear()
    o.data.materials.append(mat(color))
    if smooth:
        for p in o.data.polygons: p.use_smooth = True
    if bevel:
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        m = o.modifiers.new("b", "BEVEL"); m.width = min(bevel, min(o.dimensions) * .3); m.segments = 1
        bpy.ops.object.modifier_apply(modifier="b")
    parts.append(o)
    return o

def box(c, loc, size, rot=(0, 0, 0), bevel=.03):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    return add(c, rot, size, bevel=bevel)

def cyl(c, loc, r, h, n=8, rot=(0, 0, 0), r2=None, smooth=False):
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r, radius2=r if r2 is None else r2, depth=h, location=loc)
    return add(c, rot, smooth=smooth)

def ball(c, loc, r, squash=1, sub=2, jitter=0, smooth=True, stretch=1):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=r, location=loc)
    o = add(c, scale=(stretch, 1, squash), smooth=smooth)
    for v in o.data.vertices: v.co *= 1 + U(-jitter, jitter)
    return o

def cards(colors, spots, w, h):
    """Small leaf diamonds. spots = (position, outward direction)."""
    for c in colors:
        bm = bmesh.new()
        for p, d in spots[colors.index(c)::len(colors)]:
            d = (Vector(d) + Vector((U(-.6, .6), U(-.6, .6), U(-.3, .6)))).normalized()
            s = d.cross(Vector((U(-1, 1), U(-1, 1), U(-1, 1)))).normalized() * w * U(.7, 1.2)
            p, d = Vector(p), d * h * U(.7, 1.3)
            bm.faces.new([bm.verts.new(q) for q in (p, p + d * .5 + s, p + d, p + d * .5 - s)])
        me = bpy.data.meshes.new("cards"); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new("cards", me); bpy.context.collection.objects.link(o)
        bpy.context.view_layer.objects.active = o
        add(c)

def foliage(colors, centres, count, w, h, squash=.9, droop=0):
    """Leaves covering round clumps. Normals point away from the clump, so the crown shades as one soft volume."""
    low = min(c[2] - r for c, r in centres); high = max(c[2] + r for c, r in centres)
    weights = [r * r for _, r in centres]
    bms = {c: ([], [], [], []) for c in colors}
    for _ in range(count):
        c, r = R.choices(centres, weights)[0]; c = Vector(c)
        d = Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(.25, 1))).normalized()
        p = c + Vector((d.x, d.y, d.z * squash)) * r * U(.86, 1.06)
        if any((p - Vector(c2)).length < r2 * .8 for c2, r2 in centres): continue
        out = (d + Vector((U(-.8, .8), U(-.8, .8), U(-.5, .7) - droop))).normalized()
        side = out.cross((d + Vector((U(-.5, .5), U(-.5, .5), U(-.5, .5)))).normalized()).normalized() * w * U(.7, 1.25)
        L = out * h * U(.7, 1.3); up = (p.z - low) / (high - low)
        vs, fs, ns, sh = bms[R.choice(colors)]
        k = len(vs); vs += [p, p + L * .45 + side, p + L, p + L * .45 - side]; fs.append((k, k + 1, k + 2, k + 3))
        ns += [(d + Vector((0, 0, .25))).normalized()] * 4; s = .5 + .5 * up + U(-.07, .07); sh += [s * .82, s, s * 1.1, s]
    for c, (vs, fs, ns, sh) in bms.items():
        me = bpy.data.meshes.new("leaves"); me.from_pydata(vs, [], fs)
        me.attributes.new("cn", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", [x for n in ns for x in n])
        me.attributes.new("shade", "FLOAT", "POINT").data.foreach_set("value", sh)
        o = bpy.data.objects.new("leaves", me); bpy.context.collection.objects.link(o)
        bpy.context.view_layer.objects.active = o
        add(c)

def srgb(h): return [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]

def hemisphere(n):
    while True:
        d = Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))).normalized()
        if d.dot(n) > .1: return d

def export(name, wind=None, ao=1.0, reach=1.2, ground=True):
    if ONLY and not name.startswith(tuple(ONLY)):
        for p in parts: bpy.data.objects.remove(p)
        parts.clear(); return
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    o = bpy.context.object
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.name = name
    me = o.data; me.name = name
    top = max(v.co.z for v in me.vertices)
    tree = BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices for p in me.polygons])
    occl = {}
    def occlusion(v):
        if v.index not in occl:
            hit = 0
            for _ in range(20):
                d = hemisphere(v.normal)
                start = v.co + v.normal * .015 + d * .01
                loc, *_r, dist = tree.ray_cast(start, d, reach)
                if loc is not None: hit += 1 - dist / reach * .6
                elif ground and d.z < 0 and -start.z / d.z < reach: hit += .7
            occl[v.index] = 1 - ao * min(1, hit / 20 * 1.15) * .62
        return occl[v.index]
    shade = [a.value for a in me.attributes["shade"].data] if "shade" in me.attributes else None
    if shade:
        cn = [a.vector.copy() for a in me.attributes["cn"].data]
        normals = [cn[l.vertex_index] if shade[l.vertex_index] else me.corner_normals[l.index].vector.copy() for l in me.loops]
        me.attributes.remove(me.attributes["cn"]); me.attributes.remove(me.attributes["shade"])
        me.normals_split_custom_set(normals)
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    uv = me.uv_layers.new(name="UVMap")
    col = me.color_attributes.new("Color", "BYTE_COLOR", "CORNER")
    names = [m.name for m in me.materials]
    for p in me.polygons:
        n = names[p.material_index]; base = srgb(COLORS[n]); tone = 1 if p.use_smooth else U(.955, 1.045)
        for li in p.loop_indices:
            v = me.vertices[me.loops[li].vertex_index]
            k = shade[v.index] if shade and shade[v.index] else occlusion(v)
            # Occluded areas shift warm instead of going grey.
            col.data[li].color_srgb = [min(1, base[i] * tone * k ** (.85, 1.0, 1.1)[i]) for i in range(3)] + [1]
            w = (wind(v.co) if wind else max(0, v.co.z) / top) if n in WIND else 0
            uv.data[li].uv = (w, GLOW.get(n, 0))
    me.color_attributes.active_color = me.color_attributes["Color"]
    me.materials.clear()
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={"MESH"},
                             bake_space_transform=True, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL",
                             mesh_smooth_type="FACE", add_leaf_bones=False, colors_type="SRGB")
    print("EXPORTED", name, len(me.polygons), "faces", flush=True)
    bpy.data.objects.remove(o)
    parts.clear()

bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
os.makedirs(OUT, exist_ok=True)

# ---------- farm ----------
ROWS = (-.72, -.24, .24, .72)
box("soil", (0, 0, .04), (2.1, 2.1, .16), bevel=.06)
for y in ROWS:
    for i in range(9): ball("furrow", (-.84 + i * .21, y + U(-.02, .02), .11), U(.15, .18), .62, 1, .08, False)
for i in range(18):
    a = i / 18 * math.tau; q = max(abs(math.cos(a)), abs(math.sin(a)))
    ball("rock", (1.08 * math.cos(a) / q, 1.08 * math.sin(a) / q, .06), U(.07, .13), .7, 1, .15, False)
export("plot")

def shaped(chunks):
    """Raw meshes with their own normals and shade. chunks = {colour: (verts, faces, normals, shades)}"""
    for c, (vs, fs, ns, sh) in chunks.items():
        if not vs: continue
        me = bpy.data.meshes.new("shaped"); me.from_pydata(vs, [], fs)
        me.attributes.new("cn", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", [x for n in ns for x in n])
        me.attributes.new("shade", "FLOAT", "POINT").data.foreach_set("value", sh)
        o = bpy.data.objects.new("shaped", me); bpy.context.collection.objects.link(o)
        bpy.context.view_layer.objects.active = o
        add(c)

def wheat(name, h, stem, leaf, ears, seed=5):
    """Bending stalks with leaves; ripe ears carry rows of plump grains and long awns, and nod with their weight."""
    R.seed(seed); chunks = {}
    def put(c, vs, fs, ns, sh):
        V, F, N, S = chunks.setdefault(c, ([], [], [], [])); k = len(V)
        V += vs; F += [tuple(i + k for i in f) for f in fs]; N += ns; S += sh
    up = Vector((0, 0, 1))
    def blade(c, p, d, length, width, droop, s0, s1):
        side = d.cross(up).normalized() * width; m = p + d * length * .55; e = p + d * length - up * droop
        put(c, [p - side * .6, p + side * .6, m + side, m - side, e], [(0, 1, 2, 3), (3, 2, 4)], [(up + d * .4).normalized()] * 5, [s0, s0, (s0 + s1) / 2, (s0 + s1) / 2, s1])
    lean = Vector((.55, .8, 0)).normalized()
    for y in ROWS:
        for i in range(18):
            root = Vector((-.9 + i * .106 + U(-.03, .03), y + U(-.09, .09), .1)); hh = h * U(.82, 1.15)
            bend = (lean * U(.1, .3) + Vector((U(-.18, .18), U(-.18, .18), 0))) * (h if ears else h * .7)
            at = lambda t: root + up * hh * t + bend * t * t
            ring, r0 = [], .016
            for k in range(4):
                t = k / 3
                ring.append([at(t) + Vector((math.cos(q), math.sin(q), 0)) * r0 * (1.25 - t * .55) for q in (0, 2.1, 4.2)])
            put(stem, [v for r in ring for v in r], [(k * 3 + j, k * 3 + (j + 1) % 3, k * 3 + 3 + (j + 1) % 3, k * 3 + 3 + j) for k in range(3) for j in range(3)],
                [(Vector((math.cos(q), math.sin(q), .5))).normalized() for _ in range(4) for q in (0, 2.1, 4.2)], [.42 + .5 * (k / 3) for k in range(4) for _ in range(3)])
            for t in ((.2, .45, .7) if h > .25 else (.15, .5)):
                q = U(0, 6.28); d = Vector((math.cos(q), math.sin(q), U(.9, 1.6))).normalized()
                blade(leaf, at(t), d, h * U(.35, .55) + .06, .02, h * .12, .45 + .4 * t, .75 + .3 * t)
            if not ears: continue
            tip, d = at(1), (up * hh + bend * 2).normalized(); d = (d + lean * U(.1, .5) + Vector((U(-.2, .2), U(-.2, .2), 0))).normalized()
            sx = d.orthogonal().normalized(); sy = d.cross(sx); c0 = ears[0] if R.random() < .6 else ears[1]
            for lev in range(7):
                wide = (.75, 1, 1.05, 1, .9, .75, .5)[lev]; c = tip + d * lev * .054 - up * lev * lev * .0022
                for j in range(3):
                    q = j * 2.094 + (lev % 2) * 1.047; o = sx * math.cos(q) + sy * math.sin(q); g = (d + o * .55).normalized(); t1 = g.cross(d).normalized()
                    p = c + o * .024 * wide; L, W = .09 * wide, .031 * wide; m = p + g * L * .45; t2 = t1.cross(g)
                    s1 = U(.86, 1.08)
                    put(ears[(lev + j) % 2] if R.random() < .3 else c0, [p, m + t1 * W, m + t2 * W, m - t1 * W, m - t2 * W, p + g * L],
                        [(0, 2, 1), (0, 3, 2), (0, 4, 3), (0, 1, 4), (5, 1, 2), (5, 2, 3), (5, 3, 4), (5, 4, 1)],
                        [(o - d * .3).normalized()] + [(o + x * .7).normalized() for x in (t1, t2, -t1, -t2)] + [(o + d).normalized()], [s1 * .55, s1 * .85, s1 * .85, s1 * .85, s1 * .85, s1 * 1.12])
                    if lev > 1 and j != lev % 3: blade(ears[0], p + g * L * .8, (d + o * .28).normalized(), .17, .005, 0, .9, 1.15)
    shaped(chunks)
    export(name, wind=lambda c: max(0, c.z - .1) / .95)

wheat("wheat_0", .15, "green", "green", None)
wheat("wheat_1", .45, "green2", "green", None)
wheat("wheat_2", .68, "green2", "green", ("unripe", "green"))
wheat("wheat_3", .72, "straw", "straw", ("ripe", "ripe2"))

# ---------- trees and plants ----------
CENTRES = {}
def olive(name, seed, blobs, leaves):
    R.seed(seed)
    for k in range(5):
        a = k / 5 * math.tau
        cyl("trunk2" if k % 2 else "trunk", (.1 * math.cos(a), .1 * math.sin(a), .45), .17, 1.0, 6, (U(-.18, .18), U(-.18, .18), U(0, 3)), .1)
        cyl("trunk2", (.3 * math.cos(a), .3 * math.sin(a), .05), .12, .3, 5, (0, .9, a), .03)
    for k in range(3):
        a = k / 3 * math.tau + .4
        cyl("trunk", (.25 * math.cos(a), .25 * math.sin(a), 1.12), .09, .75, 5, (0, .6, a), .05)
    centres = [((0, 0, 1.95), .66)]
    for k in range(blobs):
        a = k / blobs * math.tau + U(-.2, .2); r = U(.52, .8)
        centres.append(((r * math.cos(a), r * math.sin(a), U(1.3, 2.0)), U(.4, .55)))
    CENTRES[name] = centres
    for c, r in centres: ball("olive3", c, r * .8, .9, 1, .05)
    big = 1 if leaves > 1000 else 1.75
    foliage(["olive", "olive2", "olive", "olive3"], centres, leaves, .05 * big, .25 * big)
    export(name, wind=lambda c: max(0, c.z - .9) / 3, reach=1.0)
olive("olive_tree", 3, 7, 2600); olive("olive_tree_b", 11, 6, 2400); olive("olive_far", 5, 6, 620)

def cypress(name, leaves, big):
    R.seed(21)
    centres = [((U(-.03, .03), U(-.03, .03), .75 + i * .42), .5 - i * .046) for i in range(9)]
    for c, r in centres: ball("cypress", c, r * .82, 1.2, 1, .04)
    foliage(["cypress", "cypress2", "cypress2"], centres, leaves, .045 * big, .26 * big, 1.2, -1.1)
    cyl("trunk", (0, 0, .2), .13, .5, 6)
    export(name, wind=lambda c: max(0, c.z - .5) / 7)
cypress("cypress", 2600, 1); cypress("cypress_far", 600, 1.8)

for i in range(8): cards(["green"], [((U(-.17, .17), U(-.17, .17), 0), (U(-.4, .4), U(-.4, .4), 1.3))], .026, .3)
export("tuft", ao=.3, wind=lambda c: c.z / .5)

def flower(name, petal, heart, n):
    for _ in range(n):
        x, y, h = U(-.25, .25), U(-.25, .25), U(.2, .36)
        cyl("green2", (x, y, h / 2), .012, h, 3)
        ball(petal, (x, y, h), .062, .55, 1, .06); ball(heart, (x, y, h + .03), .024, 1, 1)
    export(name, ao=.2, wind=lambda c: c.z / .6)
flower("poppy", "poppy", "dark", 5); flower("daisy", "white", "yellow", 5)

for x, y, r in ((0, 0, .35), (.35, .1, .22), (-.1, -.32, .16)): ball("rock", (x, y, r * .4), r, .75, 2, .12, False)
export("rock")

# ---------- buildings ----------
def window(x, y, z, side, w=.62, h=.95):
    """side 0 faces front (-Y), side 1 faces left (-X), side 2 faces right (+X)."""
    f = (lambda a, d, zz: (x + a, y - d, zz)) if side == 0 else (lambda a, d, zz: (x - d, y + a, zz)) if side == 1 else (lambda a, d, zz: (x + d, y + a, zz))
    s = (lambda a, d, zz: (a, d, zz)) if side == 0 else (lambda a, d, zz: (d, a, zz))
    rot = (math.pi / 2, 0, 0) if side == 0 else (0, math.pi / 2, 0)
    box("stone2", f(0, .02, z), s(w + .2, .1, h + .1)); cyl("stone2", f(0, .02, z + h / 2), w / 2 + .1, .1, 14, rot)
    box("window", f(0, .05, z), s(w, .08, h), bevel=0); cyl("window", f(0, .05, z + h / 2), w / 2, .08, 14, rot)
    box("frame", f(0, .1, z + .1), s(.05, .03, h + .4), bevel=0); box("frame", f(0, .1, z + .1), s(w, .03, .05), bevel=0)
    for sx in (-1, 1): box("door", f(sx * (w / 2 + .17), .09, z), s(.3, .06, h), bevel=.015)
    box("stone3", f(0, .1, z - h / 2 - .08), s(w + .3, .24, .1))

def flowers_on(x, y, z, w):
    box("clay2", (x, y, z), (w, .2, .16))
    for _ in range(12):
        p = (x + U(-w / 2, w / 2), y + U(-.08, .08), z + U(.1, .24))
        ball(R.choice(["green2", "pink", "poppy", "pink"]), p, .065, 1, 1, .1)

def house(name, dome, floor2):
    box("stone", (0, 0, 1.15), (3.4, 2.8, 2.3), bevel=.05)
    for _ in range(46):   # raised stones break up the flat walls
        s = R.choice((0, 1, 2)); z = .4 + R.randrange(7) * .27
        if s == 0: box(R.choice(["stone2", "dome", "stone"]), (U(-1.5, 1.5), -1.4, z), (U(.26, .46), .05, .2), bevel=.02)
        else: box(R.choice(["stone2", "dome", "stone"]), ((-1.7, 1.7)[s - 1], U(-1.2, 1.2), z), (.05, U(.26, .46), .2), bevel=.02)
    for sx in (-1, 1):
        for i in range(8): box("stone2", (sx * 1.66, -1.36, .18 + i * .28), (.3 if i % 2 else .44, .3 if i % 2 else .22, .24))
    box("stone3", (0, 0, .1), (3.7, 3.1, .2)); box("stone2", (0, 0, 2.36), (3.75, 3.15, .16))
    for y in (-1.45, 1.45): box("stone", (0, y, 2.56), (3.6, .16, .3))
    for x in (-1.72, 1.72): box("stone", (x, 0, 2.56), (.16, 3.0, .3))
    if dome:
        cyl("stone2", (-.5, .1, 2.6), 1.08, .4, 20); ball("dome", (-.5, .1, 2.75), 1.0, .85, 4); ball("gold2", (-.5, .1, 3.68), .09, 1.4)
    if floor2:
        box("stone", (.7, .3, 3.2), (1.9, 1.9, 1.6), bevel=.05); box("stone2", (.7, .3, 4.05), (2.15, 2.15, .14)); window(.7, -.65, 3.2, 0, .5, .7)
    box("stone2", (0, -1.42, .85), (1.1, .14, 1.7)); cyl("stone2", (0, -1.42, 1.65), .55, .14, 18, (math.pi / 2, 0, 0))
    box("door", (0, -1.48, .82), (.8, .1, 1.5)); cyl("door", (0, -1.48, 1.57), .4, .1, 18, (math.pi / 2, 0, 0))
    for x in (-.2, .2): box("frame", (x, -1.54, .85), (.28, .04, 1.2))
    ball("gold2", (.07, -1.57, .85), .04)
    box("stone3", (0, -1.85, .12), (1.5, .8, .24)); box("stone3", (0, -2.2, .05), (1.8, .6, .12))
    window(-1.12, -1.4, 1.3, 0); window(1.12, -1.4, 1.3, 0)
    window(-1.7, .55, 1.3, 1); window(1.7, 0, 1.3, 2)
    vine = [((-1.78, -1.2 + U(-.12, .12), .3 + i * .26), U(.17, .27)) for i in range(8)] + [((-1.72 + i * .24, -1.5, 2.3 + U(-.1, .14)), U(.17, .28)) for i in range(7)] + [((-1.85, -1.0 + i * .22, 2.35 + U(-.1, .1)), U(.16, .26)) for i in range(5)]
    for c, r in vine: ball("olive3", c, r * .7, 1, 1, .1)
    foliage(["magenta", "magenta2", "green2", "magenta", "olive"], vine, 1500, .05, .13)
    for x in (-1.12, 1.12): flowers_on(x, -1.6, .82, .7)
    for x in (-.85, .85):
        cyl("clay", (x, -1.85, .3), .13, .4, 10, r2=.2)
        for _ in range(12): ball(R.choice(["green2", "olive", "pink"]), (x + U(-.17, .17), -1.85 + U(-.17, .17), U(.55, .82)), .1, 1, 1, .1)
    cyl("iron", (.62, -1.62, 1.9), .015, .35, 5); box("window", (.62, -1.62, 1.62), (.15, .15, .22), bevel=0); box("iron", (.62, -1.62, 1.76), (.2, .2, .05))
    export(name, wind=lambda c: .02)

house("house", True, False); house("house_b", False, True)

ball("clay", (0, 0, .3), .85, .95, 3); ball("clay2", (0, 0, 1.08), .2, .5, 2)
for i in range(16):
    a = i / 16 * math.tau; box("stone2" if i % 2 else "stone3", (1.0 * math.cos(a), 1.0 * math.sin(a), .15), (.3, .36, .3), (0, 0, a), .05)
box("clay2", (0, -.78, .55), (.68, .26, .6), bevel=.08); box("dark", (0, -.86, .53), (.46, .16, .42))
for i in range(6): cyl("wood2", (1.35 + (i % 3) * .17 - (i // 3) * .08, .1, .1 + (i // 3) * .16), .085, .75, 7, (math.pi / 2, 0, 0))
# plates went to the bread table: for i in range(3): cyl("cream", (-1.3, -.3 + i * .02, .1 + i * .06), .24, .045, 14, smooth=False)
export("tabun")

for x in (-1.1, 1.1):
    for y in (-.65, .65): cyl("wood2", (x, y, 1.02 + .15 * (y > 0)), .06, 2.04 + .3 * (y > 0), 7)
for i in range(7): box("wood" if i % 2 else "wood2", (-.96 + i * .32, -.72, .5), (.3, .07, .95), bevel=.02)
box("wood2", (0, -.35, .5), (2.1, .66, .9)); box("wood", (0, -.38, 1.02), (2.4, .95, .09))
for i in range(8):
    c = "red" if i % 2 == 0 else "cream"; x = -1.12 + i * .32
    box(c, (x, 0, 2.2), (.32, 1.85, .05), (.22, 0, 0), .01); cyl(c, (x, -.92, 1.97), .16, .05, 12, (math.pi / 2, 0, 0))
for i, c in enumerate(("gold", "olive", "red")):
    x = -.75 + i * .72
    box("wood2", (x, -.4, 1.16), (.6, .62, .2), (.12, 0, 0))
    for dx in range(4):
        for dy in range(3): ball(c, (x - .2 + dx * .135, -.6 + dy * .18, 1.27 + dy * .02 + U(0, .03)), .082, 1, 1)
for x in (-1.45, 1.5): cyl("wood", (x, -.6, .28), .24, .56, 10, r2=.29); ball("gold", (x, -.6, .56), .26, .45, 2, .06)
cyl("iron", (-1.1, -.95, 1.75), .015, .3, 5); box("window", (-1.1, -.95, 1.5), (.16, .16, .24), bevel=0); box("iron", (-1.1, -.95, 1.64), (.21, .21, .05))
export("stall")

for x in (-1, 1): box("wood2", (x, 0, .42), (.15, .15, .86), (0, 0, U(-.1, .1)), .03)
for z in (.32, .64): box("wood", (0, U(-.02, .02), z), (2.0, .06, .13), (0, U(-.02, .02), 0), .02)
export("fence")

for ring in range(3):
    for i in range(12):
        a = (i + ring * .5) / 12 * math.tau; box(R.choice(["stone2", "stone3", "stone"]), (.62 * math.cos(a), .62 * math.sin(a), .14 + ring * .26), (.24, .32, .25), (0, 0, a), .04)
cyl("water", (0, 0, .55), .55, .05, 16)
for x in (-.72, .72): box("wood2", (x, 0, 1.0), (.12, .12, 2.0))
cyl("wood", (0, 0, 1.55), .08, 1.5, 8, (0, math.pi / 2, 0)); cyl("rope", (0, 0, 1.2), .018, .7, 5); cyl("wood2", (0, 0, .88), .12, .24, 9, r2=.15)
for s in (-1, 1): box("clay", (0, s * .36, 2.1), (1.85, .85, .07), (s * -.55, 0, 0), .02)
export("well")

cyl("iron", (0, 0, .9), .035, 1.8, 6); cyl("stone3", (0, 0, .08), .17, .16, 8); box("iron", (0, 0, 1.78), (.3, .3, .05)); box("window", (0, 0, 1.96), (.2, .2, .3), bevel=0)
cyl("iron", (0, 0, 2.18), .21, .15, 4, (0, 0, .785), .02)
export("lantern")

ball("white", (0, .03, .27), .19, .88, 2, .02, stretch=.85); ball("white", (0, -.13, .44), .095, 1.25)
for i in range(4): ball("cream", (U(-.03, .03), .22 + .025 * i, .33 + .05 * i), .075, 1.4, 1)
for s in (-1, 1): ball("cream", (s * .15, .04, .28), .11, .7, 2, 0, stretch=.4); ball("dark", (s * .07, -.19, .48), .016, 1, 1); cyl("beak", (s * .06, .02, .06), .014, .13, 4)
for i in range(3): ball("comb", (0, -.17 + i * .05, .57 - abs(i - 1) * .015), .03, 1.2, 1)
cyl("beak", (0, -.25, .45), .03, .09, 5, (math.pi / 2, 0, 0), .002); ball("comb", (0, -.21, .38), .024, 1.4, 1)
export("hen", ao=.6)

box("dark", (0, 0, 0), (.08, .3, .06)); export("bird_body", ao=0, ground=False)
cards(["dark"], [((0, 0, 0), (1, 0, 0))], .09, .5); parts[-1].data.vertices[2].co = (.5, .08, .0); parts[-1].data.vertices[1].co = (.24, .12, 0); parts[-1].data.vertices[3].co = (.24, -.1, 0); parts[-1].data.vertices[0].co = (0, 0, 0)
export("bird_wing", ao=0, ground=False)

# ---------- people and props ----------
# Each limb is its own model with the joint at the origin. Scripts/Villager.cs moves them.
def person(name, robe, over, scarf, old_man):
    # Robe: a lathe with soft folds
    n, prof = 36, ((.10, .335), (.13, .345), (.35, .30), (.6, .245), (.8, .225), (.95, .225), (1.05, .19), (1.12, .09))
    vs, fs = [], []
    for z, r in prof:
        for k in range(n):
            a = k / n * math.tau; f = 1 + .055 * math.sin(a * 9) * max(0, 1 - z / .75); vs.append((r * f * math.cos(a), r * f * math.sin(a) * .92, z))
    for i in range(len(prof) - 1):
        for k in range(n): fs.append((i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k))
    fs.append(tuple(range(n))[::-1]); fs.append(tuple((len(prof) - 1) * n + k for k in range(n)))
    me = bpy.data.meshes.new("robe"); me.from_pydata(vs, [], fs); o = bpy.data.objects.new("robe", me); bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; add(robe, smooth=True)
    if old_man:
        for s in (-1, 1): ball(over, (s * .125, -.02, .88), .185, 1.35, 3)
        for z in (.72, .8, .88, .96): ball("gold2", (0, -.222, z), .016, 1, 2)
        cyl("vest", (0, 0, .66), .247, .055, 28, r2=.243, smooth=True); box("gold2", (0, -.24, .66), (.07, .03, .06), bevel=.01)
    else:
        for row in range(6):   # tatreez: cross-stitch chest panel
            for col in range(5):
                if (row + col) % 2 == 0: box("red", ((col - 2) * .042, -.232 - .004 * row, .98 - row * .05), (.036, .02, .036), (0, math.pi / 4, 0), 0)
                elif row % 2: box("gold", ((col - 2) * .042, -.232 - .004 * row, .98 - row * .05), (.02, .02, .02), (0, 0, 0), 0)
        for band, z in ((0, .17), (1, .24)):
            for i in range(30):
                a = i / 30 * math.tau; rr = .352 - .012 * band * 1.6; box(("red", "gold")[(i + band) % 2], (rr * math.cos(a), rr * .92 * math.sin(a), z), (.025, .045, .045), (math.pi / 4, 0, a), 0)
        cyl("red", (0, 0, .68), .245, .05, 28, r2=.24, smooth=True)
    export(name + "_body", ao=.6)

    ball("skin", (0, -.02, .23), .235, 1.02, 3); ball("skin", (0, -.262, .20), .046, 1, 3); cyl("skin", (0, 0, .0), .09, .14, 12, smooth=True)
    for s in (-1, 1):
        ball("white", (s * .085, -.222, .265), .042, 1.1, 2); ball("dark", (s * .083, -.25, .263), .024, 1.2, 2); ball("white", (s * .075, -.271, .275), .008, 1, 1)
        ball("blush", (s * .14, -.195, .165), .04, .7, 2); ball("hair" if old_man else "vest", (s * .088, -.24, .328), .042, .28, 2, 0)
        if old_man: ball("hair", (s * .05, -.25, .135), .056, .55, 3, 0, stretch=1.3)
    if old_man: ball("hair", (0, -.17, .06), .12, .85, 3)
    else: ball("smile", (0, -.238, .125), .035, .4, 2, 0, stretch=1.2)
    ball(scarf, (0, .04, .3), .264, .98, 3); ball(scarf, (0, .14, .04), .24, 1.1, 3)
    for s in (-1, 1): ball(scarf, (s * .2, .03, .02), .1, 2.0, 3)
    if old_man:
        for z in (.40, .44):
            bpy.ops.mesh.primitive_torus_add(major_radius=.25, minor_radius=.02, major_segments=28, minor_segments=8, location=(0, .025, z)); add("black", (.12, 0, 0), smooth=True)
        for row in range(5):   # keffiyeh pattern on the back
            for i in range(9):
                a = .55 + i * .255; z = -.08 + row * .075; box("red", (.262 * math.cos(a), .125 + .262 * math.sin(a) * .95, z), (.042, .02, .042), (0, math.pi / 4, a + math.pi / 2), 0)
    export(name + "_head", ao=.5, ground=False)

    cyl(robe, (0, 0, -.19), .062, .4, 14, r2=.085, smooth=True); ball(robe, (0, 0, .0), .088, 1, 2); cyl("red" if not old_man else "stone2", (0, 0, -.375), .069, .04, 14, smooth=True)
    ball("skin", (0, -.005, -.43), .062, 1.1, 2); ball("skin", (0, -.055, -.41), .022, 1.4, 1)
    export(name + "_arm", ao=.4, ground=False)
person("jiddo", "thobe", "vest", "cream", True); person("teta", "black", "red", "white", False)
ball("vest", (0, -.05, -.05), .085, .62, 2); ball("vest", (0, -.12, -.06), .07, .6, 2); cyl("skin", (0, 0, .03), .045, .16, 8, smooth=True)
export("foot", ao=.2, ground=False)
cyl("wood2", (0, -.03, -.05), .02, .86, 8); ball("wood", (0, -.03, .39), .04, 1, 2)
export("cane", ao=.1, ground=False)

for s in (-1, 1):
    for i in range(12):
        a = i / 12 * math.tau; box("wood2", (s * .72, .45 * math.cos(a), .45 + .45 * math.sin(a)), (.09, .26, .09), (a, 0, 0), .015)
    for i in range(4): box("wood", (s * .72, 0, .45), (.05, .05, .84), (i * math.pi / 4, 0, 0), 0)
box("wood", (0, 0, .62), (1.25, 1.9, .1))
for s in (-1, 1): box("wood", (s * .62, 0, .84), (.07, 1.9, .34)); box("wood2", (s * .4, -1.5, .55), (.07, 1.3, .07), (.12, 0, 0))
hay = [((U(-.4, .4), U(-.7, .7), U(.85, 1.2)), U(.28, .4)) for _ in range(9)]
for c, r in hay: ball("hay2", c, r * .85, .9, 1, .1)
foliage(["hay", "hay2", "hay"], hay, 900, .016, .24)
export("cart")

for x, y, s in ((0, 0, 1), (.42, .1, .75), (.15, -.38, .58)):
    ball("clay", (x, y, .3 * s), .27 * s, 1.15, 3); cyl("clay2", (x, y, .64 * s), .1 * s, .14 * s, 14, r2=.14 * s, smooth=True); cyl("dark", (x, y, .712 * s), .11 * s, .01, 12)
    cyl("cream", (x, y, .36 * s), .272 * s, .045 * s, 20, smooth=True)
export("jars")

for x in (-1.3, 1.3): cyl("wood2", (x, 0, .95), .05, 1.9, 7); box("wood2", (x, 0, 1.8), (.06, .5, .06))
cyl("rope", (0, 0, 1.78), .012, 2.6, 4, (0, math.pi / 2, 0))
for i, (c, w, h) in enumerate((("white", .55, .8), ("blue", .4, .55), ("red", .5, .7), ("cream", .42, .6))):
    x = -.9 + i * .6
    # One rippling sheet, so it hangs like cloth
    vs = [(x + w * (a / 8 - .5), .05 * math.sin(a * 1.1 + i) * b / 6 + .035 * math.sin(b * 1.0 + i * 2), 1.77 - h * b / 6) for b in range(7) for a in range(9)]
    me = bpy.data.meshes.new("cloth"); me.from_pydata(vs, [], [(b * 9 + a, b * 9 + a + 1, b * 9 + a + 10, b * 9 + a + 9) for b in range(6) for a in range(8)])
    o = bpy.data.objects.new("cloth", me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o; add(c, smooth=True)
export("laundry")

# ---------- olive grove, press and order board ----------
def sign(x, y, tilt=.06):
    cyl("wood2", (x, y, .35), .035, .7, 6, (0, tilt, 0)); box("wood", (x, y - .03, .68), (.5, .05, .3), (0, tilt, 0), .02)
R.seed(31)
for i in range(16):
    a = i / 16 * math.tau; ball("rock", (.85 * math.cos(a), .85 * math.sin(a), .05), U(.1, .16), .7, 1, .15, False)
cyl("soil", (0, 0, .05), .85, .14, 20, r2=.72); ball("furrow", (0, 0, .08), .3, .5, 2, .06)
cyl("trunk", (0, 0, .35), .025, .5, 5); foliage(["olive", "olive2"], [((0, 0, .62), .17), ((.08, .05, .48), .12)], 46, .03, .15)
sign(.55, -.55)
export("tree_site")

def on_crown(count, put):
    for _ in range(count):
        c, r = R.choice(CENTRES["olive_tree_b"]); d = Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(-.1, .8))).normalized()
        put(Vector(c) + d * r * 1.05, d)
sway = lambda c: max(0, c.z - .9) / 3
on_crown(70, lambda p, d: ball(R.choice(["white", "cream"]), p, U(.035, .055), .8, 1)); export("olive_blossom", wind=sway, ao=.1)
on_crown(70, lambda p, d: ball(R.choice(["green", "fruit2"]), p, .058, 1.3, 1)); export("olive_green", wind=sway, ao=.1)
on_crown(95, lambda p, d: ball(R.choice(["fruit", "fruit", "fruit", "fruit2"]), p, .072, 1.3, 1)); export("olive_fruit", wind=sway, ao=.1)

# Harvest net under a ripe tree, with fallen olives
n = 28; vs = [(0, 0, .14)] + [(r * math.cos(k / n * math.tau), r * math.sin(k / n * math.tau), .13 + (.05 if r > 1.2 else 0) + U(0, .03)) for r in (.7, 1.28) for k in range(n)]
me = bpy.data.meshes.new("net"); me.from_pydata(vs, [], [(0, 1 + k, 1 + (k + 1) % n) for k in range(n)] + [(1 + k, 1 + n + k, 1 + n + (k + 1) % n, 1 + (k + 1) % n) for k in range(n)])
o = bpy.data.objects.new("net", me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o; add("net")
for _ in range(60):
    q, d = U(0, 6.28), U(.3, 1.15); ball(R.choice(["fruit", "fruit", "fruit2"]), (d * math.cos(q), d * math.sin(q), .19), .05, 1, 1)
export("olive_net", ao=.3)

def basket(x, y, z, r, fill):
    cyl("rope", (x, y, z + r * .55), r * .8, r * 1.1, 16, r2=r, smooth=True)
    for k in range(3): cyl("wood", (x, y, z + r * (.2 + k * .38)), r * (.87 + k * .07), .03, 16)
    for _ in range(26 if fill else 0):
        q, d = U(0, 6.28), r * .85 * math.sqrt(R.random()); ball(R.choice(["fruit", "fruit", "fruit2"]), (x + d * math.cos(q), y + d * math.sin(q), z + r * 1.12 + U(0, .05)), .055, 1, 1)
basket(0, 0, 0, .27, True); export("olive_basket", ao=.7)
ball("clay", (0, 0, .28), .22, 1.25, 3); cyl("clay2", (0, 0, .6), .085, .16, 14, r2=.12, smooth=True); cyl("oil", (0, 0, .68), .1, .02, 14); cyl("oil", (0, 0, .34), .222, .07, 20, smooth=True)
export("oil_jar", ao=.6)

# Orchard edging, ladder and crate
for i in range(7):
    for row in range(2): box(R.choice(["stone", "stone2", "stone3"]), (-.86 + i * .29 + (row % 2) * .1, U(-.03, .03), .1 + row * .17), (U(.24, .3), U(.24, .32), .17), (0, 0, U(-.1, .1)), .04)
export("low_wall")
for x in (-.2, .2): cyl("wood", (x, 0, .85), .03, 1.75, 6, (.0, x * -.18, 0))
for k in range(6): cyl("wood2", (0, 0, .2 + k * .27), .022, .44 - k * .012, 6, (0, math.pi / 2, 0))
export("ladder")

# ---------- the press yard: front is -Y, workshop at the back ----------
def yard():
    for ring, count in ((2.45, 34), (2.08, 28), (1.72, 23), (1.36, 18)):
        for i in range(count):
            a = (i + (ring * 7 % 1)) / count * math.tau; w = ring * math.tau / count
            box(R.choice(["stone2", "stone3", "stone", "stone2"]), (ring * math.cos(a), ring * math.sin(a), .05 + U(0, .015)), (.345, w * .95, .12), (0, 0, a), .025)
    cyl("stone3", (0, 0, .05), 1.25, .1, 30)
def shed():
    for i in range(9):   # paved floor
        for k in range(5): box(R.choice(["stone2", "stone3", "stone"]), (-1.65 + i * .41, 2.55 + k * .38, .04 + U(0, .01)), (.39, .36, .1), bevel=.025)
    for row in range(8):   # masonry back wall
        for i in range(8):
            box(R.choice(["stone", "stone", "stone2", "dome"]), (-1.68 + i * .48 + (row % 2) * .16 - .08, 4.22, .15 + row * .27), (.46, .3, .255), bevel=.03)
    for sx in (-1, 1):
        for row in range(9): box(R.choice(["stone2", "stone3"]), (sx * 1.85, 3.1, .14 + row * .27), (.34, .34, .26), bevel=.035)
        for row in range(8): box(R.choice(["stone", "stone2"]), (sx * 1.88, 3.68, .15 + row * .27), (.26, .82, .255), bevel=.03)
    box("wood2", (0, 3.1, 2.56), (4.1, .2, .16))
    for i in range(13):   # clay tile roof
        for k in range(4): cyl("clay" if (i + k) % 3 else "clay2", (-1.98 + i * .33, 3.06 + k * .4, 2.72 - k * .075), .17, .46, 9, (math.pi / 2 + .18, 0, 0), .15, True)
yard(); shed()
cyl("stone2", (0, 0, .4), .95, .6, 30, r2=.92, smooth=True); cyl("stone", (0, 0, .7), 1.04, .1, 30); cyl("dark", (0, 0, .755), .86, .02, 30); cyl("wood2", (0, 0, 1.15), .085, 1.4, 10); ball("wood", (0, 0, 1.88), .12, 1, 2)
# Screw press frame under the roof
box("stone3", (0, 3.52, .28), (1.5, .85, .46), bevel=.05); cyl("stone2", (0, 3.5, .54), .42, .08, 24)
for x in (-.58, .58): box("wood2", (x, 3.55, 1.25), (.16, .2, 1.7))
box("wood", (0, 3.55, 2.06), (1.5, .28, .22)); cyl("iron", (0, 3.55, 1.72), .055, .75, 10)
for k in range(5): cyl("rope", (0, 3.5, .63 + k * .085), .34, .07, 20)   # woven mats full of paste
box("stone2", (0, 2.92, .5), (.2, .5, .07), (.22, 0, 0)); cyl("stone2", (0, 2.52, .27), .3, .44, 20, r2=.34); cyl("dark", (0, 2.52, .485), .28, .02, 20)
for x, y in ((-1.4, 3.8), (-1.12, 3.45)):
    ball("clay", (x, y, .4), .22, 1.35, 3); cyl("clay2", (x, y, .74), .08, .2, 12, r2=.12, smooth=True); cyl("clay2", (x, y, .13), .13, .08, 12)
export("press_base", reach=.9)
cyl("iron", (0, 0, .32), .05, .7, 10); cyl("wood", (0, 0, 0), .36, .1, 20); cyl("wood", (0, 0, .5), .04, 1.1, 8, (0, math.pi / 2, .4)); export("press_plate", ao=.3, ground=False)
cyl("oil", (0, .16, .13), .035, .34, 8, (1.35, 0, 0), smooth=True); cyl("oil", (0, 0, -.08), .032, .4, 8, r2=.045, smooth=True); export("press_stream", ao=0, ground=False)
cyl("oil", (0, 0, 0), .285, .03, 20); export("press_oil", ao=0, ground=False)
for _ in range(150):
    q, d = U(0, 6.28), U(.2, .82); ball(R.choice(["fruit", "fruit", "fruit2"]), (d * math.cos(q), d * math.sin(q), .79 + U(0, .05)), .062, .9, 1)
export("press_olives", ao=.3, ground=False)
cyl("stone", (.55, 0, 1.12), .36, .24, 30, (0, math.pi / 2, 0)); cyl("stone3", (.55, 0, 1.12), .27, .26, 30, (0, math.pi / 2, 0)); cyl("iron", (.55, 0, 1.12), .11, .3, 12, (0, math.pi / 2, 0))
for k in range(4): box("stone2", (.55, 0, 1.12), (.275, .06, .56), (k * math.pi / 4, 0, 0), 0)
export("press_stone", ao=.4)
cyl("wood", (.85, 0, 1.12), .055, 2.1, 9, (0, math.pi / 2, 0)); box("wood2", (1.85, -.02, 1.02), (.1, .7, .07)); export("press_beam", ao=.4)

# Donkey: legs are separate so it can walk
ball("donkey", (0, 0, .78), .27, .95, 3); ball("donkey", (0, -.3, .8), .235, 1, 3); ball("donkey", (0, .3, .8), .25, .98, 3); ball("muzzle", (0, .02, .66), .22, .7, 2)
cyl("donkey", (0, -.55, 1.02), .15, .5, 12, (.75, 0, 0), .11, True); ball("donkey", (0, -.74, 1.22), .15, 1, 3); cyl("donkey", (0, -.88, 1.13), .115, .3, 12, (2.0, 0, 0), .09, True); ball("muzzle", (0, -1.0, 1.07), .1, .95, 3)
for sx in (-1, 1):
    ball("donkey", (sx * .085, -.66, 1.46), .055, 3.0, 2, 0, stretch=.9); ball("dark", (sx * .115, -.83, 1.24), .025, 1.2, 2); ball("dark", (sx * .04, -1.085, 1.09), .014, 1, 1)
for k in range(6): ball("dark", (0, -.62 + k * .07, 1.36 - k * .055), .045, 1.2, 1)
cyl("dark", (0, .56, .72), .02, .45, 6, (-.25, 0, 0)); ball("dark", (0, .62, .5), .05, 1.6, 1)
box("red", (0, .03, 1.0), (.4, .42, .07), bevel=.03); box("gold", (0, .03, 1.03), (.3, .32, .05), bevel=.02)
for sx in (-1, 1): box("red", (sx * .235, .03, .9), (.05, .4, .22), (0, sx * -.35, 0), .02)
cyl("rope", (0, -.42, .9), .215, .07, 16, (1.0, 0, 0))
export("donkey_body", ao=.5)
cyl("donkey", (0, 0, -.25), .06, .56, 9, r2=.085, smooth=True); cyl("dark", (0, 0, -.54), .066, .09, 9, r2=.058); export("donkey_leg", ao=.2, ground=False)

yard()
for i in range(14): box(R.choice(["stone", "stone2", "stone3"]), (U(-1.7, 1.7), 2.6 + U(-.3, .6), .16 + .2 * (i % 2)), (U(.35, .5), U(.28, .4), .24), (0, 0, U(-.3, .3)), .04)
for i in range(5): box("wood", (-.3 + i * .04, .1 + i * .2, .16 + i * .03), (2.0, .16, .07), (0, 0, U(-.12, .12)), .01)
sign(.2, -1.2)
export("press_site")

for x in (-.75, .75): cyl("wood2", (x, 0, .95), .065, 1.9, 8)
for i in range(4): box("wood" if i % 2 else "wood2", (0, 0, .82 + i * .24), (1.55, .07, .23), bevel=.015)
for s in (-1, 1): box("clay", (0, s * .2, 1.98), (1.9, .5, .06), (s * -.5, 0, 0), .015)
for x, z, c, r in ((-.45, 1.3, "cream", .08), (.05, 1.12, "white", -.06), (.48, 1.34, "cream", .05), (-.38, .92, "white", -.05)):
    box(c, (x, -.05, z), (.34, .015, .4), (0, r, 0), 0); ball("red", (x, -.07, z + .15), .03, 1, 2)
    for k in range(3): box("vest", (x - .03, -.062, z + .05 - k * .07), (.2 - k * .03, .006, .02), (0, r, 0), 0)
export("order_board")

# ---------- tomatoes ----------
def tomatoes(name, h, fruit, count, seed=3):
    R.seed(seed)
    for y in ROWS:
        for i in range(4):
            x = -.72 + i * .48 + U(-.03, .03); yy = y + U(-.03, .03); hh = h * U(.9, 1.1)
            if h > .3: cyl("wood", (x, yy, .45), .018, .85, 5, (U(-.04, .04), U(-.04, .04), 0))
            cyl("tomatoleaf", (x + .02, yy, .1 + hh / 2), .014, hh, 5)
            n = max(1, int(hh / .16)); clumps = [((x + U(-.05, .05), yy + U(-.05, .05), .14 + hh * (k + .6) / n), .07 + .06 * min(1, h) * (1 - .4 * k / n)) for k in range(n)]
            foliage(["tomatoleaf", "vineleaf", "tomatoleaf"], clumps, int(16 + 60 * h), .03, .1)
            for k in range(count):
                q = U(0, 6.28); z = .2 + hh * U(.1, .8); ball(R.choice(fruit), (x + .12 * math.cos(q), yy + .12 * math.sin(q), z), U(.045, .06), .88, 2)
    export(name, wind=lambda c: max(0, c.z - .1) / 1.4)
tomatoes("tomato_0", .14, None, 0); tomatoes("tomato_1", .42, None, 0); tomatoes("tomato_2", .68, ["unripe", "green"], 4); tomatoes("tomato_3", .74, ["tomato", "tomato", "tomato2"], 7)

# ---------- hen house: front is -Y, yard 3.4 x 3 ----------
R.seed(41)
def yard_fence(w, d, gap):
    for x, y, a, l in ((0, d / 2, 0, w), (-w / 2, 0, math.pi / 2, d), (w / 2, 0, math.pi / 2, d), (-(w + gap) / 4, -d / 2, 0, (w - gap) / 2), ((w + gap) / 4, -d / 2, 0, (w - gap) / 2)):
        n = max(2, int(l / .24)); c, sn = math.cos(a), math.sin(a)
        for i in range(n):
            t = -l / 2 + (i + .5) * l / n; hh = U(.5, .58); box(R.choice(["wood", "wood2", "wood"]), (x + c * t, y + sn * t, hh / 2), (.13, .045, hh), (0, U(-.04, .04), a), .015)
        for z in (.18, .4): box("wood2", (x, y, z), (l, .04, .06), (0, 0, a), .01)
def coop_ground(w, d):
    cyl("hay2", (0, 0, .012), 1, .024, 26); parts[-1].scale = (w / 2, d / 2, 1)
    for _ in range(60): box(R.choice(["hay", "hay2"]), (U(-w / 2, w / 2) * .85, U(-d / 2, d / 2) * .85, .04), (U(.1, .22), .014, .012), (0, 0, U(0, 3)), 0)
coop_ground(3.2, 2.8); yard_fence(3.4, 3.0, .9)
for x in (-1.15, .55):
    for y in (.35, 1.2): cyl("wood2", (x, y, .28), .055, .56, 7)
box("wood", (-.3, .78, .6), (1.95, 1.1, .09))
for i in range(9): box("cream" if i % 2 else "white", (-1.2 + i * .225, 1.28, 1.05), (.22, .06, .85), bevel=.012)
for x in (-1.22, .62):
    for i in range(5): box("cream" if i % 2 else "white", (x, .36 + i * .215, 1.05 + .0 * i), (.06, .21, .85), bevel=.012)
for i in range(4): box("wood2", (-1.22 + i * .613, .28, 1.0), (.06, .07, .8), bevel=.01)     # open front with three nests
box("wood2", (-.3, .3, .74), (1.9, .08, .16)); box("wood2", (-.3, .3, 1.42), (1.95, .08, .1))
for i in range(3):
    for _ in range(26): q = U(0, 6.28); box(R.choice(["hay", "hay2"]), (-.92 + i * .62 + .2 * math.cos(q), .55 + .17 * math.sin(q), .7 + U(0, .09)), (.2, .02, .02), (U(-.3, .3), U(-.3, .3), q + 1.57), 0)
for s in (-1, 1):
    for i in range(8): box("roof" if i % 2 else "clay2", (-1.23 + i * .266, .78 + s * .42, 1.72), (.27, 1.02, .06), (-s * .52, 0, 0), .015)
box("wood2", (-.3, .78, 1.98), (2.2, .1, .08))
box("wood", (1.02, .5, .33), (.95, .34, .05), (0, .6, 0), .01)
for i in range(5): box("wood2", (.7 + i * .16, .5, .56 - i * .109), (.04, .34, .04), (0, .6, 0), 0)
box("wood2", (-.75, -.75, .13), (1.15, .3, .05)); 
for s in (-1, 1): box("wood", (-.75, -.75 + s * .15, .2), (1.2, .05, .16)); box("wood", (-.75 + s * .58, -.75, .2), (.05, .3, .16))
cyl("clay", (1.15, -.95, .1), .24, .16, 16, r2=.28); cyl("water", (1.15, -.95, .17), .23, .02, 16)
export("coop", reach=.8)
for _ in range(120): ball(R.choice(["gold", "ripe", "gold2"]), (U(-.52, .52), U(-.11, .11), U(0, .05)), .03, .8, 1)
export("coop_feed", ao=.2, ground=False)
for i in range(3): ball("egg", ((i - 1) * .1, (i % 2) * .07, .07), .07, 1.25, 3)
export("eggs", ao=.4, ground=False)
coop_ground(3.2, 2.8); box("wood", (-.4, .7, .1), (1.6, .14, .07), (0, 0, .15)); box("wood", (-.3, .95, .1), (1.6, .14, .07), (0, 0, -.1)); box("wood2", (-.35, .82, .18), (1.5, .14, .07), (0, 0, .03))
for i in range(4): cyl("wood2", (-1.5 + i * 1.0, 1.4, .3), .05, .6, 7, (0, U(-.1, .1), 0))
sign(.9, -1.0); export("coop_site")
ball("sand", (0, 0, .24), .24, 1.1, 3); cyl("sand", (0, 0, .5), .1, .1, 10, r2=.15); cyl("rope", (0, 0, .47), .105, .03, 10); ball("gold", (0, 0, .54), .12, .5, 2); export("feed_sack", ao=.6)

# ---------- taboon oven parts ----------
R.seed(43)
for i in range(22): a = i / 22 * math.tau; box(R.choice(["stone2", "stone3", "rock"]), (1.0 * math.cos(a), 1.0 * math.sin(a), .12), (.28, .28, U(.18, .28)), (U(-.1, .1), 0, a), .05)
for i in range(9): a = 1.0 + i * .42; box("clay2" if i % 2 else "clay", (.72 * math.cos(a), .72 * math.sin(a), .2 + .1 * (i % 3)), (.2, .34, U(.25, .5)), (0, -.12, a), .05)
for _ in range(10): ball("clay", (U(-.5, .5), U(-.5, .4), .08), U(.08, .15), .6, 1, .2, False)
cyl("dark", (0, 0, .03), .6, .04, 18); sign(.95, -.95); export("oven_site")
for i in range(7):
    a = -.5 + i * .167; hh = .34 - abs(a) * .3; cyl(("fire", "gold", "fire2")[i % 3], (a * .7, .03 * (i % 2), hh / 2), .075, hh, 7, (0, a * .5, 0), r2=.004)
for x in (-.16, .16): cyl("wood2", (x * .5, 0, .03), .035, .5, 6, (0, math.pi / 2, .5 if x > 0 else -.5))
export("oven_fire", ao=0, ground=False)
box("wood", (0, 0, .62), (1.7, .62, .07)); 
for x in (-.75, .75):
    for y in (-.22, .22): cyl("wood2", (x, y, .3), .045, .6, 7)
box("wood2", (0, 0, .25), (1.45, .4, .05)); export("bread_table")
def loaf(x, y, z, r=.16):
    ball("crust", (x, y, z), r, .3, 3)
    for k in range(7): ball("crust2", (x + U(-.09, .09), y + U(-.09, .09), z + r * .26), U(.012, .026), .5, 1)
for i in range(3): loaf(U(-.03, .03), U(-.03, .03), .05 + i * .075)
export("bread_stack", ao=.4, ground=False)
cyl("wood", (0, 0, .02), .22, .035, 18)
for i in range(3): a = i * 2.09; ball("dough", (.1 * math.cos(a), .1 * math.sin(a), .08), .085, .7, 2)
export("dough_tray", ao=.4, ground=False)

# ---------- the village people ----------
def lathe(color, prof, n=36, folds=.055, deep=.92, squash=1):
    vs, fs = [], []
    for z, rad in prof:
        for k in range(n):
            a = k / n * math.tau; f = 1 + folds * math.sin(a * 9) * max(0, 1 - z / .75); vs.append((rad * f * math.cos(a), rad * f * math.sin(a) * deep, z))
    for i in range(len(prof) - 1):
        for k in range(n): fs.append((i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k))
    fs.append(tuple(range(n))[::-1]); fs.append(tuple((len(prof) - 1) * n + k for k in range(n)))
    me = bpy.data.meshes.new("robe"); me.from_pydata(vs, [], fs); o = bpy.data.objects.new("robe", me); bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; add(color, smooth=True)
def folk(name, robe, vest=None, sash=None, trim=None, apron=None, stout=1.0, head="scarf", cloth="cream", hair="lash", beard=None, tache=None, glasses=False, woman=False, sleeve=None, tie=None):
    """One villager in the same three parts as jiddo and teta."""
    lathe(robe, [(z, rad * (stout if .2 < z < 1.0 else 1)) for z, rad in ((.10, .335), (.13, .345), (.35, .30), (.6, .245), (.8, .225), (.95, .225), (1.05, .19), (1.12, .09))])
    if vest:
        for s_ in (-1, 1): ball(vest, (s_ * .125 * stout, -.02, .88), .185 * stout, 1.35, 3)
        for z in (.74, .84, .94): ball("gold2", (0, -.222 * stout, z), .015, 1, 2)
    if sash: cyl(sash, (0, 0, .67), .247 * stout, .06, 28, r2=.243 * stout, smooth=True)
    if apron:
        lathe(apron, [(.24, .318 * stout), (.45, .285 * stout), (.66, .25 * stout)], folds=.03); 
        box(apron, (0, -.225 * stout, .82), (.26, .05, .3), (.06, 0, 0), .02)
    if trim:
        for i in range(30): a = i / 30 * math.tau; box(trim[i % len(trim)], (.35 * math.cos(a), .322 * math.sin(a), .18), (.025, .045, .05), (math.pi / 4, 0, a), 0)
        for row in range(5):
            for col in range(3): box(trim[(row + col) % len(trim)], ((col - 1) * .05, -.226 * stout - .003 * row, .98 - row * .055), (.03, .02, .03), (0, math.pi / 4, 0), 0)
    if tie: box(tie, (0, -.235, .92), (.05, .03, .2), bevel=.01)
    export(name + "_body", ao=.6)
    ball("skin", (0, -.02, .23), .235, 1.02, 3); ball("skin", (0, -.262, .20), .044, 1, 3); cyl("skin", (0, 0, 0), .09, .14, 12, smooth=True)
    for s_ in (-1, 1):
        ball("white", (s_ * .085, -.222, .265), .042, 1.1, 2); ball("dark", (s_ * .083, -.25, .263), .024, 1.2, 2); ball("white", (s_ * .075, -.271, .275), .008, 1, 1)
        ball("blush", (s_ * .14, -.195, .165), .04, .7, 2); ball(beard or hair, (s_ * .088, -.24, .328), .04, .28, 2)
        if tache: ball(tache, (s_ * .05, -.25, .138), .052, .5, 3, 0, stretch=1.4)
        if glasses:
            bpy.ops.mesh.primitive_torus_add(major_radius=.056, minor_radius=.009, major_segments=18, minor_segments=6, location=(s_ * .085, -.268, .262)); add("dark", (math.pi / 2, 0, 0), smooth=True)
    if glasses: box("dark", (0, -.274, .27), (.05, .012, .012), bevel=0)
    if beard: ball(beard, (0, -.17, .075), .13, .8, 3)
    elif not tache: ball("smile", (0, -.238, .125), .035, .4, 2, 0, stretch=1.2)
    if head == "scarf":
        ball(cloth, (0, .04, .3), .264, .98, 3); ball(cloth, (0, .14, .04), .24, 1.1, 3)
        for s_ in (-1, 1): ball(cloth, (s_ * .2, .03, .02), .1, 2.0, 3)
    elif head == "wrap":     # hijab wrapped closely under the chin
        ball(cloth, (0, .045, .27), .268, 1.05, 3); ball(cloth, (0, .02, .02), .2, .75, 3); ball(cloth, (.05, -.08, -.03), .15, .7, 3)
    elif head == "agal":
        ball(cloth, (0, .04, .3), .264, .98, 3); ball(cloth, (0, .14, .04), .24, 1.1, 3)
        for s_ in (-1, 1): ball(cloth, (s_ * .2, .03, .02), .1, 2.0, 3)
        for z in (.40, .44):
            bpy.ops.mesh.primitive_torus_add(major_radius=.25, minor_radius=.02, major_segments=28, minor_segments=8, location=(0, .025, z)); add("black", (.12, 0, 0), smooth=True)
    else:
        ball(hair, (0, .06, .29), .25, .95, 3)
        for s_ in (-1, 1): ball("skin", (s_ * .232, 0, .22), .045, 1.2, 2)
        if head == "tarboush": cyl("red", (0, .03, .53), .185, .24, 24, r2=.155, smooth=True); cyl("black", (.05, .07, .655), .012, .02, 6); cyl("black", (.15, .13, .58), .014, .17, 6)
        if head == "baker": cyl("white", (0, .03, .46), .2, .1, 24, smooth=True); ball("white", (0, .04, .57), .24, .62, 3)
        if head == "cap": ball(cloth, (0, .05, .36), .245, .72, 3); ball(cloth, (0, -.16, .39), .15, .25, 3)
    export(name + "_head", ao=.5, ground=False)
    c = sleeve or robe
    cyl(c, (0, 0, -.19), .062, .4, 14, r2=.085, smooth=True); ball(c, (0, 0, 0), .088, 1, 2); cyl(trim[0] if trim else c, (0, 0, -.375), .069, .04, 14, smooth=True)
    ball("skin", (0, -.005, -.43), .062, 1.1, 2); ball("skin", (0, -.055, -.41), .022, 1.4, 1)
    export(name + "_arm", ao=.4, ground=False)
R.seed(47)
folk("umkhaled", "teal", sash="gold2", trim=["gold", "cream"], apron="cream", stout=1.12, head="wrap", cloth="pink", woman=True)
folk("abusaleem", "sand", vest="brown", sash="rust", stout=1.05, head="agal", cloth="white", hair="grey", tache="grey")
folk("fatima", "plum", sash="red", trim=["red", "gold", "red"], head="scarf", cloth="cream", hair="hair", glasses=True, woman=True)
folk("mukhtar", "navy", vest="black", sash="gold2", stout=1.18, head="tarboush", hair="lash", tache="lash")
folk("sameer", "white", apron="cream", stout=1.14, head="baker", hair="lash", beard="lash", sleeve="white")
folk("layla", "mint", vest="navy", head="wrap", cloth="sand", glasses=True, woman=True, sleeve="mint")

# ---------- batch 2: crops ----------
def spots(n, jitter=.03):
    for y in ROWS:
        for i in range(n): yield -.78 + i * 1.56 / (n - 1) + U(-jitter, jitter), y + U(-jitter, jitter)
def blade_tuft(c, x, y, z, h, n, lean=.35):
    for k in range(n):
        q = U(0, 6.28); l = U(.05, lean); cyl(c, (x + math.cos(q) * h * l * .5, y + math.sin(q) * h * l * .5, z + h / 2), .016, h * U(.8, 1.1), 4, (-math.sin(q) * l, math.cos(q) * l, 0), r2=.003)
def striped(x, y, z, r, squash=.92):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=28, ring_count=12, radius=r, location=(x, y, z)); o = add("melon", (1.25, 0, U(0, 3)), (1.12, 1, 1), smooth=True); o.data.materials.append(mat("melon2"))
    for q in o.data.polygons:
        if int((math.atan2(q.center.y, q.center.x) + math.pi) / math.tau * 14) % 2: q.material_index = 1
def low_plant(colors, x, y, r, h, n, w=.07): foliage(colors, [((x, y, .13 + h * .5), r)], n, w * .6, w * 1.5)
WAVE = lambda c: max(0, c.z - .12) / .9
R.seed(61)
for k, (h, bulb) in enumerate(((.16, 0), (.34, .03), (.44, .06), (.40, .085))):
    for x, y in spots(6):
        blade_tuft("green" if k < 3 else "stem", x, y, .1, h, 5 + k)
        if bulb: ball("onion", (x, y, .13 + bulb * .5), bulb, 1.05, 2); cyl("onion2", (x, y, .13 + bulb * 1.5), .02, bulb * .8, 5, r2=.012)
    export(f"onion_{k}", wind=WAVE)
for k, (h, r) in enumerate(((.10, .08), (.22, .13), (.32, .16), (.36, .17))):
    for x, y in spots(6): low_plant(["mintl", "mintl2", "mintl"], x, y, r, h, 14 + k * 12, .055)
    if k == 3:
        for x, y in spots(6, .06): cyl("purple", (x, y, .52), .022, .12, 5, r2=.008)
    export(f"mint_{k}", wind=WAVE)
for k, (r, n) in enumerate(((.10, 10), (.17, 22), (.22, 30), (.22, 15))):
    for x, y in spots(5): low_plant(["vineleaf", "tomatoleaf"], x, y, r, .14, n, .11)
    if k >= 2:
        for x, y in spots(5, .05):
            if k == 2: ball("yellow", (x + .06, y - .08, .3), .035, .6, 1)
            else:
                for m in range(2): a = U(0, 3.14); cyl("cuke" if m else "cuke2", (x + U(-.12, .12), y - .14 + U(-.05, .05), .27 + m * .05), .05, .3, 8, (math.pi / 2, 0, a), r2=.034, smooth=True)
    export(f"cucumber_{k}", wind=WAVE)
for k, (h, n) in enumerate(((.10, 8), (.24, 18), (.34, 26), (.32, 26))):
    for x, y in spots(7): foliage(["ripe2", "straw"] if k == 3 else ["green", "green2"], [((x, y, .12 + h * .5), .11)], n, .02, .07)
    if k == 3:
        for x, y in spots(9, .06): ball("lentil", (x, y, U(.2, .42)), .034, .6, 1)
    export(f"lentil_{k}", wind=WAVE)
for k, (r, n) in enumerate(((.10, 8), (.2, 20), (.25, 26), (.25, 24))):
    for x, y in spots(4): low_plant(["vineleaf", "green2"], x, y, r, .1, n, .13)
    if k >= 2:
        for i, (x, y) in enumerate(spots(4, .05)):
            if i % 2 == 0: continue
            q = .1 if k == 2 else .21; striped(x, y - .06, .1 + q * .85, q)
    export(f"watermelon_{k}", wind=WAVE)
for y in ROWS:
    for i in range(9): ball("mud" if i % 2 else "mud2", (-.84 + i * .21, y, .116), .185, .64, 1, .06, False)
box("mud2", (0, 0, .045), (2.02, 2.02, .165), bevel=.05); export("plot_wet", ao=.6)

# ---------- wild land, front is -Y, 4.7 square ----------
R.seed(67)
for _ in range(26): ball(R.choice(["rock", "stone3", "rock"]), (U(-2.1, 2.1), U(-2.1, 2.1), .05), U(.1, .3), .7, 1, .18, False)
for _ in range(9):
    x, y = U(-2, 2), U(-2, 2); foliage(["olive3", "stem", "green2"], [((x, y, .25), U(.2, .36))], 40, .05, .16)
for x, y, a in ((-1.2, .6, .5), (1.1, 1.3, 2.2)): cyl("wood2", (x, y, .13), .12, 1.1, 9, (0, math.pi / 2, a), r2=.09)
sign(0, -1.7); export("land_site", wind=lambda c: max(0, c.z - .2) * .5)

# ---------- sheep ----------
R.seed(71)
ball("skin", (0, .02, .46), .23, .92, 3, stretch=.86); ball("skin", (0, .2, .47), .19, .95, 3); ball("wool2", (0, .36, .5), .07, 1.3, 2)
export("sheep_body", ao=.5)
for i in range(34):
    a, b = U(0, 6.28), U(-.4, 1.4); ball("wool" if i % 3 else "wool2", (.2 * math.cos(a) * math.cos(b), .07 + .32 * math.sin(a) * math.cos(b), .48 + .2 * math.sin(b)), U(.10, .14), .95, 2, .04)
ball("wool", (0, .07, .48), .27, .9, 3, stretch=.85); export("sheep_wool", ao=.6, ground=False)
ball("face", (0, -.10, -.02), .105, 1.0, 3); ball("face", (0, -.19, -.07), .07, .85, 2)
for s_ in (-1, 1): ball("face", (s_ * .13, -.03, .03), .055, .5, 2, 0, stretch=1.5); ball("white", (s_ * .062, -.175, .03), .022, 1, 2); ball("dark", (s_ * .064, -.192, .03), .012, 1, 1)
for i in range(6): ball("wool", (U(-.06, .06), U(-.06, .03), .09 + U(-.02, .02)), .055, .9, 1, .05)
export("sheep_head", ao=.4, ground=False)
cyl("face", (0, 0, -.12), .032, .26, 7, r2=.036); export("sheep_leg", ao=.2, ground=False)

# pen 4.2 x 3.4 with an open shelter
def pen_ground():
    cyl("hay2", (0, 0, .012), 1, .024, 26); parts[-1].scale = (2.0, 1.6, 1)
    for _ in range(80): box(R.choice(["hay", "hay2"]), (U(-1.7, 1.7), U(-1.3, 1.3), .04), (U(.1, .24), .014, .012), (0, 0, U(0, 3)), 0)
pen_ground()
def rail(x0, y0, x1, y1):
    l = math.hypot(x1 - x0, y1 - y0); a = math.atan2(y1 - y0, x1 - x0); n = max(1, round(l / 1.0))
    for i in range(n + 1): t = i / n; cyl("wood2", (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, .33), .06, .68, 7)
    for z in (.22, .48): cyl("wood", ((x0 + x1) / 2, (y0 + y1) / 2, z), .038, l, 7, (0, math.pi / 2, a))
rail(-2.1, 1.7, 2.1, 1.7); rail(-2.1, -1.7, -2.1, 1.7); rail(2.1, -1.7, 2.1, 1.7); rail(-2.1, -1.7, -.55, -1.7); rail(.55, -1.7, 2.1, -1.7)
for x in (-1.7, 0, 1.7): cyl("wood2", (x, .55, .62), .055, 1.24, 7); cyl("wood2", (x, 1.5, .78), .055, 1.56, 7)
for i in range(11): box("hay" if i % 2 else "hay2", (-1.85 + i * .37, 1.03, 1.5), (.38, 1.35, .09), (.3, 0, 0), .03)
box("wood2", (-.9, -.72, .3), (1.5, .36, .06))
for q in (-1, 1): box("wood", (-.9, -.72 + q * .18, .38), (1.55, .05, .2)); box("wood", (-.9 + q * .75, -.72, .38), (.05, .36, .2)); box("wood2", (-.9 + q * .55, -.72, .14), (.08, .3, .28))
export("pen", reach=.8)
for _ in range(90): box(R.choice(["hay", "hay2", "green2"]), (-.0 + U(-.66, .66), U(-.14, .14), U(0, .1)), (U(.12, .24), .016, .014), (U(-.3, .3), U(-.3, .3), U(0, 3)), 0)
export("pen_feed", ao=.2, ground=False)
pen_ground(); 
for i in range(5): cyl("wood", (-.8 + i * .06, .5 + i * .13, .1 + .05 * (i % 2)), .05, 2.4, 7, (0, math.pi / 2, .1 * i))
for i in range(4): cyl("wood2", (-1.9 + i * 1.25, 1.55, .3), .055, .6, 7, (0, U(-.1, .1), 0))
sign(1.2, -1.2); export("pen_site")
cyl("steel", (0, 0, .16), .15, .3, 18, r2=.17); cyl("milk", (0, 0, .305), .155, .025, 18); box("wood", (0, 0, .45), (.34, .035, .035), bevel=0)
for q in (-1, 1): box("iron", (q * .165, 0, .38), (.02, .02, .15), bevel=0)
export("milk", ao=.5)
for i in range(13): ball("wool" if i % 3 else "wool2", (U(-.12, .12), U(-.12, .12), .14 + U(-.05, .12)), U(.09, .13), .9, 2, .05)
box("rope", (0, 0, .16), (.42, .03, .03), bevel=0); export("wool", ao=.6)

# ---------- dairy: a goat skin swings from a tripod, white balls dry on a rack ----------
R.seed(73)
for i in range(46): a, q = U(0, 6.28), math.sqrt(U(0, 1)); box(R.choice(["stone", "stone2", "stone3"]), (1.85 * q * math.cos(a), 1.6 * q * math.sin(a), .02), (U(.35, .5), U(.3, .42), .06), (0, 0, U(0, 3)), .03)
for x in (-1.75, 1.75): box("stone", (x, .95, .85), (.28, .9, 1.7), bevel=.05)
for i in range(9):
    for z in range(4): box(R.choice(["stone", "stone2", "stone"]), (-1.6 + i * .4, 1.32, .22 + z * .43), (.41, .3, .43), bevel=.045)
for i in range(7): cyl("wood2", (-1.75 + i * .583, .85, 1.76), .05, 1.35, 7, (math.pi / 2, 0, 0))
for i in range(12): box("hay" if i % 2 else "hay2", (-1.76 + i * .32, .85, 1.86), (.34, 1.5, .08), (U(-.03, .03), 0, 0), .02)
box("wood", (.95, .85, .66), (1.3, .55, .07))
for x in (.4, 1.5): box("wood2", (x, .85, .32), (.08, .45, .62))
for x, c in ((.6, "clay"), (.95, "cream"), (1.3, "clay2")): cyl(c, (x, .9, .82), .1, .24, 12, r2=.13); cyl("milk", (x, .9, .945), .11, .012, 12)
for q in range(3): a = q * math.tau / 3 + .5; cyl("wood2", (-.75 + .33 * math.cos(a), -.1 + .33 * math.sin(a), .85), .04, 1.85, 7, (-math.sin(a) * -.36, math.cos(a) * -.36, 0))
box("rope", (-.75, -.1, 1.72), (.12, .12, .1))
for x in (.35, 1.65): cyl("wood2", (x, -.75, .35), .04, .7, 7)
for x in (.35, 1.65): cyl("wood2", (x, -.3, .35), .04, .7, 7)
box("cream", (1.0, -.52, .71), (1.5, .62, .035)); export("dairy", reach=.8)
ball("hide", (0, 0, -.55), .2, .95, 3, 0, stretch=1.7); ball("hide2", (.32, 0, -.47), .085, 1, 2); 
for x in (-.27, .27): cyl("rope", (x * .5, 0, -.26), .014, .55, 5, (0, -x * 1.9, 0))
for x in (-.2, .2):
    for y in (-.1, .1): cyl("hide2", (x, y, -.76), .025, .14, 6, r2=.015)
export("dairy_skin", ao=.4, ground=False)
cyl("stone3", (0, 0, .02), 1.5, .05, 20)
for i in range(7): box(R.choice(["stone", "stone2"]), (-1.4 + i * .45, 1.2, .2 + .12 * (i % 3)), (.42, .3, .4), bevel=.05)
for i in range(3): cyl("wood2", (.2 + i * .1, -.1 + i * .2, .1), .06, 1.8, 7, (0, math.pi / 2, .2 * i))
sign(-.9, -1.1); export("dairy_site")
cyl("clay", (0, 0, .07), .13, .14, 16, r2=.19); ball("milk", (0, 0, .13), .165, .45, 3); ball("oil", (.02, -.02, .195), .06, .3, 2); export("labneh", ao=.4)
cyl("cheese", (0, 0, .08), .19, .16, 20, smooth=False); cyl("cream", (.04, 0, .19), .13, .07, 18); export("cheese", ao=.4)
for x, y, z in ((-.1, -.06, .08), (.1, -.06, .08), (0, .1, .08), (0, 0, .2)): ball("milk", (x, y, z), .095, .9, 2, .03)
export("jameed", ao=.4)

# ---------- upgrades and stores ----------
for x, y in ((-.28, 0), (.28, .05)): 
    cyl("clay", (x, y, .15), .13, .3, 12, r2=.19); flowers_on(x, y, .4, .3)
export("tier_pots", ao=.6)
cyl("wood2", (-1.5, 0, 1.05), .04, 2.1, 7); cyl("wood2", (1.5, 0, 1.05), .04, 2.1, 7); ball("gold", (-1.5, 0, 2.13), .07); ball("gold", (1.5, 0, 2.13), .07)
for i in range(13):
    t = (i + .5) / 13; z = 2.05 - .34 * math.sin(t * math.pi); x = -1.5 + 3 * t
    box("rope", (x, 0, z), (.24, .012, .012), (0, .9 * (t - .5) * -1.0, 0), 0); cyl(("bunt1", "bunt2", "bunt3")[i % 3], (x, 0, z - .12), .1, .012, 3, (math.pi / 2, math.pi, 0))
    parts[-1].scale = (1, 1, 1)
export("tier_flags", ao=.2)
for k, (x, y, z) in enumerate(((0, 0, .2), (.5, .05, .2), (.25, 0, .58))):
    for i in range(4): box("wood" if i % 2 else "wood2", (x, y - .2, z - .15 + i * .1), (.46, .04, .085), bevel=.01); box("wood" if i % 2 else "wood2", (x, y + .2, z - .15 + i * .1), (.46, .04, .085), bevel=.01)
    for q in (-1, 1): box("wood2", (x + q * .22, y, z), (.04, .4, .38), bevel=.01)
    for i in range(12): ball(R.choice((("tomato", "tomato2"), ("cuke", "cuke2"), ("gold", "ripe"))[k]), (x + U(-.15, .15), y + U(-.13, .13), z + .16 + U(0, .06)), .07, .9, 2)
export("crates", ao=.7)
cyl("teal", (0, 0, .16), .14, .28, 16, r2=.12); cyl("teal", (.2, 0, .2), .022, .3, 8, (0, .8, 0)); cyl("teal", (.32, 0, .32), .055, .05, 10, (0, .8, 0), r2=.03)
bpy.ops.mesh.primitive_torus_add(major_radius=.13, minor_radius=.018, major_segments=18, minor_segments=6, location=(-.1, 0, .26)); add("teal", (math.pi / 2, 0, 0), smooth=True)
cyl("water", (0, 0, .3), .11, .02, 14); export("watering_can", ao=.4)
# single goods for pictures
for x, y, r in ((-.09, 0, 0), (.1, -.03, .4)):
    ball("onion", (x, y, .12), .12, .92, 3); cyl("onion2", (x, y, .26), .03, .12, 7, r2=.012)
    for q in range(3): cyl("green", (x + (q - 1) * .02, y, .36), .014, .2, 5, (0, (q - 1) * .3, 0), r2=.004)
export("item_onion", ao=.3)
for i in range(3): cyl("cuke", ((i - 1) * .1, -.02 * i, .06 + .02 * i), .055, .42, 14, (math.pi / 2, 0, .5 + (i - 1) * .18), r2=.05, smooth=True); 
for i in range(3): ball("cuke2", ((i - 1) * .1 - .1 * math.cos(.5), -.2, .06 + .02 * i), .03, 1, 2)
export("item_cucumber", ao=.3)
for i in range(7): a = -.7 + i * .23; cyl("cuke", (a * .12, 0, .16), .01, .3, 5, (0, a * .6, 0))
foliage(["mintl", "mintl2", "mintl"], [((a * .2, 0, .33 + .03 * math.cos(a * 3)), .12) for a in (-.8, -.4, 0, .4, .8)], 130, .055, .11); box("rope", (0, 0, .1), (.1, .06, .03)); export("item_mint", ao=.3)
cyl("clay", (0, 0, .06), .17, .12, 18, r2=.24)
for i in range(90): a, q = U(0, 6.28), math.sqrt(U(0, 1)) * .2; ball(R.choice(["lentil", "lentil", "ripe2"]), (q * math.cos(a), q * math.sin(a), .13 + (.2 - q) * .35), .026, .55, 1)
export("item_lentil", ao=.3)
striped(0, .08, .2, .2)
cyl("red", (.14, -.2, .12), .15, .05, 20, (math.pi / 2, 0, .3)); cyl("cuke2", (.143, -.19, .12), .168, .04, 20, (math.pi / 2, 0, .3)); cyl("melon", (.146, -.18, .12), .182, .035, 20, (math.pi / 2, 0, .3))
for i in range(6): a = i * 1.05; ball("dark", (.13 + .08 * math.cos(a), -.235, .12 + .08 * math.sin(a)), .012, 1.3, 1)
export("item_watermelon", ao=.2)
box("red", (0, .02, .2), (.44, .1, .4), (-.25, 0, 0), .02); box("cream", (.012, -.01, .2), (.4, .09, .36), (-.25, 0, 0), .01); box("red", (0, -.06, .2), (.44, .03, .4), (-.25, 0, 0), .015); box("gold", (0, -.085, .22), (.2, .02, .16), (-.25, 0, 0), .01); export("item_book", ao=.2)

# ---------- batch 3: the village ----------
def painted(name, door, frame, dome, floor2, extra=None):
    old = COLORS["door"], COLORS["frame"]; COLORS["door"], COLORS["frame"] = door, frame
    if ONLY and not name.startswith(tuple(ONLY)): COLORS["door"], COLORS["frame"] = old; return
    if extra: extra()
    house(name, dome, floor2); COLORS["door"], COLORS["frame"] = old
R.seed(83)
painted("house_1", "3E62A8", "2C467C", True, False); painted("house_2", "5E8C4A", "446A36", True, False); painted("house_3", "B5552E", "8A3D20", True, False); painted("house_4", "8E5BB5", "694388", True, False)
def props_bread():
    box("wood", (2.35, -.9, .5), (.7, .5, .06)); [cyl("wood2", (2.35 + a * .28, -.9 + b * .18, .24), .03, .5, 6) for a in (-1, 1) for b in (-1, 1)]
    for i in range(3): ball("crust", (2.2 + i * .15, -.9, .56), .12, .4, 2)
def props_oil(): [(ball("clay", (2.2 + i * .35, -1.1 + (i % 2) * .3, .28), .2, 1.4, 2), cyl("clay2", (2.2 + i * .35, -1.1 + (i % 2) * .3, .6), .07, .14, 9)) for i in range(3)]
def props_herbs():
    for i in range(3): box("wood2", (2.25, -1.1 + i * .6, .16), (.8, .4, .3)); foliage(["mintl", "mintl2"], [((2.25, -1.1 + i * .6, .42), .22)], 50, .035, .1)
def props_seat(): box("wood", (2.3, -.8, .42), (.55, 1.4, .08)); box("wood", (2.6, -.8, .75), (.07, 1.4, .5)); box("red", (2.3, -.8, .5), (.5, 1.3, .08)); [cyl("wood2", (2.3 + a * .22, -.8 + b * .6, .2), .04, .4, 6) for a in (-1, 1) for b in (-1, 1)]
def props_sacks(): [(ball("sand", (2.2 + (i % 2) * .42, -1.2 + i * .35, .26), .25, 1.1, 2), ball("gold", (2.2 + (i % 2) * .42, -1.2 + i * .35, .5), .13, .5, 2)) for i in range(3)]
def props_books():
    box("wood", (2.35, -.8, .5), (.75, 1.1, .06)); [cyl("wood2", (2.35 + a * .3, -.8 + b * .48, .24), .03, .5, 6) for a in (-1, 1) for b in (-1, 1)]
    for i in range(5): box(("red", "blue", "gold", "teal", "plum")[i], (2.3 + U(-.04, .04), -1.05 + (i // 3) * .5, .56 + (i % 3) * .07), (.32, .24, .065), (0, 0, U(-.3, .3)), .01)
painted("home_umkhaled", "D05C86", "9A3E60", True, False, props_bread); painted("home_abusaleem", "8A5A3C", "633E28", False, True, props_oil); painted("home_fatima", "7A4467", "57304A", True, False, props_herbs)
painted("home_mukhtar", "B03A32", "7E2822", False, True, props_seat); painted("home_sameer", "D08A2E", "9A631C", False, False, props_sacks); painted("home_layla", "3F9F86", "2C7462", False, True, props_books)

# what the family house gains, at the origin of the house
R.seed(89)
for x in (.62, 1.6):
    for y in (-1.25, .1): cyl("wood2", (x, y, 3.1), .05, 1.2, 7)
for y in (-1.25, .1): cyl("wood", (1.1, y, 3.7), .045, 1.35, 7, (0, math.pi / 2, 0))
for i in range(5): cyl("wood", (.6 + i * .25, -.57, 3.76), .03, 1.65, 6, (math.pi / 2, 0, 0))
foliage(["vineleaf", "tomatoleaf", "vineleaf"], [((.6 + (i % 4) * .33, -1.2 + (i // 4) * .45, 3.82 + U(-.06, .06)), .22) for i in range(14)], 520, .07, .13)
for i in range(6): 
    q = (.7 + (i % 3) * .4, -1.0 + (i // 3) * .7)
    for k in range(8): ball("purple", (q[0] + U(-.05, .05), q[1] + U(-.05, .05), 3.62 - k * .035), .045, 1, 1)
box("red", (1.1, -.55, 2.5), (.95, .5, .12)); box("cream", (1.1, -.35, 2.6), (.9, .12, .2)); export("house_up2", wind=lambda c: .15 if c.z > 3.4 else 0, ground=False)
box("stone", (1.05, .78, 3.2), (1.3, 1.1, 1.6), bevel=.05); box("stone2", (1.05, .78, 4.04), (1.5, 1.3, .14)); ball("dome", (1.05, .78, 4.1), .52, .8, 3); ball("gold2", (1.05, .78, 4.56), .06, 1.4)
window(1.05, .23, 3.2, 0, .42, .62); window(1.7, .78, 3.2, 2, .42, .62); window(.4, .78, 3.2, 1, .42, .62); export("house_up3", ground=False)
for x in (-.95, .95): box("stone2", (x, -2.55, .95), (.26, .26, 1.9), bevel=.04)
for i in range(11): a = math.pi * i / 10; box("stone" if i % 2 else "stone2", (.95 * math.cos(a), -2.55, 1.9 + .8 * math.sin(a)), (.3, .28, .24), (0, -a + math.pi / 2, 0), .03)
foliage(["magenta", "magenta2", "green2", "magenta"], [((.98 * math.cos(math.pi * i / 9), -2.6, 2.0 + .85 * math.sin(math.pi * i / 9)), .24) for i in range(10)] + [((-.98, -2.6, .5 + i * .3), .18) for i in range(5)], 800, .05, .12)
for i in range(15): x = -1.75 + i * .25; box("rope", (x, -1.56, 2.68 - .1 * abs(math.sin(i * .63))), (.25, .012, .012)); ball("window", (x, -1.56, 2.6 - .1 * abs(math.sin(i * .63))), .05, 1.2, 2)
export("house_up4", wind=lambda c: .06, ground=False)

def rubble(w, d, h, n=26):
    for i in range(n):
        a = U(0, 6.28); box(R.choice(["stone", "stone2", "stone3", "rock"]), (w * .5 * math.cos(a) * U(.75, 1.1), d * .5 * math.sin(a) * U(.75, 1.1), U(.08, .16)), (U(.25, .45), U(.2, .35), U(.18, .3)), (U(-.3, .3), U(-.3, .3), U(0, 3)), .04)
def broken_wall(x, y, l, along, h):
    n = max(2, round(l / .42))
    for i in range(n):
        for z in range(int(h / .3 * U(.35, 1.0)) + 1):
            p = -l / 2 + (i + .5 + (z % 2) * .25) * l / n; box(R.choice(["stone", "stone2", "stone3"]), (x + p, y, .15 + z * .3) if along else (x, y + p, .15 + z * .3), (.42, .3, .29) if along else (.3, .42, .29), bevel=.04)
def weeds(n, w, d):
    for _ in range(n): foliage(["olive3", "stem", "green2"], [((U(-w / 2, w / 2), U(-d / 2, d / 2), .2), U(.16, .28))], 26, .045, .14)
R.seed(97)
broken_wall(0, 1.0, 3.2, True, 1.8); broken_wall(-1.5, 0, 2.0, False, 1.3); broken_wall(1.5, .2, 1.8, False, 1.0); rubble(3.4, 2.4, .3); weeds(5, 3, 2); sign(.6, -1.6); export("ruin")
rubble(2.6, 2.0, .3, 20); broken_wall(0, .7, 2.0, True, 1.0); cyl("dark", (0, -.1, .06), .7, .04, 18); weeds(4, 2, 1.6); sign(.9, -1.2); export("spring_site")
for i in range(40): a, q = U(0, 6.28), math.sqrt(U(0, 1)) * 2.3; box(R.choice(["stone2", "stone3", "rock"]), (q * math.cos(a), q * math.sin(a), .03), (U(.25, .5), U(.25, .5), .07), (U(-.15, .15), U(-.15, .15), U(0, 3)), .03)
for i in range(3): cyl("trunk", (0, 0, .2 + i * .1), .3 - i * .04, .3, 9)
weeds(7, 4, 4); sign(1.2, -1.8); export("square_site")

box("stone", (0, .75, 1.0), (2.8, .5, 2.0), bevel=.05)
for i in range(30): box(R.choice(["stone2", "dome", "stone3"]), (U(-1.25, 1.25), .49, .2 + R.randrange(6) * .3), (U(.28, .46), .05, .22), bevel=.02)
box("stone2", (0, .75, 2.06), (3.0, .66, .16)); cyl("stone3", (0, .47, 1.1), .62, .1, 24, (math.pi / 2, 0, 0)); box("stone3", (0, .47, .7), (1.24, .1, .8)); cyl("teal", (0, .43, 1.1), .5, .08, 24, (math.pi / 2, 0, 0)); box("teal", (0, .43, .75), (1.0, .08, .7))
for i in range(8): a = i * math.pi / 4; box("gold2", (.25 * math.cos(a), .38, 1.1 + .25 * math.sin(a)), (.13, .03, .13), (0, a, 0), 0)
cyl("iron", (0, .3, .85), .045, .3, 8, (math.pi / 2, 0, 0)); cyl("water", (0, .13, .58), .03, .55, 8, r2=.045, smooth=True)
for x, y, sx, sy in ((0, -.62, 2.4, .2), (0, .4, 2.4, .1), (-1.12, -.1, .2, 1.1), (1.12, -.1, .2, 1.1)): box("stone2", (x, y, .22), (sx, sy, .44), bevel=.04)
box("water", (0, -.1, .34), (2.1, .95, .06)); box("stone3", (0, -.95, .06), (2.6, .5, .12))
for x in (-1.45, 1.45): cyl("clay", (x, -.3, .2), .16, .4, 12, r2=.22); flowers_on(x, -.3, .5, .3)
export("spring")

def walls(w, d, h, color="stone"):
    box(color, (0, 0, h / 2), (w, d, h), bevel=.05); box("stone3", (0, 0, .1), (w + .3, d + .3, .2)); box("stone2", (0, 0, h + .06), (w + .35, d + .35, .16))
    for _ in range(int(w * 11)): box(R.choice(["stone2", "dome"]), (U(-w / 2 + .2, w / 2 - .2), -d / 2 - .01, .35 + R.randrange(int((h - .4) / .28)) * .28), (U(.26, .44), .05, .2), bevel=.02)
walls(3.4, 2.4, 2.2); box("dark", (0, -1.17, 1.0), (2.5, .12, 1.7), bevel=0)
for z in (.75, 1.25):
    box("wood", (0, -1.2, z), (2.4, .2, .05))
    for i in range(11): c = R.choice(["red", "gold", "teal", "cream", "blue", "tomato"]); cyl(c, (-1.1 + i * .22, -1.24, z + .14), .075, .22, 10)
box("wood", (0, -1.55, .42), (2.6, .5, .84)); box("wood2", (0, -1.55, .87), (2.75, .62, .08))
for i in range(9): box("cuke2" if i % 2 else "cream", (-1.52 + i * .38, -1.75, 2.0), (.38, 1.25, .05), (.42, 0, 0), .01)
for x, c in ((-1.9, "gold"), (-2.25, "lentil"), (1.95, "olive2")): cyl("sand", (x, -1.3, .25), .24, .5, 14, r2=.27); ball(c, (x, -1.3, .5), .23, .4, 2)
box("wood2", (0, -1.28, 2.6), (1.9, .08, .5)); box("cream", (0, -1.33, 2.6), (1.75, .04, .38)); 
for i in range(5): ball(("red", "gold", "teal", "blue", "plum")[i], (-.6 + i * .3, -1.36, 2.6), .08, 1, 2)
export("shop")

walls(4.0, 2.3, 2.3)
for x in (-1.4, -.5, .5, 1.4): window(x if abs(x) > 1 else x * 1.0, -1.15, 1.35, 0, .45, .8)
box("wood2", (0, -1.2, .75), (.01, .01, .01)); 
for x in (-.55, .55): box("stone", (x * 1.0, .2, 3.1), (.22, .5, 1.5), bevel=.04)
box("stone2", (0, .2, 3.9), (1.45, .65, .18)); cyl("gold2", (0, .2, 3.35), .24, .36, 14, r2=.12, smooth=True); ball("gold", (0, .2, 3.15), .06)
box("wood2", (1.55, -1.6, .75), (.06, .5, 1.5)); box("wood2", (.55, -1.6, .75), (.06, .5, 1.5)); box("dark", (1.05, -1.62, 1.05), (1.0, .06, .7)); 
for i in range(3): box("cream", (1.05 + U(-.1, .1), -1.66, .9 + i * .16), (U(.4, .7), .01, .03), bevel=0)
cyl("iron", (-1.75, -1.6, 1.7), .03, 3.4, 8)
for i, c in enumerate(("black", "white", "melon")): box(c, (-1.2, -1.6, 3.2 - i * .2), (1.05, .02, .2), bevel=0)
cyl("red", (-1.52, -1.6, 3.0), .35, .03, 3, (math.pi / 2, 0, 0)); parts[-1].rotation_euler = (math.pi / 2, math.pi / 2, 0)
ball("white", (-1.6, -1.63, 3.0), .055, 1, 1)
export("school", wind=lambda c: .3 * max(0, c.x * -1 - .0) if c.z > 2.75 and c.y < -1.5 else 0)

# madafa: a long goat hair tent, open to the front
for x in (-1.9, 0, 1.9):
    cyl("wood2", (x, .0, 1.1), .045, 2.2, 7); cyl("wood2", (x, 1.3, .7), .04, 1.4, 7); cyl("wood2", (x, -1.35, .85), .04, 1.7, 7)
def cloth(n, ys, zs, color):
    for i in range(n):
        x0 = -2.2 + 4.4 * i / n; x1 = x0 + 4.4 / n
        sag = lambda x: -.12 * abs(math.sin((x + 1.9) / 1.9 * math.pi)); vs = []
        for y, z in zip(ys, zs):
            for x in (x0, x1): vs.append((x, y, z + sag(x)))
        me = bpy.data.meshes.new("cloth"); f = [(k * 2, k * 2 + 1, k * 2 + 3, k * 2 + 2) for k in range(len(ys) - 1)]; me.from_pydata(vs, [], f); o = bpy.data.objects.new("cloth", me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o
        m = o.modifiers.new("s", "SOLIDIFY"); m.thickness = .04; bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.ops.object.modifier_apply(modifier="s"); add(color(i))
stripes = lambda i: ("black", "vest", "black", "cream", "red", "cream", "black")[i % 7]
cloth(21, (-1.5, 0, 1.4), (1.7, 2.25, 1.35), stripes); cloth(21, (1.4, 1.5), (1.35, .05), lambda i: ("vest", "red", "cream", "red")[i % 4])
box("red", (0, .0, .03), (4.0, 2.5, .05)); 
for i in range(9): box("cream" if i % 2 else "gold2", (-1.8 + i * .45, -1.15, .06), (.3, .12, .02), bevel=0)
for x in (-1.5, -.5, .5, 1.5): box("plum", (x, 1.0, .16), (.95, .5, .2), bevel=.06); box("red" if x < 0 else "gold2", (x, 1.25, .42), (.9, .16, .4), bevel=.06)
for i in range(8): a = i * math.pi / 4; ball("rock", (.3 * math.cos(a), -.4 + .3 * math.sin(a), .09), .09, .8, 1)
for i in range(3): cyl("fire" if i % 2 else "fire2", (-.06 + i * .06, -.4, .18), .06, .24, 6, r2=.004)
for x in (-.55, .55): cyl("gold2", (x, -.4, .18), .08, .26, 12, r2=.05, smooth=True); cyl("gold2", (x + .1, -.4, .24), .018, .16, 6, (0, 1.0, 0)); ball("gold", (x, -.4, .33), .04)
export("madafa", wind=lambda c: .05 if c.z > 1.2 else 0)

for ring, (r0, n) in enumerate(((2.35, 40), (1.95, 34), (1.55, 28), (1.15, 20))):
    for i in range(n): a = (i + ring * .5) / n * math.tau; box((("teal", "cream"), ("cream", "clay"), ("gold2", "cream"), ("clay", "teal"))[ring][i % 2], (r0 * math.cos(a), r0 * math.sin(a), .03), (.39, r0 * math.tau / n * .95, .06), (0, 0, a), .01)
for i in range(16): a = i / 16 * math.tau; box("stone2" if i % 2 else "stone", (.85 * math.cos(a), .85 * math.sin(a), .22), (.3, .36, .44), (0, 0, a), .04)
cyl("wood", (0, 0, .46), .98, .06, 24); cyl("soil", (0, 0, .47), .62, .08, 18); cyl("trunk", (0, 0, 1.2), .24, 1.7, 10, r2=.17)
for a in (0, 2.1, 4.2): cyl("trunk2", (.3 * math.cos(a), .3 * math.sin(a), 2.0), .09, 1.0, 7, (-math.sin(a) * .7, math.cos(a) * .7, 0))
crown = [((U(-.95, .95), U(-.95, .95), 2.55 + U(-.3, .5)), U(.5, .72)) for _ in range(11)]
for c, r in crown: ball("cuke", c, r * .75, .9, 2, .08)
foliage(["cuke", "green2", "tomatoleaf"], crown, 1500, .09, .2)
for i in range(8): a = i * math.pi / 4; cyl("wood2", (2.6 * math.cos(a), 2.6 * math.sin(a), 1.1), .035, 2.2, 6) if i % 2 else None
for i in range(4):
    a0, a1 = [(2 * i + 1 + 2 * k) * math.pi / 4 for k in (0, 1)]; p0, p1 = [Vector((2.6 * math.cos(a), 2.6 * math.sin(a), 2.15)) for a in (a0, a1)]
    for k in range(9): t = (k + .5) / 9; q = p0.lerp(p1, t); ball("window" if k % 2 else "bunt1", (q.x, q.y, q.z - .3 * math.sin(math.pi * t)), .06, 1.2, 1)
export("square", wind=lambda c: max(0, c.z - 1.8) * .2)

# ---------- decorations ----------
R.seed(101)
box("wood", (0, 0, .42), (1.3, .42, .07)); box("wood", (0, .2, .72), (1.3, .06, .4), (-.15, 0, 0)); [box("wood2", (a * .52, b * .14, .2), (.08, .08, .42)) for a in (-1, 1) for b in (-1, 1)]; export("decor_bench")
box("stone2", (0, 0, .1), (1.2, .6, .2)); foliage(["green2", "cuke"], [((-.35 + i * .35, 0, .4), .26) for i in range(3)], 160, .06, .13)
for i in range(16): ball(R.choice(["poppy", "pink", "cream"]), (U(-.5, .5), U(-.22, .22), U(.4, .68)), .075, .85, 2)
export("decor_roses", wind=lambda c: max(0, c.z - .2) * .4)
ball("clay", (0, 0, .42), .36, 1.1, 3); cyl("clay2", (0, 0, .82), .2, .1, 14, r2=.27); [box("cream", (.355 * math.cos(i * .52), .355 * math.sin(i * .52), .45), (.05, .05, .05), (.78, 0, i * .52), 0) for i in range(12)]
foliage(["magenta", "magenta2", "green2"], [((0, 0, 1.0), .33)], 200, .05, .12); export("decor_jar", wind=lambda c: max(0, c.z - .8) * .4)
cyl("wood2", (0, 0, .75), .045, 1.5, 7); cyl("wood2", (0, 0, 1.05), .035, 1.3, 7, (0, math.pi / 2, 0)); box("plum", (0, 0, .95), (.42, .22, .55), bevel=.05); box("blue", (0, 0, .58), (.36, .2, .3)); ball("sand", (0, 0, 1.42), .2, 1, 3); cyl("hay2", (0, 0, 1.55), .34, .04, 18); cyl("hay2", (0, 0, 1.66), .19, .2, 14, r2=.12)
for s_ in (-1, 1): box("plum", (s_ * .4, 0, 1.05), (.45, .16, .17)); ball("dark", (s_ * .07, -.185, 1.45), .022, 1, 1); [box("hay", (s_ * .64, U(-.05, .05), 1.03 + U(-.05, .05)), (.16, .015, .015), (0, U(-.4, .4), 0), 0) for _ in range(6)]
box("smile", (0, -.19, 1.35), (.1, .02, .02), bevel=0); export("decor_scarecrow", wind=lambda c: .05 * c.z)
cyl("stone2", (0, 0, .18), .85, .36, 20); cyl("water", (0, 0, .33), .72, .08, 20); cyl("stone", (0, 0, .6), .14, .7, 12, r2=.1); cyl("stone2", (0, 0, .95), .22, .12, 16, r2=.42); cyl("water", (0, 0, 1.0), .37, .04, 16); cyl("stone", (0, 0, 1.15), .07, .3, 10); 
for i in range(8): a = i * math.pi / 4; cyl("water", (.42 * math.cos(a), .42 * math.sin(a), .68), .018, .62, 5, (-math.sin(a) * -.25, math.cos(a) * -.25, 0))
ball("water", (0, 0, 1.36), .1, 1.4, 2); export("decor_fountain")
for s_ in (-1, 1): cyl("wood2", (s_ * .75, -.3, .95), .05, 2.0, 7, (-.3, 0, 0)); cyl("wood2", (s_ * .75, .3, .95), .05, 2.0, 7, (.3, 0, 0))
cyl("wood2", (0, 0, 1.88), .05, 1.7, 7, (0, math.pi / 2, 0)); box("red", (0, 0, .55), (.9, .36, .07)); [cyl("rope", (s_ * .4, 0, 1.2), .015, 1.32, 5) for s_ in (-1, 1)]; export("decor_swing")
for s_ in (-1, 1): box("wood2", (s_ * .6, 0, .9), (.1, .3, 1.8))
for i in range(9): a = math.pi * i / 8; box("wood2", (.6 * math.cos(a), 0, 1.8 + .5 * math.sin(a)), (.22, .3, .08), (0, math.pi / 2 - a, 0), .01)
foliage(["magenta", "magenta2", "green2", "pink"], [((.64 * math.cos(math.pi * i / 10), 0, 1.85 + .55 * math.sin(math.pi * i / 10)), .22) for i in range(11)] + [((s_ * .64, 0, .4 + k * .35), .17) for s_ in (-1, 1) for k in range(4)], 700, .05, .12); export("decor_arch", wind=lambda c: .1 * c.z)
for i in range(5):
    x, y, h = U(-.45, .45), U(-.25, .25), U(1.0, 1.45); cyl("cuke", (x, y, h / 2), .025, h, 6); foliage(["green2"], [((x, y, h * .5), .14)], 12, .09, .16)
    cyl("dark", (x, y - .06, h), .1, .05, 14, (math.pi / 2 - .2, 0, 0)); [ball("yellow", (x + .15 * math.cos(q * .628), y - .05, h + .15 * math.sin(q * .628)), .06, .5, 1) for q in range(10)]
export("decor_sunflowers", wind=lambda c: .35 * c.z)
cyl("stone", (0, 0, .8), .5, 1.6, 14, r2=.4); cyl("roof", (0, 0, 1.8), .55, .45, 14, r2=.05); [box("dark", (.44 * math.cos(a), .44 * math.sin(a), z), (.12, .12, .14), (0, 0, a), 0) for z in (.8, 1.2) for a in (-2.6, -1.9, -1.2, -.5)]
for a, z in ((-1.9, .72), (-.6, 1.62), (-2.4, 1.62)): ball("white", (.55 * math.cos(a), .55 * math.sin(a), z + .06), .08, .9, 2, 0, stretch=1.3); ball("white", (.55 * math.cos(a) + .06, .55 * math.sin(a) - .04, z + .15), .045)
export("decor_dovecote")
box("red", (0, 0, .03), (1.7, 1.2, .05)); [box("cream", (0, s_ * .5, .06), (1.6, .08, .015), bevel=0) for s_ in (-1, 1)]
for x, y, r_ in ((-.65, .3, 0), (.65, .3, 0), (0, .45, 0)): box(R.choice(["plum", "teal", "gold2"]), (x, y, .16), (.42, .36, .2), (0, 0, r_), .06)
cyl("wood", (0, -.1, .16), .28, .06, 18); cyl("gold2", (0, -.1, .3), .08, .22, 12, r2=.05, smooth=True); [cyl("cream", (.15 * math.cos(a), -.1 + .15 * math.sin(a), .22), .03, .06, 8) for a in (0, 2, 4)]; export("decor_majlis")

# ---------- batch 3: works, people, small things ----------
R.seed(107)
for i in range(3):
    for k in range(4 - i): box(R.choice(["stone", "stone2", "stone3"]), (-.6 + k * .42 + i * .2, U(-.04, .04), .15 + i * .29), (.4, .34, .28), (0, 0, U(-.06, .06)), .04)
for i in range(5): box("wood", (1.25 + U(-.03, .03), -.1 + i * .02, .08 + i * .09), (.32, 1.5, .07), (0, 0, U(-.05, .05)), .01)
ball("sand", (-1.45, -.1, .05), .5, .7, 2); cyl("iron", (-.9, -.6, .2), .15, .28, 12, r2=.19); export("materials")
for x in (-1.7, 0, 1.7):
    for y in (-1.5, -.7): cyl("wood2", (x, y, 1.4), .05, 2.8, 7)
for z in (1.05, 2.15):
    for y in (-1.5, -.7): cyl("wood2", (0, y, z), .04, 3.7, 7, (0, math.pi / 2, 0))
    for i in range(3): box("wood", (0, -1.38 + i * .28, z + .07), (3.7, .25, .05), bevel=.01)
for s_ in (-1, 1): cyl("wood2", (s_ * .85, -1.53, 1.55), .035, 2.4, 6, (0, s_ * .95, 0))
for x in (-1.15, -.85): cyl("wood", (x, -1.95 + .0, 1.1), .035, 2.35, 6, (-.3, 0, 0))
for i in range(6): cyl("wood", (-1.0, -2.2 + i * .105, .3 + i * .34), .025, .34, 6, (0, math.pi / 2, 0))
cyl("iron", (.9, -1.1, 1.27), .12, .22, 12, r2=.15); [box("stone2", (.2 + i * .33, -1.1, 2.3), (.3, .26, .2), bevel=.03) for i in range(3)]; export("scaffold")
# worn first look of the family house
for z, r_ in ((1.05, .16), (1.42, -.13)): box("wood", (1.12, -1.63, z), (1.05, .05, .17), (0, r_, 0), .01)
for _ in range(9): box(R.choice(["stone2", "stone3", "stone"]), (U(-1.75, -1.0), U(-2.1, -1.7), .1), (U(.2, .36), U(.18, .28), U(.16, .24)), (U(-.3, .3), U(-.3, .3), U(0, 3)), .03)
box("dark", (-1.28, -1.41, 2.05), (.5, .03, .26), (0, .1, 0), .0); box("dark", (.55, -1.41, 2.1), (.03, .03, .4), (0, .5, 0), 0); box("dark", (.63, -1.41, 1.85), (.03, .03, .25), (0, -.4, 0), 0)
box("sack", (1.0, -.2, 2.76), (1.5, 1.7, .05), (.04, .05, .1), .02) if "sack" in COLORS else box("hay", (1.0, -.2, 2.76), (1.5, 1.7, .05), (.04, .05, .1), .02)
for q in ((.4, -.9), (1.6, -.8), (.5, .6)): box("stone3", (*q, 2.84), (.26, .22, .16), (0, 0, U(0, 3)), .03)

export("house_worn", ground=False)

folk("hani", "blue", vest="wood2", head="none", hair="black", tache="black", apron="cream", stout=1.12)
folk("elder", "robe" if "robe" in COLORS else "cream", vest="black", head="agal", cloth="red", beard="white", tache="white")
folk("kid_a", "red", head="none", hair="black"); folk("kid_b", "teal", head="none", hair="wood2")


for a in range(26): t_ = a / 26 * math.tau; ball("crust", (.17 * math.cos(t_), .17 * math.sin(t_), .07), .075, .85, 2)
for a in range(40): t_ = U(0, 6.28); q = .17 + U(-.045, .045); ball("cream", (q * math.cos(t_), q * math.sin(t_), .128), .012, .6, 1, stretch=1.4)
export("kaak_one", ground=False)
for i, (x, y) in enumerate(((-.16, .05), (.16, .02), (0, -.02))):
    z = .06 + (i == 2) * .12
    for a in range(22): t_ = a / 22 * math.tau; ball("crust" if i != 1 else "gold2", (x + .15 * math.cos(t_), y + .15 * math.sin(t_), z), .062, .85, 2)
    for a in range(18): t_ = U(0, 6.28); ball("cream", (x + .15 * math.cos(t_), y + .15 * math.sin(t_), z + .05), .011, .6, 1)
export("kaak")
for i in range(9):
    a = i % 3 - 1, i // 3 - 1; box(("teal", "cream", "clay", "gold2")[(i * 3) % 4], (a[0] * .4, a[1] * .4, .025), (.38, .38, .05), bevel=.01); ball("cream" if i % 2 else "red", (a[0] * .4, a[1] * .4, .05), .07, .12, 2)
export("decor_tiles")
for c, n in (("gold", "ring_ok"), ("red", "ring_bad")):
    for i in range(40): a = i / 40 * math.tau; box(c, (math.cos(a), math.sin(a), .04), (.09, .17, .05), (0, 0, a), .01)
    export(n, ground=False)
# icons of the tools
box("red", (0, 0, 0), (1.3, .16, 1.0), bevel=.05); box("cream", (0, -.1, 0), (1.05, .04, .76), bevel=.01); box("sky" if "sky" in COLORS else "teal", (0, -.13, .02), (.86, .03, .55), bevel=0); ball("green2", (-.2, -.13, -.2), .24, .5, 2); ball("cuke", (.2, -.14, -.22), .22, .5, 2); ball("gold", (.24, -.15, .14), .09, 1, 2); export("item_album", ground=False)
for s_ in (-1, 1): ball("red", (s_ * .2, 0, .15), .27, 1, 3)
for i in range(8): ball("red", (0, 0, .06 - i * .06), .36 - i * .043, .55, 3)
export("item_heart", ground=False)
folk("groom", "white", vest="black", sash="gold2", head="agal", cloth="white", hair="lash", tache="lash"); folk("bride", "white", sash="red", trim=["red", "gold", "red"], head="scarf", cloth="white", hair="lash", woman=True)
cyl("wood", (0, 0, -.05), .07, 1.2, 10); box("iron", (0, 0, .52), (.62, .26, .28), bevel=.05); box("steel", (.33, 0, .52), (.1, .3, .32), bevel=.03); export("item_hammer", ground=False)

# ---------- batch 4: orchard ----------
COLORS.update(figleaf="4C8A3E", figleaf2="6BA84C", lemonleaf="3E8E46", lemonleaf2="68B254", pomleaf="6FA03A", pomleaf2="8DBB4B", figfruit="6B3A63", lemonfruit="FFD93B", pomfruit="D8342F", grapes="7A3F8E", grapes2="9A5CB0", honey="F2A41C", busblue="3E7FB5", glass="A9D8E6", pickle="8FA84A", jam="8A2F4A", molasses="5B1626", lid="C9A05A")
WIND.update(("figleaf", "figleaf2", "lemonleaf", "lemonleaf2", "pomleaf", "pomleaf2"))
def fruit_tree(name, seed, leaves, count, size, wide, tall, bloom, unripe, ripe, r, squash=1.0, stems=1):
    R.seed(seed)
    if ONLY and not (name + "_tree").startswith(tuple(ONLY)) and not any(q.startswith(name + "_") for q in ONLY): return
    for k in range(stems + 2):
        a = k / (stems + 2) * math.tau; cyl("trunk2" if k % 2 else "trunk", (.07 * stems * math.cos(a), .07 * stems * math.sin(a), .45), .13, 1.0, 6, (U(-.2, .2), U(-.2, .2), 0), .08)
    for k in range(4): a = k / 4 * math.tau + .3; cyl("trunk", (.22 * math.cos(a), .22 * math.sin(a), 1.05), .075, .7, 5, (0, .65, a), .04)
    centres = [((0, 0, tall), .6)] + [((wide * math.cos(k / 6 * math.tau + U(-.2, .2)), wide * math.sin(k / 6 * math.tau), tall - U(.15, .55)), U(.42, .55)) for k in range(6)]
    for c, r_ in centres: ball(leaves[0], c, r_ * .78, .9, 1, .05)
    foliage(leaves, centres, count, size, size * 1.7); sway = lambda c: max(0, c.z - .9) / 3; export(name + "_tree", wind=sway, reach=1.0)
    for part, colours, n, k_ in (("blossom", bloom, 60, .55), ("green", unripe, 38, .75), ("fruit", ripe, 46, 1)):
        for _ in range(n):
            c, q = R.choice(centres); d = Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(-.05, .8))).normalized(); ball(R.choice(colours), Vector(c) + d * q * 1.08, r * k_, squash, 2)
        export(f"{name}_{part}", wind=sway, ao=.1)
fruit_tree("fig", 41, ["figleaf", "figleaf2", "figleaf"], 760, .17, .72, 1.75, ["figleaf2", "pomleaf2"], ["pomleaf2", "figleaf2"], ["figfruit", "figfruit", "plum"], .085, 1.15, 2)
fruit_tree("lemon", 43, ["lemonleaf", "lemonleaf2", "lemonleaf"], 1500, .08, .58, 1.8, ["white", "cream"], ["pomleaf2", "lemonleaf2"], ["lemonfruit", "lemonfruit", "yellow"], .085, 1.25)
fruit_tree("pomegranate", 47, ["pomleaf", "pomleaf2", "pomleaf"], 1500, .07, .62, 1.6, ["poppy", "fire2"], ["blush", "pomleaf2"], ["pomfruit", "pomfruit", "poppy"], .115, .95, 3)
R.seed(53)
for x in (-1.1, 1.1):
    for y in (-.8, .8): cyl("wood2", (x, y, 1.05), .06, 2.1, 8)
for y in (-.8, .8): cyl("wood", (0, y, 2.1), .05, 2.6, 7, (0, math.pi / 2, 0))
for i in range(6): cyl("wood", (-1.1 + i * .44, 0, 2.17), .035, 2.0, 6, (math.pi / 2, 0, 0))
for x, y in ((-1.1, .8), (1.1, -.8)): cyl("trunk", (x + .1, y, .9), .07, 1.8, 6, (U(-.06, .06), U(-.06, .06), 0), .05); cyl("trunk2", (x + .02, y - .08, 1.0), .045, 1.9, 6, (.05, .07, 0))
vine = [((-1.0 + (i % 6) * .4, -.75 + (i // 6) * .5, 2.27 + U(-.05, .05)), U(.22, .3)) for i in range(24)]; foliage(["vineleaf", "tomatoleaf", "vineleaf"], vine, 1100, .09, .16)
box("cream", (0, 0, .04), (1.6, 1.1, .06)); box("red", (0, 0, .05), (1.4, .9, .06)); sway = lambda c: .2 if c.z > 2 else 0; export("grape_tree", wind=sway)
BUNCH = [(-.9 + (i % 5) * .45 + U(-.06, .06), -.6 + (i // 5) * .6 + U(-.08, .08)) for i in range(15)]
for x, y in BUNCH: ball("pomleaf2", (x, y, 2.08), .05, 1, 1)
export("grape_blossom", wind=sway, ao=.1)
for colours, n, name in ((("pomleaf2", "mintl2"), 9, "grape_green"), (("grapes", "grapes2"), 16, "grape_fruit")):
    for x, y in BUNCH:
        for k in range(n): q = (1 - k / n) * .085; a = k * 2.4; ball(R.choice(colours), (x + q * math.cos(a), y + q * math.sin(a), 2.08 - k * (.022 if n > 9 else .028)), .05, 1, 1)
    export(name, wind=sway, ao=.2)
def one(name, *what): 
    for w in what: w()
    export(name, ao=.3, ground=False)
one("item_fig", *[lambda x=x, z=z, t=t: (ball("figfruit", (x, 0, z), .2, 1.1, 3), cyl("figleaf2", (x + t, 0, z + .24), .035, .14, 7, (0, t * 2, 0), .02)) for x, z, t in ((-.2, 0, -.05), (.2, .02, .05), (0, .3, 0))])
one("item_lemon", *[lambda x=x, z=z, y=y: (ball("lemonfruit", (x, y, z), .2, .92, 3, stretch=1.2), ball("lemonfruit", (x + .24, y, z), .06, .9, 2), box("lemonleaf", (x - .2, y, z + .14), (.18, .02, .09), (0, -.5, 0), .01)) for x, z, y in ((-.22, 0, 0), (.2, 0, .02), (0, .3, .05))])
one("item_pomegranate", lambda: ball("pomfruit", (-.18, .05, .05), .29, .95, 3), lambda: [box("poppy", (-.18 + .06 * math.cos(a), .05 + .06 * math.sin(a), .36), (.035, .035, .12), (.3 * math.sin(a), .3 * math.cos(a), 0), 0) for a in (0, 1.26, 2.5, 3.8, 5)],
    lambda: ball("pomfruit", (.28, -.12, -.04), .24, .9, 3), lambda: cyl("cream", (.29, -.3, -.02), .19, .05, 20, (math.pi / 2 - .2, 0, 0)), lambda: [ball(R.choice(["pomfruit", "poppy"]), (.29 + U(-.14, .14), -.34, -.02 + U(-.13, .13)), .036, 1, 1) for _ in range(30)])
one("item_grape", lambda: [ball(R.choice(["grapes", "grapes2"]), ((1 - k / 34) * .27 * math.cos(k * 2.4), (1 - k / 34) * .2 * math.sin(k * 2.4) - .02, .3 - k * .024), .085, 1, 2) for k in range(34)], lambda: cyl("trunk", (0, 0, .42), .025, .2, 6), lambda: box("vineleaf", (.18, 0, .42), (.3, .03, .24), (0, .3, 0), .06))

# bees
R.seed(59)
def hive(x, y, turn):
    c, n = math.cos(turn), math.sin(turn); P = lambda a, b, z: (x + a * c - b * n, y + a * n + b * c, z)
    for a in (-.2, .2):
        for b in (-.18, .18): box("wood2", P(a, b, .16), (.06, .06, .32), (0, 0, turn), 0)
    box("cream", P(0, 0, .5), (.56, .5, .36), (0, 0, turn), .02); box(R.choice(["mint", "gold2", "blue"]), P(0, 0, .78), (.54, .48, .2), (0, 0, turn), .02); box("steel", P(0, 0, .92), (.64, .58, .07), (0, 0, turn), .02)
    box("dark", P(0, -.26, .37), (.24, .02, .04), (0, 0, turn), 0); box("wood", P(0, -.32, .33), (.36, .14, .03), (0, 0, turn), 0)
for i, (x, y, q) in enumerate(((-.95, .35, .12), (0, .55, 0), (.95, .35, -.12))): hive(x, y, q)
for x in (-1.6, 1.6, -.5, .5): flowers_on(x, -.55 if abs(x) < 1 else -.1, .12, .55)
foliage(["purple", "grapes2", "green2"], [((-1.55, .7, .3), .24), ((1.55, .7, .3), .24)], 240, .03, .16)
box("wood", (1.45, -1.05, .28), (.7, .45, .06)); [box("wood2", (1.45 + a * .28, -1.05 + b * .16, .13), (.05, .05, .26), bevel=0) for a in (-1, 1) for b in (-1, 1)]
export("bees", wind=lambda c: .2 * max(0, c.z - .2)); ball("wood", (0, .3, .1), .2, .5, 1); box("wood2", (-.6, .3, .2), (.6, .5, .3), (0, .2, .3)); box("wood", (.5, .5, .1), (.7, .5, .06), (0, .1, -.2)); sign(.8, -.6); export("bees_site")
cyl("honey", (0, 0, .13), .12, .24, 18, r2=.125, smooth=True); cyl("lid", (0, 0, .28), .128, .06, 18); box("cream", (0, -.122, .13), (.13, .02, .1), bevel=0); ball("honey", (0, -.135, .13), .03, 1, 1); export("honey", ao=.3)
ball("gold", (0, 0, 0), .035, .9, 2, stretch=.9); ball("dark", (0, .03, 0), .03, .9, 2); [box("white", (s_ * .035, 0, .03), (.05, .03, .004), (0, s_ * .4, 0), 0) for s_ in (-1, 1)]; export("bee", ao=0, ground=False)

# teta's kitchen
R.seed(61)
box("stone", (0, 1.0, .95), (3.2, .3, 1.9), bevel=.05)
for _ in range(34): box(R.choice(["stone2", "dome", "stone3"]), (U(-1.45, 1.45), .84, .2 + R.randrange(6) * .28), (U(.28, .44), .05, .2), bevel=.02)
box("stone2", (0, 1.0, 1.95), (3.4, .46, .14)); box("wood", (.75, .74, 1.45), (1.5, .24, .05))
for i, c in enumerate(("clay", "teal", "gold2", "clay2", "cream")): cyl(c, (.2 + i * .27, .72, 1.56), .08, .18, 12, r2=.1)
cyl("dark", (-.85, .8, .7), .42, .1, 24, (math.pi / 2, 0, 0)); cyl("stone3", (-.85, .83, .7), .52, .1, 24, (math.pi / 2, 0, 0))
box("stone2", (-.75, .25, .4), (1.6, 1.0, .8), bevel=.05); box("stone3", (-.75, .25, .82), (1.7, 1.1, .08))
for x in (-1.15, -.35): box("dark", (x, -.26, .38), (.4, .06, .36)); cyl("iron", (x, .2, .87), .24, .04, 18)
box("wood", (1.1, -.35, .74), (1.3, .8, .07)); [box("wood2", (1.1 + a * .55, -.35 + b * .3, .36), (.08, .08, .72)) for a in (-1, 1) for b in (-1, 1)]; box("cream", (1.1, -.35, .785), (1.34, .5, .02), bevel=0); [box("red", (.55 + i * .22, -.35, .797), (.08, .5, .01), bevel=0) for i in range(6)]
for x in (-1.6, 1.6): cyl("wood2", (x, -.95, 1.05), .05, 2.1, 7)
for i in range(8): box("roof" if i % 2 else "cream", (-1.4 + i * .4, .05, 2.17), (.4, 2.2, .05), (.14, 0, 0), .01)
for i in range(5): ball("onion", (-.2 + i * .1, .72, 1.2 - .04 * (i % 2)), .05, 1.1, 1); ball("poppy", (-1.45 + (i % 2) * .08, .75, 1.6 - i * .09), .035, 1.6, 1)
flowers_on(-1.55, -.9, .16, .4); export("kitchen", reach=.9)
cyl("steel", (0, 0, .14), .22, .28, 22, r2=.24, smooth=True); [cyl("iron", (s_ * .27, 0, .2), .03, .08, 8, (0, math.pi / 2, 0)) for s_ in (-1, 1)]; export("pot", ao=.4, ground=False)
cyl("steel", (0, 0, 0), .25, .03, 22); ball("dark", (0, 0, .04), .04, 1, 1); export("pot_lid", ao=.2, ground=False)
for i in range(7): a = i * .9; cyl("fire" if i % 2 else "fire2", (.09 * math.cos(a), .09 * math.sin(a), .1), .05, .2, 6, r2=.004)
export("stove_fire", ao=0, ground=False)
box("stone3", (0, 0, .04), (3.0, 1.8, .06)); [box(R.choice(["stone", "stone2"]), (-1.3 + i * .43, .9, .2 + (i % 3) * .1), (.4, .3, .4), bevel=.05) for i in range(7)]; cyl("steel", (.7, -.1, .16), .22, .26, 18, (.6, 0, .3)); sign(-.7, -.9); export("kitchen_site")
def dish(name, body, *top): cyl("cream", (0, 0, .03), .17, .05, 20, r2=.22); cyl("teal", (0, 0, .057), .222, .012, 20); body(); [t() for t in top]; export(name, ao=.3)
dish("qallaya", lambda: ball("tomato", (0, 0, .06), .185, .35, 3), lambda: [ball(R.choice(["tomato2", "cream", "mintl"]), (U(-.12, .12), U(-.12, .12), .115), .025, .5, 1) for _ in range(14)])
dish("mujaddara", lambda: ball("lentil", (0, 0, .06), .185, .5, 3), lambda: [box("crust2", (U(-.08, .08), U(-.08, .08), .155), (.1, .018, .018), (0, U(-.3, .3), U(0, 3)), 0) for _ in range(16)])
dish("mansaf", lambda: (cyl("dough", (0, 0, .07), .21, .02, 20), ball("milk", (0, 0, .07), .18, .55, 3)), lambda: [ball("brown", (.08 * math.cos(a), .08 * math.sin(a), .16), .05, .9, 1, .1) for a in (0, 1.6, 3.1, 4.7)], lambda: [ball(R.choice(["gold2", "mintl"]), (U(-.13, .13), U(-.13, .13), .135), .014, 1, 1) for _ in range(26)])
dish("manaqeesh", lambda: cyl("crust", (0, 0, .08), .2, .04, 22), lambda: cyl("fruit2", (0, 0, .105), .165, .012, 20), lambda: [ball("cream", (U(-.11, .11), U(-.11, .11), .115), .009, 1, 1) for _ in range(24)])
box("blush", (0, 0, .06), (.3, .22, .1), bevel=.04); box("cream", (0, .09, .07), (.28, .05, .09), bevel=.02); box("wood", (0, 0, 0), (.44, .32, .03)); box("poppy", (.02, -.03, .112), (.18, .1, .01), bevel=0); export("item_meat", ao=.3)

# pantry
R.seed(67)
box("stone", (0, .55, 1.0), (2.9, 1.5, 2.0), bevel=.06)
for _ in range(40): box(R.choice(["stone2", "dome", "stone3"]), (U(-1.35, 1.35), -.21, .2 + R.randrange(7) * .26), (U(.26, .42), .05, .2), bevel=.02)
box("stone2", (0, .55, 2.05), (3.1, 1.7, .16)); ball("dome", (0, .6, 2.05), .85, .5, 3); box("dark", (-.55, -.2, .85), (1.4, .1, 1.35), bevel=0)
for z in (.4, .85, 1.3):
    box("wood", (-.55, -.28, z), (1.36, .24, .05))
    if z > .5: [cyl(R.choice(["pickle", "jam", "honey", "figfruit", "gold2"]), (-1.08 + i * .21, -.28, z + .12), .07, .19, 12) or cyl("lid", (-1.08 + i * .21, -.28, z + .235), .072, .04, 12) for i in range(6)]
box("door", (.85, -.24, .72), (.75, .08, 1.4)); box("frame", (.85, -.29, .75), (.5, .04, 1.1)); cyl("stone2", (.85, -.2, 1.42), .46, .12, 18, (math.pi / 2, 0, 0))
for i in range(3): ball("clay", (1.6 + i * .06, -.55 + i * .5, .3), .24, 1.3, 2); cyl("clay2", (1.6 + i * .06, -.55 + i * .5, .63), .11, .1, 12)
box("wood", (-.55, -1.0, .38), (1.7, .5, .06)); [box("wood2", (-.55 + a * .75, -1.0 + b * .18, .18), (.07, .07, .36)) for a in (-1, 1) for b in (-1, 1)]; export("pantry")
[box(R.choice(["stone", "stone2"]), (-1.2 + i * .42, .7, .2 + (i % 4) * .11), (.4, .5, .42), bevel=.05) for i in range(7)]; cyl("clay", (.7, -.3, .2), .2, .5, 12, (1.4, 0, .4)); box("wood", (-.4, -.3, .08), (1.3, .3, .06), (0, 0, .2)); sign(.1, -.95); export("pantry_site")
for name, c in (("rasees", "pickle"), ("pickles", "cuke2"), ("figjam", "jam"), ("molasses", "molasses")):
    cyl(c, (0, 0, .14), .125, .26, 18, r2=.13, smooth=True); cyl("glass", (0, 0, .28), .125, .03, 18); cyl("lid" if name != "molasses" else "red", (0, 0, .32), .135, .07, 18); box("cream", (0, -.127, .14), (.14, .02, .11), bevel=0)
    ball({"rasees": "fruit2", "pickles": "cuke", "figjam": "figfruit", "molasses": "pomfruit"}[name], (0, -.14, .14), .035, 1.1, 1); export(name, ao=.3)

# bus to Amman
R.seed(71)
box("busblue", (0, .1, .95), (1.5, 3.6, 1.1), bevel=.12); box("cream", (0, .15, 1.72), (1.42, 3.3, .75), bevel=.14); box("busblue", (0, .15, 2.12), (1.5, 3.4, .1), bevel=.04); box("busblue", (0, -1.95, .8), (1.3, .7, .7), bevel=.14)
for s_ in (-1, 1):
    for i in range(5): box("window", (s_ * .72, -1.05 + i * .62, 1.75), (.04, .48, .46), bevel=.02)
    for y in (-1.6, 1.2): cyl("dark", (s_ * .72, y, .36), .36, .24, 22, (0, math.pi / 2, 0)); cyl("steel", (s_ * .85, y, .36), .17, .04, 14, (0, math.pi / 2, 0))
    ball("window", (s_ * .42, -2.32, .85), .12, 1, 2); box("red", (s_ * .76, .1, 1.22), (.02, 3.4, .1), bevel=0)
box("glass", (0, -1.52, 1.75), (1.2, .06, .5), bevel=.02); box("steel", (0, -2.34, .52), (1.36, .1, .14)); box("steel", (0, -2.31, .85), (.5, .04, .26)); [box("dark", (0, -2.34, .77 + i * .07), (.46, .02, .02), bevel=0) for i in range(3)]
box("gold", (0, -1.56, 2.02), (.9, .05, .16), bevel=0); box("wood2", (0, .5, 2.22), (1.3, 2.4, .05)); [cyl("steel", (s_ * .64, .5, 2.36), .02, 2.4, 6, (math.pi / 2, 0, 0)) for s_ in (-1, 1)]
export("bus", reach=.8)
box("wood", (0, 0, .2), (.5, .42, .4), bevel=.02); [box("wood2", (0, -.215, .08 + i * .12), (.52, .02, .06), bevel=0) for i in range(3)]; ball("gold", (-.1, 0, .4), .13, .8, 2); ball("tomato", (.12, .04, .4), .12, .8, 2); ball("cuke2", (.02, -.1, .42), .1, .8, 2); export("bus_crate", ao=.5)
cyl("iron", (0, 0, 1.2), .045, 2.4, 8); box("busblue", (0, -.03, 2.15), (.75, .06, .5)); box("cream", (0, -.065, 2.15), (.62, .02, .38), bevel=0); box("busblue", (0, -.08, 2.17), (.34, .02, .18), bevel=.02); [cyl("dark", (s_ * .1, -.09, 2.06), .035, .02, 10, (math.pi / 2, 0, 0)) for s_ in (-1, 1)]
box("wood", (1.0, .1, .42), (1.2, .4, .07)); [box("wood2", (1.0 + a * .48, .1, .2), (.08, .34, .4)) for a in (-1, 1)]; export("bus_stop")

# soil, love, donkey dress
R.seed(73)
for i in range(4):
    for _ in range(9): ball(R.choice(["mud", "mud2", "furrow"]), (U(-.95, .95), -.75 + i * .5 + U(-.07, .07), .2), U(.04, .075), .6, 1, .15, False)
for _ in range(30): box(R.choice(["hay", "hay2"]), (U(-.95, .95), U(-.9, .9), .22), (.12, .014, .012), (0, U(-.2, .2), U(0, 3)), 0)
export("plot_rich", ao=.2, ground=False)
ball("mud", (0, 0, .1), .3, .6, 2, .1); ball("furrow", (-.12, -.08, .17), .2, .7, 2, .1); ball("mud", (.14, .02, .17), .17, .7, 2, .1); [box("hay", (U(-.2, .2), U(-.2, .1), .27), (.16, .02, .015), (0, U(-.4, .4), U(0, 3)), 0) for _ in range(14)]; ball("green2", (.05, 0, .38), .05, 2, 1); ball("green", (.12, 0, .38), .05, 1.6, 1); export("item_manure", ground=False)
box("gold2", (0, .04, 1.055), (.46, .56, .05), bevel=.02); [box(("teal", "red", "cream", "plum")[i % 4], (0, -.2 + i * .08, 1.085), (.44, .035, .02), bevel=0) for i in range(7)]
for s_ in (-1, 1): box("gold2", (s_ * .265, .04, .9), (.04, .54, .3), (0, s_ * -.3, 0), .01); [ball("red", (s_ * .315, -.18 + i * .11, .73), .035, 1.3, 1) for i in range(5)]
export("donkey_blanket", ao=.2, ground=False)
cyl("red", (0, -.44, .92), .225, .09, 18, (1.0, 0, 0)); [ball("gold", (.2 * math.sin(a), -.5 - .07 * math.cos(a), .9 - .19 * math.cos(a)), .042, 1.1, 2) for a in (-1.0, -.5, 0, .5, 1.0)]; export("donkey_bells", ao=.2, ground=False)
for i in range(12): a = i / 12 * math.tau; ball(R.choice(["poppy", "yellow", "pink", "white"]), (.15 * math.cos(a), -.7 + .12 * math.sin(a), 1.36 + .02 * math.sin(a * 3)), .045, .9, 1)
export("donkey_crown", ao=.2, ground=False)
