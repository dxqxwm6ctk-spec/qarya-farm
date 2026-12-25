"""Grandpa's house, realistic: walls of cut stone with real openings, a door that opens, and a furnished room.
Run: blender -b --factory-startup -P Art/build_real_house.py -- <repo folder> [photo] [bake]
It looks to -Y, the middle of the door is at x = 0, the floor inside at FLOOR. Pieces:
  house_base  floor, steps, walls that always stay      house_front, house_roof  go away when we look inside
  house_paint shutters of the front, house_paint2 the others, house_leaf the door (its hinge at the origin): coloured by the game
  house_room  what stands inside      house_up2..4, house_worn, house_green  what is added (leaves are cards, Art/leaves.py)"""
import bpy, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import real
from real import Piece, U, R, stone, wood, clay, iron, earth, weave, Mat, fbm
from mathutils import Vector, Matrix, noise
TAU = math.tau
ROOT = sys.argv[sys.argv.index("--") + 1]; DO = sys.argv[sys.argv.index("--") + 2:] or ["photo", "bake"]
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
X, Y0, Y1, TOP, FLOOR, THICK = 1.85, -1.45, 1.65, 2.55, .16, .30      # outside of the walls, their height, the floor, how thick they are
CUT = .80                                                              # below this the front stays

# ---------- what it is made of ----------
stone("wall", "E6D8BA", "D0BC96", "AF9872"); stone("quoin", "ECDFC4", "D8C5A0", "B8A07A"); stone("trim", "E6DAC0", "D2BF9B", "B09A74", moss=.5); stone("paving", "CDBB97", "AE9870", "8B7450", moss=.6, polish=.28); stone("tiles", "C9B48F", "A8855F", "8A6A4A", moss=0, polish=.3)
wood("beam", "7A5230", "5B3A20", "2C1809", grey=.35); wood("plank", "8B6239", "6C4826", "38200F", grey=.45); wood("olivewood", "A87440", "7F5228", "3A200E", grey=.05, wet=.12, crack=.6)
clay("jar", "C98154", "B0683E", "80452A", rings=210); iron("iron", .35); earth("earth", "A08763", "7A5F40"); weave("mat", "C2A263", "8A6A38", oily=0); weave("rope", "C2A66E", "7E6238", turns=60, oily=.1)

def plaster(name, light, dark, dirt=.6, foot=None):
    """Lime wash over clay, many coats, by hand."""
    m = Mat(name); broad = m.noise(2.2, 6, .6, .4, at=m.pos); fine = m.noise(24, 7, .6, at=m.pos); hand = m.noise(7, 3, .5, .8, at=m.pos, stretch=(1, 1, .5)); joint = m.corner(.14)
    c = m.mix(m.step(broad, .35, .7), light, dark); c = m.mix(.35, c, m.ramp(fine, (.3, "B8AC9A"), (.7, "FFFFFF")), "MULTIPLY"); crack = m.mul(m.step(m.cells(2.2, "DISTANCE_TO_EDGE", at=m.pos, wobble=.25), .012, .002), m.step(m.noise(2, 3, at=m.pos), .5, .6))
    gone = m.step(m.noise(3.1, 7, .68, .3, at=m.vec("ADD", m.pos, (3, 1, 4))), .67, .70); c = m.mix(m.mul(gone, .75), c, "B39A74"); c = m.mix(m.mul(crack, .6), c, "7A6A54"); c = m.mix(m.mul(m.step(joint, .7, .2), dirt), c, "6E5A42")
    if foot: c = m.mix(m.mul(m.step(m.math("ADD", m.z, m.mul(hand, .05)), 1.03, 1.00), .85), c, m.mix(m.step(fine, .3, .7), foot, "C9D2CC"))
    m.done(c, m.add(.8, m.mul(fine, .12)), m.add(m.add(m.mul(broad, .012), m.mul(hand, .010)), m.add(m.mul(fine, .003), m.add(m.mul(crack, -.003), m.mul(gone, -.004))))); return m
plaster("lime", "F1EADB", "DFD3BC"); plaster("inside", "F3ECDD", "E6DAC4", foot="7FA3A8"); plaster("roofing", "DCCFB4", "BBA986", dirt=.8)
def paint():
    """Old oil paint, almost white here, as the game gives it its colour. Where it has gone the wood is brown."""
    m = Mat("paint"); fibre = m.noise(90, 5, .6, .3, stretch=(.03, 1, 1)); broad = m.noise(3, 5); flake = m.mul(m.step(m.noise(9, 7, .7, .4, stretch=(.35, 1, 1)), .60, .63), m.step(m.noise(3, 3), .42, .6)); edge = m.mul(m.step(m.corner(.02, True), .60, .30), m.step(m.noise(26, 4), .52, .64)); gone = m.math("MAXIMUM", flake, edge)
    c = m.mix(m.step(broad, .3, .7), "F2F2F2", "CFCFCF"); c = m.mix(m.mul(m.step(fibre, .5, .75), .4), c, "A5A5A5"); c = m.mix(m.mul(m.step(m.corner(.05), .75, .2), .7), c, "4A4A4A"); c = m.mix(gone, c, m.ramp(fibre, (.3, "5C3A1E"), (.7, "9A6A3C")))
    m.done(c, m.add(m.mul(gone, .3), .46), m.add(m.mul(fibre, .0025), m.mul(gone, -.0015)))
def bands(name, stops, turns, knots=300, rough=.9):
    """Thick wool woven in stripes along its grain; between them rows of small diamonds."""
    m = Mat(name); f = m.math("FRACT", m.add(m.mul(m.a, turns), m.mul(m.s3, 5))); n = m.node("ShaderNodeValToRGB"); n.color_ramp.interpolation = "CONSTANT"; m.put(n.inputs[0], f); e = n.color_ramp.elements
    while len(e) < len(stops): e.new(.5)
    for q, (p, c) in zip(e, stops): q.position = p; m.put_color(q, c)
    c = n.outputs[0]; tri = m.math("ABSOLUTE", m.math("SUBTRACT", m.math("FRACT", m.mul(m.b, 11)), .5)); mid = m.math("ABSOLUTE", m.math("SUBTRACT", f, .5)); dia = m.step(m.add(m.mul(tri, .17), mid), .078, .070); c = c if name == "linen" else m.mix(dia, c, "EADBB8"); c = c if name == "linen" else m.mix(m.step(m.add(m.mul(tri, .17), mid), .044, .038), c, "2A1A1A")
    warp, weft = m.math("SINE", m.mul(m.a, knots * 2)), m.math("SINE", m.mul(m.b, knots * 1.3)); w = m.math("MAXIMUM", warp, weft); fuzz = m.noise(150, 4, .7); c = m.mix(.5, c, m.ramp(fuzz, (.3, "8E8680"), (.7, "FFFFFF")), "MULTIPLY"); c = m.mix(m.mul(m.step(w, .2, -.6), .4), c, "1C1210"); c = m.mix(m.mul(m.step(m.corner(.06), .75, .2), .7), c, "20120E"); c = m.mix(m.mul(m.step(m.noise(3, 4), .5, .8), .25), c, "B59C7C")
    m.done(c, rough, m.add(m.mul(w, .0016), m.mul(fuzz, .002)))
