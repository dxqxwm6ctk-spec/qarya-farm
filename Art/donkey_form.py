"""The donkey's body as clay (Art/sculpt.py). Proportions measured from photographs of real donkeys: height at the withers 1.02 m, as long as it is high,
belly half the height, head almost half the height, knees at 0.31 m and hocks at 0.39 m. It looks towards -Y, hooves on z = 0."""
import math
import numpy as np
from sculpt import Clay, Spine, curve, unit

run = lambda a, b, s: np.arange(a, b - s * .5, s)
def P(*q): return np.array(q, float)

# The head has its own directions: t runs from the poll down the face, h stands out of the forehead.
LEAN = math.radians(57); BIG = 1.05; FD, FN = P(-math.cos(LEAN), -math.sin(LEAN)), P(-math.sin(LEAN), math.cos(LEAN)); POLL = P(-.650, 1.330)
HEAD = np.array(((1, 0, 0), (0, *FD), (0, *FN)))
def on_head(x, t, h): q = POLL + (FD * t + FN * h) * BIG; return P(x * BIG, *q)
def H(t, h): return tuple(POLL + (FD * t + FN * h) * BIG)
EYE, EYE_R = (.0675, .160, -.047), .0204
SLIT, OPEN, LID = P(.80, .60), P(-.60, .80), (.0142, .0088, .0226)   # the eye lies level when the head is carried, not along the face
MOUTH = np.array(((0, .476, -.076), (.016, .472, -.077), (.030, .458, -.081), (.039, .435, -.087), (.0425, .405, -.092), (.0415, .378, -.095), (.039, .366, -.099)))   # between the lips, from the middle to the corner
CORNER, HINGE = MOUTH[-1], (.085, -.085)
def gape(t):
    """Height of the line between upper and lower jaw, from the hinge to the lips."""
    return np.interp(t, np.r_[HINGE[0], MOUTH[::-1, 1]], np.r_[HINGE[1], MOUTH[::-1, 2]])

