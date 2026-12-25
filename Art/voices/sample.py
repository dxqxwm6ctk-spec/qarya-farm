"""Joins the best takes into one listening sample: sound for each voice, and a film with a picture and the words.
  C:/Users/USER/voice-tools/env/Scripts/python.exe Art/voices/sample.py"""
import subprocess, sys
from pathlib import Path
import numpy as np, soundfile as sf, parselmouth
from parselmouth.praat import call
from scipy.signal import butter, sosfilt
sys.path.insert(0, str(Path(__file__).parent))
from lines import CAST, LINES
ROOT = Path(__file__).parents[2]; V = ROOT / "Logs/voices"; SHOT = ROOT / "Logs/shots"
PICK = {"donkey": (0, 4, 4), "jiddo": (2, 3, 2), "teta": (2, 0, 1)}
NAMES = {"donkey": "أبو صابر", "jiddo": "الجد", "teta": "التيتا"}

def finish(name, i, k):
    """The same pitch, pace and loudness for every line of one person, without the silence around it."""
    who = CAST[name]; x, sr = sf.read(V / f"{name}_{i}_{k}.wav")
    s = parselmouth.Sound(x, sr); f = s.to_pitch(pitch_floor=60, pitch_ceiling=400).selected_array["frequency"]
    now = float(np.median(f[f > 0])); goal = now * (who["pitch"] / now) ** .8
    x = call(s, "Change gender", 60, 400, 1.0, goal, 1.0, who["slow"]).values[0]
    x = sosfilt(butter(2, 70, "high", fs=sr, output="sos"), x)
    loud = np.sqrt(np.convolve(x * x, np.ones(480) / 480, "same")); on = np.flatnonzero(loud > loud.max() * .03)
    x = x[max(on[0] - 900, 0):on[-1] + 2400]; n = 480; x[:n] *= np.linspace(0, 1, n); x[-1200:] *= np.linspace(1, 0, 1200)
    x = x * .11 / np.sqrt(np.mean(x[np.abs(x) > .01] ** 2)); return np.tanh(x * 1.1) / 1.1, sr

def stamp(t): return f"{int(t//3600)}:{int(t//60)%60:02}:{t%60:05.2f}"

track, events, spans, sr = [np.zeros(12000)], [], [], 24000; t = .5
for name in ("donkey", "jiddo", "teta"):
    own, start = [], t
    for i, k in enumerate(PICK[name]):
        x, sr = finish(name, i, k); gap = np.zeros(int(sr * (.55 if i < 2 else 1.1)))
        events.append((t, t + len(x) / sr + .3, name, LINES[name][i])); own += [x, gap[:int(sr * .5)]]; track += [x, gap]; t += (len(x) + len(gap)) / sr
    spans.append((name, start if spans else 0, t)); sf.write(V / f"voice_{name}.wav", np.concatenate(own), sr)
track = np.concatenate(track); sf.write(V / "sample.wav", track, sr)
import re
bare = lambda s: re.sub("[\u064b-\u0650\u0652]", "", s)
(V / "sample.ass").write_text("[Script Info]\nPlayResX: 1280\nPlayResY: 720\n[V4+ Styles]\nFormat: Name,Fontname,Fontsize,PrimaryColour,OutlineColour,BackColour,Bold,Outline,Shadow,Alignment,MarginL,MarginR,MarginV,Encoding\n"
    "Style: L,Segoe UI,40,&H00FFFFFF,&H00101820,&H0,-1,2,0,2,40,40,42,1\nStyle: N,Segoe UI,30,&H0070C8FF,&H00101820,&H0,-1,2,0,2,40,40,100,1\n[Events]\nFormat: Start,End,Style,Text\n"
    + "".join(f"Dialogue: {stamp(a)},{stamp(b)},L,\u200f{bare(w)}\u200f\nDialogue: {stamp(a)},{stamp(b)},N,{NAMES[n]}\n" for a, b, n, w in events), encoding="utf-8")
# Pictures: 15 a second. The donkey's mouth moves only while there is a voice.
from PIL import Image
def frame(path, box): return Image.open(path).convert("RGB").crop(box).resize((1280, 568 * 1280 // 1010), Image.LANCZOS)
FPS = 15; mouth = [frame(SHOT / f"donkey_talk_free_{i:02}.png", (180, 84, 1190, 652)) for i in range(80)]
still = {"jiddo": frame(sys.argv[1], tuple(map(int, sys.argv[2].split(",")))), "teta": frame(SHOT / "teta_3_face.png", (380, 84, 1390, 652))}
p = subprocess.Popen(["ffmpeg", "-y", "-v", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "1280x720", "-r", str(FPS), "-i", "-", "-i", "sample.wav", "-vf", "ass=sample.ass", "-c:v", "libx264", "-crf", "19", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-shortest", "-movflags", "+faststart", str(ROOT / "Logs/send/voices_sample.mp4")], stdin=subprocess.PIPE, cwd=V)
m = 0
for f in range(int(t * FPS)):
    now = f / FPS; name = next((n for n, a, b in spans if a <= now < b), "teta"); talk = any(a <= now < b - .3 for a, b, *_ in events)
    page = Image.new("RGB", (1280, 720), (14, 12, 10))
    if name == "donkey": m += talk; page.paste(mouth[m % 80], (0, 0))
    else: page.paste(still[name], (0, 0))
    p.stdin.write(page.tobytes())
p.stdin.close(); print("film", p.wait(), f"{t:.1f}s")