paint(); RED, NAVY, CREAM, OCHRE, BLACK, GREEN = "8E1F22", "22304F", "E4D6B6", "C28A2C", "1D1616", "3E5A38"
bands("rug", ((0, RED), (.12, BLACK), (.16, CREAM), (.20, NAVY), (.30, OCHRE), (.34, RED), (.66, OCHRE), (.70, NAVY), (.80, CREAM), (.84, BLACK), (.88, RED)), 2.1)
bands("sadu", ((0, BLACK), (.10, CREAM), (.14, RED), (.38, BLACK), (.62, RED), (.86, CREAM), (.90, BLACK)), 3.1)
bands("quilt", ((0, "A8383A"), (.3, "E3D2B2"), (.36, "3F6B72"), (.42, "A8383A"), (.7, "D9B45A"), (.76, "3F6B72")), 2.7)
bands("linen", ((0, "E9E0CC"), (.38, "E9E0CC"), (.62, "DCD0B6")), 2.0)
def brass():
    m = Mat("brass"); broad = m.noise(8, 6, .6, .5); fine = m.noise(70, 5); d = m.cells(60, wobble=.03); c = m.mix(m.step(broad, .35, .7), "D9A648", "9A6B28"); c = m.mix(m.mul(m.step(m.corner(.04), .8, .3), .8), c, "33200E"); m.done(c, m.add(.26, m.mul(fine, .22)), m.add(m.mul(d, .0016), m.mul(fine, .0006)), metal=.95)
def coal():
    m = Mat("coal"); f = m.noise(30, 6, .7); m.done(m.ramp(f, (.3, "120E0C"), (.55, "3A332E"), (.72, "A79D92")), .9, m.mul(f, .012))
def glaze():
    """Plates of Hebron: white, blue brush strokes."""
    m = Mat("glaze"); rad = m.math("SQRT", m.add(m.mul(m.b, m.b), m.mul(m.c, m.c))); ang = m.math("ARCTAN2", m.c, m.b); p = m.math("SINE", m.mul(ang, 8)); k = m.step(m.add(m.math("ABSOLUTE", m.math("SUBTRACT", rad, m.add(.085, m.mul(p, .02)))), 0), .012, .007); c = m.mix(k, "EFEBE0", "1F4C8C"); c = m.mix(m.step(m.math("ABSOLUTE", m.math("SUBTRACT", rad, .125)), .007, .004), c, "1F4C8C"); c = m.mix(m.step(m.math("ABSOLUTE", m.math("SUBTRACT", rad, .035)), .012, .008), c, "2E8A86"); m.done(c, .2, m.mul(m.noise(20, 3), .002))
brass(); coal(); glaze()

# ---------- walls: u runs along, d outwards from the face, z up ----------
WALLS = {"front": (lambda u, d, z: Vector((u, Y0 - d, z)), X), "back": (lambda u, d, z: Vector((u, Y1 + d, z)), X), "left": (lambda u, d, z: Vector((-X - d, (Y0 + Y1) / 2 + u, z)), (Y1 - Y0) / 2), "right": (lambda u, d, z: Vector((X + d, (Y0 + Y1) / 2 + u, z)), (Y1 - Y0) / 2)}
DOOR = (0, .47, 0, 1.66)                            # middle, half width, from, where the arch begins
WIN = [("front", (-1.17, .27, 1.02, 1.62)), ("front", (1.17, .27, 1.02, 1.62)), ("left", (.35, .29, 1.02, 1.62)), ("right", (-.10, .29, 1.02, 1.62))]
def slab(p, mat, a, b, z0, z1, d0, d1, at, sides="i"):
    """A flat piece of wall without soft corners. sides: i = inside, t = top, e = ends."""
    m, seed = p._begin(mat, lambda v: at(v.x, v.y, v.z)); n = max(1, round((b - a) / .5)); us = [a + (b - a) * i / n for i in range(n + 1)]
    def quad(q): ids = [p._vert(at(*c), c, seed) for c in q]; e = [(Vector(q[1]) - Vector(q[0])).length, (Vector(q[3]) - Vector(q[0])).length]; p._face(ids, [(0, 0), (e[0], 0), (e[0], e[1]), (0, e[1])], m)
    for u, v in zip(us, us[1:]):
        if "i" in sides: quad([(v, d0, z0), (u, d0, z0), (u, d0, z1), (v, d0, z1)][::-1])
        if "t" in sides: quad([(u, d0, z1), (u, d1, z1), (v, d1, z1), (v, d0, z1)][::-1])
    if "e" in sides: quad([(a, d1, z0), (a, d0, z0), (a, d0, z1), (a, d1, z1)]); quad([(b, d0, z0), (b, d1, z0), (b, d1, z1), (b, d0, z1)])
HOLES = {w: [q for k, q in WIN if k == w] + ([DOOR] if w == "front" else []) for w in WALLS}
def free(wall, z, end, room=0.):
    """The pieces of a row that no opening takes."""
    L = WALLS[wall][1]; out = [(-L + end, L - end)]
    for c, h, lo, hi in HOLES[wall]:
        if z < lo - .02: continue
        r = h + room; q = r if z <= hi else math.sqrt(max(r * r - (z - hi) ** 2, 0))
        if q <= 0: continue
        out = [s for a, b in out for s in ((a, min(b, c - q)), (max(a, c + q), b)) if s[1] - s[0] > .03]
    return out
def outer(p, a, b, z0, z1, at):
    """Mortar behind the stones."""
    m, seed = p._begin("earth", lambda v: at(v.x, v.y, v.z)); ids = [p._vert(at(*c), c, seed) for c in ((b, -.05, z0), (a, -.05, z0), (a, -.05, z1), (b, -.05, z1))]; p._face(ids, [(0, 0), (b - a, 0), (b - a, z1 - z0), (0, z1 - z0)], m)
def rows():
    z, out = .10, []
    while z < TOP - .10: h = U(.225, .275); h = TOP - z if TOP - z - h < .14 else h; out.append((z, h)); z += h
    return out
