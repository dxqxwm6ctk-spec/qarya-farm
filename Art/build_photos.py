"""Old family photos, staged with the game's own models. Run: blender -b --factory-startup -P Art/build_photos.py -- <output folder> [names]"""
import bpy, math, os, sys, numpy as np
from mathutils import Matrix, Vector
a = sys.argv[sys.argv.index("--") + 1:]; OUT, ONLY = a[0], a[1:]; MODELS = os.path.join(os.path.dirname(OUT.rstrip("/\\")), "Models")
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(); s = bpy.context.scene
s.render.engine = "CYCLES"; s.cycles.samples = 40; s.cycles.device = "CPU"; s.cycles.use_denoising = False; s.render.resolution_x, s.render.resolution_y = 448, 320; s.view_settings.view_transform = "Standard"
s.render.threads_mode = "FIXED"; s.render.threads = 8
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (.9, .88, .82, 1); bg.inputs[1].default_value = .75
vm = bpy.data.materials.new("vertex"); vm.use_nodes = True; vb = next(n for n in vm.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); vb.inputs["Roughness"].default_value = .85
vc = vm.node_tree.nodes.new("ShaderNodeVertexColor"); vm.node_tree.links.new(vc.outputs[0], vb.inputs["Base Color"])
gm = bpy.data.materials.new("ground"); gm.use_nodes = True; next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (.42, .36, .25, 1)
def put(name, x=0, y=0, yaw=0, k=1, z=0):
    bpy.ops.object.select_all(action="DESELECT"); bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx")); o = bpy.context.selected_objects[0]
    o.data.materials.clear(); o.data.materials.append(vm); o.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Scale(k, 4) @ o.matrix_world
def person(name, x, y, yaw=0, k=1, up=0):
    c, n = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    def at(px, py): return x + (px * c - py * n) * k, y + (px * n + py * c) * k
    put(name + "_body", x, y, yaw, k, .03); put(name + "_head", x, y, yaw, k, 1.13 * k)
    for sx in (-1, 1): put(name + "_arm", *at(sx * .215, 0), yaw, k, 1.0 * k); put("foot", *at(sx * .11, 0), yaw, k, .1 * k)
def shot(name, build, eye=(0, -8.2, 2.1), look=(0, 0, 1.05), lens=52):
    if ONLY and name not in ONLY: return
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, 0)); bpy.context.object.data.materials.append(gm)
    R = np.random.default_rng(3); [put("tuft", float(R.uniform(-6, 6)), float(R.uniform(-3.5, 5)), float(R.uniform(0, 360)), 1.2) for _ in range(26)]
    [put("olive_far", x, y, x * 40, 1.6) for x, y in ((-8, 11), (-4, 14), (7, 12), (11, 15), (2, 17))]
    build(); d = Vector(look) - Vector(eye)
    bpy.ops.object.camera_add(location=eye, rotation=d.to_track_quat("-Z", "Y").to_euler()); s.camera = bpy.context.object; s.camera.data.lens = lens
    bpy.ops.object.light_add(type="SUN", rotation=(.75, -.45, 0)); bpy.context.object.data.energy = 3.2; bpy.context.object.data.angle = .1
    path = os.path.join(OUT, f"photo_{name}.png"); s.render.filepath = path; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path); W, H = im.size; p = np.array(im.pixels[:]).reshape(H, W, 4); g = p[..., :3] @ [.3, .59, .11]
    y, x = np.mgrid[-1:1:H * 1j, -1:1:W * 1j]; g = np.clip((g - .5) * 1.12 + .52, 0, 1) * (1 - .38 * (x * x + y * y) ** 1.3) + R.normal(0, .025, g.shape)
    g += .16 * (np.sin(x * 90 + y * 14) > .9995); g = np.clip(g, 0, 1)[..., None]; p[..., :3] = (1 - g) * np.array([.17, .09, .04]) + g * np.array([.98, .88, .70]); p[..., 3] = 1
    b = 14; edge = np.ones((H, W), bool); edge[b:-b, b:-b] = False; p[edge, :3] = np.array([.95, .90, .79]) + R.normal(0, .012, (edge.sum(), 1))
    im.pixels = p.ravel().tolist(); im.filepath_raw = path; im.file_format = "PNG"; im.save(); print("PHOTO", name, flush=True)
def donkey():
    put("donkey_body", .5, .3, -62, 1.25); m = bpy.data.materials.new("coat"); m.use_nodes = True; t = m.node_tree; i = t.nodes.new("ShaderNodeTexImage")
    i.image = bpy.data.images.load(os.path.join(os.path.dirname(MODELS), "Textures", "donkey_color.jpg")); b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Roughness"].default_value = .8; t.links.new(i.outputs[0], b.inputs["Base Color"])
    bpy.context.selected_objects[0].data.materials[0] = m
    person("kid_a", -.75, -.2, 12, .8); put("low_wall", -1, 2.4); put("low_wall", 1, 2.4); put("jars", 2.2, 1.2)
def well(): put("well", .5, .6, 20); person("kid_a", -.8, -.1, 25, .78); person("kid_b", 1.9, -.2, -25, .72); put("jars", -2.1, .9)
def wedding(): person("groom", -.38, 0, 8, 1.08); person("bride", .38, 0, -8, 1.02); put("tier_flags", 0, 1.3, 0, 1.4); [person(n, x, 1.2, 0, 1) for n, x in (("fatima", -1.5), ("elder", 1.5), ("umkhaled", -2.4), ("abusaleem", 2.4))]
def house(): put("house", 0, 2.2); put("scaffold", 0, 1.4, 0, .9); person("groom", -1.7, -1.4, 15); person("elder", 1.7, -1.4, -15); put("materials", 3, -.6)
def school():
    put("school", 0, 2.8); person("layla", 1.9, -.6, -10, 1.05); [person("kid_a" if i % 2 else "kid_b", -1.7 + i * .6, -.6 - i % 2 * .25, 0, .72) for i in range(5)]
def harvest(): put("olive_tree_b", 0, 1.2, 0, 1.25); put("olive_net", 0, 1.2); put("ladder", .9, .7, 40); person("groom", -1.4, -.1, 25); person("bride", 1.6, -.2, -25); put("olive_basket", .1, -.7); put("olive_basket", .7, -.9)
def shop(): put("shop", 0, 1.8); person("hani", 2.3, -.3, -18, 1.08); person("kid_b", -1.3, -.9, 20, .75)
def family():
    put("house", 0, 4); [person(n, x, .6, -x * 5, 1.05) for n, x in (("elder", -1.6), ("groom", -.8), ("bride", 0), ("hani", .8), ("umkhaled", 1.6))]; [person(n, x, -.3, 0, .72) for n, x in (("kid_a", -.7), ("kid_b", 0), ("kid_a", .7))]
for name, f, extra in (("donkey", donkey, {}), ("well", well, {}), ("wedding", wedding, {}), ("house", house, dict(eye=(0, -11.5, 2.8), look=(0, 0, 1.5))), ("school", school, dict(eye=(0, -11.5, 2.6), look=(0, 0, 1.5))),
    ("harvest", harvest, dict(eye=(0, -9.5, 2.2), look=(0, 0, 1.4))), ("shop", shop, dict(eye=(0, -9.5, 2.3), look=(.2, 0, 1.2))), ("family", family, dict(eye=(0, -9, 2.2), look=(0, 0, 1.2)))): shot(name, f, **extra)