def body(fine=1.):
    C = Clay(np.r_[run(0, .10, .002 * fine), run(.10, .27, .004 * fine)], np.r_[run(-.97, -.56, .002 * fine), run(-.56, .66, .004 * fine)], np.r_[run(-.012, .90, .004 * fine), run(.90, 1.44, .002 * fine)])
    # ---------- trunk ----------
    C.loft(Spine.level([(y, a, b, w, n, 2.2) for y, a, b, w, n in (
        (.500, .870, .760, .062, 2), (.470, .915, .660, .104, 2), (.420, .957, .610, .136, 1.95), (.350, .994, .585, .160, 1.9), (.270, 1.014, .570, .172, 1.9), (.180, 1.003, .540, .178, 1.9), (.100, .986, .508, .188, 1.95),
        (.000, .973, .487, .198, 2.0), (-.100, .978, .488, .196, 1.95), (-.190, .992, .500, .180, 1.8), (-.270, 1.008, .525, .156, 1.75), (-.340, 1.004, .555, .138, 1.75), (-.400, .972, .600, .122, 1.8), (-.440, .905, .650, .100, 2))]), .01, (.045, .030))
    C.ball((0, -.01, .665), (.196, .30, .185), k=.06)   # belly
    C.loft(Spine.between([(-.17, .985, -.34, .72, .105), (-.27, 1.018, -.468, .80, .106), (-.36, 1.110, -.522, .885, .096), (-.46, 1.203, -.550, .975, .082), (-.555, 1.280, -.575, 1.055, .073), (-.635, 1.325, -.590, 1.110, .066)]), .09, (.03, .03))
    C.ball((.045, -.415, .715), (.070, .052, .100), k=.08)   # breast
    s = unit(P(0, -.50, -.866)); C.ball((.098, -.350, .815), (.046, .215, .098), (P(1, 0, 0), s, np.cross(s, P(1, 0, 0))), k=.08)   # shoulder blade
    C.ball((.112, -.285, .665), (.052, .105, .105), k=.05)   # upper arm
    # ---------- fore leg ----------
    fore = [(-.400, .860, -.240, .860, .020, .086), (-.440, .760, -.212, .760, .044, .098), (-.440, .680, -.205, .680, .060, .106), (-.418, .610, -.222, .610, .058, .108), (-.397, .535, -.250, .535, .049, .107), (-.381, .455, -.272, .455, .040, .106), (-.371, .385, -.286, .385, .034, .105), (-.370, .340, -.288, .340, .0355, .104), (-.370, .305, -.287, .302, .0365, .103),
            (-.361, .266, -.292, .262, .031, .102), (-.354, .228, -.298, .228, .0235, .101), (-.353, .168, -.298, .168, .0225, .100), (-.357, .126, -.290, .122, .0285, .100), (-.372, .092, -.314, .086, .0245, .100), (-.388, .062, -.324, .052, .029, .100)]
    global FORE, HIND; FORE = Spine.between(fore); C.loft(FORE, .060, (.04, .008)); C.loft(Spine.between([(-.389, .056, -.324, .052, .0300, .100, 2.2, 2.2), (-.398, .028, -.322, .028, .0325, .100, 2.2, 2.2), (-.408, -.010, -.320, -.010, .0355, .100, 2.2, 2.2)]), .005, (.006, .004))
    # ---------- hind leg ----------
    hind = [(.215, .930, .440, .915, .022, .070), (.185, .860, .490, .860, .056, .085), (.165, .770, .512, .800, .079, .098), (.168, .660, .512, .710, .080, .103), (.190, .580, .494, .622, .071, .106), (.240, .505, .474, .545, .057, .106), (.297, .447, .466, .482, .043, .103), (.343, .405, .476, .428, .0365, .101), (.371, .366, .481, .386, .0365, .100),
            (.386, .325, .468, .335, .0335, .100), (.399, .278, .456, .280, .0255, .100), (.401, .200, .453, .200, .0240, .100), (.398, .152, .456, .150, .0265, .100), (.388, .122, .458, .120, .0300, .100), (.370, .090, .432, .086, .0255, .100), (.353, .062, .422, .052, .0295, .100)]
    HIND = Spine.between(hind); C.loft(HIND, .070, (.07, .008)); C.ball((0, .455, .790), (.075, .050, .120), k=.05); C.loft(Spine.between([(.352, .056, .422, .052, .0295, .100, 2.2, 2.2), (.343, .028, .422, .028, .0320, .100, 2.2, 2.2), (.333, -.010, .423, -.010, .0345, .100, 2.2, 2.2)]), .005, (.006, .004))
    # ---------- what lies under the skin ----------
    X = lambda x, y, z: (x, y, z)
    for q, r, a in ((X(.112, -.455, .725), .045, .006), (X(.150, -.235, .610), .035, .006), (X(.150, .240, .950), (.030, .045, .032), .014), (X(.175, .165, .850), .065, -.008), (X(.150, .205, .590), .040, .008), (X(.105, .49, .840), .035, .008),
                    (X(.135, -.372, .312), .022, .004), (X(.104, -.283, .328), (.016, .014, .018), .006), (X(.104, .486, .392), .016, .004), (X(.070, .385, .372), .02, .003), (X(.100, -.292, .118), .016, .003), (X(.100, .459, .114), .016, .003), (X(.135, .40, .70), (.03, .05, .12), .006)): C.push(q, r, a)
    C.line([(.165, -.205, .900), (.172, -.200, .780), (.160, -.190, .680)], .036, -.006); C.line([(.110, -.300, .985), (.140, -.370, .850), (.140, -.440, .740)], .028, -.0022); C.line([(.150, .02, .56), (.170, .12, .60), (.170, .19, .68)], .035, -.008)
    for x in (.082, .126): C.line([(x, .430, .520), (x, .445, .460), (x, .452, .415)], .015, -.007); C.line([(x - .004, -.316, .245), (x - .004, -.316, .150)], .008, -.0045); C.line([(x - .004, .434, .290), (x - .004, .433, .160)], .008, -.0045)
    C.line([(0, .46, .935), (0, .27, 1.022), (0, .10, .988), (0, 0, .975), (0, -.12, .983), (0, -.27, 1.02)], .022, .006); C.line([(0, -.48, .60), (0, -.485, .74), (0, -.51, .84)], .030, -.012)
    C.line([(.075, -.51, .84), (.074, -.535, .94), (.072, -.555, 1.03)], .022, -.005)   # throat groove
    # ---------- head ----------
    top = [(-.005, -.012, -.095, .048), (.03, .004, -.115, .062), (.07, .015, -.128, .074), (.11, .020, -.136, .080), (.15, .018, -.138, .079), (.19, .012, -.134, .070), (.23, .006, -.124, .059), (.27, .003, -.112, .0505), (.31, .002, -.103, .0455), (.35, .002, -.097, .0450), (.39, .001, -.094, .0485), (.42, -.003, -.091, .0515), (.443, -.012, -.088, .0490), (.456, -.021, -.084, .0420)]
    low = [(.05, -.06, -.150, .036), (.09, -.07, -.196, .048), (.13, -.07, -.214, .054), (.17, -.07, -.217, .054), (.21, -.07, -.202, .048), (.25, -.07, -.177, .040), (.29, -.07, -.156, .035), (.33, -.07, -.142, .032), (.37, -.07, -.133, .033), (.405, -.074, -.128, .0350), (.430, -.079, -.121, .0320)]
    C.loft(Spine.between([(*H(t, a), *H(t, b), w * BIG, 0, 2.3, 2.2) for t, a, b, w in top]), .035, (.02, .013)); C.loft(Spine.between([(*H(t, a), *H(t, b), w * BIG, 0, 2.2, 2.2) for t, a, b, w in low]), .040, (.02, .013))
    C.ball(on_head(.036, .150, -.132), (.034, .084, .080), HEAD, .045)   # cheek
    C.ball(on_head(.0575, .154, -.046), (.0285, .042, .038), HEAD, .035)   # rim round the eye
    C.line([on_head(.071, .185, -.078), on_head(.060, .235, -.074), on_head(.050, .285, -.068)], .016, .0035)   # cheekbone
    for q, r, a in ((on_head(.062, .100, -.020), .018, -.006), (on_head(.080, .128, -.030), .016, .004), (on_head(.0, .22, .0), (.02, .06, .02), .002), (on_head(.052, .325, -.085), .024, -.002), (on_head(.0, .418, -.122), .024, .007), (on_head(.030, .452, -.052), .018, .003)): C.push(q, r, a, HEAD if np.ndim(r) else None)
    C.ball(on_head(.044, .030, -.018), (.026, .028, .030), HEAD, .022)   # root of the ear
    # ---------- eye, nostril, mouth ----------
    r, q = C.local(on_head(*EYE), .055, HEAD); u, v = q[1] * SLIT[0] + q[2] * SLIT[1], q[1] * OPEN[0] + q[2] * OPEN[1]
    lid = np.where(v > 0, LID[0], LID[1]) * np.clip(1 - (u / LID[2]) ** 2, 0, 1) ** .72; C.carve(r, np.maximum(np.maximum(np.abs(v) - lid, np.abs(u) - LID[2]), .001 - q[0]), .0022)
    L = lambda k, up: on_head(EYE[0] + .021 * (1 - .35 * k * k), *(np.array(EYE[1:]) + SLIT * k * .0275 + OPEN * up * (1 - .55 * k * k)))
    C.line([L(k, .0185) for k in np.linspace(-1, 1, 9)], .0042, -.0030); C.line([L(k, .0275) for k in np.linspace(-1, 1, 9)], .0070, .0028); C.line([L(k, -.0165) for k in np.linspace(-1, 1, 9)], .0046, -.0016); C.line([L(k, -.0245) for k in np.linspace(-1, 1, 9)], .0060, .0014)
    C.push(on_head(.040, .417, -.030), .021, .0045)   # nostril: a comma, open to the front and side
    n1, n2 = unit(P(0, .82, -.57)), unit(P(.86, .25, .44)); n2 = unit(n2 - n1 * (n1 @ n2)); C.ball(on_head(.0445, .4165, -.0255), (.0165, .0078, .013), np.array((n1, np.cross(n1, n2), n2)) @ HEAD, .005, True, .03)
    C.ball(on_head(.0375, .4065, -.0135), (.0085, .0050, .009), np.array((unit(P(-.4, .9, .1)), unit(P(.7, .3, -.6)), unit(P(.6, .2, .78)))) @ HEAD, .006, True, .03)
    C.line([on_head(*q) for q in MOUTH], .0040, -.0075)
    C.line([on_head(.020, .468, -.064), on_head(.038, .440, -.072), on_head(.045, .400, -.078)], .010, .0022); C.line([on_head(.018, .446, -.098), on_head(.034, .425, -.103), on_head(.038, .392, -.108)], .009, .0020)
    # ---------- tail and mane ----------
    C.loft(Spine([(.420, .925, .026, .026, .034, 0, 2, 2), (.462, .902, .026, .026, .033, 0, 2, 2), (.496, .866, .023, .023, .028, 0, 2, 2), (.516, .815, .0195, .0195, .024, 0, 2, 2), (.526, .740, .0165, .0165, .019, 0, 2, 2), (.531, .650, .0145, .0145, .016, 0, 2, 2), (.532, .580, .0135, .0135, .0145, 0, 2, 2)]), .030, (.02, .012))
    crest = Spine.between([(-.215, .995, -.24, .97, .008), (-.271, 1.043, -.30, .99, .0095), (-.352, 1.158, -.39, 1.08, .0100), (-.452, 1.261, -.49, 1.16, .0105), (-.547, 1.332, -.575, 1.23, .0105), (-.608, 1.357, -.620, 1.27, .0100)]); C.loft(crest, .022, (.012, .020), .05)
    f = C.d; f[:, :, C.z < .002] = np.maximum(f[:, :, C.z < .002], (.0 - C.z[C.z < .002])[None, None, :])   # flat soles
    return C

