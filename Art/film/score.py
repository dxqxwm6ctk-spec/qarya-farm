"""The music of the store video, synthesised, no samples: 104 beats a minute, maqam Hijaz on D, oud, qanun, ney, strings, darbuka, riqq and clapping.
  python Art/film/score.py <out.wav>     13 bars of 2.308 s; cut.py puts the shots on the same bars."""
import sys, numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io import wavfile
R = 48000; BPM = 104; bl = 60 / BPM; bar = 4 * bl; T = 13 * bar + 1.0; r = np.random.default_rng(7)
HZ = {"D": 146.83, "Eb": 155.56, "F#": 185., "G": 196., "A": 220., "Bb": 233.08, "C": 261.63}
def hz(n): return HZ[n.rstrip("0123456789-")] * 2. ** (int(n[-1]) if n[-1].isdigit() else 0)
def tt(d): return np.arange(int(d * R)) / R
def filt(x, lo=None, hi=None): return sosfilt(butter(2, [lo, hi] if lo and hi else (lo or hi), "band" if lo and hi else "high" if lo else "low", fs=R, output="sos"), x)
buses = {k: np.zeros((int(T * R), 2)) for k in ("dry", "room", "hall")}
def put(x, at, vol=1., pan=0., bus="room"):
    i = int(at * R)
    if i >= int(T * R): return
    if i < 0: x = x[-i:]; i = 0
    x = x[:int(T * R) - i]; a = (pan + 1) * np.pi / 4; buses[bus][i:i + len(x)] += np.stack([x * np.cos(a), x * np.sin(a)], 1) * vol * 1.41
