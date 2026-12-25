"""Tools for realistic pieces: worn stone, old wood, clay, iron, all made here without outside files.
A piece is built from parts with clean UVs, shaded with Cycles materials, then baked to three pictures that the game reads:
  <set>_color.jpg   colour
  <set>_normal.jpg  surface, tangent space (OpenGL, as Unity wants)
  <set>_mask.jpg    red = light that reaches it (occlusion), green = roughness, blue = metal
Used by Art/build_real_*.py."""
import bpy, math, os, random
from mathutils import Vector, noise

R = random.Random(11)
U = R.uniform
FACES = ("-x", "+x", "-y", "+y", "-z", "+z")

def fbm(p, octaves=4):
    return sum(noise.noise(p * 2 ** i) / 2 ** i for i in range(octaves)) / 1.6

def mirrors(xf):
    """True when a placing function turns things inside out."""
    if not xf: return False
    o = Vector((.01, .01, .01)); e = 1e-3; a, b, c = ((Vector(xf(o + Vector(d) * e)) - Vector(xf(o))) for d in ((1, 0, 0), (0, 1, 0), (0, 0, 1)))
    return a.cross(b).dot(c) < 0

class Piece:
    """Collects parts into one mesh. Every vertex knows its place on its own part (loc, x runs along the grain) and a random seed."""
    def __init__(self):
        self.v, self.f, self.uv, self.loc, self.seed, self.mat, self.mats = [], [], [], [], [], [], []; self.flip = False

    def _begin(self, mat, xf=None):
        self.flip = mirrors(xf)
        if mat not in self.mats: self.mats.append(mat)
        return self.mats.index(mat), (R.random(), R.random(), R.random())

    def _vert(self, world, loc, seed):
        self.v.append(tuple(world)); self.loc.append(tuple(loc)); self.seed.append(seed); return len(self.v) - 1

    def _face(self, ids, uvs, m):
        if self.flip: ids, uvs = ids[::-1], uvs[::-1]
        self.f.append(ids); self.uv += uvs; self.mat.append(m)

    def block(self, mat, size, at=(0, 0, 0), turn=0, r=.03, cell=.085, rough=.012, chip=.03, skip="", xf=None, grain=None):
        """A box with worn corners. xf(point) may bend it. grain: which axis the fibres follow (0, 1, 2)."""
        m, seed = self._begin(mat, xf); h = [s / 2 for s in size]; r = min(r, *(q * .45 for q in h)); off = Vector(seed) * 40
        def line(a):
            n = max(1, round((2 * (a - r)) / cell)); return [-a] + [-a + r + 2 * (a - r) * i / n for i in range(n + 1)] + [a]
        L = [line(a) for a in h]; g = grain if grain is not None else max(range(3), key=lambda i: size[i])
        c, s = math.cos(turn), math.sin(turn); done = {}
        def vert(k):
            if k in done: return done[k]
            p = Vector(L[i][k[i]] for i in range(3)); inner = Vector(max(-h[i] + r, min(h[i] - r, p[i])) for i in range(3)); d = p - inner
            edge = sum(abs(x) > 1e-6 for x in d) > 1; n = d.normalized() if d.length > 1e-6 else Vector((0, 0, 1)); p = inner + n * r
            move = rough * fbm(p * 5 + off, 3) * 1.6
            if chip:
                c_ = noise.noise(p * 8 + off * 1.7) - (.12 if edge else .42)
                if c_ > 0: move -= min(chip, c_ * chip * 3)
            q = p + n * move; loc = (q[g], q[(g + 1) % 3], q[(g + 2) % 3])
            w = xf(q) if xf else Vector((q.x * c - q.y * s, q.x * s + q.y * c, q.z)) + Vector(at)
            done[k] = self._vert(w, loc, seed); return done[k]
        for side in FACES:
            if side in skip: continue
            ax = "xyz".index(side[1]); a, b = [(1, 2), (0, 2), (0, 1)][ax]; end = len(L[ax]) - 1 if side[0] == "+" else 0
            flip = (side[0] == "+") != (ax == 1)
            for i in range(len(L[a]) - 1):
                for j in range(len(L[b]) - 1):
                    ks = []
                    for di, dj in ((0, 0), (1, 0), (1, 1), (0, 1)):
                        k = [0, 0, 0]; k[ax] = end; k[a] = i + di; k[b] = j + dj; ks.append(tuple(k))
                    if not flip: ks.reverse()
                    self._face([vert(k) for k in ks], [((L[a][k[a]]) * (1 if flip else -1), L[b][k[b]]) for k in ks], m)

    def lathe(self, mat, prof, n=32, at=(0, 0, 0), xf=None, rough=0, freq=5, wave=None, squeeze=1):
        """Turns (radius, height) points round the z axis. Its grain runs along that axis. wave(angle, height) adds to the radius."""
        m, seed = self._begin(mat, xf); off = Vector(seed) * 40; rows = []
        for r, z in prof:
            row = []
            for k in range(1 if r < 1e-5 else n):
                a = k / n * math.tau; q = r + (wave(a, z) if wave else 0); p = Vector((q * math.cos(a), q * math.sin(a) * squeeze, z))
                if rough and r > 1e-5: p += Vector((math.cos(a), math.sin(a), .35)) * rough * fbm(p * freq + off, 3) * 1.6
                row.append(self._vert(xf(p) if xf else p + Vector(at), (p.z, p.x, p.y), seed))
            rows.append(row)
        big = max(r for r, _ in prof); along = 0
        for i in range(len(prof) - 1):
            (r0, z0), (r1, z1) = prof[i], prof[i + 1]; step = math.hypot(r1 - r0, z1 - z0); flat = abs(z1 - z0) < abs(r1 - r0) * .8
            for k in range(n):
                j = k + 1; ids, uvs = [], []
                for row, kk, r, d in ((i, k, r0, along), (i, j, r0, along), (i + 1, j, r1, along + step), (i + 1, k, r1, along + step)):
                    one = len(rows[row]) == 1
                    if one and rows[row][0] in ids: continue
                    a = kk / n * math.tau; ids.append(rows[row][0 if one else kk % n])
                    uvs.append((r * math.cos(a) * (1 if r1 < r0 else -1), r * math.sin(a)) if flat else (a * big + 50, d))
                self._face(ids, uvs, m)
            along += step

    def sweep(self, mat, section, length, steps, xf, closed=True, cap=True):
        """Pulls a flat outline (x, z) along y and places it with xf(point)."""
        m, seed = self._begin(mat); n = len(section); rows = []
        for i in range(steps + 1):
            y = length * (i / steps - .5); rows.append([self._vert(xf(Vector((x, y, z))), (y, x, z), seed) for x, z in section])
        run = [0]
        for k in range(n): a, b = section[k], section[(k + 1) % n]; run.append(run[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
        for i in range(steps):
            for k in range(n if closed else n - 1):
                l = (k + 1) % n
                self._face([rows[i][k], rows[i][l], rows[i + 1][l], rows[i + 1][k]][::-1], [(run[k], length * i / steps), (run[k + 1], length * i / steps), (run[k + 1], length * (i + 1) / steps), (run[k], length * (i + 1) / steps)][::-1], m)
        if cap and closed:
            half = n // 2
            for row, flip in ((rows[0], False), (rows[-1], True)):
                for k in range(half - 1):
                    q = [k, k + 1, n - 2 - k, n - 1 - k]; q = q[::-1] if flip else q
                    self._face([row[j] for j in q], [(section[j][0] + 90, section[j][1] + (3 if flip else 0)) for j in q], m)

    def tube(self, mat, points, r, n=10, taper=None):
        """A rope or bar through the given points."""
        m, seed = self._begin(mat); self.flip = True; points = [Vector(p) for p in points]; rows = []; up = Vector((.13, .21, 1)).normalized(); run = 0; runs = []
        for i, p in enumerate(points):
            d = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized(); a = d.cross(up).normalized(); b = a.cross(d); q = r * (taper(i / (len(points) - 1)) if taper else 1)
            if i: run += (p - points[i - 1]).length
            runs.append(run); rows.append([self._vert(p + (a * math.cos(k / n * math.tau) + b * math.sin(k / n * math.tau)) * q, (run, q * math.cos(k / n * math.tau), q * math.sin(k / n * math.tau)), seed) for k in range(n)])
        for i in range(len(rows) - 1):
            for k in range(n): self._face([rows[i][k], rows[i][(k + 1) % n], rows[i + 1][(k + 1) % n], rows[i + 1][k]], [(k / n * math.tau * r, runs[i]), ((k + 1) / n * math.tau * r, runs[i]), ((k + 1) / n * math.tau * r, runs[i + 1]), (k / n * math.tau * r, runs[i + 1])], m)
        for row, flip in ((rows[0], True), (rows[-1], False)):
            ids = row[::-1] if flip else row; self._face(ids, [(r * math.cos(k / n * math.tau) + 70, r * math.sin(k / n * math.tau)) for k in range(n)], m)

    def mesh(self, name):
        me = bpy.data.meshes.new(name); me.from_pydata(self.v, [], self.f)
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", [x for q in self.uv for x in q])
        me.attributes.new("loc", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", [x for q in self.loc for x in q])
        me.attributes.new("seed", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", [x for q in self.seed for x in q])
        for m in self.mats: me.materials.append(bpy.data.materials[m])
        me.polygons.foreach_set("material_index", self.mat); me.polygons.foreach_set("use_smooth", [True] * len(self.f)); me.update()
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
        return o

# ---------- materials ----------
class Mat:
    """Short way to write a node tree. Values are numbers, colours or sockets."""
    def __init__(self, name):
        self.m = bpy.data.materials.new(name); self.m.use_nodes = True; self.t = self.m.node_tree; self.t.nodes.clear()
        self.seed = self.attr("seed"); self.loc = self.attr("loc"); self.pos = self.node("ShaderNodeNewGeometry").outputs["Position"]
        self.own = self.vec("ADD", self.loc, self.vec("SCALE", self.seed, scale=37))
        s = self.node("ShaderNodeSeparateXYZ"); self.t.links.new(self.seed, s.inputs[0]); self.s1, self.s2, self.s3 = s.outputs
        s = self.node("ShaderNodeSeparateXYZ"); self.t.links.new(self.pos, s.inputs[0]); self.x, self.y, self.z = s.outputs
        s = self.node("ShaderNodeSeparateXYZ"); self.t.links.new(self.loc, s.inputs[0]); self.a, self.b, self.c = s.outputs
        s = self.node("ShaderNodeSeparateXYZ"); self.t.links.new(self.node("ShaderNodeNewGeometry").outputs["Normal"], s.inputs[0]); self.up = s.outputs[2]
    def node(self, kind): return self.t.nodes.new(kind)
    def put(self, socket, value):
        if hasattr(value, "is_output"): self.t.links.new(value, socket)
        elif isinstance(value, str): socket.default_value = (*[(int(value[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4)], 1)
        else: socket.default_value = value
    def attr(self, name):
        n = self.node("ShaderNodeAttribute"); n.attribute_name = name; return n.outputs["Vector"]
    def vec(self, op, a, b=None, scale=None):
        n = self.node("ShaderNodeVectorMath"); n.operation = op; self.put(n.inputs[0], a)
        if b is not None: self.put(n.inputs[1], b)
        if scale is not None: self.put(n.inputs["Scale"], scale)
        return n.outputs[0]
    def math(self, op, a, b=0, c=0):
        n = self.node("ShaderNodeMath"); n.operation = op
        for i, q in enumerate((a, b, c)): self.put(n.inputs[i], q)
        return n.outputs[0]
    def add(self, a, b): return self.math("ADD", a, b)
    def mul(self, a, b): return self.math("MULTIPLY", a, b)
    def step(self, value, low, high, a=0., b=1.):
        n = self.node("ShaderNodeMapRange"); n.interpolation_type = "SMOOTHSTEP"
        if low > high: low, high, a, b = high, low, b, a
        for i, q in enumerate((value, low, high, a, b)): self.put(n.inputs[i], q)
        return n.outputs[0]
    def noise(self, scale, detail=5, rough=.55, bend=0, at=None, stretch=None):
        n = self.node("ShaderNodeTexNoise"); at = at or self.own
        if stretch: at = self.vec("MULTIPLY", at, stretch)
        self.put(n.inputs["Vector"], at)
        for k, v in (("Scale", scale), ("Detail", detail), ("Roughness", rough), ("Distortion", bend)): n.inputs[k].default_value = v
        return n.outputs[0]
    def cells(self, scale, feature="F1", at=None, stretch=None, wobble=0):
        n = self.node("ShaderNodeTexVoronoi"); n.feature = feature; at = at or self.own
        if stretch: at = self.vec("MULTIPLY", at, stretch)
        if wobble:
            w = self.node("ShaderNodeTexNoise"); self.put(w.inputs["Vector"], at); w.inputs["Scale"].default_value = scale * 1.7
            at = self.vec("ADD", at, self.vec("SCALE", w.outputs["Color"], scale=wobble))
        self.put(n.inputs["Vector"], at); n.inputs["Scale"].default_value = scale
        return n.outputs["Distance"]
    def mix(self, k, a, b, way="MIX"):
        n = self.node("ShaderNodeMix"); n.data_type = "RGBA"; n.blend_type = way; n.clamp_factor = True
        self.put(n.inputs[0], k); self.put(n.inputs[6], a); self.put(n.inputs[7], b)
        return n.outputs[2]
    def ramp(self, value, *stops):
        n = self.node("ShaderNodeValToRGB"); self.put(n.inputs[0], value); e = n.color_ramp.elements
        while len(e) < len(stops): e.new(.5)
        for q, (p, c) in zip(e, stops): q.position = p; self.put_color(q, c)
        return n.outputs[0]
    def put_color(self, e, c): e.color = (*[(int(c[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4)], 1)
    def corner(self, size, inside=False):
        """1 in the open, 0 deep in a corner. inside=True: the same for sticking out edges."""
        n = self.node("ShaderNodeAmbientOcclusion"); n.samples = 12; n.inside = inside; n.inputs["Distance"].default_value = size
        return n.outputs["AO"]
    def done(self, color, rough, height=None, metal=0., depth=1.0, more=None):
        """height in metres."""
        normal = None
        for h in (height, more):
            if h is None: continue
            n = self.node("ShaderNodeBump"); n.inputs["Strength"].default_value = 1; n.inputs["Distance"].default_value = depth; self.put(n.inputs["Height"], h)
            if normal: self.put(n.inputs["Normal"], normal)
            normal = n.outputs[0]
        b = self.node("ShaderNodeBsdfPrincipled"); self.put(b.inputs["Base Color"], color); self.put(b.inputs["Roughness"], rough); self.put(b.inputs["Metallic"], metal)
        if normal: self.put(b.inputs["Normal"], normal)
        self.out = self.node("ShaderNodeOutputMaterial"); self.t.links.new(b.outputs[0], self.out.inputs[0]); self.bsdf = b
        self.glow = self.node("ShaderNodeEmission"); mask = self.node("ShaderNodeCombineColor"); self.put(mask.inputs[0], 0.); self.put(mask.inputs[1], rough); self.put(mask.inputs[2], metal)
        self.color, self.mask = color, mask.outputs[0]; ALL.append(self)
    def show(self, what):
        """what: None = the real thing, or 'color' / 'mask' as plain light for baking."""
        if what is None: self.t.links.new(self.bsdf.outputs[0], self.out.inputs[0]); return
        self.put(self.glow.inputs[0], getattr(self, what)); self.t.links.new(self.glow.outputs[0], self.out.inputs[0])
ALL = []

def stone(name, light, mid, dark, moss=1.0, polish=0.0, stain=None):
    """Hand cut limestone: pits, tool marks, dirt in the joints, lichen and a little moss near the ground."""
    m = Mat(name); broad = m.noise(3.5, 6, .6, .6); fine = m.noise(22, 8, .65); grit = m.noise(130, 3, .6)
    worn = m.step(m.noise(4.5, 5, .65, .8), .46, .68)   # pits come in patches, elsewhere the stone is dense
    pits = m.math("SUBTRACT", 1., m.mul(m.step(m.cells(44, wobble=.05), .30, .08), worn)); holes = m.math("SUBTRACT", 1., m.mul(m.step(m.cells(13, wobble=.12), .24, .04), m.step(m.noise(6, 4, .6), .52, .66)))
    tool = m.noise(9, 3, .5, 0, stretch=(1, 7, 7)); joint = m.corner(.10); edge = m.corner(.05, True)
    c = m.mix(m.s1, light, mid); c = m.mix(m.step(broad, .35, .7), c, dark); c = m.mix(m.mul(m.step(m.s2, .72, .95), .55), c, "B98B63")
    c = m.mix(.5, c, m.ramp(fine, (.3, "8E8272"), (.55, "D9CFBD"), (.75, "FFFFFF")), "MULTIPLY"); c = m.mix(m.mul(m.math("SUBTRACT", 1., m.mul(pits, holes)), .6), c, "6A553C")
    c = m.mix(m.mul(m.step(edge, .7, .4), .3), c, "E6D8BC"); c = m.mix(m.mul(m.step(joint, .75, .25), .8), c, "3E2F20")
    lichen = m.mul(m.step(m.noise(6, 6, .7, .4, at=m.pos), .60, .66), m.step(m.noise(45, 4), .42, .55)); c = m.mix(m.mul(lichen, .6 * moss), c, "B9B08A")
    rust_l = m.mul(m.step(m.noise(5, 6, .7, .8, at=m.vec("ADD", m.pos, (7, 3, 1))), .66, .70), m.step(m.noise(60, 3), .45, .6)); c = m.mix(m.mul(rust_l, .6 * moss), c, "B9822F")
    damp = m.mul(m.step(m.z, .55, .02), m.step(m.noise(7, 6, .65, at=m.pos), .42, .62)); green = m.mul(m.mul(m.add(damp, m.mul(m.step(joint, .7, .3), .5)), m.step(m.noise(3, 4, at=m.pos), .45, .6)), .85 * moss)
    c = m.mix(green, c, m.ramp(m.noise(70, 3), (.3, "2C3414"), (.7, "66752C")))
    rough = m.add(.74, m.mul(fine, .22))
    if stain: c, rough = stain(m, c, rough)
    if polish: rough = m.math("SUBTRACT", rough, m.mul(polish, m.step(m.noise(4, 4, at=m.pos), .35, .65)))
    h = m.add(m.add(m.mul(broad, .012), m.mul(fine, .009)), m.add(m.mul(m.mul(pits, holes), .006), m.add(m.mul(tool, .003), m.add(m.mul(grit, .0012), m.mul(green, .006)))))
    m.done(c, rough, h); return m

def wood(name, light, mid, dark, grey=.4, wet=0, crack=1.0):
    """Old beams: rings, fibres, drying cracks, knots, sun bleached on top."""
    m = Mat(name); knot = m.cells(2.6, stretch=(1, 3.2, 3.2), wobble=.12); near = m.step(knot, .34, .05)
    way = m.vec("ADD", m.own, m.vec("SCALE", m.vec("MULTIPLY", (0, 1, .7), m.vec("SCALE", (1, 1, 1), scale=near)), scale=.05))
    ring = m.noise(15, 4, .55, .9, at=way, stretch=(.10, 1, 1)); fibre = m.noise(95, 5, .6, .3, at=way, stretch=(.035, 1, 1)); broad = m.noise(2.2, 4)
    split = m.step(m.math("ABSOLUTE", m.math("SUBTRACT", m.noise(10, 3, .5, .5, at=way, stretch=(.07, 1, 1)), .5)), .012, .001); split = m.mul(split, m.mul(m.step(m.noise(4, 3), .48, .6), crack))
    c = m.mix(m.s1, light, mid); c = m.mix(m.step(ring, .38, .66), c, dark); c = m.mix(m.mul(m.step(fibre, .35, .7), .5), c, dark); c = m.mix(m.mul(near, .8), c, "2A170B")
    sun = m.mul(m.step(m.up, .1, .9), m.step(broad, .3, .7)); c = m.mix(m.mul(m.add(m.mul(sun, .6), .25), grey), c, m.ramp(fibre, (.3, "6D655A"), (.7, "B1A794")))
    c = m.mix(m.mul(m.step(m.corner(.09), .75, .2), .75), c, "1E130A"); c = m.mix(split, c, "120A05"); c = m.mix(m.mul(m.step(m.corner(.03, True), .8, .45), .35), c, light)
    h = m.add(m.add(m.mul(ring, .006), m.mul(fibre, .0035)), m.add(m.mul(split, -.012), m.mul(near, -.004)))
    m.done(c, m.math("SUBTRACT", m.add(.62, m.mul(fibre, .25)), wet), h); return m

def clay(name, light, mid, dark, rings=0, moss=0., stain=None):
    """Fired clay with finger lines, lime stains and soot."""
    m = Mat(name); broad = m.noise(5, 6, .6, .5); fine = m.noise(40, 6, .6); grit = m.cells(120)
    c = m.mix(m.s1, light, mid); c = m.mix(m.step(broad, .4, .72), c, dark); c = m.mix(.4, c, m.ramp(fine, (.3, "9A8A80"), (.7, "FFFFFF")), "MULTIPLY")
    lime = m.mul(m.step(m.noise(4, 7, .7, .7, at=m.pos), .56, .68), .5); c = m.mix(lime, c, "D8C2A6"); c = m.mix(m.mul(m.step(m.corner(.08), .7, .2), .8), c, "2E1A10")
    c = m.mix(m.mul(m.step(m.corner(.025, True), .8, .45), .4), c, "E0A27A"); rough = m.add(.7, m.mul(fine, .2))
    if moss: g = m.mul(m.mul(m.step(m.noise(5, 6, .7, at=m.pos), .5, .64), m.step(m.up, .1, .7)), moss); c = m.mix(g, c, m.ramp(m.noise(80, 3), (.3, "3A3D1C"), (.7, "7D7A3C")))
    if stain: c, rough = stain(m, c, rough)
    h = m.add(m.mul(broad, .006), m.add(m.mul(fine, .003), m.mul(m.step(grit, .1, .3), .0012)))
    if rings: h = m.add(h, m.mul(m.math("SINE", m.add(m.mul(m.a, rings), m.mul(broad, 5))), .0005))
    m.done(c, rough, h); return m

def iron(name, rust=.5):
    m = Mat(name); broad = m.noise(7, 6, .65, .5); fine = m.noise(60, 5); dents = m.cells(26, wobble=.03); k = m.mul(m.step(m.add(broad, m.mul(m.step(m.corner(.05), .8, .3), .25)), .62 - rust * .25, .74 - rust * .2), 1.)
    c = m.mix(k, m.ramp(fine, (.3, "2B2A2B"), (.7, "5A5654")), m.ramp(m.noise(35, 5), (.3, "3E1D0E"), (.55, "7A3A18"), (.75, "A85F2A"))); c = m.mix(m.mul(m.step(m.corner(.02, True), .8, .4), .5), c, "9A948C")
    m.done(c, m.add(m.mul(k, .42), m.add(.36, m.mul(fine, .16))), m.add(m.mul(dents, .0025), m.add(m.mul(k, .0015), m.mul(fine, .0012))), metal=m.math("SUBTRACT", 1., m.mul(k, .85))); return m

def earth(name, light, dark):
    m = Mat(name); broad = m.noise(2.5, 7, .6, at=m.pos); fine = m.noise(28, 8, .7, at=m.pos); pebble = m.step(m.cells(24, at=m.pos, wobble=.02), .30, .12); few = m.step(m.noise(9, 3, at=m.pos), .5, .62)
    c = m.mix(m.step(broad, .35, .65), light, dark); c = m.mix(.6, c, m.ramp(fine, (.3, "6E6258"), (.7, "FFFFFF")), "MULTIPLY"); c = m.mix(m.mul(m.mul(pebble, few), .7), c, "A89878")
    g = m.mul(m.step(m.noise(4, 6, .7, at=m.pos), .54, .64), .7); c = m.mix(g, c, m.ramp(m.noise(90, 3, at=m.pos), (.3, "36401A"), (.7, "6F7C34")))
    m.done(c, .92, m.add(m.mul(broad, .02), m.add(m.mul(fine, .012), m.add(m.mul(m.mul(pebble, few), .012), m.mul(g, .008))))); return m

def weave(name, light, dark, turns=95, oily=.5):
    """Round mats of twisted grass, soaked with oil."""
    m = Mat(name); rad = m.math("SQRT", m.add(m.mul(m.b, m.b), m.mul(m.c, m.c))); ang = m.math("ARCTAN2", m.c, m.b); lay = m.mul(m.add(rad, m.a), turns * 3.3)
    coil = m.math("ABSOLUTE", m.math("SINE", lay)); twist = m.math("SINE", m.add(m.mul(ang, 70), m.mul(lay, 2))); strand = m.noise(170, 4, .6); broad = m.noise(6, 5)
    c = m.mix(m.step(broad, .35, .7), light, dark); c = m.mix(m.mul(m.step(coil, .5, .05), .8), c, "20130A"); c = m.mix(m.mul(m.step(twist, .2, -.9), .45), c, dark); c = m.mix(.4, c, m.ramp(strand, (.3, "8A7A66"), (.7, "FFFFFF")), "MULTIPLY")
    c = m.mix(m.mul(m.step(m.corner(.06), .8, .3), .8), c, "150C06"); soak = m.mul(m.step(m.noise(5, 4, at=m.pos), .4, .6), oily); c = m.mix(m.mul(soak, .6), c, "3A2410")
    m.done(c, m.math("SUBTRACT", .85, m.mul(soak, .5)), m.add(m.mul(coil, .007), m.add(m.mul(twist, .0025), m.mul(strand, .002)))); return m

# ---------- baking ----------
def gpu():
    p = bpy.context.preferences.addons["cycles"].preferences
    for kind in ("OPTIX", "CUDA"):
        try: p.compute_device_type = kind; p.get_devices()
        except Exception: continue
        if any(d.type == kind for d in p.devices):
            for d in p.devices: d.use = d.type == kind
            bpy.context.scene.cycles.device = "GPU"; return kind
    return "CPU"

def pack(objects, margin=.0011, shape="AABB"):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]; bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method="FRACTION", margin=margin, shape_method=shape); bpy.ops.object.mode_set(mode="OBJECT")

def bake(objects, name, size, folder, ao=.9, ground=True, alone=False, after=None):
    """objects share one set of pictures. alone: the others are out of the way while one is baked. after(pictures) may paint over them before they are saved."""
    import numpy as np
    s = bpy.context.scene; s.render.engine = "CYCLES"; print("BAKE on", gpu(), flush=True); s.render.bake.margin = 6; s.render.bake.use_clear = False
    floor = None
    if ground: bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, 0)); floor = bpy.context.object
    if not s.world: s.world = bpy.data.worlds.new("w")
    s.world.light_settings.distance = ao
    os.makedirs(folder, exist_ok=True); used = {m.name for o in objects for m in o.data.materials}; mats = [m for m in ALL if m.m.name in used]; pics = {}
    def run(pic, kind, samples, raw):
        img = bpy.data.images.new(pic, size, size, float_buffer=False, is_data=raw); img.generated_color = (.5, .5, 1, 1) if pic == "normal" else (.3, .25, .2, 1)
        nodes = []
        for m in mats:
            n = m.node("ShaderNodeTexImage"); n.image = img; m.t.nodes.active = n; nodes.append((m, n))
            for q in m.t.nodes: q.select = q == n
        s.cycles.samples = samples; s.cycles.use_denoising = False
        for o in objects:
            if alone:
                for q in objects: q.hide_render = q != o
            bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type=kind)
        for m, n in nodes: m.t.nodes.remove(n)
        px = np.empty(size * size * 4, dtype=np.float32); img.pixels.foreach_get(px); pics[pic] = px.reshape(size, size, 4); bpy.data.images.remove(img); print("BAKED", name, pic, flush=True)
    for m in mats: m.show("color")
    run("color", "EMIT", 16, False)
    for m in mats: m.show("mask")
    run("mask", "EMIT", 8, True)
    for m in mats: m.show(None)
    run("normal", "NORMAL", 16, True); run("ao", "AO", 48, True)
    pics["mask"][..., 0] = pics.pop("ao")[..., 0]
    if floor: bpy.data.objects.remove(floor)
    if after: after(pics)
    s.render.image_settings.file_format = "JPEG"; s.render.image_settings.quality = 93
    for pic, px in pics.items():
        img = bpy.data.images.new("save_" + pic, size, size, is_data=pic != "color"); img.pixels.foreach_set(px.ravel()); img.filepath_raw = os.path.join(folder, f"{name}_{pic}.jpg"); img.file_format = "JPEG"; img.save(quality=93)

def export(o, folder, tint=None):
    """tint(vertex) = extra colour the game multiplies in."""
    me = o.data; col = me.color_attributes.new("Color", "BYTE_COLOR", "CORNER")
    for l in me.loops: col.data[l.index].color_srgb = (*(tint(me.vertices[l.vertex_index]) if tint else (1, 1, 1)), 1)
    me.color_attributes.active_color = col
    mats = list(me.materials); index = [p.material_index for p in me.polygons]; me.materials.clear()
    for a in ("loc", "seed", "tint"):
        if a in me.attributes and folder: pass
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(folder, o.name + ".fbx"), use_selection=True, object_types={"MESH"}, bake_space_transform=True, axis_forward="-Z", axis_up="Y",
                             apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", add_leaf_bones=False, colors_type="SRGB")
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set("material_index", index)
    print("EXPORTED", o.name, sum(len(p.vertices) - 2 for p in me.polygons), "triangles", flush=True)

def photo(path, eye, target, lens=40, size=(1280, 720), samples=64, sun=(48, 215), f=4.0, exposure=.75):
    """A finished picture with real light, to judge the piece before it goes into the game."""
    s = bpy.context.scene; s.render.engine = "CYCLES"; gpu(); w = s.world or bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; t = w.node_tree; t.nodes.clear()
    bg = t.nodes.new("ShaderNodeBackground"); out = t.nodes.new("ShaderNodeOutputWorld"); t.links.new(bg.outputs[0], out.inputs[0]); bg.inputs[0].default_value = (.42, .58, .85, 1); bg.inputs[1].default_value = .55
    bpy.ops.object.light_add(type="SUN"); l = bpy.context.object; l.data.energy = 4.6; l.data.angle = .012; l.data.color = (1, .82, .6); l.rotation_euler = (math.radians(90 - sun[0]), 0, math.radians(sun[1]))
    bpy.ops.object.camera_add(location=eye); c = bpy.context.object; c.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler(); c.data.lens = lens; c.data.dof.use_dof = True; c.data.dof.focus_distance = (Vector(target) - Vector(eye)).length; c.data.dof.aperture_fstop = f / 4
    s.camera = c; s.render.resolution_x, s.render.resolution_y = size; s.cycles.samples = samples; s.cycles.use_denoising = True; s.view_settings.view_transform = "AgX"; s.view_settings.look = "AgX - Medium High Contrast"; s.view_settings.exposure = exposure
    s.render.image_settings.file_format = "PNG" if path.endswith("png") else "JPEG"; s.render.filepath = path; bpy.ops.render.render(write_still=True); bpy.data.objects.remove(l); bpy.data.objects.remove(c)