def ear(side, n=26, m=9):
    """One ear as a leaf that is rolled at its root: rows of (place, how far up, how far across, outside or inside)."""
    root = on_head(.045, .030, -.020) * (side, 1, 1); up = unit(P(side * .30, .10, .95)); front = unit(P(side * .34, -.94, 0)); front = unit(front - up * (front @ up)); wide = np.cross(up, front); rows = {}
    s = np.linspace(0, 1, n); w = curve((0, .10, .28, .48, .66, .82, .93, 1), (.040, .046, .052, .050, .041, .0265, .0135, .0025), s); roll = curve((0, .14, .32, .6, .85, 1), (2.55, 2.05, 1.40, 1.08, .80, .5), s); L = .245
    for inside in (0, 1):
        for i in range(n):
            for j in range(m):
                q = j / (m - 1) * 2 - 1; rad = w[i] / roll[i]; a = q * roll[i]; thick = (.0062 * (1 - q * q) ** .5 * (1 - .55 * s[i]) + .0004) * inside
                c = root + up * (L * s[i] - .012) + front * (.020 * s[i] ** 2 - .012 * np.sin(s[i] * np.pi)) - P(side * .018, 0, 0) * s[i] ** 2.2
                rows[inside, i, j] = c + wide * np.sin(a) * (rad - thick) + front * (rad * (1 - np.cos(a)) + thick * np.cos(a) - .45 * rad)
    return rows, n, m, L, w

