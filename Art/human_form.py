"""An old man, 1.70 m: his joints and his body as clay (Art/sculpt.py), on which his clothes are cut and hung. He looks towards -Y, his left hand is at +x,
arms a hand's breadth from the body, back a little bent. The same joints move him in the game (Assets/Scripts/HumanRig.cs)."""
import numpy as np, os
from sculpt import Clay, Spine, unit, curve

WHO = os.environ.get("WHO", "jiddo"); HER = WHO == "teta"     # his wife stands on the same bones, stouter and softer; build_real_teta.py makes her smaller at the end
def V(*q): return np.array(q, float)
run = lambda a, b, s: np.arange(a, b - s * .5, s)

# name, parent, place on the left side or in the middle. The right side is its mirror image.
MIDDLE = [("hips", None, (0, 0, .930)), ("belly", "hips", (0, .010, 1.020)), ("ribs", "belly", (0, .010, 1.150)), ("chest", "ribs", (0, .020, 1.280)), ("neck", "chest", (0, .020, 1.455)), ("head", "neck", (0, .000, 1.535))]
SIDE = [("eye", "head", (.032, -.075, 1.600)), ("clav", "chest", (.020, -.010, 1.410)), ("arm", "clav", (.175, .020, 1.400)), ("fore", "arm", (.305, .035, 1.155)), ("hand", "fore", (.420, .005, .940)),
        ("index1", "hand", (.462, -.022, .862)), ("index2", "index1", (.480, -.032, .822)), ("middle1", "hand", (.468, .004, .858)), ("middle2", "middle1", (.488, -.004, .815)), ("thumb1", "hand", (.430, -.030, .905)), ("thumb2", "thumb1", (.440, -.052, .872)),
        ("thigh", "hips", (.092, 0, .900)), ("shin", "thigh", (.102, -.010, .485)), ("foot", "shin", (.108, .025, .085)), ("toe", "foot", (.118, -.115, .022))]
def joints():
    """name, parent's number, place: the list of the rig file."""
    out = [(n, p, V(*q)) for n, p, q in MIDDLE]
    for s, k in (("L", 1), ("R", -1)):
        for n, p, q in SIDE: name = n[:-1] + s + n[-1] if n[-1].isdigit() else n + s; up = p if p in dict((m[0], 0) for m in MIDDLE) else p[:-1] + s + p[-1] if p[-1].isdigit() else p + s; out.append((name, up, V(q[0] * k, q[1], q[2])))
    names = [n for n, _, _ in out]; return [(n, -1 if p is None else names.index(p), q) for n, p, q in out]
J = {n: q for n, _, q in joints()}

# height, front, back, half width of the trunk under the clothes
TRUNK = [(.780, -.070, .085, .130), (.830, -.092, .115, .160), (.880, -.108, .130, .174), (.930, -.118, .130, .177), (1.000, -.132, .114, .170), (1.060, -.142, .100, .164), (1.120, -.142, .096, .160), (1.190, -.133, .102, .160), (1.260, -.122, .114, .165),
         (1.320, -.110, .124, .170), (1.370, -.094, .127, .170), (1.410, -.074, .120, .150), (1.445, -.052, .106, .108), (1.475, -.044, .088, .070), (1.505, -.046, .074, .060), (1.550, -.052, .068, .058)]
if HER:
    TRUNK = [(.780, -.088, .108, .152), (.830, -.108, .138, .180), (.880, -.126, .152, .194), (.930, -.140, .150, .197), (1.000, -.153, .134, .190), (1.060, -.156, .120, .179), (1.120, -.148, .110, .168), (1.190, -.140, .110, .161), (1.260, -.134, .116, .160),
             (1.320, -.114, .122, .160), (1.370, -.088, .120, .156), (1.410, -.066, .112, .138), (1.445, -.048, .098, .100), (1.475, -.042, .084, .068), (1.505, -.044, .072, .058), (1.550, -.050, .066, .056)]
ARM = [(V(.120, .022, 1.392), .060), (V(.168, .021, 1.380), .061), (V(.225, .026, 1.290), .053), (J["foreL"], .044), (V(.340, .025, 1.085), .044), (V(.395, .010, .985), .032), (V(.440, .000, .900), .030)]
NECK = [(V(.020, .030, 1.500), .050), (V(.080, .034, 1.440), .040), (V(.150, .026, 1.400), .042)]   # from the neck down to the shoulder
LEG = [(V(.085, .005, .880), .092), (V(.095, .000, .760), .084), (V(.099, -.004, .620), .068), (J["shinL"], .057), (V(.105, .012, .370), .057), (V(.107, .022, .220), .043), (J["footL"], .040)]

def limb(C, line, k=.03, more=0.):
    """A round limb with changing thickness."""
    at = np.r_[0, np.cumsum([np.linalg.norm(b[0] - a[0]) for a, b in zip(line[:-1], line[1:])])]; t = np.linspace(0, at[-1], 40); P = curve(at, np.array([p for p, _ in line]), t); R = curve(at, np.array([r for _, r in line]), t) + more
    big = R.max() + k + .02; r, x, y, z = C.box(P.min(0) - big, P.max(0) + big); best = np.full(np.broadcast(x, y, z).shape, 9., np.float32)
    for a, b, ra, rb in zip(P[:-1], P[1:], R[:-1], R[1:]):
        e = b - a; f = np.clip(((x - a[0]) * e[0] + (y - a[1]) * e[1] + (z - a[2]) * e[2]) / (e @ e), 0, 1); np.minimum(best, (np.sqrt((x - a[0] - e[0] * f) ** 2 + (y - a[1] - e[1] * f) ** 2 + (z - a[2] - e[2] * f) ** 2) - (ra + (rb - ra) * f)).astype(np.float32), out=best)
    C.melt(r, best, k)

def body(fine=.006, arms=True, legs=True, head=True):
    """The body under the clothes. The head is only a skull for the cloth to lie on."""
    C = Clay(run(0, .56, fine), run(-.26, .26, fine), run(.0, 1.80, fine))
    C.loft(Spine.between([(f, z, b, z, w, 0, 2.15, 2.25) for z, f, b, w in TRUNK]), .02, (.05, .02))
    C.ball((.085, .062, .900), (.085, .070, .095), k=.05)                      # seat
    C.ball((.095, .070, 1.330), (.070, .045, .110), k=.05)                     # shoulder blade
    C.ball(*((.074, -.112, 1.232), (.070, .058, .072)) if HER else ((.085, -.066, 1.330), (.070, .035, .060)), k=.05)                    # breast
    limb(C, NECK, .06)
    if arms: limb(C, ARM, .05)
    if legs: limb(C, LEG, .03)
    if head: C.ball((0, -.002, 1.610), (.076, .096, .108), k=.02); C.ball((0, -.045, 1.545), (.056, .060, .066), k=.04)
    return C
