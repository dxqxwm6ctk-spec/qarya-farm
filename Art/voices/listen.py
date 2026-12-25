"""Writes down what a listener understands of every take, and how much of the line that is. Picks the clearest take of each line.
  C:/Users/USER/voice-tools/env/Scripts/python.exe Art/voices/listen.py [pattern]"""
import os, re, sys, json
from pathlib import Path
import torch
os.add_dll_directory(str(Path(torch.__file__).parent / "lib")); os.environ["PATH"] = str(Path(torch.__file__).parent / "lib") + os.pathsep + os.environ["PATH"]
os.environ["HF_HUB_OFFLINE"] = "1"
from faster_whisper import WhisperModel
sys.path.insert(0, str(Path(__file__).parent))
from lines import BASE, LINES
sys.stdout.reconfigure(encoding="utf-8")
OUT = Path(__file__).parents[2] / "Logs/voices"

def plain(s):
    s = re.sub("[\u064b-\u0652\u0640]", "", s)
    for a, b in (("أإآٱ", "ا"), ("ىئ", "ي"), ("ؤ", "و"), ("ة", "ه")): s = re.sub(f"[{a}]", b, s)
    return re.sub("[^\u0621-\u064a]", "", s.replace("ء", ""))

def far(a, b):
    row = list(range(len(b) + 1))
    for i, x in enumerate(a, 1):
        last, row[0] = row[0], i
        for j, y in enumerate(b, 1): last, row[j] = row[j], min(row[j] + 1, row[j - 1] + 1, last + (x != y))
    return row[-1]

model = WhisperModel("medium", device="cuda", compute_type="int8_float16")
best = {}
for f in sorted(OUT.glob(sys.argv[1] if len(sys.argv) > 1 else "*_[0-9]_[0-9]*.wav")):
    said = " ".join(s.text for s in model.transcribe(str(f), language="ar", beam_size=5, condition_on_previous_text=False)[0]).strip()
    who, *n = f.stem.split("_"); want = BASE if who == "base" else LINES[who][int(n[0])]
    clear = 1 - far(plain(want), plain(said)) / len(plain(want)); print(f"{f.stem:14} {clear:.2f}  {said}", flush=True)
    key = who if who == "base" else f"{who}_{n[0]}"
    if clear > best.get(key, (-9,))[0]: best[key] = (clear, f.stem)
(OUT / "best.json").write_text(json.dumps(best), encoding="utf-8"); print(best)