# ---------- bones ----------
# name, parent, joint (x, y, z). Left is +x here. Limbs: joint at the trunk, knee or stifle, hock, fetlock.
BONES = [("body", None, (0, .02, .80)), ("neck1", 0, (0, -.330, .855)), ("neck2", 1, (0, -.398, .962)), ("neck3", 2, (0, -.467, 1.066)), ("neck4", 3, (0, -.533, 1.156)), ("head", 4, (0, -.592, 1.225)), ("jaw", 5, tuple(on_head(0, *HINGE))),
         ("earL", 5, tuple(on_head(.045, .030, -.012))), ("earR", 5, tuple(on_head(-.045, .030, -.012))), ("tail1", 0, (0, .478, .895)), ("tail2", 9, (0, .526, .770)), ("tail3", 10, (0, .531, .630))]
for _n, _s in (("L", 1), ("R", -1)): BONES += [("arm" + _n, 0, (_s * .106, -.300, .700)), ("knee" + _n, len(BONES), (_s * .103, -.328, .306)), ("foot" + _n, len(BONES) + 1, (_s * .100, -.324, .122))]
for _n, _s in (("L", 1), ("R", -1)): BONES += [("thigh" + _n, 0, (_s * .095, .300, .830)), ("shin" + _n, len(BONES), (_s * .107, .222, .585)), ("hock" + _n, len(BONES) + 1, (_s * .100, .428, .382)), ("toe" + _n, len(BONES) + 2, (_s * .100, .424, .126))]
# what it speaks and blinks with
BONES += [("lipUp", 5, tuple(on_head(0, .440, -.066))), ("lipLow", 6, tuple(on_head(0, .428, -.104))), ("lipL", 5, tuple(on_head(*CORNER))), ("lipR", 5, tuple(on_head(-CORNER[0], *CORNER[1:]))),
          ("tongue1", 6, tuple(on_head(0, .362, -.108))), ("tongue2", len(BONES) + 4, tuple(on_head(0, .402, -.101))), ("lidL", 5, tuple(on_head(*EYE))), ("lidR", 5, tuple(on_head(-EYE[0], *EYE[1:])))]
