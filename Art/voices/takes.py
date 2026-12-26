"""The chosen take of every line, made even in pitch, pace and loudness."""
import sys
from pathlib import Path
import numpy as np, soundfile as sf, parselmouth
from parselmouth.praat import call
from scipy.signal import butter, sosfilt
sys.path.insert(0, str(Path(__file__).parent))
from lines import CAST, LINES
V = Path(__file__).parents[2] / "Logs/voices"
PICK = {"donkey": (0, 4, 4), "jiddo": (2, 3, 2), "teta": (5, 0, 1)}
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
