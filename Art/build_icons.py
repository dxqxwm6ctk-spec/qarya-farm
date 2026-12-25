"""Renders UI icons. Run: blender -b --factory-startup -P Art/build_icons.py -- <output folder>"""
import bpy, math, os, sys
OUT = sys.argv[sys.argv.index("--") + 1]
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
s = bpy.context.scene
s.render.engine = "CYCLES"; s.cycles.samples = 48; s.cycles.device = "CPU"; s.cycles.use_denoising = False
s.render.resolution_x = s.render.resolution_y = 192; s.render.film_transparent = True; s.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (1, .93, .82, 1); bg.inputs[1].default_value = .8
def mat(n, rgb, metal=0, rough=.4):
    m = bpy.data.materials.new(n); m.use_nodes = True; b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rough; return m
GOLD, DEEP, WHEAT, STEM = mat("a", (1, .56, .06), .35, .3), mat("b", (.8, .3, .02), .3, .4), mat("c", (1, .5, .05)), mat("d", (.55, .42, .06))
def fin(m):
    o = bpy.context.object; o.data.materials.append(m); bpy.ops.object.shade_smooth_by_angle(); return o
def cyl(m, r, h, loc, rot=(0, 0, 0), bevel=.04):
    bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=r, depth=h, location=loc, rotation=rot); o = fin(m)
    b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 3; return o
bpy.ops.object.camera_add(location=(0, 0, 8)); cam = bpy.context.object; cam.data.type = "ORTHO"; cam.data.ortho_scale = 2.5; s.camera = cam
bpy.ops.object.light_add(type="AREA", location=(-2.5, 3, 4)); L = bpy.context.object; L.data.energy = 260; L.data.size = 2; L.rotation_euler = (-.6, -.5, 0)
ONLY = sys.argv[sys.argv.index("--") + 2:]   # optional name prefixes
def render(name):
    if ONLY and not name.startswith(tuple(ONLY)):
        for o in list(bpy.data.objects):
            if o.type == "MESH": bpy.data.objects.remove(o)
        return
    s.render.filepath = os.path.join(OUT, name + ".png"); bpy.ops.render.render(write_still=True)
    for o in list(bpy.data.objects):
        if o.type == "MESH": bpy.data.objects.remove(o)
    print("ICON", name, flush=True)
cyl(DEEP, 1.12, .2, (0, 0, 0)); cyl(GOLD, 1.0, .3, (0, 0, 0)); cyl(DEEP, .74, .32, (0, 0, 0)); cyl(GOLD, .7, .34, (0, 0, 0))
for i in range(4):   # eight-pointed star
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, .2 + i * .006)); o = fin(DEEP); o.scale = (.62, .62, .1); o.rotation_euler[2] = i * math.pi / 4
render("icon_coin")
for k, a in enumerate((-.42, 0, .42)):
    dx, dy = math.sin(a), math.cos(a)
    cyl(STEM, .035, 1.7, (dx * .5, dy * .5 - .55, 0), (0, 0, 0), .005).rotation_euler = (math.pi / 2, 0, -a) if False else (-math.pi / 2, 0, -a)
    for i in range(5):
        for sx in ((-1, 1) if i < 4 else (0,)):
            r = .45 + i * .24; px, py = dx * r + dy * sx * .13, dy * r - dx * sx * .13 - .3
            bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=.15, location=(px, py, .1 + .1 * (k == 1))); o = fin(WHEAT); o.scale = (.62, 1.15, .7); o.rotation_euler[2] = -a - sx * .4
bpy.ops.mesh.primitive_torus_add(major_radius=.15, minor_radius=.06, location=(0, -.55, 0), rotation=(math.pi / 2, 0, 0)); fin(mat("e", (.7, .06, .04)))
render("icon_wheat")

