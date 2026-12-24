"""Synthesises all audio, no samples. Run: blender -b --factory-startup -P Art/build_audio.py -- <output folder>"""
import numpy as np, os, sys, wave
OUT = sys.argv[sys.argv.index("--") + 1]; SR = 32000; rng = np.random.default_rng(4)
def save(name, x, peak=.8):
    x = x / max(1e-9, np.abs(x).max()) * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x * 32767).astype("<i2").tobytes())
    print("AUDIO", name, round(len(x) / SR, 1), "s", flush=True)
def t(d): return np.arange(int(d * SR)) / SR
def smooth(x, n): return np.convolve(x, np.ones(n) / n, "same")
def pluck(f, d, bright=.5):
    """Karplus-Strong string, two slightly detuned strings per course like an oud."""
    out = np.zeros(int(d * SR))
    for det in (1, 1.003):
        n = int(SR / (f * det)); b = smooth(rng.uniform(-1, 1, n), 2 + int(4 * (1 - bright))); m = len(out) // n + 1; rows = [b]
        for _ in range(m - 1): b = .997 * (.5 * b + .5 * np.roll(b, 1)); rows.append(b)
        out += np.concatenate(rows)[:len(out)]
    a = np.arange(len(out)) / SR
    return out * np.exp(-a * 1.5) * np.minimum(1, a / .003) * np.minimum(1, (d - a) / .05)
def put(buf, x, at):
    i = np.arange(int(at * SR), int(at * SR) + len(x)) % len(buf); np.add.at(buf, i, x)   # wraps, so the loop is seamless
# Oud melody in maqam Hijaz on D
N = {"A": 110, "D": 146.83, "Eb": 155.56, "F#": 185, "G": 196, "a": 220, "bb": 233.08, "c": 261.63, "d": 293.66, "eb": 311.13, "f#": 369.99}
beat = .42; song = ("D:2 Eb:1 F#:1 G:2 F#:1 Eb:1 F#:2 Eb:1 D:1 D:4 a:2 bb:1 a:1 G:2 F#:1 G:1 a:3 G:1 F#:4 "
  "d:2 c:1 bb:1 a:2 G:1 a:1 bb:1 a:1 G:1 F#:1 G:4 F#:1 G:1 a:1 G:1 F#:1 Eb:1 D:1 Eb:1 F#:2 Eb:2 D:4")
notes = [(n.split(":")[0], int(n.split(":")[1])) for n in song.split()]; beats = sum(b for _, b in notes); buf = np.zeros(int(beats * beat * SR)); p = 0
for n, b in notes:
    put(buf, pluck(N[n] * 2, min(2.4, b * beat + .9)) * rng.uniform(.75, 1), p * beat + rng.uniform(0, .012))
    if b >= 3:
        for k in range(1, b): put(buf, pluck(N[n] * 2, .8) * .35, (p + k) * beat)
    p += b
