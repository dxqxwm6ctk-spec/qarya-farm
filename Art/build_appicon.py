"""The app icon: grandfather in his wheat, an olive tree behind him at sunset.
Run: blender -b --factory-startup -P Art/build_appicon.py -- <project folder>/Assets/UI"""
import bpy, math, os, sys, random
from mathutils import Matrix, Vector
OUT = sys.argv[sys.argv.index("--") + 1]; MODELS = os.path.join(os.path.dirname(OUT.rstrip("/\\")), "Models"); R = random.Random(4)
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(); s = bpy.context.scene
s.render.engine = "CYCLES"; s.cycles.samples = 160; s.cycles.device = "CPU"; s.cycles.use_denoising = False
s.render.resolution_x = s.render.resolution_y = 1024; s.view_settings.view_transform = "Standard"; s.render.threads_mode = "FIXED"; s.render.threads = 8
s.render.image_settings.color_mode = "RGB"
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (1, .86, .66, 1); bg.inputs[1].default_value = .75
def glow(name, stops):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear()
    c = t.nodes.new("ShaderNodeTexCoord"); d = t.nodes.new("ShaderNodeVectorMath"); d.operation = "DISTANCE"; d.inputs[1].default_value = (.5, .56, 0)
    r = t.nodes.new("ShaderNodeValToRGB"); e = t.nodes.new("ShaderNodeEmission"); o = t.nodes.new("ShaderNodeOutputMaterial")
    r.color_ramp.elements[0].position, r.color_ramp.elements[0].color = stops[0]; r.color_ramp.elements[1].position, r.color_ramp.elements[1].color = stops[-1]
    for p, col in stops[1:-1]: r.color_ramp.elements.new(p).color = col
    t.links.new(c.outputs["Generated"], d.inputs[0]); t.links.new(d.outputs["Value"], r.inputs[0]); t.links.new(r.outputs[0], e.inputs[0]); t.links.new(e.outputs[0], o.inputs[0]); return m
sky = glow("sky", [(.0, (1, .93, .55, 1)), (.2, (1, .72, .2, 1)), (.42, (.95, .36, .09, 1)), (.7, (.55, .13, .08, 1))])
vm = bpy.data.materials.new("vertex"); vm.use_nodes = True; b = next(n for n in vm.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Roughness"].default_value = .7
c = vm.node_tree.nodes.new("ShaderNodeVertexColor"); vm.node_tree.links.new(c.outputs[0], b.inputs["Base Color"])
def put(name, x, y, z, yaw=0, k=1):
    bpy.ops.object.select_all(action="DESELECT"); bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx")); o = bpy.context.selected_objects[0]
    o.data.materials.clear(); o.data.materials.append(vm); o.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Scale(k, 4) @ o.matrix_world
put("jiddo_body", 0, 0, .03, 12); put("jiddo_head", 0, 0, 1.13, 12)
for sx in (-1, 1): put("jiddo_arm", sx * .21, sx * .045, 1.0, 12)
put("olive_tree_b", 2.0, 3.4, -.95, 30, 1.15); put("olive_tree_b", -2.1, 3.8, -.95, 100, 1.15)
for i in range(9): put("wheat_3", -1.0 + i * .25, -.5 - i % 2 * .16, -.16 + abs(i - 4) * .06, i * 47, .85)
bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 9, 1.35), rotation=(math.pi / 2, 0, 0)); o = bpy.context.object; o.scale = (4.6, 4.6, 1); o.data.materials.append(sky)
eye, look = Vector((0, -5.2, 1.5)), Vector((0, 0, 1.39))
bpy.ops.object.camera_add(location=eye, rotation=(look - eye).to_track_quat("-Z", "Y").to_euler()); s.camera = bpy.context.object; s.camera.data.lens = 158
for loc, e, sz, col in (((-3, -4, 4), 330, 2, (1, .9, .75)), ((2.5, 2.5, 3), 420, 1.5, (1, .6, .25)), ((3, -4, 1.5), 60, 3, (1, .8, .7))):
    bpy.ops.object.light_add(type="AREA", location=loc); L = bpy.context.object; L.data.energy = e; L.data.size = sz; L.data.color = col
    L.rotation_euler = (Vector((0, 0, 1.3)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
s.render.filepath = os.path.join(OUT, "appicon.png"); bpy.ops.render.render(write_still=True); print("APPICON", flush=True)