def slab(m, w, h, d, z, r):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, z)); o = fin(m); o.scale = (w, h, d); bpy.ops.object.transform_apply(location=False, scale=True)
    b = o.modifiers.new("r", "BEVEL"); b.affect = "EDGES"; b.width = r; b.segments = 12; b.limit_method = "ANGLE"
    return o
def wood():
    m = mat("wood", (.23, .09, .03), 0, .45); t = m.node_tree; b = next(x for x in t.nodes if x.type == "BSDF_PRINCIPLED")
    n = t.nodes.new("ShaderNodeTexNoise"); mp = t.nodes.new("ShaderNodeMapping"); tc = t.nodes.new("ShaderNodeTexCoord"); r = t.nodes.new("ShaderNodeValToRGB")
    mp.inputs["Scale"].default_value = (.5, 7, 1); n.inputs["Scale"].default_value = 2.2; r.color_ramp.elements[0].color = (.12, .045, .015, 1); r.color_ramp.elements[1].color = (.36, .16, .06, 1)
    r.color_ramp.elements[0].position = .3; r.color_ramp.elements[1].position = .7
    t.links.new(tc.outputs["Object"], mp.inputs["Vector"]); t.links.new(mp.outputs["Vector"], n.inputs["Vector"]); t.links.new(n.outputs[0], r.inputs[0]); t.links.new(r.outputs["Color"], b.inputs["Base Color"])
    return m
s.render.resolution_x, s.render.resolution_y = 384, 144; cam.data.ortho_scale = 5.4
slab(GOLD, 5.2, 1.9, .5, 0, .24); slab(wood(), 4.94, 1.64, .5, .06, .22); render("panel_wood")
slab(DEEP, 5.2, 1.9, .5, 0, .24); slab(mat("honey", (1, .5, .05), 0, .28), 5.04, 1.66, .62, .08, .3); render("panel_gold")
# ---------- goods and buttons ----------
s.render.resolution_x = s.render.resolution_y = 192; cam.data.ortho_scale = 2.5
def ell(m, loc, sc, rot=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=20, radius=1, location=loc, rotation=(0, 0, rot)); o = bpy.context.object
    o.scale = sc; o.data.materials.append(m); bpy.ops.object.shade_smooth(); return o
def slabs(m, w, h, d, loc, r=.04, rot=0):
    o = slab(m, w, h, d, loc[2], r); o.location = loc; o.rotation_euler[2] = rot; return o
LEAF, OL1, OL2, STEMC = mat("lf", (.16, .33, .07)), mat("o1", (.24, .32, .03), 0, .2), mat("o2", (.09, .025, .09), 0, .2), mat("st", (.2, .1, .03))
ell(OL1, (-.35, -.25, 0), (.5, .64, .5), .35); ell(OL2, (.45, -.4, .2), (.46, .6, .46), -.3)
for a, x, y in ((.5, -.45, .72), (-.5, .55, .62), (0, .05, .9)): ell(LEAF, (x, y, -.1), (.17, .5, .08), a)
cyl(STEMC, .035, .8, (.02, .4, -.1), (math.pi / 2, 0, 0), .005); render("icon_olive")
OIL, CORK, LABEL = mat("oil", (.80, .47, .02), 0, .12), mat("ck", (.42, .2, .07)), mat("lb", (.95, .85, .62), 0, .6)
ell(OIL, (0, -.35, 0), (.62, .72, .5)); cyl(OIL, .2, .8, (0, .45, 0), (math.pi / 2, 0, 0)); cyl(OIL, .27, .12, (0, .8, 0), (math.pi / 2, 0, 0)); cyl(CORK, .17, .28, (0, .97, 0), (math.pi / 2, 0, 0))
slabs(LABEL, .66, .5, .12, (0, -.38, .47), .05); ell(OL1, (0, -.38, .55), (.12, .17, .06), .3); render("icon_oil")
def star(m, r1, r2, d, z):
    vs = [(math.sin(i * math.pi / 5) * (r1 if i % 2 == 0 else r2), math.cos(i * math.pi / 5) * (r1 if i % 2 == 0 else r2), zz) for zz in (z - d, z + d) for i in range(10)]
    me = bpy.data.meshes.new("s"); me.from_pydata(vs, [], [tuple(range(10)), tuple(range(19, 9, -1))] + [(i, i + 10, (i + 1) % 10 + 10, (i + 1) % 10) for i in range(10)]); me.update()
    o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); me.materials.append(m)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT")
    b = o.modifiers.new("b", "BEVEL"); b.width = .09; b.segments = 4; bpy.ops.object.shade_smooth_by_angle(); o.select_set(False)