NUM = {b[0]: i for i, b in enumerate(BONES)}
_ss = lambda v, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))

def chain(at, joints, soft):
    """Shares of a row of bones along a limb: at = place along it, joints = where each next bone takes over."""
    k = [np.ones_like(at)] + [_ss(at, j - s, j + s) for j, s in zip(joints, soft)] + [np.zeros_like(at)]; return [k[i] - k[i + 1] for i in range(len(joints) + 1)]

def open_at(t): """0 at the corner of the mouth, 1 where the lips are free of each other."""; return _ss(t, CORNER[1] + .001, CORNER[1] + .034)
def jaw_share(t, h, side=0):
    """How much of the head goes with the lower jaw. side tells the lips apart where they touch: 1 above, -1 below."""
    v = h - gape(t); half = .5 * (1 - open_at(t)); band = np.interp(t, (.10, .30, CORNER[1], .42), (.048, .036, .024, .012)); up = np.where(side != 0, side > 0, v > 0)
    return np.where(up, half * (1 - _ss(v, 0, band)), 1 - half * (1 - _ss(-v, 0, band))) * _ss(t, .090, .260)
def lips(P, W, side=0, deep=0.):
    """Lips and corners of the mouth take over what moves with them. deep: 0 on the rim .. 1 far behind it."""
    y, z = P[:, 1] - POLL[0], P[:, 2] - POLL[1]; t, h = (y * FD[0] + z * FD[1]) / BIG, (y * FN[0] + z * FN[1]) / BIG; v = h - gape(t); up = np.where(side != 0, side > 0, v > 0); out = (1 - _ss(deep, 0, .32)) * (h < -.02) * (h > -.17) * (t > .30)
    near = .85 * np.exp(-((t - CORNER[1] - .003) ** 2 + v ** 2) / .022 ** 2) * _ss(np.abs(P[:, 0]) / BIG, .010, .030) * out
    for k, name in ((near * (P[:, 0] > 0), "lipL"), (near * (P[:, 0] <= 0), "lipR"), (up * _ss(t, .384, .448) * (1 - _ss(v, .004, .064)) * out, "lipUp"), (~up * _ss(t, .376, .436) * (1 - .4 * _ss(-v, .010, .040)) * out, "lipLow")): W *= (1 - k)[:, None]; W[:, NUM[name]] += k
    return W
