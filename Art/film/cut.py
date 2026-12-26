"""Joins the filmed shots into the store video, on the bars of the music, with the speech, the sounds of the game and Arabic captions.
  python Art/film/cut.py iphone|ipad <out.mp4>      needs film.sh (the shots) and score.py (the music) first"""
import sys, os, subprocess, tempfile, numpy as np
from math import gcd
from scipy.io import wavfile
from scipy.signal import resample_poly, butter, sosfilt, fftconvolve
from scipy.ndimage import maximum_filter1d, uniform_filter1d
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))).replace("\\", "/"); CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
kind, OUT = sys.argv[1:3]; W, H = {"iphone": (1920, 886), "ipad": (1600, 1200)}[kind]; FILM = os.environ.get("FILM", "C:/Users/USER/voice-tools/film"); D = f"{FILM}/{kind}/"
FPS = 30; R = 48000; BAR = 4 * 60 / 104; END = 897; AT = lambda b: min(END, round(b * BAR * FPS))
# shot, first bar, last bar, second of the clip it starts with
SHOTS = [("donkey", 0, 2, .45), ("reveal", 2, 3, .9), ("harvest", 3, 4, .35), ("mill", 4, 4.5, 2.7), ("press", 4.5, 5, 1.4), ("knead", 5, 5.5, .8), ("teta", 5.5, 7, .2), ("repair", 7, 8, 2 - BAR / 2),
         ("snow", 8, 8.5, .8), ("feast", 8.5, 9, .8), ("ride", 9, 10, .3), ("home", 10, 13, .1)]
# words, first bar, last bar, kind. The speech is found by its shot.
SAID = {"donkey": ("donkey_line_0", "يا صاحبي! أنا مش حمار، أنا <b>تكسي القرية!</b>"), "teta": ("teta_line_0", "أكلت إشي يا حبيبي؟ <b>وجهك أصفر، تعال كول!</b>"),
        "ride": ("jiddo_line_2", "شايف هالأرض؟ <b>كل حجر فيها بيعرفني.</b>"), "home": ("jiddo_line_0", "أهلا وسهلا يا ابني، <b>نوّرت المزرعة.</b>")}
TEXT = [("مزرعة جدّك بتستنّاك", 2.1, 3), ("ازرع واحصد", 3.05, 4), ("واعصر زيتك", 4.05, 5), ("رجّع الحياة للقرية", 7.05, 8), ("أربع فصول", 8.03, 8.5), ("وليالي رمضان", 8.53, 9)]
TITLE = (11.55, 13)
u = H / 886 if kind == "iphone" else W / 1500
CSS = f"""@font-face{{font-family:D;font-weight:700;src:url('file:///C:/Windows/Fonts/DUBAI-BOLD.TTF')}}@font-face{{font-family:D;font-weight:500;src:url('file:///C:/Windows/Fonts/DUBAI-MEDIUM.TTF')}}
*{{margin:0;box-sizing:border-box}}html,body{{width:{W}px;height:{H}px;overflow:hidden;background:transparent}}body{{direction:rtl;font-family:D;color:#fffaf0;position:relative}}
.cap{{position:absolute;right:{84*u}px;bottom:{66*u}px;font-weight:700;font-size:{104*u}px;line-height:1.25;text-shadow:0 {3*u}px {26*u}px rgba(20,10,2,.75),0 {2*u}px {4*u}px rgba(20,10,2,.55)}}
.cap i{{display:block;width:{92*u}px;height:{7*u}px;border-radius:9px;background:#ffc24a;margin-top:{4*u}px;box-shadow:0 2px 10px rgba(20,10,2,.5)}}
.left{{right:auto;left:{84*u}px}}
.high{{bottom:{230*u}px}}
.say{{position:absolute;left:0;right:0;bottom:{54*u}px;text-align:center;font-weight:500;font-size:{58*u}px;line-height:1.35;text-shadow:0 {2*u}px {18*u}px rgba(20,10,2,.85),0 {2*u}px {4*u}px rgba(20,10,2,.65)}}.say b{{font-weight:700;color:#ffd36b}}
.shade{{position:absolute;left:0;right:0;bottom:0;height:46%;background:linear-gradient(to top,rgba(24,12,4,.62),rgba(24,12,4,.26) 45%,transparent)}}
.dim{{position:absolute;inset:0;background:radial-gradient(ellipse at 50% 46%,rgba(24,12,4,.42),rgba(24,12,4,.16) 40%,transparent 75%)}}
.name{{position:absolute;left:0;right:0;top:40%;transform:translateY(-50%);text-align:center}}.name h1{{font-weight:700;font-size:{250*u}px;line-height:1.02;color:#fff3d2;text-shadow:0 {5*u}px {40*u}px rgba(20,10,2,.8),0 {3*u}px {6*u}px rgba(20,10,2,.6)}}
.name h2{{font-weight:500;font-size:{80*u}px;line-height:1.5;color:#ffd36b;text-shadow:0 {3*u}px {22*u}px rgba(20,10,2,.85)}}"""
tmp = tempfile.mkdtemp().replace("\\", "/")
def page(name, body):
    open(f"{tmp}/{name}.html", "w", encoding="utf-8").write(f"<!DOCTYPE html><meta charset=utf-8><style>{CSS}</style><body>{body}")
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--mute-audio", "--hide-scrollbars", "--allow-file-access-from-files", "--force-device-scale-factor=1", "--default-background-color=00000000", f"--user-data-dir={tmp}/u",
                    f"--window-size={W},{H}", f"--screenshot={tmp}/{name}.png", f"file:///{tmp}/{name}.html"], check=True, capture_output=True); return f"{tmp}/{name}.png"