star(mat("sb", (.02, .16, .32)), 1.18, .66, .15, 0); star(mat("sf", (.05, .55, .85)), .98, .52, .2, .12); render("icon_star")
PAPER, INK = mat("pp", (.95, .82, .55), 0, .7), mat("ink", (.3, .13, .05))
slabs(PAPER, 1.5, 1.7, .08, (0, 0, 0), .03)
for y in (.92, -.92): cyl(PAPER, .17, 1.75, (0, y, .06), (0, math.pi / 2, 0)); [cyl(STEMC, .09, .2, (sx * .97, y, .06), (0, math.pi / 2, 0)) for sx in (-1, 1)]
for i in range(3): slabs(INK, .85 - i * .15, .1, .03, (.12, .42 - i * .3, .07), .01)
ell(mat("seal", (.65, .03, .02)), (-.4, -.5, .1), (.2, .2, .08)); render("icon_orders")
W1, W2 = mat("w1", (.50, .25, .08), 0, .6), mat("w2", (.30, .13, .04), 0, .6)
for r_ in range(4):
    for c_ in range(6): slabs(W1 if (r_ + c_) % 2 else W2, .32, .3, .3, ((c_ - 2.5) * (.29 - r_ * .012), .1 - r_ * .28, .1), .06)
slabs(W2, 1.95, .2, .4, (0, .32, .15), .08)
for i in range(5): ell((WHEAT, OL1, GOLD)[i % 3], ((i - 2) * .33, .55 + .12 * (i % 2), -.1), (.26, .28, .25))
render("icon_storage")
s.render.resolution_x, s.render.resolution_y = 384, 384; cam.data.ortho_scale = 5.4
slab(mat("pb", (.42, .2, .07), 0, .6), 5.2, 5.2, .4, 0, .19); slab(mat("pf", (.93, .80, .55), 0, .75), 4.86, 4.86, .42, .06, .15); render("panel_paper")
# ---------- batch 1 ----------
s.render.resolution_x = s.render.resolution_y = 192; cam.data.ortho_scale = 2.5
LEAF2 = mat("lf2", (.10, .32, .05)); TOM = mat("tom", (.80, .045, .015), 0, .18)
for k in range(5): a = k * math.tau / 5; ell(TOM, (.34 * math.cos(a), .3 * math.sin(a) - .12, 0), (.62, .62, .6))
for k in range(6): a = k * math.tau / 6; ell(LEAF2, (.26 * math.cos(a), .5 + .16 * math.sin(a), .62), (.3, .09, .05), a)
cyl(LEAF2, .06, .4, (.04, .74, .6), (math.pi / 2, 0, -.2), .01); render("icon_tomato")
SHELL, STRAW = mat("shell", (.95, .80, .60), 0, .35), mat("straw", (.72, .43, .10), 0, .7)
for k in range(46):
    a = k * 2.4; slabs(STRAW, .62, .05, .05, (.82 * math.cos(a) * (.6 + .4 * (k % 5) / 4), -.42 + .34 * math.sin(a), .1 + (k % 7) * .03), .01, a * 1.7)