ROWS = rows()
def walls(low, high):
    """low takes what stays, high what goes: front and left above CUT."""
    for k, (z, h) in enumerate(ROWS):
        mid = z + h / 2
        for w, (at, L) in WALLS.items():
            p = high if w in ("front", "left") and z > CUT - .12 else low; q = (.42 if (k + (w in ("front", "back"))) % 2 else .25)
            for a, b in free(w, mid, q, .16 if mid > .9 or w == "front" else 0):
                x = a
                while x < b - .02:
                    l = U(.27, .56); l = b - x if b - x - l < .20 else l
                    p.block("wall", (l - U(.008, .018), .20 + U(-.02, .018), h - U(.008, .016)), r=.026, rough=.014, chip=.028, cell=.22, skip="-y", xf=lambda v, c=x + l / 2, at=at, m=mid: at(c + v.x, v.y - .10, m + v.z)); x += l
            for a, b in free(w, mid, .06, .06): slab(p, "earth", a, b, z, z + h, -.20, -.05, at, "te");
            for a, b in free(w, mid, .06, .06): outer(p, a, b, z, z + h, at)
            n = max(1, round(h / .13))
            for i in range(n):
                zz = z + h * (i + .5) / n
                for a, b in free(w, zz, .28, .05): slab(p, "inside", a, b, z + h * i / n, z + h * (i + 1) / n, -.30, -.20, at, "ite" if i == n - 1 else "ie")
        for sx in (-1, 1):     # corner stones, long and short by turns
            for sy, y in ((-1, Y0), (1, Y1)):
                a, b = (.42, .25) if k % 2 else (.25, .42)
                p = high if sy < 0 and sx < 0 and z > CUT - .12 else low
                a, b = (b, a) if False else (a, b); wx, wy = (.42, .25) if (k + 1) % 2 else (.25, .42); p.block("quoin", (wx + .02, wy + .02, h - .010), (sx * (X + .015 - wx / 2), y - sy * (wy / 2 - .015), mid), U(-.008, .008), r=.03, rough=.014, chip=.036, cell=.17)