# ---- the sound
mono = lambda x: np.stack([x, x], 1); hp = lambda x, f: sosfilt(butter(2, f, "high", fs=R, output="sos"), x, axis=0)
n = END * R // FPS; sr, music = wavfile.read(f"{FILM}/score.wav"); music = np.pad(music / 32768., ((0, max(0, n - len(music))), (0, 0)))[:n]; sfx = np.zeros((n, 2)); speech = np.zeros((n, 2)); says = []
for name, a, b, cut in SHOTS:
    s = np.fromfile(D + name + ".f32", np.float32).reshape(-1, 2); i, j = AT(a) * R // FPS, AT(b) * R // FPS; s = s[int(cut * R):int(cut * R) + j - i]; f = np.minimum(1, np.minimum(np.arange(len(s)), np.arange(len(s))[::-1]) / (R * .06))[:, None]; sfx[i:i + len(s)] += s * f
    if name in SAID:
        clip, words = SAID[name]; fr = int(open(D + name + ".txt", encoding="utf-8").read().split()[0]); sr, v = wavfile.read(f"{ROOT}/Assets/Audio/voices/{clip}.wav"); v = v / (32768. if v.dtype == np.int16 else 1.); g = gcd(R, sr); v = hp(resample_poly(v, R // g, sr // g), 85)
        env = np.sqrt(uniform_filter1d(v ** 2, int(.03 * R))) + 1e-4; v = v * np.minimum(6, (env / .16) ** -.35); v = v / np.sqrt((v[env > .02] ** 2).mean()) * .17
        t = AT(a) / FPS + fr / FPS - cut; k = int(t * R); m = min(len(v), n - k); speech[k:k + m] += mono(v[:m]); says.append((words, t, t + len(v) / R)); print(f"{name}: speech {t:.2f}-{t + len(v) / R:.2f}, shot {AT(a)/FPS:.2f}-{AT(b)/FPS:.2f}")
rng = np.random.default_rng(3); L = int(.5 * R); room = np.stack([rng.standard_normal(L) * np.exp(-np.arange(L) / R * 13) for _ in range(2)], 1); room = hp(room, 300); room /= np.sqrt((room ** 2).sum(0)); speech += .07 * np.stack([fftconvolve(speech[:, c], room[:, c])[:n] for c in (0, 1)], 1)
talk = maximum_filter1d((np.abs(speech[:, 0]) > .02).astype(float), int(.5 * R)); talk = uniform_filter1d(talk, int(.22 * R))[:, None]
sfx = hp(sfx, 60); sfx *= .10 / max(.02, np.sqrt((sfx ** 2).mean())) * .55
end = np.clip((n - np.arange(n)) / (.5 * R), 0, 1)[:, None] ** .7; mix = (music * .62 * (1 - .66 * talk) + np.tanh(sfx) * (1 - .5 * talk) + speech * 1.5) * end
wavfile.write(f"{tmp}/mix.wav", R, (np.tanh(mix / 1.1) * 32000).astype(np.int16))

# ---- the picture
ins = []; fc = []; k = 0
def add(*a): global k; ins.extend(a); k += 1; return k - 1
for name, a, b, cut in SHOTS:
    q = add("-i", D + name + ".mp4"); f0 = round(cut * FPS); c = AT(b) - AT(a); fc.append(f"[{q}:v]trim=start_frame={f0}:end_frame={f0 + c},setpts=PTS-STARTPTS,fps={FPS},settb=1/{FPS}[s{q}]")
fc.append("".join(f"[s{i}]" for i in range(k)) + f"concat=n={k}:v=1,eq=contrast=1.05:saturation=1.06:gamma=1.01,unsharp=5:5:0.35[v]"); last = "v"
def over(png, t0, t1, slide=0, fin=.22, fout=.18):
    global last
    q = add("-loop", "1", "-r", str(FPS), "-t", f"{t1 - t0:.3f}", "-i", png); o = f"o{q}"; e = f"pow(1-min(1,(t-{t0:.3f})/0.42),3)"
    fade = f"fade=in:st=0:d={fin}:alpha=1" + (f",fade=out:st={t1 - t0 - fout:.3f}:d={fout}:alpha=1" if fout else "")
    fc.append(f"[{q}:v]format=rgba,{fade},setpts=PTS+{t0:.3f}/TB[{o}i];[{last}][{o}i]overlay=0:'{slide * u:.0f}*{e}':eval=frame:eof_action=pass[{o}]"); last = o
shade = page("shade", "<div class=shade></div>")
for i, (w, a, b) in enumerate(TEXT): t0, t1 = a * BAR, AT(b) / FPS; high = ("", "high", "left")[i] if i < 3 else ""; high == "high" or over(shade, t0, t1, 0, .15, .1); over(page(f"c{i}", f"<div class='cap {high}'>{w}<i></i></div>"), t0, t1, 70, .2, .1)
for i, (w, a, b) in enumerate(says): over(shade, a - .1, b + .25); over(page(f"w{i}", f"<div class=say>{w}</div>"), a - .05, b + .22, 26)
t0, t1 = TITLE[0] * BAR, END / FPS; over(page("dim", "<div class=dim></div>"), t0 - .15, t1, 0, .6, 0); over(page("name", "<div class=name><h1>قرية</h1><h2>مزرعة جدّك</h2></div>"), t0, t1, 60, .45, 0)
a = add("-i", f"{tmp}/mix.wav")
subprocess.run(["ffmpeg", "-y", "-v", "error", *ins, "-filter_complex", ";".join(fc) + f";[{last}]format=yuv420p[out];[{a}:a]loudnorm=I=-14:TP=-1.5:LRA=9,aresample={R}[au]", "-map", "[out]", "-map", "[au]", "-frames:v", str(END), "-r", str(FPS),
                "-c:v", "libx264", "-preset", "slow", "-profile:v", "high", "-level", "4.0" if kind == "iphone" else "4.0", "-b:v", "11M", "-maxrate", "12M", "-bufsize", "20M", "-color_primaries", "bt709", "-color_trc", "bt709", "-colorspace", "bt709",
                "-c:a", "aac", "-b:a", "256k", "-ac", "2", "-t", f"{END / FPS:.3f}", "-movflags", "+faststart", OUT], check=True)
print("done", OUT, round(os.path.getsize(OUT) / 1e6, 1), "MB")
