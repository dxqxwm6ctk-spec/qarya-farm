"""Grandpa's left hand as clay: a farmer's hand with thick knuckles, sinews, veins and nails. The right one is its mirror image.
It is made in its own space: X towards the thumb (moved by OFF, so that it stays positive), Y out of the palm, Z from the wrist to the fingertips."""
import numpy as np
from sculpt import Clay, curve, unit
from human_form import J, HER
from jiddo_head import rod, run, V
OFF = .062; WRIST = J["handL"]
_f = unit(J["middleL1"] - WRIST); _n = unit(np.cross(J["middleL1"] - WRIST, J["indexL1"] - J["middleL1"])); _b = np.cross(_n, _f); _b = _b if _b @ (J["indexL1"] - J["middleL1"]) > 0 else -_b
AXES = np.array((_b, _n, _f))                                            # rows: thumb side, palm, fingers
def local(P): return (np.asarray(P, float) - WRIST) @ AXES.T + (OFF, 0, 0)
def world(L): return (np.asarray(L, float) - (OFF, 0, 0)) * ((.90, .88, .97) if HER else (1, 1, 1)) @ AXES + WRIST
def spin(L): return np.asarray(L, float) @ AXES                          # directions
at = {n: local(J[n]) for n in ("indexL1", "indexL2", "middleL1", "middleL2", "thumbL1", "thumbL2")}
def _chain(a, d0, lengths, bends, side=0.):
    """Joints of a finger: from a along d0, bent towards the palm at every joint."""
    P = [a]; d = unit(d0)
    for l, b in zip(lengths, bends): c, s = np.cos(b), np.sin(b); d = unit(np.array((d[0] + side, c * d[1] + s * d[2], -s * d[1] + c * d[2]))); P.append(P[-1] + d * l)
    return np.array(P)
_i = at["indexL2"] - at["indexL1"]; _m = at["middleL2"] - at["middleL1"]
FINGERS = [_chain(at["indexL1"], _i, (np.linalg.norm(_i), .0255, .0150), (0, .30, .16)), _chain(at["middleL1"], _m, (np.linalg.norm(_m), .0290, .0165), (0, .32, .18)),
           _chain(at["middleL1"] + (-.0200, .0015, -.0030), _m + (-.0035, .0030, 0), (.0460, .0270, .0160), (0, .34, .20)), _chain(at["middleL1"] + (-.0375, .0050, -.0095), _m + (-.0075, .0050, 0), (.0430, .0200, .0135), (0, .36, .20))]
_t = at["thumbL2"] - at["thumbL1"]; THUMB = np.array((at["thumbL1"] - (.0160, -.0010, .0230), at["thumbL1"], at["thumbL2"], at["thumbL2"] + unit(_t + (-.006, .004, .006)) * .0190))
RADII = [(.0108, .0092, .0098, .0082, .0084, .0076), (.0112, .0094, .0101, .0084, .0086, .0078), (.0106, .0089, .0095, .0080, .0081, .0074), (.0096, .0079, .0084, .0070, .0072, .0064)]
def nail(k):
    """Middle of a nail, its three directions (across, along, out of it) and its half sizes."""
    P = THUMB if k == 4 else FINGERS[k]; d = unit(P[-1] - P[-2]); palm = V(.72, .62, .10) * (-1, 1, 1) if k == 4 else V(0, 1, 0); out = unit(-(palm - d * (palm @ d))); a = unit(np.cross(d, out)); r = .0092 if k == 4 else RADII[k][-1]; w = (.0079 if k == 4 else r * .80); return P[-1] - d * (.0010 if k == 4 else .0012) + out * r * .86, np.array((a, d, out)), (w, w * 1.05, .0016)