def arch(p, w, hole, n, ring=.17, deep=THICK + .06, mat="trim", out=.03):
    """Frame of an opening: stones at the sides, a ring of wedges above, a sill or a threshold below."""
    at = WALLS[w][0]; c, h, lo, hi = hole; mid = out - deep / 2
    z, k = lo, 0; m = max(2, round((hi - lo) / .27)); s = (hi - lo) / m
    for i in range(m):
        for sd in (-1, 1): wide = ring + (.05 if (i + (sd > 0)) % 2 else -.02); p.block(mat, (wide, deep, s - .008), r=.018, rough=.008, chip=.02, cell=.2, xf=lambda v, sd=sd, zz=lo + s * (i + .5), wide=wide: at(c + sd * (h + wide / 2) + v.x, v.y + mid, zz + v.z))
    for i in range(n):
        a = math.pi * (i + .5) / n; span = math.pi / n; r0, r1 = h, h + ring + (.045 if i == n // 2 else 0)
        def xf(v, a=a, r=(r0 + r1) / 2): t = a + v.x / (h + ring / 2) ; q = r + v.z; return at(c - q * math.cos(t), v.y + mid + (.02 if i == n // 2 else 0), hi + q * math.sin(t))
        p.block(mat, (span * (h + ring / 2) - .008, deep, r1 - r0), r=.016, rough=.008, chip=.018, cell=.16, xf=xf)
    if lo > .3: p.block(mat, (2 * h + 2 * ring + .10, deep + .09, .085), r=.02, rough=.008, chip=.02, cell=.25, xf=lambda v: at(c + v.x, v.y + mid + .045, lo - .043 + v.z))

def floor(p):
    x = -X + .26; k = 0
    while x < X - .28:
        y = Y0 + .26 + (0 if k % 2 else -.18)
        while y < Y1 - .28: p.block("tiles", (.395, .395, .07), (min(x + .2, X - .3), max(Y0 + .3, min(y + .2, Y1 - .3)), FLOOR - .035 + U(-.003, .003)), U(-.008, .008), r=.010, rough=.004, chip=.012, skip="-z", cell=.2); y += .402
        x += .402; k += 1
    p.block("earth", (2 * X - .2, Y1 - Y0 - .2, .12), (0, (Y0 + Y1) / 2, .05), cell=.8, rough=0, chip=0)
    p.block("trim", (.96, .40, .09), (0, Y0 + .13, FLOOR - .040), r=.02, chip=.02, cell=.2)
    for i in range(3): p.block("paving", (.50, .40, .16), (-.50 + i * .50, Y0 - .24, .05), U(-.01, .01), r=.03, rough=.012, chip=.03, skip="-z", cell=.16)
    for i in range(4): p.block("paving", (.48, .36, .10), (-.74 + i * .49, Y0 - .62, .015), U(-.03, .03), r=.03, rough=.012, chip=.035, skip="-z", cell=.16)
    for sx, sy, n, l in ((0, -1, 8, X), (0, 1, 8, X), (-1, 0, 7, 1.55), (1, 0, 7, 1.55)):   # a foot of heavier stones
        for i in range(n):
            t = -l + (i + .5) * 2 * l / n
            if sy < 0 and abs(t) < .75: continue
            s = (2 * l / n - .015, .16, .26); at = (t, Y0 - .03, .06) if sy < 0 else (t, Y1 + .03, .06) if sy > 0 else (sx * (X + .03), .1 + t, .06); p.block("wall", s if sy else (s[1], s[0], s[2]), at, U(-.012, .012), r=.035, rough=.018, chip=.035, cell=.18)

def roof(p):
    z = TOP; p.block("roofing", (2 * X - .1, Y1 - Y0 - .1, .12), (0, (Y0 + Y1) / 2, z + .03), cell=.35, r=.01, rough=.012, chip=0)
    def band(mat, z, h, deep, out, low, high):
        for w, (at, L) in WALLS.items():
            side = w in ("left", "right"); x = -L - out + (deep if side else 0); b = -x
            while x < b - .02: l = U(low, high); l = b - x if b - x - l < low * .7 else l; p.block(mat, (l - .01, deep, h - .008), r=.02, rough=.010, chip=.024, cell=.2, xf=lambda v, c=x + l / 2, at=at: at(c + v.x, v.y + out - deep / 2, z + h / 2 + v.z)); x += l
    band("trim", z, .10, .34, .075, .45, .7); band("wall", z + .10, .20, .20, .0, .3, .55); band("quoin", z + .30, .06, .26, .03, .4, .65)
    for i in range(8): x = -1.6 + i * 3.2 / 7; p.lathe("beam", [(0, 0), (.045, 0), (.052, .015), (.05, .24), (0, .24)], 9, xf=lambda q, x=x: Vector((x + q.x, Y0 - .20 + q.z, z - .075 + q.y)), rough=.006)
    c = Vector((-.52, .12, z + .09)); r, h = 1.02, .80
    p.lathe("trim", [(r + .10, 0), (r + .10, .15), (r + .02, .19), (r - .06, .20)], 40, tuple(c), rough=.006)
    prof = [(r * math.cos(a), .19 + h * math.sin(a)) for a in (math.pi / 2 * i / 11 for i in range(12))]; prof[-1] = (0, .19 + h); p.lathe("lime", prof, 40, tuple(c), rough=.014, freq=2.2)
    p.lathe("brass", [(.05, 0), (.03, .05), (.022, .09), (.055, .14), (.06, .18), (.03, .23), (.012, .26), (.008, .40), (0, .41)], 14, (c.x, c.y, c.z + .17 + h))
    for x in (-1.5, 1.5): p.sweep("trim", [(-.07, 0), (.07, 0), (.07, .10), (.04, .10), (.03, .03), (-.03, .03), (-.04, .10), (-.07, .10)], .34, 3, lambda q, x=x: Vector((x + q.x, Y0 - .16 + q.y, z + .09 + q.z)))

# ---------- door and shutters ----------
def leaf(p):
    """The door, closed; hinge at the origin, it reaches to +x. 0 is the threshold."""
    w, hi, r = .93, DOOR[3] - FLOOR, .465; top = lambda x: hi + math.sqrt(max(r * r - (x - w / 2) ** 2, 0)) - .005
    for i in range(6):
        a = i * w / 6; b = a + w / 6 - .005
        def xf(v, a=a, b=b): x = (a + b) / 2 + v.x; t = v.z + .5; return Vector((x, v.y, .012 + (top(x) - .012) * t))
        p.block("paint", (b - a, .045, 1), r=.006, rough=.002, chip=.004, cell=.12, xf=xf, grain=2)
    for z in (.22, .82, 1.42): p.block("paint", (w - .03, .03, .11), (w / 2, .036, z), r=.008, rough=.002, chip=.005, cell=.2, grain=0)
    p.block("paint", (1.25, .028, .10), r=.008, rough=.002, chip=.004, cell=.2, grain=0, xf=lambda v: Vector((w / 2 + v.x * .56 - v.z * .8, .037 + v.y, .82 + v.x * .83 * .62 + v.z * .5)))
    for z in (.30, 1.36):       # straps with big nails
        p.block("iron", (.80, .012, .055), (.42, -.028, z), r=.004, rough=.002, chip=.004, cell=.2, grain=0)
        for i in range(6): p.lathe("iron", [(.017, 0), (.015, .008), (.008, .014), (0, .016)], 9, xf=lambda q, x=.08 + i * .14, z=z: Vector((x + q.x, -.034 - q.z, z + q.y)))
    p.tube("iron", [(.80 + .052 * math.cos(a), -.052 - .006 * math.sin(a * 2), .86 + .052 * math.sin(a)) for a in (TAU * i / 18 for i in range(19))], .008, 7); p.lathe("iron", [(.034, 0), (.03, .012), (.013, .026), (0, .03)], 12, xf=lambda q: Vector((.80 + q.x, -.022 - q.z, .915 + q.y))); p.block("iron", (.06, .01, .12), (.80, -.027, .73), r=.004, rough=.001, chip=0)
def shutters(p, w, hole, open_=2.45):
    """Window frame with bars, and two leaves folded back."""
    at = WALLS[w][0]; c, h, lo, hi = hole; d = -.10
    for s in (-1, 1): p.block("paint", (.05, .05, hi - lo), r=.006, rough=.002, chip=.004, cell=.3, grain=2, xf=lambda v, s=s: at(c + s * (h - .025) + v.x, d + v.y, (lo + hi) / 2 + v.z))
    for z in (lo + .025, hi): p.block("paint", (2 * h, .05, .05), r=.006, rough=.002, chip=.004, cell=.3, grain=0, xf=lambda v, z=z: at(c + v.x, d + v.y, z + v.z))
    p.block("paint", (.035, .04, hi - lo + h - .02), r=.005, rough=.002, chip=.003, cell=.3, grain=2, xf=lambda v: at(c + v.x, d + v.y, (lo + hi + h) / 2 + v.z)); p.block("paint", (2 * h, .035, .03), r=.005, rough=.002, chip=.003, cell=.3, grain=0, xf=lambda v: at(c + v.x, d + v.y, (lo + hi) / 2 + v.z))
    p.sweep("paint", [(-.025, -.02), (.025, -.02), (.025, .02), (-.025, .02)], math.pi, 10, lambda q: at(c + (h - .02 + q.x) * math.sin(q.y), d + q.z, hi + (h - .02 + q.x) * math.cos(q.y)))
    H = hi - lo + h * .55
    for s in (-1, 1):
        t = open_ + U(-.12, .12); L = h - .01; off = (h + .02)
        def place(x, y, z, s=s, t=t): return at(c + s * (off - x * math.cos(t) - y * math.sin(t) * 0), .035 + x * math.sin(t) + y, lo + .01 + z)
        top = lambda x: H - .13 * (x / L)
        for x in (.022, L - .022): p.block("paint", (.044, .028, 1), r=.005, rough=.002, chip=.004, cell=.3, grain=2, xf=lambda v, x=x: place(x + v.x, v.y, (v.z + .5) * top(L - x if False else x)))
        for z in (.025, H * .5, H - .15): p.block("paint", (L - .07, .026, .05), r=.005, rough=.002, chip=.004, cell=.3, grain=0, xf=lambda v, z=z: place(L / 2 + v.x, v.y, z + v.z))
        for i in range(12):
            z = .075 + i * (H - .25) / 12 + (.02 if i > 5 else 0); p.block("paint", (L - .08, .006, .048), r=.002, rough=.001, chip=0, cell=.4, grain=0, xf=lambda v, z=z: place(L / 2 + v.x, v.y + v.z * .55, z + v.z * .8))
        p.block("iron", (.10, .008, .025), r=.002, rough=.001, chip=0, cell=.3, xf=lambda v: place(.04 + v.x, .018 + v.y, H * .25 + v.z)); p.block("iron", (.10, .008, .025), r=.002, rough=.001, chip=0, cell=.3, xf=lambda v: place(.04 + v.x, .018 + v.y, H * .75 + v.z))

# ---------- the room ----------
def soft(p, mat, size, at, turn=0, r=.07, sag=.02, cell=.09, tilt=0):
    """Something stuffed with wool."""
    c, s = math.cos(turn), math.sin(turn); h = [q / 2 for q in size]; off = U(0, 50); long = 0 if size[0] >= size[1] else 1
    def xf(q):
        a, b = 1 - (q.x / h[0]) ** 4, 1 - (q.y / h[1]) ** 4; bulge = .72 + .28 * a * b; z = q.z * bulge + sag * noise.noise(Vector((q.x * 4 + off, q.y * 4, 0)))
        y, z = q.y * math.cos(tilt) - z * math.sin(tilt), q.y * math.sin(tilt) + z * math.cos(tilt); return Vector((at[0] + q.x * c - y * s, at[1] + q.x * s + y * c, at[2] + z))
    p.block(mat, size, r=r, rough=.004, chip=0, cell=cell, xf=xf, grain=long)
def pot(p, at, k=1.0, mat="brass", turn=0):
    """A dallah: belly, waist, pointed lid, a beak and a handle."""
    x, y, z = at; prof = [(0, 0), (.060, 0), (.066, .01), (.075, .05), (.066, .085), (.040, .12), (.034, .135), (.043, .16), (.046, .165), (.040, .175), (.022, .20), (.010, .215), (.012, .23), (.006, .245), (0, .25)]; p.lathe(mat, [(a * k, b * k) for a, b in prof], 20, at)
    f = lambda a, b: (x + a * k * math.cos(turn), y + a * k * math.sin(turn), z + b * k); p.tube(mat, [f(.035, .125), f(.075, .135), f(.115, .165), f(.125, .150)], .012 * k, 7, lambda t: 1.4 - t); p.tube(mat, [f(-.04, .155), f(-.09, .165), f(-.105, .12), f(-.09, .06), f(-.068, .04)], .007 * k, 7)
def cup(p, at): p.lathe("glaze", [(0, .004), (.016, .004), (.018, 0), (.030, .045), (.028, .045), (.017, .008), (0, .008)], 12, at)
def chair(p, at, turn):
    """A low chair with a seat of straw rope."""
    c, s = math.cos(turn), math.sin(turn); g = lambda x, y, z: Vector((at[0] + x * c - y * s, at[1] + x * s + y * c, at[2] + z))       # it looks to -y
    for sx in (-1, 1):
        p.tube("olivewood", [g(sx * .21, -.19, 0), g(sx * .205, -.19, .25), g(sx * .20, -.19, .47)], .021, 9); p.tube("olivewood", [g(sx * .20, .22, 0), g(sx * .195, .20, .45), g(sx * .19, .25, .75), g(sx * .185, .29, .98)], .021, 9)
        for z in (.16, .30): p.tube("olivewood", [g(sx * .205, -.19, z), g(sx * .20, .21, z)], .013, 7)
    for z in (.14, .28): p.tube("olivewood", [g(-.205, -.19, z), g(.205, -.19, z)], .013, 7)
    for z in (.62, .76, .90): p.block("olivewood", (.38, .018, .075), r=.007, rough=.002, chip=.004, cell=.1, xf=lambda v, z=z: g(v.x, .245 + (z - .75) * .19 + .02 - .10 * (v.x / .19) ** 2 * .2 + v.y, z + v.z))
    soft(p, "mat", (.46, .46, .055), tuple(g(0, 0, .455)), turn, r=.022, sag=.004)
def room(p):
    f = FLOOR
    def rug(x, y, a, b, turn, mat): p.block(mat, (a, b, .014), r=.006, rough=.0, chip=0, cell=.12, xf=lambda q: Vector((x + q.x * math.cos(turn) - q.y * math.sin(turn), y + q.x * math.sin(turn) + q.y * math.cos(turn), f + .010 + q.z + .006 * fbm(Vector((q.x * 2.4, q.y * 2.4, 3))))), grain=0); [p.tube("linen", [(x + math.cos(turn) * s * a / 2 - math.sin(turn) * t, y + math.sin(turn) * s * a / 2 + math.cos(turn) * t, f + .012), (x + math.cos(turn) * s * (a / 2 + .05) - math.sin(turn) * (t + .006), y + math.sin(turn) * s * (a / 2 + .05) + math.cos(turn) * (t + .006), f + .006)], .004, 4) for s in (-1, 1) for t in (-b / 2 + .03 + i * (b - .06) / 21 for i in range(22))]
    rug(-.12, .12, 1.75, 1.05, .10, "rug")
    for y, l in ((.62, 1.45),): soft(p, "sadu", (.62, l, .15), (-X + .30 + .33, y, f + .085), r=.06); [soft(p, "quilt" if i % 2 else "sadu", (.15, .42, .30), (-X + .30 + .10, y - .50 + i * .50, f + .29), r=.06) for i in range(3)]
    # the niche in the back wall, full of bedding for guests
    nx, ny = -.42, Y1 - .30
    p.block("trim", (1.30, .40, .10), (nx, ny - .17, f + .42), r=.02, chip=.015, cell=.25); p.block("inside", (1.22, .34, .40), (nx, ny - .17, f + .20), r=.02, cell=.3, chip=0, rough=.004)
    for s in (-1, 1): p.block("inside", (.13, .34, .92), (nx + s * .58, ny - .17, f + .92), r=.02, cell=.3, chip=0, rough=.004)
    for i in range(9): a = math.pi * (i + .5) / 9; p.block("trim", (.225, .36, .13), r=.014, rough=.006, chip=.012, cell=.2, xf=lambda v, a=a: Vector((nx - (.58 + v.z) * math.cos(a - v.x / .58 * -1 * -1), ny - .17 + v.y, f + 1.38 + (.58 + v.z) * .62 * math.sin(a - v.x / .58 * -1 * -1))))
    for i, (m, h, w) in enumerate((("quilt", .13, 1.0), ("linen", .12, .98), ("sadu", .12, 1.0), ("linen", .11, .96), ("quilt", .12, .95), ("rug", .10, .92))): soft(p, m, (w, .32, h), (nx + U(-.02, .02), ny - .18, f + .53 + i * .117), U(-.02, .02), r=.05, sag=.012)
    for s in (-.25, .25): soft(p, "linen", (.42, .28, .13), (nx + s, ny - .18, f + 1.27), U(-.1, .1), r=.06)
    # shelf with plates and jars, right of it
    for z in (1.42, 1.80):
        p.block("plank", (.92, .20, .032), (.95, Y1 - .40, z), r=.006, rough=.003, chip=.006, cell=.2); [p.block("plank", (.03, .16, .14), (.95 + s * .36, Y1 - .39, z - .08), r=.006, rough=.002, chip=.004) for s in (-1, 1)]
    for i in range(4): p.lathe("glaze", [(0, .010), (.07, .012), (.135, .030), (.14, .028), (.075, .0), (0, 0)][::-1], 26, xf=lambda q, x=.62 + i * .22: Vector((x + q.x, Y1 - .335 - q.z * 1.0 - (q.y + .14) * -.12, 1.96 + q.y)))
    for i, (x, k) in enumerate(((.60, .8), (.80, 1.05), (1.02, .7), (1.24, .95))): p.lathe("jar", [(0, 0), (.045 * k, 0), (.072 * k, .06 * k), (.075 * k, .11 * k), (.05 * k, .17 * k), (.036 * k, .19 * k), (.045 * k, .21 * k), (.034 * k, .208 * k), (.03 * k, .17 * k), (0, .16 * k)], 16, (x, Y1 - .42, 1.437), rough=.002)
    # chest under the shelf, a lantern on it
    cx, cy = 1.08, Y1 - .53
    p.block("olivewood", (.80, .42, .36), (cx, cy, f + .24), r=.012, rough=.003, chip=.006, cell=.12); p.block("olivewood", (.84, .46, .06), (cx, cy, f + .455), r=.018, rough=.003, chip=.006, cell=.14); [p.block("brass", (.045, .012, .38), (cx + s * .26, cy - .215, f + .25), r=.003, rough=.001, chip=0) for s in (-1, 1)]; p.lathe("brass", [(.05, 0), (.045, .01), (.015, .018), (0, .02)], 14, xf=lambda q: Vector((cx + q.x, cy - .212 - q.z, f + .34 + q.y))); [p.block("olivewood", (.07, .07, .07), (cx + a * .34, cy + b * .15, f + .03), r=.008) for a in (-1, 1) for b in (-1, 1)]
    p.lathe("iron", [(0, 0), (.07, 0), (.075, .02), (.06, .06), (.03, .07), (.03, .085), (0, .085)], 16, (cx + .22, cy, f + .485)); p.lathe("brass", [(.04, .24), (.05, .245), (.045, .27), (.02, .29), (.018, .31), (0, .315)], 14, (cx + .22, cy, f + .485)); [p.tube("iron", [(cx + .22 + s * .045, cy, f + .55), (cx + .22 + s * .062, cy, f + .65), (cx + .22 + s * .045, cy, f + .74)], .004, 5) for s in (-1, 1)]
    # his chair, and coffee on the coals
    chair(p, (.98, .52, f), -.70); kx, ky = .20, .06
    p.lathe("iron", [(0, .10), (.17, .10), (.21, .15), (.22, .16), (.205, .165), (.16, .115), (0, .115)], 24, (kx, ky, f + .02), rough=.003); [p.tube("iron", [(kx + .16 * math.cos(a), ky + .16 * math.sin(a), f + .13), (kx + .20 * math.cos(a), ky + .20 * math.sin(a), f + .02)], .011, 6) for a in (.5, 2.6, 4.7)]
    for i in range(26): a, d = U(0, TAU), math.sqrt(U(0, 1)) * .15; p.block("coal", (U(.03, .06), U(.03, .05), U(.025, .04)), (kx + d * math.cos(a), ky + d * math.sin(a), f + .148), U(0, 3), r=.008, rough=.006, chip=.01, cell=.06)
    pot(p, (kx - .05, ky + .04, f + .155), 1.15, turn=3.6); pot(p, (kx + .09, ky - .03, f + .155), .85, turn=4.4)
    tx, ty = .40, -.40; p.lathe("olivewood", [(0, .16), (.21, .16), (.215, .175), (.21, .19), (0, .19)], 26, (tx, ty, f), rough=.002); [p.tube("olivewood", [(tx + .14 * math.cos(a), ty + .14 * math.sin(a), f + .165), (tx + .18 * math.cos(a), ty + .18 * math.sin(a), f + .012)], .014, 7) for a in (.4, 2.0, 3.5, 5.1)]
    p.lathe("brass", [(0, .192), (.165, .192), (.18, .205), (.176, .207), (.16, .198), (0, .198)], 26, (tx, ty, f)); [cup(p, (tx + .09 * math.cos(a), ty + .09 * math.sin(a), f + .199)) for a in (.6, 2.1, 3.7, 5.2)]
    # water jar by the door, a stick with a cloak, pictures on the wall
    p.lathe("jar", [(0, 0), (.10, 0), (.17, .12), (.20, .28), (.17, .42), (.09, .52), (.075, .57), (.095, .60), (.075, .60), (.06, .55), (0, .5)], 24, (1.27, -.86, f), rough=.004); [p.tube("jar", [(1.27 + s * .09, -.86, f + .56), (1.27 + s * .17, -.86, f + .53), (1.27 + s * .16, -.86, f + .42)], .014, 7) for s in (-1, 1)]
    p.block("olivewood", (.03, .36, .46), (X - .325, .86, 1.66), r=.008, rough=.002, chip=.003, cell=.2); p.block("linen", (.012, .29, .39), (X - .342, .86, 1.66), r=.003, rough=0, chip=0); p.block("sadu", (.014, .42, .62), (X - .315, -.92, 1.55), r=.004, rough=.004, chip=0, cell=.12, grain=2); p.tube("olivewood", [(X - .325, -1.16, 1.87), (X - .325, -.68, 1.87)], .012, 7)

# ---------- what the house gains ----------
def up2(p):
    """A terrace for the evening: posts for the vine, a bench with cushions."""
    z = TOP + .09
    for x in (.72, 1.62):
        for y in (-1.12, .45): p.tube("beam", [(x, y, z), (x + U(-.02, .02), y, z + .6), (x, y, z + 1.32)], .042, 9)
    for y in (-1.12, .45): p.tube("beam", [(.45, y, z + 1.33), (1.2, y, z + 1.35), (1.88, y, z + 1.32)], .038, 9)
    for i in range(6): p.tube("olivewood", [(.60 + i * .23, -1.35, z + 1.39), (.60 + i * .23 + U(-.03, .03), -.3, z + 1.41), (.60 + i * .23, .68, z + 1.39)], .022, 7)
    p.block("plank", (.95, .42, .04), (1.18, -.05, z + .30), r=.008, chip=.006, rough=.003); [p.block("plank", (.05, .36, .28), (1.18 + s * .40, -.05, z + .14), r=.006, chip=.005) for s in (-1, 1)]; soft(p, "sadu", (.90, .40, .09), (1.18, -.05, z + .36), r=.04); [soft(p, "quilt", (.34, .13, .26), (1.18 + s * .24, .10, z + .52), s * .1, r=.05, tilt=-.15) for s in (-1, 1)]
def up3(p, pp):
    """A room upstairs."""
    x0, x1, y0, y1, z0, h = .52, 1.74, .60, 1.56, TOP + .08, 1.36; cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; z = z0; k = 0
    while z < z0 + h - .02:
        q = .2267
        for (a, b, fx) in ((x0, x1, lambda u, d, z: Vector((u, y0 - d, z))), (y0 + .2, y1, lambda u, d, z: Vector((x1 + d, u, z))), (y0 + .2, y1, lambda u, d, z: Vector((x0 - d, u, z))), (x0, x1, lambda u, d, z: Vector((u, y1 + d, z)))):
            x = a; front = a == x0 and fx(0, 0, 0).y < y1 - .3
            while x < b - .02:
                l = U(.24, .42); l = b - x if b - x - l < .16 else l
                if not (front and abs(x + l / 2 - cx) < .17 + l / 2 - .10 and .3 < z - z0 < 1.0): p.block("wall" if x > a else "quoin", (l - .012, .17, q - .012), r=.024, rough=.013, chip=.026, cell=.2, xf=lambda v, c=x + l / 2, fx=fx, m=z + q / 2: fx(c + v.x, v.y - .085, m + v.z))
                x += l
        z += q; k += 1
    p.block("earth", (x1 - x0 - .2, y1 - y0 - .2, h), (cx, cy, z0 + h / 2), cell=.6, rough=0, chip=0); p.block("trim", (x1 - x0 + .14, y1 - y0 + .14, .09), (cx, cy, z0 + h + .04), r=.02, rough=.01, chip=.02, cell=.25)
    r = .47; p.lathe("lime", [(r * math.cos(a), .09 + .40 * math.sin(a)) for a in (math.pi / 2 * i / 8 for i in range(8))] + [(0, .49)], 28, (cx, cy, z0 + h), rough=.008); p.lathe("brass", [(.03, 0), (.014, .04), (.034, .08), (.012, .13), (.005, .2), (0, .21)], 10, (cx, cy, z0 + h + .48))
    WALLS["up"] = (lambda u, d, z: Vector((u, y0 - d, z)), 1); hole = (cx, .19, z0 + .42, z0 + .85); arch(p, "up", hole, 7, .12, .24); shutters(pp, "up", hole); return hole
def up4(p):
    """An arch over the way to the door."""
    y = Y0 - .92
    for s in (-1, 1):
        for i in range(7): p.block("quoin" if i % 2 else "trim", (.27 + U(-.01, .01), .27, .255), (s * 1.02, y, .12 + i * .262), U(-.02, .02), r=.028, rough=.012, chip=.03, cell=.14)
    for i in range(13):
        a = math.pi * (i + .5) / 13; p.block("trim" if i % 2 else "quoin", (.235, .27, .25), r=.022, rough=.010, chip=.022, cell=.14, xf=lambda v, a=a: Vector((-(1.02 + v.z) * math.cos(a + v.x / 1.02), y + v.y, 1.83 + (1.02 + v.z) * .80 * math.sin(a + v.x / 1.02))))
    for i in range(16): t = i / 15; x = -1.78 + 3.56 * t; z = TOP + .03 - .11 * abs(math.sin(t * 9)); p.tube("iron", [(x, Y0 - .20, z), (x, Y0 - .20, z - .05)], .012, 6); BULBS.append(((x, Y0 - .20, z - .085), .034, .044))
    wire = [(-1.78 + 3.56 * t, Y0 - .20, TOP + .035 - .11 * abs(math.sin(t * 9))) for t in (i / 60 for i in range(61))]; p.tube("iron", wire, .005, 4)
def worn(p):
    """Before anybody looked after it."""
    at = WALLS["front"][0]
    for z, r_ in ((1.20, .17), (1.52, -.12)): p.block("plank", (.95, .03, .15), r=.006, chip=.012, rough=.004, cell=.14, grain=0, xf=lambda v, z=z, r_=r_: at(1.17 + v.x * math.cos(r_) - v.z * math.sin(r_), .10 + v.y, z + v.x * math.sin(r_) + v.z * math.cos(r_)))
    for i in range(13): p.block("wall", (U(.16, .34), U(.15, .26), U(.12, .22)), (U(-1.95, -1.0), Y0 - U(.22, .62), U(.05, .10)), U(0, 3), r=.035, rough=.02, chip=.04, cell=.12)
    for i in range(5): p.block("wall", (U(.18, .3), U(.15, .22), U(.13, .18)), (U(.6, 1.6), U(-1.0, .9), TOP + .16), U(0, 3), r=.035, rough=.02, chip=.04, cell=.12)
    for i in range(30): x = .62 + i * .034; p.tube("mat", [(x, -1.05 + U(-.08, .08), TOP + .20 + U(0, .03)), (x + U(-.05, .05), .1, TOP + .22 + U(0, .03)), (x + U(-.06, .06), 1.1 + U(-.1, .1), TOP + .20)], .012, 5)
def lantern(p):
    """By the door, on an iron arm."""
    x, y, z = LAMP; p.tube("iron", [(x, Y0 - .02, z + .10), (x, Y0 - .02, z + .34), (x, y + .06, z + .37), (x, y, z + .32), (x, y, z + .24)], .011, 7); p.lathe("iron", [(0, .235), (.012, .23), (.03, .20), (.085, .155), (.09, .145), (.0, .145)], 8, (x, y, z)); p.lathe("iron", [(0, -.03), (.05, -.03), (.075, -.01), (.075, .005), (0, .005)], 8, (x, y, z)); [p.tube("iron", [(x + .068 * math.cos(a), y + .068 * math.sin(a), z), (x + .080 * math.cos(a), y + .080 * math.sin(a), z + .15)], .005, 5) for a in (TAU * i / 4 + .78 for i in range(4))]
LAMP = (.70, Y0 - .27, 2.08)
def glow(name, balls):
    """Glass that shines at night: for the World shader of the game, which reads the glow from the second texture coordinate."""
    import bmesh
    bm = bmesh.new(); [bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1, matrix=Matrix.Translation(c) @ Matrix.Diagonal((r, r, h, 1))) for c, r, h in balls]; me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.uv_layers.new(name="UVMap").data.foreach_set("uv", [0., 1.] * len(me.loops)); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o
BULBS = []
def pots(p):
    for x, k in ((-.86, 1.), (.84, .9)): p.lathe("jar", [(0, 0), (.115 * k, 0), (.135 * k, .10 * k), (.175 * k, .30 * k), (.19 * k, .31 * k), (.19 * k, .345 * k), (.165 * k, .345 * k), (.15 * k, .29 * k), (0, .28 * k)], 22, (x, Y0 - .34, .005 if False else .0), rough=.003)
    at = WALLS["front"][0]
    for c in (-1.17, 1.17):
        for q, s in (((0, .24, .015), (.62, .20, .02)), ((0, .335, .08), (.62, .02, .15)), ((0, .15, .08), (.62, .02, .15)), ((-.30, .24, .08), (.02, .2, .15)), ((.30, .24, .08), (.02, .2, .15))): p.block("plank", s, r=.005, rough=.002, chip=.004, cell=.2, xf=lambda v, q=q, c=c: at(c + q[0] + v.x, q[1] + v.y - .02, .73 + q[2] + v.z))
        p.block("earth", (.58, .17, .06), xf=lambda v, c=c: at(c + v.x, .22 + v.y, .83 + v.z), cell=.2)

# ---------- leaves: cards with the sprays of Art/leaves.py ----------
class Green:
    def __init__(self): self.v, self.f, self.uv, self.n, self.tint = [], [], [], [], []
    def card(self, tile, at, up, out, size, shade=1.):
        at, up, out = Vector(at), Vector(up).normalized(), Vector(out); out = (out - up * out.dot(up)).normalized(); side = up.cross(out); tx, ty = tile % 2 * .5, .5 - tile // 2 * .5; flip = R.random() < .5; k = len(self.v)
        for i, t in enumerate((0, .5, 1)):
            for s in (-1, 1): self.v.append(at + side * s * size * .5 * (1 - .1 * t) + up * size * t + out * size * (.16 * t - .30 * t * t)); self.n.append((out + up * .35 + side * s * .45).normalized()); self.uv.append((tx + .5 * (.5 + (.5 if s > 0 else -.5) * (-1 if flip else 1)), ty + .5 * t)); self.tint.append(shade * (.72 + .28 * t))
        for i in (0, 2): self.f.append((k + i, k + i + 1, k + i + 3, k + i + 2))
    def bush(self, tile, at, r, n, size, out=(0, -1, 0), down=0.):
        at = Vector(at)
        for _ in range(n): d = (Vector((U(-1, 1), U(-1, 1), U(-.5, 1))).normalized() + Vector(out) * .7).normalized(); up = (d * .7 + Vector((U(-.6, .6), 0, U(.2, 1) - down))).normalized(); self.card(tile if isinstance(tile, int) else R.choice(tile), at + d * r * U(.2, .8), up, d, size * U(.8, 1.2), U(.8, 1))
    def mesh(self, name):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in self.v], [], self.f); li = [i for f in self.f for i in f]; me.uv_layers.new(name="UVMap").data.foreach_set("uv", [x for i in li for x in self.uv[i]]); me.polygons.foreach_set("use_smooth", [True] * len(self.f)); me.update(); me.normals_split_custom_set_from_vertices([tuple(n) for n in self.n]); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
        if "leaves" not in bpy.data.materials:
            m = bpy.data.materials.new("leaves"); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; i = t.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(os.path.join(ROOT, "Assets/Textures/leaves_color.png")); g = t.nodes.new("ShaderNodeMath"); g.operation = "GREATER_THAN"; g.inputs[1].default_value = .42; t.links.new(i.outputs[0], b.inputs["Base Color"]); t.links.new(i.outputs[1], g.inputs[0]); t.links.new(g.outputs[0], b.inputs["Alpha"]); b.inputs["Roughness"].default_value = .5
        me.materials.append(bpy.data.materials["leaves"]); return o