for x, y, r_, z in ((-.4, .12, .25, .3), (.4, .1, -.25, .3), (0, -.12, 0, .6)): ell(SHELL, (x, y, z), (.42, .56, .42), r_)
render("icon_egg")
CR, CR2 = mat("cr", (.72, .33, .08), 0, .6), mat("cr2", (.42, .15, .03), 0, .7)
ell(CR, (.28, .3, 0), (.82, .74, .2)); ell(CR, (-.22, -.22, .2), (.88, .78, .24))
for k in range(16): a = k * 2.4; q = .16 * math.sqrt(k); ell(CR2, (-.22 + q * math.cos(a), -.22 + q * math.sin(a), .43 - q * .16), (.05, .04, .02), a)
render("icon_bread")
IR = mat("ir", (.20, .24, .30), .3, .35); LT = mat("lt", (.62, .68, .74), .2, .35)
for k in range(8): a = k * math.pi / 4; slabs(LT, .42, .42, .34, (.86 * math.cos(a), .86 * math.sin(a), 0), .08, a)
cyl(LT, .82, .4, (0, 0, 0)); cyl(IR, .4, .46, (0, 0, 0)); render("icon_settings")
cyl(GOLD, .62, .5, (0, .42, 0), (math.pi / 2, 0, 0)); ell(GOLD, (0, .2, 0), (.62, .62, .5)); cyl(DEEP, .12, .6, (0, -.5, 0), (math.pi / 2, 0, 0)); slabs(DEEP, .9, .22, .5, (0, -.85, 0), .06)
for sx in (-1, 1): bpy.ops.mesh.primitive_torus_add(major_radius=.3, minor_radius=.08, location=(sx * .66, .35, -.05)); fin(GOLD)
star(mat("sb2", (.95, .3, .02)), .3, .16, .06, .6); render("icon_trophy")
SK = mat("sk", (.95, .62, .36), 0, .5); CUFF = mat("cuff", (.93, .88, .78))
ell(SK, (.1, -.25, 0), (.5, .55, .3)); cyl(SK, .15, .95, (-.2, .55, .1), (math.pi / 2, 0, 0), .1); ell(SK, (-.2, 1.02, .1), (.15, .17, .15))
for i in range(3): ell(SK, (.08 + i * .22, .18 - i * .06, .22), (.13, .24, .16), -.1 * i)
ell(SK, (-.42, -.12, .1), (.16, .36, .16), .5); slabs(CUFF, .95, .36, .55, (.12, -.86, 0), .1); render("icon_hand")
# Portraits come from the game's own characters.
MODELS = os.path.join(os.path.dirname(OUT.rstrip("/\\")), "Models")
vm = bpy.data.materials.new("vertex"); vm.use_nodes = True; vb = next(n for n in vm.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); vb.inputs["Roughness"].default_value = .75
vc = vm.node_tree.nodes.new("ShaderNodeVertexColor"); vm.node_tree.links.new(vc.outputs[0], vb.inputs["Base Color"])
def model(name, loc, scale, rot):
    from mathutils import Matrix, Euler
    bpy.ops.object.select_all(action="DESELECT"); bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx")); o = bpy.context.selected_objects[0]
    o.data.materials.clear(); o.data.materials.append(vm)
    o.matrix_world = Matrix.Translation(loc) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Scale(scale, 4) @ o.matrix_world; return o
# Grandpa and grandma: jiddo_portrait.py
BACK = mat("back", (.96, .74, .40), 0, .8); RING = mat("ring", (.42, .2, .07), 0, .5)
for who in ("umkhaled", "abusaleem", "fatima", "mukhtar", "sameer", "layla", "hani"):
    cyl(RING, 1.2, .2, (0, 0, -2.4)); cyl(BACK, 1.08, .24, (0, 0, -2.4))
    up = (-math.pi / 2 + .05, .32, 0); model(who + "_head", (0, -.42, 0), 2.35, up); model(who + "_body", (0, -.42 - 1.13 * 2.35, -.12), 2.35, up)
    # The body ends behind the lower half of the ring.
    import bmesh
    for o in [o for o in bpy.data.objects if o.name.startswith(who + "_body")]:
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if (lambda q: math.hypot(q.x, q.y) > 1.16 or q.y < -1.1)(o.matrix_world @ v.co)], context="VERTS"); bm.to_mesh(o.data); bm.free()
    bpy.ops.mesh.primitive_torus_add(major_radius=1.13, minor_radius=.09, major_segments=96, location=(0, 0, 3)); arc = fin(RING); arc.scale.z = .4
    bm = bmesh.new(); bm.from_mesh(arc.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y > -.2], context="VERTS"); bm.to_mesh(arc.data); bm.free()
    render("face_" + who)