def carry(P, side=0):
    """How much of every bone each point follows. (points, bones)"""
    P = np.asarray(P, float); x, y, z = P.T; X = np.abs(x); W = np.zeros((len(P), len(BONES)))
    J = np.array([(b[2][1], b[2][2]) for b in BONES[1:6]]); A = np.vstack(((-.195, .710), J, (-.70, 1.36))); u = np.r_[0, np.cumsum(np.linalg.norm(np.diff(A, axis=0), axis=1))]; best = np.full(len(P), 9.); at = np.zeros(len(P))
    for i in range(len(A) - 1):   # place along the line from the chest to the poll
        e = A[i + 1] - A[i]; n = np.linalg.norm(e); f = ((y - A[i, 0]) * e[0] + (z - A[i, 1]) * e[1]) / n ** 2; f = np.clip(f, -9 if i == 0 else 0, 9 if i == len(A) - 2 else 1); d = np.hypot(y - A[i, 0] - e[0] * f, z - A[i, 1] - e[1] * f); hit = d < best; best = np.where(hit, d, best); at = np.where(hit, u[i] + f * n, at)
    front = _ss(-y, .16, .30) * _ss(z, .66, .80); q = chain(at, u[1:6] + np.array((.070, .046, .024, .008, 0)), (.080, .072, .060, .052, .045)); q[1:] = [v * front for v in q[1:]]; ry, rz = y - POLL[0], z - POLL[1]; t, h = (ry * FD[0] + rz * FD[1]) / BIG, (ry * FN[0] + rz * FN[1]) / BIG
    on = _ss(t, .02, .09) * _ss(h, -.250, -.205); q = [v * (1 - on) for v in q]; q[5] = q[5] + on; q[0] = 1 - sum(q[1:]); W[:, 0:6] = np.stack(q, 1)
    jaw = W[:, 5] * jaw_share(t, h, side); W[:, 6] = jaw; W[:, 5] -= jaw
    for name, rows, ztop, zlow, js, soft in (("arm", FORE, .840, .600, (.306, .122), (.034, .020)), ("thigh", HIND, .930, .660, None, None)):
        for s, c in ((1, "L"), (-1, "R")):
            S, V, _ = rows.read(y, z); g = lambda a: np.interp(S, np.arange(rows.M), a); rho = np.hypot((s * x - g(rows.x)) / g(rows.w), V / np.where(V > 0, g(rows.up), g(rows.down))); k = _ss(-rho, -1.9, -1.15) * _ss(-z, -ztop, -zlow) * (s * x > 0); k = np.where(z < .44, (s * x > 0) & (np.abs(y - (-.33 if name == "arm" else .38)) < .2), k)
            i = NUM[name + c]; parts = chain(-z, [-v for v in js], soft) if js else None
            if not js:   # hind leg: the stifle turns the shin, then hock and fetlock
                shin = _ss(.60 - z + (y - .30) * -.35, -.035, .075); hock = _ss(-z, -.425, -.350); toe = _ss(-z, -.146, -.106); parts = [1 - shin, shin * (1 - hock), hock * (1 - toe), toe]
            W[:, i:i + len(parts)] = np.stack(parts, 1) * k[:, None]; W[:, 0:7] *= (1 - k)[:, None]
    tail = _ss(y + (.90 - z) * .55, .475, .535) * (X < .06) * _ss(-X, -.055, -.035) * _ss(y, .44, .50); a, b, c = chain(-z, (-.770, -.630), (.05, .05)); i = NUM["tail1"]; W[:, i:i + 3] = np.stack((a, b, c), 1) * tail[:, None]; keep = np.ones(len(BONES), bool); keep[i:i + 3] = False; W[:, keep] *= (1 - tail)[:, None]
    return W / W.sum(1, keepdims=True)