def creeper(g, way, n, r, size, tiles, out):
    """Climbs along the points, thicker in the middle."""
    way = [Vector(p) for p in way]
    for i in range(n):
        t = U(0, len(way) - 1.001); k = int(t); at = way[k].lerp(way[k + 1], t - k) + Vector((U(-r, r), U(-r, r), U(-r, r))) * .8; d = (Vector(out) + Vector((U(-.7, .7), U(-.7, .7), U(-.2, .7)))).normalized(); g.card(R.choice(tiles), at, Vector((U(-.8, .8), U(-.6, .6), U(-.7, .9))) + d * .5, d, size * U(.75, 1.25), U(.75, 1))
def greens():
    a, b, c = Green(), Green(), Green(); L, F = -X - .10, Y0 - .12
    creeper(a, [(L, -1.0, .1), (L, -1.1, .9), (L, -1.2, 1.7), (L + .02, -1.2, 2.45)], 120, .17, .40, (0, 1, 1), (-1, -.4, .1)); creeper(a, [(L, -1.2, 2.5), (L, -.5, 2.62), (L, .3, 2.60)], 70, .15, .40, (0, 0, 1), (-1, 0, .3)); creeper(a, [(L + .05, F, 2.35), (-1.2, F, 2.52), (-.4, F, 2.46), (.35, F, 2.56)], 135, .16, .42, (0, 0, 1), (0, -1, .2))
    for x in (-.86, .84): a.bush(1, (x, Y0 - .34, .36), .12, 12, .30); a.bush(2, (x, Y0 - .34, .42), .16, 22, .34, (0, -.3, .4))
    for x in (-1.17, 1.17): [a.bush(2, (x + i * .12, Y0 - .23, .86), .07, 7, .26, (0, -.7, .5)) for i in (-2, -1, 0, 1, 2)]
    z = TOP + 1.50; creeper(b, [(1.62, -1.12, TOP + .2), (1.60, -1.10, z - .1)], 34, .10, .36, (3,), (.3, -.5, .3))
    for _ in range(150): b.card(3, (U(.55, 1.80), U(-1.3, .6), z + U(-.05, .07)), (U(-1, 1), U(-1, 1), U(-.25, .3)), (U(-.4, .4), U(-.4, .4), 1), U(.34, .52), U(.8, 1))
    y = Y0 - .92; pts = [(-1.04, y - .05, .1), (-1.06, y - .05, 1.0), (-1.05, y - .05, 1.8)] + [(-1.12 * math.cos(q), y - .04, 1.83 + 1.16 * .82 * math.sin(q)) for q in (math.pi * i / 6 for i in range(1, 7))] + [(1.12, y - .04, 1.2)]; creeper(c, pts, 170, .13, .36, (0, 0, 1), (0, -.8, .3)); return a.mesh("house_green"), b.mesh("house_green2"), c.mesh("house_green4")

