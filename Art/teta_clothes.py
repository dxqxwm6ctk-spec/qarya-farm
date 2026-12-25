"""Grandma's clothes, cut to her body with the tools of jiddo_clothes.py and let hang: the skirt and the bodice of her black robe, and the white cloth over her hair.
Run with WHO=teta: blender -b --factory-startup -P Art/teta_clothes.py -- robe bodice veil     -> Logs/teta/<piece>.npz"""
import os; os.environ["WHO"] = "teta"
import bpy, numpy as np, sys, math, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); import human_form as H, jiddo_clothes as T
from sculpt import curve, unit
T.COAT = [(.880, -.146, .172, .210), (.960, -.164, .164, .210), (1.010, -.178, .152, .203), (1.060, -.178, .144, .200), (1.120, -.178, .134, .192), (1.190, -.182, .126, .178), (1.240, -.186, .128, .176), (1.290, -.172, .134, .178), (1.340, -.140, .140, .180), (1.390, -.106, .138, .166), (1.430, -.080, .126, .126), (1.470, -.066, .108, .088), (1.510, -.066, .096, .078)]
T.GAP = [(.70, -1.), (1.52, -1.)]; T.HIP = 1.018; T.SLEEVE = .0215; T.HALF, T.CROWN = .80, .120
robe = T.robe
def bodice(): T.jacket()
# Where the front edge of the white cloth runs: metres from its middle -> forehead, temple, cheek, under the chin, and out over the breast.
EDGE = [(0, 0, -.099, 1.664), (.045, .044, -.080, 1.662), (.085, .071, -.050, 1.640), (.125, .078, -.046, 1.602), (.175, .077, -.048, 1.552), (.225, .066, -.055, 1.505), (.275, .042, -.074, 1.472), (.320, -.016, -.094, 1.452), (.400, .066, -.150, 1.395), (.500, .125, -.182, 1.310)]
def veil():
    C = H.body(.006); A, F = T.triangle(.0088); a, b = A[:, 0] + .004, A[:, 1] - T.CROWN; P = np.c_[a, b, np.full(len(A), 1.728)]; r = np.hypot(a, b); P[:, 2] -= .10 * np.clip(r - .06, 0, None) ** 2; bp, bf = C.skin(); T.solid("body", bp, bf, .003, 40); j = T.load("jacket"); T.solid("jacket", j["P"], j["F"], .004, 14); flat = np.c_[a, b, np.zeros(len(a))]
    S = T.hang("veil", P, F, np.where(r < .022, .8, 0), 60, stiff=18, bend=.8, mass=.20, air=2.0, quality=5, gap=.003, own=.004, rest=flat, shear=2.5, still=.0015)
    # Drawn round the face and crossed under the chin.
    E = np.array(EDGE); s = np.sign(A[:, 0]); m = np.abs(A[:, 0]); goal = curve(E[:, 0], E[:, 1:], np.clip(m, 0, .5)); goal[:, 0] *= np.where(s == 0, 1, s); goal[:, 1] += np.where((s < 0) & (m > .24), .005, 0); deep = A[:, 1]
    back = np.interp(m, (0, .08, .22, .30, .5), (.95, .80, .75, .35, .2)); goal[:, 1] += deep * back; goal[:, 2] += deep * np.interp(m, (0, .06, .14, .30), (.30, .15, 0, 0)); goal[:, 0] += s * deep * np.interp(m, (0, .1, .25, .32, .5), (0, .10, .35, .75, .8))
    w = np.clip(1 - deep / .055, 0, 1) * np.interp(m, (0, .34, .50, .52), (1, 1, .5, 0)); goal = S * (1 - (w > 0)[:, None]) + goal * (w > 0)[:, None]; hold = np.where(w > .3, .92 * w, 0); hold = np.maximum(hold, np.where(r < .022, .8, 0)); print("drawn", int((w > .3).sum()), "places")
    for o in list(bpy.data.objects):
        if o.name == "veil": bpy.data.objects.remove(o, do_unlink=True)
    Q = T.hang("veil", S, F, hold, 55, stiff=18, bend=1.0, mass=.20, air=2.5, quality=6, gap=.003, own=.004, rest=flat, shear=2.5, pull=(goal, 25), still=.0008); T.keep("shemagh", Q, [f if len(f) == 4 else [*f, f[-1]] for f in F], uv=A, flat=A)
if __name__ == "__main__":
    for w in sys.argv[sys.argv.index("--") + 1:]:
        T.fresh(); t = time.time()
        if w.startswith("shot:"): T.shot(w[5:].split("@")[0].split("+"), os.path.join(T.OUT, "look"), T.VIEWS.get(w[5:].split("@")[-1], T.VIEWS["all"]))
        else: globals()[w]()
        print(f"DONE {w} {time.time() - t:.0f} s", flush=True)
