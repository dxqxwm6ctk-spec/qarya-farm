"""A quick look at the form in plain clay: side, three quarters, front, back, head."""
import bpy, os, sys, time, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, real, donkey_form as F
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; ROOT = A[0]; VIEWS = A[1:] or ["side", "quarter", "front", "back", "head", "face"]
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(); t0 = time.time(); C = F.body(1.); print("CLAY", round(time.time() - t0, 1), C.d.shape, flush=True)
P, Q = C.skin(); print("SKIN", len(P), len(Q), round(time.time() - t0, 1), flush=True)
me = bpy.data.meshes.new("d"); me.vertices.add(len(P)); me.vertices.foreach_set("co", P.astype(np.float32).ravel()); me.loops.add(len(Q) * 4); me.loops.foreach_set("vertex_index", Q.ravel().astype(np.int32)); me.polygons.add(len(Q)); me.polygons.foreach_set("loop_start", np.arange(0, len(Q) * 4, 4, dtype=np.int32)); me.update(calc_edges=True); me.validate(); me.shade_smooth()
o = bpy.data.objects.new("d", me); bpy.context.collection.objects.link(o)
def mat(name, c, r): m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*c, 1); b.inputs["Roughness"].default_value = r; return m
me.materials.append(mat("clay", (.17, .14, .115), .7))
for s in (-1, 1): bpy.ops.mesh.primitive_uv_sphere_add(radius=F.EYE_R * F.BIG, segments=32, ring_count=20, location=F.on_head(F.EYE[0], *F.EYE[1:]) * (s, 1, 1)); bpy.ops.object.shade_smooth(); bpy.context.object.data.materials.append(bpy.data.materials.get("eye") or mat("eye", (.02, .012, .008), .08))
for side in (-1, 1):
    rows, n, m, L, w = F.ear(side); keys = list(rows); at = {k: i for i, k in enumerate(keys)}; fs = []
    for k in (0, 1):
        for i in range(n - 1):
            for j in range(m - 1): q = [at[k, i, j], at[k, i, j + 1], at[k, i + 1, j + 1], at[k, i + 1, j]]; fs.append(q[::-1] if (side > 0) == (k == 0) else q)
    e = bpy.data.meshes.new("ear"); e.from_pydata([tuple(rows[k]) for k in keys], [], fs); e.shade_smooth(); e.materials.append(bpy.data.materials["clay"]); bpy.context.collection.objects.link(bpy.data.objects.new("ear", e))
bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.data.materials.append(mat("floor", (.42, .40, .37), .9))
CAM = {"side": ((-5.6, -.17, .85), (0, -.17, .80), 92), "quarter": ((-3.6, -4.0, 1.45), (0, -.20, .80), 92), "front": ((-.35, -6.0, 1.15), (0, -.3, .80), 92), "back": ((-3.0, 4.2, 1.45), (0, .0, .78), 92), "rump": ((-1.2, 2.6, 1.75), (0, .30, .82), 90), "head": ((-2.4, -.78, 1.22), (0, -.72, 1.24), 88), "face": ((-1.35, -2.5, 1.40), (0, -.74, 1.24), 92)}
for v in VIEWS: e, t, l = CAM[v]; real.photo(os.path.join(ROOT, f"Logs/art/clay_{v}.jpg"), e, t, l, (960, 720), 40, sun=(50, 235 if v != "back" else 300), f=16, exposure=.35)
print("DONE", round(time.time() - t0, 1), flush=True)
