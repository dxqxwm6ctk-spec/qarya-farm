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
