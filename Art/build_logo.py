"""Renders the logo. The lettering is drawn here stroke by stroke, no font is used.
Run: blender -b --factory-startup -P Art/build_logo.py -- <output folder>"""
import bpy, math, os, random, sys
from mathutils import Vector
OUT = sys.argv[sys.argv.index("--") + 1]; R = random.Random(5)
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = 64; s.cycles.device = "CPU"
s.render.resolution_x, s.render.resolution_y = 1024, 640; s.render.film_transparent = True; s.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (1, .9, .75, 1); bg.inputs[1].default_value = .6
def mat(n, rgb, metal=0, rough=.35):
    m = bpy.data.materials.new(n); m.use_nodes = True; b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rough; return m
FACE, GOLD, EDGE = mat("face", (1, .66, .22), .0, .32), mat("gold", (.95, .42, .04), .25, .3), mat("edge", (.10, .035, .012), 0, .5)
LEAF, LEAF2, OLIVE, RED = mat("leaf", (.10, .24, .05)), mat("leaf2", (.22, .38, .10)), mat("olive", (.05, .10, .02), 0, .2), mat("red", (.62, .03, .02))
def stroke(pts, closed=False):
    for m, r, z in ((EDGE, .315, -.30), (GOLD, .235, -.10), (FACE, .165, .10)):
        cu = bpy.data.curves.new("s", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = 8; cu.use_fill_caps = True
        sp = cu.splines.new("NURBS"); sp.points.add(len(pts) - 1); sp.use_endpoint_u = not closed; sp.use_cyclic_u = closed; sp.order_u = 4; sp.resolution_u = 10
        for p, (x, y) in zip(sp.points, pts): p.co = (x, y, z, 1)
        o = bpy.data.objects.new("s", cu); bpy.context.collection.objects.link(o); cu.materials.append(m)
        for x, y in (() if closed else (pts[0], pts[-1])): ball(m, (x, y, z), r)
def ball(m, loc, r, scale=(1, 1, 1), rot=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=r, location=loc, rotation=(0, 0, rot)); o = bpy.context.object
    o.scale = scale; o.data.materials.append(m); bpy.ops.object.shade_smooth(); return o
def dot(x, y):
    for m, r, z in ((EDGE, .30, -.30), (RED, .2, .05)):   # diamond dots, like a reed pen
        bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z), rotation=(0, 0, math.pi / 4)); o = bpy.context.object
        o.scale = (r * 1.75, r * 1.75, .3); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        b = o.modifiers.new("b", "BEVEL"); b.width = .07; b.segments = 5; o.data.materials.append(m); bpy.ops.object.shade_smooth()
# Right to left: qaf, reh, yeh, teh marbuta
stroke([(3.45, .95), (3.45, 1.5), (2.55, 1.5), (2.45, .8), (2.9, .58), (3.45, .75)], True)
stroke([(3.42, .95), (3.5, .45), (3.3, .0), (2.8, 0), (2.2, 0), (1.74, 0)])
stroke([(1.72, .42), (1.62, .1), (1.6, -.35), (1.25, -.8), (.75, -.98), (.45, -.95)])
stroke([(.62, .78), (.60, .35), (.55, .0), (.2, 0), (-.4, 0), (-1.0, 0)])
stroke([(-1.0, 0), (-.72, .45), (-.95, 1.0), (-1.3, 1.25), (-1.85, .85), (-1.95, .2), (-1.55, -.05)], True)
dot(2.68, 2.12); dot(3.3, 2.12); dot(-1.62, 1.92); dot(-1.0, 1.92); dot(-.80, -.74); dot(-.18, -.74)
# Olive branch sweeping under the word
def branch(p0, p1, p2, n):
    f = lambda t: Vector(p0) * (1 - t) ** 2 + Vector(p1) * 2 * t * (1 - t) + Vector(p2) * t * t
    for i in range(40): ball(EDGE, f(i / 39), .045 * (1.3 - i / 60))
    for i in range(n):
        t = (i + .6) / n; p, d = f(t), (f(min(1, t + .02)) - f(t - .02)).normalized(); a = math.atan2(d.y, d.x)
        for sd in (-1, 1):
            b = a + sd * (.75 + R.uniform(-.12, .12)); L = .3 * (1.1 - t * .35)
            ball(LEAF if (i + sd) % 3 else LEAF2, p + Vector((math.cos(b), math.sin(b), .15)) * L, L, (1, .3, .22), b)
        if i % 3 == 1: ball(OLIVE, p + Vector((d.y, -d.x, .5)) * .2, .11, (1, .85, 1), a)
branch((.7, -1.62, 0), (2.4, -1.75, 0), (4.0, -.85, 0), 10); branch((.7, -1.62, 0), (-1.0, -1.75, 0), (-2.55, -.95, 0), 10)
bpy.ops.object.camera_add(location=(.75, .28, 12)); c = bpy.context.object; c.data.type = "ORTHO"; c.data.ortho_scale = 7.6; s.camera = c
for loc, e, sz in (((-3, 5, 6), 430, 3), ((5, -3, 7), 70, 4)):
    bpy.ops.object.light_add(type="AREA", location=loc); L = bpy.context.object; L.data.energy = e; L.data.size = sz
    L.rotation_euler = (Vector((.75, .3, 0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
s.render.filepath = os.path.join(OUT, "logo.png"); bpy.ops.render.render(write_still=True); print("LOGO", flush=True)