# ---------- together ----------
base, front, top, leaf_, sh1, sh2, inn = (Piece() for _ in range(7))
floor(base); walls(base, front); arch(front, "front", DOOR, 13, .20)
for w, q in WIN: arch(base if w == "right" else front, w, q, 7, .14); shutters(sh2 if w == "right" else sh1, w, q)
roof(top); leaf(leaf_); room(inn); pots(front); lantern(front)
extra = [Piece() for _ in range(4)]; up2(extra[0]); up3p = Piece(); up3(extra[1], up3p); up4(extra[2]); worn(extra[3])
shell = [base.mesh("house_base"), front.mesh("house_front"), top.mesh("house_roof")]; painted = [sh1.mesh("house_paint"), sh2.mesh("house_paint2"), leaf_.mesh("house_leaf"), up3p.mesh("house_paint3")]; room_o = inn.mesh("house_room"); more = [q.mesh(n) for q, n in zip(extra, ("house_up2", "house_up3", "house_up4", "house_worn"))]
greens_o = list(greens())
for o in shell + painted + [room_o] + more + greens_o: print("BUILT", o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), flush=True)
lights = [glow("house_lamp", [((LAMP[0], LAMP[1], LAMP[2] + .07), .052, .066)]), glow("house_bulbs", BULBS)]
HINGE = Vector((-.465, Y0 + .10, FLOOR))
if "photo" in DO:
    bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.data.materials.append(bpy.data.materials["earth"]); painted[2].location = HINGE; painted[2].rotation_euler.z = 0; [setattr(o, "hide_render", True) for o in more + [painted[3]] + greens_o[1:]]
    ink = bpy.data.materials["paint"].node_tree.nodes; b = next(n for n in ink if n.type == "BSDF_PRINCIPLED"); t = bpy.data.materials["paint"].node_tree; mx = t.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1; t.links.new(b.inputs["Base Color"].links[0].from_socket, mx.inputs[6]); mx.inputs[7].default_value = (.05, .22, .32, 1); t.links.new(mx.outputs[2], b.inputs["Base Color"])
    real.photo(os.path.join(ROOT, "Logs/art/house_out.jpg"), (-4.6, -7.2, 4.2), (0, 0, 1.45), 42, (1200, 900), 40, sun=(42, 330))
    for o in more[:3] + [painted[3]] + greens_o[1:]: o.hide_render = False
    real.photo(os.path.join(ROOT, "Logs/art/house_full.jpg"), (-4.6, -7.2, 5.0), (0, 0, 1.75), 38, (1200, 900), 40, sun=(42, 330))
    for o in [shell[1], shell[2], painted[0], painted[3]] + greens_o + more: o.hide_render = True
    painted[2].hide_render = True; real.photo(os.path.join(ROOT, "Logs/art/house_in.jpg"), (-2.9, -4.9, 4.3), (0, .15, .75), 42, (1200, 900), 40, sun=(46, 330))