def goods(icon, name, yaw=.45, tilt=-1.05, size=2.15):
    """A picture of a model from the game, seen from the front and a little above."""
    if ONLY and not icon.startswith(tuple(ONLY)): return
    from mathutils import Matrix, Vector
    bpy.ops.object.select_all(action="DESELECT"); bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx")); o = bpy.context.selected_objects[0]
    o.data.materials.clear(); o.data.materials.append(vm); o.matrix_world = Matrix.Rotation(tilt, 4, "X") @ Matrix.Rotation(yaw, 4, "Z") @ o.matrix_world; bpy.context.view_layer.update()
    c = [o.matrix_world @ Vector(v) for v in o.bound_box]; lo, hi = [Vector(f(v[i] for v in c) for i in range(3)) for f in (min, max)]; k = size / max((hi - lo).x, (hi - lo).y)
    o.matrix_world = Matrix.Scale(k, 4) @ Matrix.Translation(-(lo + hi) / 2) @ o.matrix_world; render(icon)
for n in ("onion", "cucumber", "mint", "lentil", "watermelon", "book"): goods("icon_" + n, "item_" + n)
for n in ("milk", "wool", "labneh", "cheese", "jameed"): goods("icon_" + n, n)
goods("icon_can", "watering_can", 0)
for n in ("album", "heart", "hammer"): goods("icon_" + n, "item_" + n, {"album": .25, "heart": 0, "hammer": .6}[n])
goods("icon_kaak", "kaak")
for n in ("jar", "roses", "bench", "tiles", "sunflowers", "scarecrow", "swing", "majlis", "arch", "dovecote", "fountain"): goods("icon_decor_" + n, "decor_" + n, .5, -1.2)
goods("icon_decor_fence", "fence", .5, -1.2); goods("icon_decor_lantern", "lantern", .5, -1.3)
for n in ("fig", "lemon", "pomegranate", "grape", "meat", "manure"): goods("icon_" + n, "item_" + n)
for n in ("honey", "qallaya", "mujaddara", "mansaf", "manaqeesh", "rasees", "pickles", "figjam", "molasses", "bus"): goods("icon_" + n, n, .45 if n != "bus" else .7, -.72 if n not in ("honey", "rasees", "pickles", "figjam", "molasses", "bus") else -1.3)
# icon_donkey comes from build_real_donkey.py (icon).
# ---------- batch 5 ----------
for n in ("fish", "thyme"): goods("icon_" + n, "item_" + n)
for n in ("rug", "cushion", "goatmilk", "balls", "qatayef", "maamoul", "grilled"): goods("icon_" + n, n, .45, -.72 if n in ("qatayef", "maamoul", "grilled") else -1.1)
for n in ("sun", "cloud", "rain", "snow", "wind", "spring", "autumn", "winter", "feast"): goods("icon_sky_" + n, "item_" + n, .15, -1.45)
goods("icon_market", "market", .4, -1.25); goods("icon_dog", "dog_head", .3, -1.45); goods("icon_cat", "cat_sleep", .3, -1.0); goods("icon_umbrella", "umbrella", .3, -1.2)
goods("icon_decor_rug", "decor_rug", .4, -.8); goods("icon_decor_cushions", "decor_cushions", .4, -1.0)
