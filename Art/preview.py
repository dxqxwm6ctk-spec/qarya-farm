"""Contact sheet of models. Run: blender -b --factory-startup -P Art/preview.py -- <models folder> <out.png> name [name+name ...]"""
import bpy, math, sys, os
a = sys.argv[sys.argv.index("--") + 1:]; src, out, names = a[0], a[1], a[2:]
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
m = bpy.data.materials.new("v"); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Roughness"].default_value = .8
c = t.nodes.new("ShaderNodeVertexColor"); t.links.new(c.outputs[0], b.inputs["Base Color"])
cols = math.ceil(math.sqrt(len(names) * 1.7)); z = {"_head": 1.13, "_arm": 1.0}
for i, group in enumerate(names):
    obs = []
    for n in group.split("+"):
        for dx in ((-.215, .215) if n.endswith("_arm") else (0,)):
            bpy.ops.import_scene.fbx(filepath=os.path.join(src, n + ".fbx")); o = bpy.context.selected_objects[0]
            o.location.x += dx; o.location.z += next((v for k, v in z.items() if n.endswith(k)), 0); o.data.materials.clear(); o.data.materials.append(m); obs.append(o)
    size = max(max(o.dimensions) for o in obs); size = max(size, 1.6) if len(obs) > 1 else size
    e = bpy.data.objects.new("e", None); bpy.context.collection.objects.link(e)
    for o in obs: o.parent = e
    e.scale = [1 / size] * 3; e.rotation_euler[2] = -.5; e.location = ((i % cols) * 1.25, 0, -(i // cols) * 1.25)
rows = math.ceil(len(names) / cols)
bpy.ops.object.camera_add(location=((cols - 1) * .625, -20, 9 - (rows - 1) * .625 + .35), rotation=(math.radians(66), 0, 0)); cam = bpy.context.object; cam.data.type = "ORTHO"; cam.data.ortho_scale = max(cols * 1.3, rows * 1.3 * 1.6)
s = bpy.context.scene; s.camera = cam; bpy.ops.object.light_add(type="SUN", rotation=(.7, .5, 0)); bpy.context.object.data.energy = 3
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (.6, .65, .7, 1)
s.render.engine = "BLENDER_EEVEE"; s.render.resolution_x, s.render.resolution_y = 1600, 1000; s.view_settings.view_transform = "Standard"; s.render.filepath = out; bpy.ops.render.render(write_still=True)
