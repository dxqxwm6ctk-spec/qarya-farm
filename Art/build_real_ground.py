"""Pictures for the ground: a meadow and trodden earth that repeat without a seam, and clumps of grass to stand on them.
Run: blender -b --factory-startup -P Art/build_real_ground.py -- <repo folder> [meadow] [soil] [blades]
Thousands of modelled blades and pebbles are photographed from above. Out: Assets/Textures/<name>_color, _normal, _mask (occlusion, roughness, height)."""
import bpy, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import real
from real import U, R, Mat
from mathutils import Vector, noise

ROOT = sys.argv[sys.argv.index("--") + 1]; DO = sys.argv[sys.argv.index("--") + 2:] or ["meadow", "soil", "blades"]
OUT = os.path.join(ROOT, "Assets/Textures"); T = 2.4   # metres per picture
lin = lambda h: tuple((int(h[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4))

def clear():
    bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()

class Bits:
    """Many small things in one mesh, each with its own colour. shade darkens towards the root."""
    def __init__(self): self.v, self.f, self.c = [], [], []
    def blade(self, at, way, lean, L, w, color, bow=.5, steps=4, tile=True):
        side = Vector((-math.sin(way), math.cos(way), 0)); out = Vector((math.cos(way), math.sin(way), 0)); rows = []; at = Vector(at); twist = U(-.5, .5)
        for i in range(steps + 1):
            t = i / steps; a = lean + bow * t * t; p = at + out * L * t * math.sin(a) + Vector((0, 0, L * t * math.cos(a))); q = w * (1 - t ** 2.2) + .0002; s = (side + Vector((0, 0, twist * t))).normalized()
            k = .42 + .75 * t; rows.append(((p - s * q, p + s * q), tuple(min(1, x * k) for x in color)))
        self.wrap(rows, at, tile)
    def wrap(self, rows, at, tile):
        r = .2
        for dx in (-T, 0, T) if tile else (0,):
            for dy in (-T, 0, T) if tile else (0,):
                if tile and not (-T / 2 - r < at.x + dx < T / 2 + r and -T / 2 - r < at.y + dy < T / 2 + r): continue
                o = len(self.v)
                for (a, b), c in rows: self.v += [(a.x + dx, a.y + dy, a.z), (b.x + dx, b.y + dy, b.z)]; self.c += [c, c]
                self.f += [(o + i * 2, o + i * 2 + 1, o + i * 2 + 3, o + i * 2 + 2) for i in range(len(rows) - 1)]
    def pebble(self, at, r, color, flat=.55):
        off = Vector((U(0, 50), U(0, 50), 0)); n, m = 9, 6; vs = []; a0 = U(0, 6)
        for i in range(m + 1):
            for k in range(n):
                t, a = math.pi / 2 * i / m, math.tau * k / n; d = Vector((math.cos(a) * math.cos(t), math.sin(a) * math.cos(t) * .78, math.sin(t))); q = r * (1 + .32 * noise.noise(d * 1.7 + off))
                vs.append(Vector((d.x * math.cos(a0) - d.y * math.sin(a0), d.x * math.sin(a0) + d.y * math.cos(a0), d.z * flat)) * q)
        for dx in (-T, 0, T):
            for dy in (-T, 0, T):
                if abs(at[0] + dx) > T / 2 + r * 2 or abs(at[1] + dy) > T / 2 + r * 2: continue
                o = len(self.v); self.v += [(p.x + at[0] + dx, p.y + at[1] + dy, p.z + at[2]) for p in vs]; self.c += [color] * len(vs)
                self.f += [(o + i * n + k, o + i * n + (k + 1) % n, o + (i + 1) * n + (k + 1) % n, o + (i + 1) * n + k) for i in range(m) for k in range(n)]
    def done(self, name):
        me = bpy.data.meshes.new(name); me.from_pydata(self.v, [], self.f); me.attributes.new("tone", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", [x for c in self.c for x in c]); me.polygons.foreach_set("use_smooth", [True] * len(self.f)); me.update()
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); me.materials.append(bpy.data.materials["bits"]); return o

def torus(m):
    """Coordinates that come back to where they began, so that patterns fit at the edges."""
    a, b = m.mul(m.x, math.tau / T), m.mul(m.y, math.tau / T); k = T / math.tau; c = m.node("ShaderNodeCombineXYZ")
    for i, q in enumerate((m.math("COSINE", a), m.math("SINE", a), m.math("COSINE", b))): m.put(c.inputs[i], m.mul(q, k))
    return c.outputs[0], m.mul(m.math("SINE", b), k)
def loop(m, scale, detail=6, rough=.6, bend=0):
    n = m.node("ShaderNodeTexNoise"); n.noise_dimensions = "4D"; v, w = m.around; m.put(n.inputs["Vector"], v); m.put(n.inputs["W"], w)
    for k, q in (("Scale", scale), ("Detail", detail), ("Roughness", rough), ("Distortion", bend)): n.inputs[k].default_value = q
    return n.outputs[0]
def loop_cells(m, scale):
    n = m.node("ShaderNodeTexVoronoi"); n.voronoi_dimensions = "4D"; v, w = m.around; m.put(n.inputs["Vector"], v); m.put(n.inputs["W"], w); n.inputs["Scale"].default_value = scale; return n.outputs["Distance"]

def soil(name, light, dark, dry):
    m = Mat(name); m.around = torus(m); broad, fine, grit, crumb = loop(m, 2.2, 5, .55, .4), loop(m, 13, 8, .68), loop(m, 70, 4), loop_cells(m, 22)
    c = m.mix(m.step(broad, .32, .66), light, dark); c = m.mix(.65, c, m.ramp(fine, (.3, "6E6156"), (.72, "FFFFFF")), "MULTIPLY"); c = m.mix(m.mul(m.step(grit, .55, .75), .35), c, dry); c = m.mix(m.mul(m.step(crumb, .28, .06), .25), c, dry)
    h = m.add(m.mul(broad, .05), m.add(m.mul(fine, .034), m.add(m.mul(grit, .006), m.mul(m.step(crumb, .32, .05), .012)))); m.done(c, .9, h, depth=1); m.high = m.mul(h, .8); return m
def bits():
    m = Mat("bits"); n = m.noise(260, 3, at=m.pos); c = m.mix(.35, m.attr("tone"), m.ramp(n, (.3, "8A8A80"), (.7, "FFFFFF")), "MULTIPLY"); m.done(c, .6, m.mul(n, .001)); m.high = m.math("SUBTRACT", m.z, 0)

def shoot(name, size, cam, scale, ratio=1.0, passes=("color", "normal", "mask"), deep=.12, clear_film=False):
    s = bpy.context.scene; s.render.engine = "CYCLES"; real.gpu(); w = s.world or bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes.clear(); s.render.film_transparent = clear_film
    bpy.ops.object.camera_add(location=cam[0], rotation=cam[1]); c = bpy.context.object; c.data.type = "ORTHO"; c.data.ortho_scale = scale; s.camera = c; s.render.resolution_x, s.render.resolution_y = size, round(size * ratio)
    s.cycles.use_denoising = False; s.view_settings.look = "None"; s.render.dither_intensity = 0; s.cycles.pixel_filter_type = "BLACKMAN_HARRIS"
    for kind in passes:
        s.view_settings.view_transform = "Standard" if kind == "color" else "Raw"; s.cycles.samples = 48 if kind == "mask" else 32
        for m in real.ALL:
            if kind == "color": g = m.color
            elif kind == "normal":
                b = m.bsdf.inputs["Normal"]; n = b.links[0].from_socket if b.links else m.node("ShaderNodeNewGeometry").outputs["Normal"]; g = m.vec("ADD", m.vec("SCALE", n, scale=.5), (.5, .5, .5))
            else:
                a = m.node("ShaderNodeAmbientOcclusion"); a.samples = 8; a.inputs["Distance"].default_value = .09; k = m.node("ShaderNodeCombineColor"); m.put(k.inputs[0], a.outputs["AO"]); m.put(k.inputs[1], .85); m.put(k.inputs[2], m.mul(m.high, 1 / deep)); g = k.outputs[0]
            m.put(m.glow.inputs[0], g); m.t.links.new(m.glow.outputs[0], m.out.inputs[0])
        s.render.image_settings.file_format = "PNG" if clear_film else "JPEG"
        if clear_film: s.render.image_settings.color_mode = "RGBA"
        else: s.render.image_settings.quality = 93
        s.render.filepath = os.path.join(OUT, f"{name}_{kind}.{'png' if clear_film else 'jpg'}"); bpy.ops.render.render(write_still=True); print("SHOT", name, kind, flush=True)
    bpy.data.objects.remove(c)

GREEN = [lin(c) for c in ("6F8A3A", "5E7B30", "7E9A46", "4F6B2C", "88A050", "63803A")]; DRY = [lin(c) for c in ("B9A266", "A48C54", "CDBA80", "8F7A48")]; ROCK = [lin(c) for c in ("B5A78C", "9C8E76", "C6BAA0", "8A7B66", "A98F70")]
def place(): return U(-T / 2, T / 2), U(-T / 2, T / 2)
def patch(x, y, k, o):   # repeats with the picture
    a, b = x / T * math.tau, y / T * math.tau; return noise.noise(Vector((math.cos(a) * k + o, math.sin(a) * k + math.cos(b) * k, math.sin(b) * k)))
def new_picture(): clear(); real.ALL.clear(); [bpy.data.materials.remove(m) for m in list(bpy.data.materials)]; bits(); os.makedirs(OUT, exist_ok=True)
def floor(name): bpy.ops.mesh.primitive_plane_add(size=T * 1.3); bpy.context.object.data.materials.append(bpy.data.materials[name])
TOP = ((0, 0, 2), (0, 0, 0))

if "meadow" in DO:
    new_picture(); soil("soil", "7A6242", "54402A", "A08A62"); floor("soil"); b = Bits(); n = 0
    while n < 52000:
        x, y = place(); d = patch(x, y, 1.1, 3)
        if R.random() > .72 + d * .9: continue
        n += 1; dry = R.random() < .13 + max(0, patch(x, y, 1.3, 40)) * .5; c = R.choice(DRY if dry else GREEN); k = U(.75, 1.2); b.blade((x, y, U(-.004, .012)), U(0, math.tau), U(.35, 1.25), U(.035, .115), U(.0012, .0027), tuple(q * k for q in c), U(.1, .7), 3)
    for _ in range(150):   # clover and small round leaves
        x, y = place()
        if patch(x, y, 1.6, 80) < .06: continue
        for _ in range(9):
            q, w, z = x + U(-.05, .05), y + U(-.05, .05), U(.02, .05); c = lin(R.choice(("4E7A33", "5C8A3C", "456C30")))
            for i in range(3): b.blade((q, w, z), i * 2.09 + U(-.3, .3), 1.45, .016, .0065, c, .1, 3)
    for _ in range(120): x, y = place(); b.pebble((x, y, .0), U(.004, .014), R.choice(ROCK))
    b.done("grass"); shoot("meadow", 2048, TOP, T)
if "soil" in DO:
    new_picture(); soil("soil", "B3946A", "8A6A46", "CDB48A"); floor("soil"); b = Bits()
    for r0, r1, n in ((.002, .005, 5200), (.005, .011, 1100), (.012, .026, 150), (.03, .045, 14)):
        for _ in range(n):
            x, y = place()
            if patch(x, y, 1.2, 9) + U(-.2, .3) < 0: continue
            k = U(.8, 1.15); b.pebble((x, y, -r0 * .3), U(r0, r1), tuple(q * k for q in R.choice(ROCK)))
    for _ in range(900): x, y = place(); b.blade((x, y, .003), U(0, 6.28), 1.52, U(.015, .07), U(.0006, .0014), R.choice(DRY), .05, 2)
    for _ in range(1500):
        x, y = place()
        if patch(x, y, 1.5, 60) > .22: b.blade((x, y, 0), U(0, 6.28), U(.3, 1.2), U(.02, .06), U(.0009, .0018), R.choice(GREEN), .5, 3)
    b.done("bits"); shoot("soil", 2048, TOP, T)
if "blades" in DO:
    new_picture(); b = Bits()
    for k in range(4):   # four clumps side by side: x along the picture, z up, seen from the front
        for _ in range((74, 60, 82, 46)[k]):
            x = (k - 1.5) * .5 + R.gauss(0, .055); dry = R.random() < (.14, .30, .08, .5)[k]; c = R.choice(DRY if dry else GREEN); y = U(-.05, .05); q = U(.8, 1.25) * (1 - y * 4)
            right = x > (k - 1.5) * .5; way = (0 if right else math.pi) + U(-.9, .9); L = U(.15, .39); b.blade((x, y, -.01), way, U(.02, .30), L, U(.0028, .0058), tuple(w * q for w in c), U(.1, .75), 7, False)
        if k in (1, 3):   # ears of wild oats
            for _ in range(7):
                x = (k - 1.5) * .5 + U(-.05, .05); top = U(.36, .45); tilt = U(-.12, .12); b.blade((x, 0, 0), 0 if tilt > 0 else math.pi, abs(tilt), top, .0013, DRY[0], .1, 4, False)
                for j in range(9): t = 1 - j * .035; b.blade((x + math.sin(tilt) * top * t, U(-.004, .004), top * t * math.cos(tilt)), R.choice((0, math.pi)), U(.2, .7), .026, .0027, DRY[2], .3, 3, False)
    b.done("blades"); shoot("blades", 2048, ((0, -2, .24), (math.pi / 2, 0, 0)), 2.0, .25, ("color",), clear_film=True)
    # Empty pixels take the colour of their neighbours, else the blades get dark seams from far away.
    import numpy as np
    img = bpy.data.images.load(os.path.join(OUT, "blades_color.png")); w, h = img.size; px = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(h, w, 4); rgb, a = px[..., :3].copy(), (px[..., 3] > .5).astype(np.float32); fill = rgb * a[..., None]; k = a.copy()
    for _ in range(40):
        s = sum(np.roll(fill, d, (0, 1)) for d in ((1, 0), (-1, 0), (0, 1), (0, -1))); n = sum(np.roll(k, d, (0, 1)) for d in ((1, 0), (-1, 0), (0, 1), (0, -1))); new = (k == 0) & (n > 0); fill[new] = s[new] / n[new][:, None]; k[new] = 1
    fill[k == 0] = (rgb * a[..., None]).sum((0, 1)) / a.sum(); px[..., :3] = np.where(a[..., None] > 0, rgb, fill); img.pixels.foreach_set(px.ravel()); img.filepath_raw = img.filepath; img.file_format = "PNG"; img.save()
    clear(); p = real.Piece()   # the clump itself: four crossed cards that lean out a little
    p.mats = ["bits"]
    for i in range(4):
        a = i / 4 * math.pi + .3; d = Vector((math.cos(a), math.sin(a), 0)); lean = Vector((-math.sin(a), math.cos(a), 0)) * (.05 if i % 2 else -.05); u0 = i / 4; rows = []
        for t in (0, .5, 1): rows.append([p._vert(d * s * .25 + lean * t * t + Vector((0, 0, t * .5)), (0, 0, 0), (0, 0, 0)) for s in (-1, 1)])
        for j in range(2): p._face([rows[j][0], rows[j][1], rows[j + 1][1], rows[j + 1][0]], [(u0, j / 2), (u0 + .25, j / 2), (u0 + .25, (j + 1) / 2), (u0, (j + 1) / 2)], 0)
    real.export(p.mesh("tuft"), os.path.join(ROOT, "Assets/Models"))
print("DONE", flush=True)