for k in range(0, beats, 4): put(buf, pluck(N["D"] if (k // 4) % 4 != 2 else N["G"] / 1, 2.8, .1) * .8, k * beat)
for k in range(beats):   # soft frame drum
    if k % 8 in (0, 3, 4, 6):
        a = t(.3); put(buf, np.sin(2 * np.pi * (75 + 45 * np.exp(-a * 40)) * a) * np.exp(-a * 14) * (.55 if k % 4 == 0 else .3), k * beat)
wet = buf.copy()
for d, g in ((.11, .25), (.23, .18), (.37, .12), (.53, .07)): wet += np.roll(smooth(buf, 6), int(d * SR)) * g
save("music", wet, .7)
# Ambience: wind plus birds
L = 20; n = L * SR; f = np.fft.rfftfreq(n, 1 / SR); spec = np.fft.rfft(rng.normal(size=n)) * (f > 60) / np.maximum(f, 60) ** 1.1
wind = np.fft.irfft(spec, n); wind /= np.abs(wind).max(); wind *= .5 + .3 * np.sin(2 * np.pi * np.arange(n) / n * 2) + .2 * np.sin(2 * np.pi * np.arange(n) / n * 5)
amb = wind * .5
for _ in range(16):
    at, base = rng.uniform(0, L), rng.uniform(2600, 4600)
    for k in range(rng.integers(2, 6)):
        a = t(rng.uniform(.06, .13)); fr = base * (1 + .25 * np.sin(np.pi * a / a[-1]) * rng.choice([-1, 1]))
        put(amb, np.sin(2 * np.pi * np.cumsum(fr) / SR) * np.sin(np.pi * a / a[-1]) ** 2 * rng.uniform(.05, .16), at + k * .15)
save("ambience", amb, .5)
a = t(.2); save("plant", np.sin(2 * np.pi * (170 + 260 * a / .2) * a) * np.exp(-a * 22) + smooth(rng.normal(size=len(a)), 12) * np.exp(-a * 30) * .9)
a = t(.32); sw = np.diff(rng.normal(size=len(a) + 1)) * np.sin(np.pi * np.minimum(1, a / .16)) ** 2 * .22; put(sw, pluck(587.3, .3) * .5, 0); save("harvest", sw)
x = np.zeros(int(.8 * SR))
for i, fr in enumerate((1318, 1760, 2093, 2637)):
    a = t(.45); put(x, (np.sin(2 * np.pi * fr * a) + .4 * np.sin(2 * np.pi * fr * 2.76 * a)) * np.exp(-a * 11), i * .065)
save("coins", x, .6)
a = t(.18); save("deny", np.sin(2 * np.pi * 150 * a) * np.exp(-a * 18), .5)
x = np.zeros(int(2.2 * SR))   # level up: rising Hijaz run on the oud, then a chord
for i, n in enumerate(("D", "F#", "a", "d")): put(x, pluck(N[n] * 2, 1.3, .8), i * .11)
for n in ("D", "a", "d", "f#"): put(x, pluck(N[n] * 2, 1.6, .8) * .8, .5)
save("levelup", x, .75)
# ---------- batch 1: places and people ----------
def noise(d): return rng.normal(size=int(d * SR))
def band(x, lo, hi):
    f = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(np.fft.rfft(x) * np.exp(-((np.log(np.maximum(f, 1)) - np.log(math_sqrt(lo * hi))) / np.log(hi / lo)) ** 2 * 4), len(x))
def math_sqrt(v): return float(np.sqrt(v))
a = t(.12); save("step", band(noise(.12), 150, 900) * np.exp(-a * 45) + .5 * np.sin(2 * np.pi * 90 * a) * np.exp(-a * 50), .5)
def cluck(base, d):
    a = t(d); fr = base * (1 + .5 * np.sin(np.pi * a / d)); ph = 2 * np.pi * np.cumsum(fr) / SR; return (np.sin(ph) + .6 * np.sin(2 * ph) + .4 * np.sin(3 * ph)) * np.sin(np.pi * a / d) ** 1.5
x = np.zeros(int(.9 * SR))
for i, (b_, d) in enumerate(((420, .09), (450, .08), (430, .09), (620, .26))): put(x, cluck(b_, d) * (.5 if i < 3 else 1), i * .15)
save("cluck", x, .5)
L = 4; n = L * SR; loop = 1 - np.abs(np.linspace(-1, 1, n)) ** 30
fire = band(noise(L), 60, 500) * .5
for _ in range(90): put(fire, band(noise(.03), 1500, 6000) * np.exp(-t(.03) * 160) * rng.uniform(.5, 4), rng.uniform(0, L))
save("fire", fire, .6)
stone = band(noise(L), 50, 260) * (.7 + .3 * np.sin(2 * np.pi * 2 * np.arange(n) / n * 2)) + band(noise(L), 700, 2200) * .14 * (.5 + .5 * np.sin(2 * np.pi * 6 * np.arange(n) / n)); save("stone", stone, .6)
water = band(noise(L), 500, 3500) * .35
for _ in range(120): a = t(.06); f0 = rng.uniform(500, 1500); put(water, np.sin(2 * np.pi * (f0 + 900 * a / .06) * a) * np.exp(-a * 60) * rng.uniform(.1, .5), rng.uniform(0, L))
save("water", water, .5)
x = np.zeros(int(1.3 * SR))
for i, n_ in enumerate(("a", "d", "f#")): put(x, pluck(N[n_] * 2, 1.0, .9), i * .09)
save("goal", x, .6)
a = t(.05); save("click", np.sin(2 * np.pi * 900 * a) * np.exp(-a * 120) + .3 * noise(.05) * np.exp(-a * 200), .35)
# Night: a slow ney over a drone, same maqam
def ney(f, d):
    a = t(d); vib = 1 + .006 * np.sin(2 * np.pi * 5 * a) * np.minimum(1, a / .5); ph = 2 * np.pi * np.cumsum(f * vib) / SR
    env = np.minimum(1, a / .14) * np.minimum(1, (d - a) / .25); return (np.sin(ph) + .28 * np.sin(2 * ph) + .1 * np.sin(3 * ph) + band(rng.normal(size=len(a)), f, f * 3) * .12) * env
song = "D:4 Eb:2 F#:2 G:6 F#:2 Eb:4 D:4 a:4 bb:2 a:2 G:4 F#:4 Eb:2 F#:2 D:8"; notes = [(q.split(":")[0], int(q.split(":")[1])) for q in song.split()]; beat = .62; beats = sum(b for _, b in notes); buf = np.zeros(int(beats * beat * SR)); p = 0
for q, b in notes: put(buf, ney(N[q] * 2, b * beat + .15) * .55, p * beat); p += b
for k in range(0, beats, 4): put(buf, pluck(N["D"], 3, .05) * .5, k * beat); put(buf, pluck(N["a"], 2.4, .05) * .25, (k + 2) * beat)
wet = buf.copy()
for d, g in ((.17, .35), (.31, .28), (.53, .2), (.83, .13)): wet += np.roll(smooth(buf, 8), int(d * SR)) * g
save("music_night", wet, .6)
# ---------- batch 2 ----------
x = band(noise(.5), 600, 5000) * np.exp(-t(.5) * 9)
for _ in range(14): a = t(.05); put(x, np.sin(2 * np.pi * (rng.uniform(600, 1400) + 12000 * a) * a) * np.exp(-a * 70) * .8, rng.uniform(0, .35))
save("splash", x, .5)
a = t(.75); vib = 1 + .035 * np.sign(np.sin(2 * np.pi * 9 * a)); ph = 2 * np.pi * np.cumsum((330 - 60 * a) * vib) / SR
bleat = sum(np.sin(k * ph) / k ** .8 * (1.6 if k in (2, 3, 4) else .7) for k in range(1, 9)) * np.minimum(1, a / .05) * np.minimum(1, (.75 - a) / .2)
save("sheep", band(bleat, 250, 2600), .45)
# ---------- batch 3 ----------
x = np.zeros(int(.35 * SR)); put(x, pluck(N["a"] * 2, .3, .3), 0); put(x, pluck(N["d"] * 2, .25, .3) * .5, .05); save("talk", x, .4)
x = np.zeros(int(1.1 * SR))
for k in range(4): a = t(.12); put(x, (band(noise(.12), 700, 3200) * 2 + np.sin(2 * np.pi * 240 * a)) * np.exp(-a * 50) * (1 if k % 2 == 0 else .7), .05 + k * .22)
save("build", x, .6)
x = np.zeros(int(2.4 * SR))
for i, n_ in enumerate(("d", "f#", "a", "d")): put(x, pluck(N[n_] * (4 if i == 3 else 2), 1.6, .9) * .7, .12 * i)
put(x, ney(N["d"], 2.0) * .35, .2); save("photo", x, .5)
x = np.zeros(int(3.4 * SR))
for n_ in ("D", "a", "d", "f#"): put(x, ney(N[n_] * 2, 3.0) * .4, 0)
for i, n_ in enumerate(("D", "a", "d", "f#", "a")): put(x, pluck(N[n_] * 2, 2.0, .8), .5 + i * .16)
save("moment", x, .6)
# ---------- batch 4 ----------
a = t(3); hum = sum(np.sin(2 * np.pi * (f_ + 6 * np.sin(2 * np.pi * (1 / 3) * k_ * a)) * a) * (.6 + .4 * np.sin(2 * np.pi * k_ / 3 * a)) for f_, k_ in ((210, 1), (233, 2), (187, 3))); save("bees", band(hum + .15 * noise(3), 150, 900), .4)
x = band(noise(3), 200, 1400) * .25
for _ in range(70): b_ = t(.09); put(x, np.sin(2 * np.pi * (rng.uniform(160, 380) + 700 * b_) * b_) * np.exp(-b_ * 40) * rng.uniform(.2, .8), rng.uniform(0, 3))
save("pot", x, .5)
a = t(1.6); horn = sum(np.sin(2 * np.pi * f_ * a) + .5 * np.sin(4 * np.pi * f_ * a) + .3 * np.sin(6 * np.pi * f_ * a) for f_ in (311, 392)) * (np.minimum(1, a / .02) * ((a < .35) | ((a > .5) & (a < 1.3)))); save("horn", smooth(horn, 6), .4)
a = t(3); save("engine", band(np.sign(np.sin(2 * np.pi * 42 * a)) * (.7 + .3 * np.sin(2 * np.pi * 14 * a)) + .3 * noise(3), 40, 400), .4)
x = np.zeros(int(.7 * SR)); put(x, pluck(N["f#"] * 4, .5, .6) * .6, 0); put(x, pluck(N["a"] * 4, .5, .6) * .6, .1); save("love", x, .4)
a = t(1.5); f0 = np.where(a % .5 < .25, 640, 330); ph = 2 * np.pi * np.cumsum(f0 * (1 + .03 * np.sin(2 * np.pi * 30 * a))) / SR; save("donkey", band(sum(np.sin(k * ph) / k for k in range(1, 7)) * np.sin(np.pi * np.minimum(1, (a % .5) / .45)) * np.exp(-a * .6), 250, 2200), .35)
