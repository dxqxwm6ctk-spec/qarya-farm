"""Puts the chosen takes into the game: Assets/Audio/voices/*.wav and lines.txt (file|speaker|text)."""
import re
from pathlib import Path
import soundfile as sf
from takes import PICK, finish
from lines import LINES
OUT = Path(__file__).parents[2] / "Assets/Audio/voices"; OUT.mkdir(parents=True, exist_ok=True); rows = []
for who, picks in PICK.items():
    for i, k in enumerate(picks):
        x, sr = finish(who, i, k); sf.write(OUT / f"{who}_line_{i}.wav", x, sr, subtype="PCM_16")
        rows.append(f"{who}_line_{i}|{who}|" + re.sub("[\u064b-\u0650\u0652]", "", LINES[who][i])); print(rows[-1], f"{len(x)/sr:.2f}s")
(OUT / "lines.txt").write_text("\n".join(rows) + "\n", encoding="utf-8")