if "bake" in DO:
    art, models = os.path.join(ROOT, "Assets/Textures"), os.path.join(ROOT, "Assets/Models"); every = shell + painted + [room_o] + more + greens_o
    def alone(show): [setattr(o, "hide_render", o not in show) for o in every]
    for o in shell[:1] + shell[1:]: pass
    alone(shell); real.pack(shell); real.bake(shell, "house", 4096, art, ao=.28, alone=True)   # one by one: what the front covers must not be black when it is gone
    alone(shell[:1] + [room_o]); real.pack([room_o]); real.bake([room_o], "house_room", 2048, art, ao=.35, ground=False)
    for i, o in enumerate(painted): o.location.x = 20 + i * 8
    if "nopaint" not in DO: alone(painted); real.pack(painted, .0015); real.bake(painted, "house_paint", 2048, art, ao=.15, ground=False)
    for o in painted: o.location.x = 0
    for i, o in enumerate(more): o.location.x = 20 + i * 8
    alone(more); real.pack(more); real.bake(more, "house_more", 2048, art, ao=.4, ground=False)
    for o in more: o.location.x = 0
    for o in every[:-3]:
        if o not in painted or "nopaint" not in DO: real.export(o, models)
    for o in lights: real.export(o, models, tint=lambda v: (1, .86, .55))
    for o in greens_o: real.export(o, models, tint=lambda v: (1, 1, 1))
print("DONE", flush=True)