def clay(fine=.0008):
    C = Clay(run(.012, .150, fine), run(-.030, .062, fine), run(-.052, .206, fine))
    for s in (-.0105, .0105): rod(C, ((OFF + s, .001, -.050, .0185), (OFF + s * 1.05, .001, -.012, .0180), (OFF + s * 1.3, .002, .010, .0170)), .012)
    for k, F in enumerate(FINGERS): a = F[0]; rod(C, ((OFF + (a[0] - OFF) * .42, .0005, .010, .0130), ((a[0] + OFF * .15 + (OFF * .85)) / 2 if False else OFF + (a[0] - OFF) * .75, .0010, .050, .0118), (*(a + (0, .0010, -.004)), .0112)), .014)
    C.ball((OFF + .0235, .0135, .0350), (.0155, .0135, .0310), k=.014); C.ball((OFF - .0235, .0095, .0430), (.0130, .0125, .0340), k=.014); C.ball((OFF + .002, .0085, .0830), (.0360, .0085, .0110), k=.012); C.push((OFF + .001, .0190, .0560), (.013, .012, .020), -.0045)
    rod(C, [(*p, r) for p, r in zip(THUMB[:2], (.0145, .0125))], .013); rod(C, [(*p, r) for p, r in zip((THUMB[1], (THUMB[1] + THUMB[2]) / 2, THUMB[2], (THUMB[2] + THUMB[3]) / 2, THUMB[3]), (.0124, .0106, .0113, .0104, .0092))], .006)
    C.ball(tuple((THUMB[1] + V(OFF + .020, .006, .080)) / 2), (.0125, .0070, .0200), k=.014)                       # the web between thumb and hand
    for F, R in zip(FINGERS, RADII): q = np.array((F[0], (F[0] + F[1]) / 2, F[1], (F[1] + F[2]) / 2, F[2], F[3])); rod(C, [(*p, r) for p, r in zip(q, R)], .0045); C.ball(tuple((F[0] + F[1]) / 2 + (0, R[1] * .45, -.004)), (R[1] * .80, R[1] * .62, .0125), k=.006); C.ball(tuple((F[1] + F[2]) / 2 + (0, R[3] * .45, 0)), (R[3] * .8, R[3] * .62, .0085), k=.005); C.ball(tuple(F[3] + (0, R[5] * .20, -.002)), (R[5] * .82, R[5] * .80, .0080), k=.004)
    def L(pts, size, high, n=15): P = np.array(pts, float); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; C.line(C.onto(curve(s, P, np.linspace(0, s[-1], n)), 0, 5)[0], size, high)
    def fade(pts, size, high, parts=4):
        """Deepest in the middle, running out at both ends."""
        P = np.array(pts, float); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
        for i in range(parts): w = .42 * (i + .3) / parts; L(curve(s, P, np.linspace(w, 1 - w, 13) * s[-1]), size, high / parts * 1.2, 15)
    back = lambda x, z: (x, -.0190, z)
    for F, r in zip(FINGERS, (.0085, .0092, .0085, .0076)):
        a = F[0]; C.ball(tuple(a + (0, -.0062, -.001)), (r, .0062, r * 1.05), k=.008); fade([back(OFF + (a[0] - OFF) * w, z) for w, z in ((.12, -.006), (.34, .016), (.62, .045), (.94, a[2] - .006))], .0034, .0012)      # knuckle and sinew
        for j, h in ((1, 1.), (2, .7)):       # folds over the joints, and creases inside
            d = unit(F[j + 1] - F[j - 1]); o = unit(V(0, -1, 0) + d * d[1]); x = np.cross(d, o); rr = .0100 if j == 1 else .0086
            for m in (-.0034, -.0012, .0012, .0034) if j == 1 else (-.0014, .0014): L([F[j] + d * (m + .0006 * abs(u)) + (o * np.cos(u) + x * np.sin(u)) * rr for u in np.linspace(-1.05, 1.05, 7)], .00075, -.00070 * h, 9)
            L([F[j] - o * rr * np.cos(u) + x * rr * np.sin(u) for u in np.linspace(-1.2, 1.2, 7)], .0009, -.0011, 9)
        d = unit(F[1] - F[0]); L([F[0] + d * .0205 + V(np.sin(u), np.cos(u), 0) * .0095 for u in np.linspace(-1.1, 1.1, 7)], .0010, -.0012, 9)
    # veins of a hand that has worked a lot
    wind = lambda pts, k: [back(OFF + x + .0016 * np.sin(z * 210 + k * 2.1) + .0008 * np.sin(z * 470 + k), z) for x, z in curve(np.linspace(0, 1, len(pts)), np.array(pts, float), np.linspace(0, 1, 17))]
    for k, (pts, h) in enumerate(((((.030, .002), (.020, .028), (.025, .050), (.013, .082)), .0010), (((-.014, -.050), (-.006, -.010), (-.015, .022), (-.011, .048), (-.030, .082)), .0011), (((.024, .046), (.033, .066), (.036, .092)), .0008), (((-.014, .018), (-.027, .042), (-.024, .074)), .0008), (((.008, -.052), (.013, -.015), (.020, .034)), .0009), (((-.011, .044), (.001, .064), (-.007, .090)), .0007))): fade(wind(pts, k), .0024, h)
    for pts, h in ((((.036, .062), (.014, .058), (.006, .034), (.010, .012)), -.0022), (((.034, .070), (.008, .066), (-.014, .056), (-.026, .046)), -.0018), (((-.036, .074), (-.014, .080), (.008, .088), (.014, .098)), -.0018)): fade([(OFF + x, .030, z) for x, z in pts], .0013, h * .8)       # lines of the palm
    d = unit(THUMB[3] - THUMB[1]); o = -unit(V(-.72, .62, .10)); x = np.cross(d, o)
    for m in (-.0034, -.0012, .0012, .0034): L([THUMB[2] + d * m + (o * np.cos(u) + x * np.sin(u)) * .0112 for u in np.linspace(-1, 1, 7)], .0008, -.0007, 9)
    for k in range(5):       # nails: a bed pressed in, and the plate on it
        c, A, s = nail(k); C.ball(tuple(c + A[2] * .0010), (s[0] * 1.16, s[1] * 1.14, .0024), A, k=.0010, cut=True); C.ball(tuple(c - A[2] * .0002), s, A, k=.0003)
    return C