def string(f, d, bright=.6, damp=.996, det=(1, 1.0025), pick=.17):
    """Plucked string with a real pick position; two strings a course."""
    n = int(d * R); out = np.zeros(n)
    for q in det:
        p = R / (f * q); m = int(p); b = r.uniform(-1, 1, m); k = 1 + int(9 * (1 - bright)); b = np.convolve(np.tile(b, 3), np.ones(k) / k, "same")[m:2 * m]
        b = b - np.roll(b, int(m * pick)); rows = []
        for _ in range(n // m + 1): rows.append(b); b = damp * (.5 * b + .5 * np.roll(b, 1))
        x = np.concatenate(rows); y = np.arange(n) * (m + .5) / p; out += np.interp(y, np.arange(len(x)), x)
    a = tt(d)[:n]; return out * np.minimum(1, a / .002) * np.minimum(1, (d - a) / .06)
def oud(f, d=1.6, v=1.): x = string(f, d, .35 + .25 * v, .9955); a = tt(d); body = filt(x, 90, 1000) * 1.0 + x * .5; return body[:len(a)] * np.exp(-a[:len(body)] * 1.7) * v
def qanun(f, d=1.8, v=1.): x = string(f, d, .95, .9975, (1, 1.0015, .9985), .09); return filt(x, 250) * np.exp(-tt(d)[:len(x)] * 1.6) * v
def ney(f0, f1, d, v=1.):
    a = tt(d); g = np.clip(a / .10, 0, 1); f = f0 + (f1 - f0) * g ** 2; vib = 1 + .009 * np.sin(2 * np.pi * 5.3 * a) * np.clip((a - .25) / .4, 0, 1); ph = 2 * np.pi * np.cumsum(f * vib) / R
    s = np.sin(ph) + .28 * np.sin(2 * ph) + .22 * np.sin(3 * ph) + .06 * np.sin(5 * ph); br = filt(r.standard_normal(len(a)), f0 * 1.2, f0 * 4) * .22
    return (s + br) * np.clip(a / .07, 0, 1) * np.clip((d - a) / .12, 0, 1) * v
def strings(f, d, v=1., hi=2600):
    a = tt(d); s = 0
    for q in (-.10, -.05, 0, .06, .11): ph = f * 2 ** (q / 12) * (1 + .003 * np.sin(2 * np.pi * (4.7 + q) * a + q * 40)); s = s + ((np.cumsum(ph) / R + r.random()) % 1) * 2 - 1
    return filt(s / 5, 120, hi) * np.clip(a / .16, 0, 1) * np.clip((d - a) / .22, 0, 1) * v
def bass(f, d=.5, v=1.): a = tt(d); return np.tanh(1.8 * (np.sin(2 * np.pi * f * a) + .3 * np.sin(4 * np.pi * f * a))) * np.exp(-a * 3.4) * np.clip(a * 250, 0, 1) * np.clip((d - a) / .03, 0, 1) * v
def dum(v=1.): a = tt(.55); return v * (np.sin(2 * np.pi * (68 * a + 2.6 * (1 - np.exp(-a * 38)))) * np.exp(-a * 7.5) + .3 * np.sin(2 * np.pi * 151 * a) * np.exp(-a * 17) + .12 * filt(r.standard_normal(len(a)), 300, 2500) * np.exp(-a * 60))
def tak(v=1.): a = tt(.16); return v * (filt(r.standard_normal(len(a)), 1800, 7500) * np.exp(-a * 55) * 1.5 + .5 * np.sin(2 * np.pi * 640 * a) * np.exp(-a * 48) + .3 * np.sin(2 * np.pi * 1010 * a) * np.exp(-a * 60))
def riqq(v=1., d=.11): a = tt(d); return v * filt(r.standard_normal(len(a)), 6500) * (np.exp(-a * 38) + .3 * np.exp(-a * 14))
def clap(v=1.):
    out = np.zeros(int(.25 * R))
    for k in range(5): a = tt(.13); i = int((.004 * k + r.uniform(0, .010)) * R); out[i:i + len(a)] += filt(r.standard_normal(len(a)), 850, 3800) * np.exp(-a * 44) * r.uniform(.6, 1)
    return out * v
def big(v=1.): a = tt(2.2); return v * (np.sin(2 * np.pi * (43 * a + 4.5 * (1 - np.exp(-a * 20)))) * np.exp(-a * 2.6) + .3 * filt(r.standard_normal(len(a)), 60, 420) * np.exp(-a * 9))
def rise(d, v=1.): n = int(d * R); k = np.linspace(0, 1, n); x = r.standard_normal(n); return (filt(x, 400, 1600) * (1 - k) + filt(x, 2500, 9000) * k) * k ** 2.4 * v
def B(b, q=0.): return b * bar + q * bl
def groove(b, v=1., full=True):
    """Maqsum: dum tak - tak dum - tak -, with the fingers filling in."""
    for q, k in ((0, 1.), (2, .9)): put(dum(k), B(b, q), .62 * v, 0, "dry")
    for q, k in ((.5, .75), (1.5, .95), (3, 1.)): put(tak(k), B(b, q), .33 * v, .15)
    for q in np.arange(0, 4, .25):
        if q % 1 == .75 or (q % .5 == .25 and r.random() < .55): put(tak(.35), B(b, q) + r.uniform(0, .006), .22 * v, .3)
    if full:
        for q in np.arange(0, 4, .25): put(riqq((.9 if q % 1 == .5 else .45) * r.uniform(.85, 1.1)), B(b, q), .16 * v, -.35)
        for q in (1, 3): put(clap(), B(b, q), .30 * v, .05)
def line(b, text, inst, v=.4, pan=-.2, long=1.0, shift=0):
    q = 0
    for w in text.split():
        n, L = w.split(":"); L = float(L)
        if n != "-": put(inst(hz(n) * 2. ** shift, min(2.2, L * bl * long + .5)), B(b, q) + r.uniform(0, .006), v * r.uniform(.88, 1), pan)
        q += L
def chord(b, notes, bars=1., v=.10, hi=2400):
    for i, n in enumerate(notes): put(strings(hz(n), bars * bar + .15, 1, hi), B(b) - .05, v, (-.6, -.2, .25, .6)[i % 4], "hall")
# 0-2 the donkey speaks: a sly oud, plucked and dry
line(0, "D:1 -:.5 Eb:.5 F#:.5 -:.5 Eb:.5 D:.5", oud, .30, -.25); line(1, "D:1 -:.5 Eb:.5 F#:.5 G:.5 A:1", oud, .26, -.25)
for b, q in ((0, 1.5), (0, 3), (1, 1.5)): put(tak(.5), B(b, q), .16, .2)
put(rise(1.6 * bl), B(2) - 1.6 * bl, .10, 0, "hall")
# 2-5 the farm opens, everybody works
theme = ["D1:.5 D1:.5 C1:.5 Bb:.5 A:1 Bb:.5 A:.5", "G:.5 A:.5 Bb:.5 A:.5 G:.5 F#:.5 G:1", "F#:.5 G:.5 A:.5 G:.5 F#:.5 Eb:.5 D:1"]
roots = ["D", "G", "D"]; pads = [("D", "A", "D1", "F#1"), ("G", "Bb", "D1", "G1"), ("D", "F#", "A", "D1")]
put(big(1.), B(2), .55, 0, "hall")
for i in range(3):
    b = 2 + i; groove(b); line(b, theme[i], oud, .40, -.3); line(b, theme[i], qanun, .17, .35, shift=1); chord(b, pads[i], v=.085)
    for q, k in ((0, 1), (1.5, .6), (2, .9), (3.5, .6)): put(bass(hz(roots[i]) / 2, .5, k), B(b, q), .30, 0, "dry")
# 5-7 grandma: warm, the ney far behind her voice
chord(5, ("G", "Bb", "D1"), 1, .075, 1500); chord(6, ("D", "F#", "A"), 1, .075, 1500); line(5, "G:1 D1:1 Bb:1 D1:1", oud, .20, -.3); line(6, "D:1 A:1 F#:1 A:1", oud, .20, -.3)
put(ney(hz("A1") * .97, hz("A1"), bar * .9), B(5, .2), .045, .4, "hall"); put(ney(hz("G1"), hz("F#1"), bar * .8), B(6, .2), .045, .4, "hall")
for b in (5, 6):
    for q in (1.5, 3): put(tak(.4), B(b, q), .10, .2)
put(rise(2 * bl), B(7) - 2 * bl, .14, 0, "hall")
for k in range(8): put(tak(.3 + .08 * k), B(7) - (8 - k) * bl / 4, .26, .15)
# 7-9 the village comes back: everything plays
put(big(1.2), B(7), .6, 0, "hall"); put(big(.9), B(8), .4, 0, "hall")
for i, (th, root, pad) in enumerate((("D1:.5 Eb1:.5 F#1:1 Eb1:.5 D1:.5 C1:.5 Bb:.5", "D", ("D", "A", "D1", "F#1")), ("C1:.5 D1:.5 Bb:.5 C1:.5 A:.5 Bb:.5 A:.5 G:.5", "G", ("G", "Bb", "D1", "G1")))):
    b = 7 + i; groove(b, 1.1); line(b, th, oud, .42, -.3); line(b, th, qanun, .22, .35, shift=1); chord(b, pad, v=.12, hi=3600)
    for q in np.arange(0, 4, .5): put(bass(hz(root) / 2, .42, 1 if q % 1 == 0 else .65), B(b, q), .28, 0, "dry")
put(ney(hz("D1") * 2 * .97, hz("D1") * 2, bar * .95), B(7), .06, .3, "hall"); put(ney(hz("C1") * 2, hz("Bb1"), bar * .9), B(8), .06, .3, "hall")
# 9-11 grandpa in the saddle: the pace of a donkey
for b, th in ((9, "D:1 F#:.5 G:.5 A:1 G:.5 F#:.5"), (10, "G:1 F#:.5 Eb:.5 D:2")): line(b, th, oud, .24, -.3); chord(b, ("D", "A", "D1") if b == 9 else ("G", "Bb", "D1"), 1, .06, 1500)
for b in (9, 10):
    for q in np.arange(0, 4, 1): put(dum(.45), B(b, q), .28, 0, "dry"); put(tak(.35), B(b, q + .5), .13, .2)
put(rise(1.5 * bl), B(11) - 1.5 * bl, .12, 0, "hall")
# 11-13 home
put(big(1.3), B(11), .55, 0, "hall"); chord(11, ("D", "A", "D1", "F#1"), 1.0, .11, 3000); chord(12, ("D", "A", "D1", "A1"), 1.35, .10, 2600)
groove(11, .75, True); line(11, "D1:1 C1:.5 Bb:.5 A:.5 G:.5 F#:.5 Eb:.5", oud, .38, -.3); line(11, "D1:1 C1:.5 Bb:.5 A:.5 G:.5 F#:.5 Eb:.5", qanun, .2, .35, shift=1)
for q in (0, 1.5, 2, 3.5): put(bass(hz("D") / 2, .5), B(11, q), .28, 0, "dry")
put(big(1.0), B(12), .5, 0, "hall"); put(bass(hz("D") / 2, 1.4), B(12), .3, 0, "dry")
for i, n in enumerate(("D", "A", "D1", "F#1", "A1", "D2")): put(qanun(hz(n), 2.0), B(12) + i * .055, .24, -.4 + i * .16, "hall"); put(oud(hz(n) / 2, 2.0), B(12) + i * .03, .22, -.2)
def verb(x, d, bright): n = int(d * R); a = np.arange(n) / R; ir = np.stack([filt(r.standard_normal(n), 180, bright) * np.exp(-a * 6.9 / d) for _ in range(2)], 1); ir /= np.sqrt((ir ** 2).sum(0)); return np.stack([fftconvolve(x[:, c], ir[:, c])[:len(x)] for c in range(2)], 1)
mix = buses["dry"] + buses["room"] + .22 * verb(buses["room"], .7, 7000) + .75 * buses["hall"] + .55 * verb(buses["hall"], 2.4, 6000)
mix = np.stack([filt(mix[:, c], 32) for c in range(2)], 1); mix = np.tanh(mix / np.percentile(np.abs(mix), 99.8) * .95) * .9
wavfile.write(sys.argv[1], R, (mix * 32767).astype(np.int16))
print("bar", round(bar, 4), "length", round(T, 2), "loud", [round(20 * np.log10(np.sqrt((mix[int(b * bar * R):int((b + 1) * bar * R)] ** 2).mean()) + 1e-9), 1) for b in range(13)])
