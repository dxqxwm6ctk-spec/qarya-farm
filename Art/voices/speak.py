"""Arabic speech for the people of the farm, made on this computer (Chatterbox Multilingual, MIT licence).
No real person's voice is copied: every voice is bent out of the program's own one.
  C:/Users/USER/voice-tools/env/Scripts/python.exe Art/voices/speak.py cast        -> Logs/voices/ref_*.wav
  ... speak.py say [takes] [who ...]                                               -> Logs/voices/<who>_<line>_<take>.wav"""
import os, sys, time
from pathlib import Path
HOME = "C:/Users/USER/voice-tools"
os.environ.update(HF_HOME=HOME + "/models", HF_HUB_OFFLINE="1", HF_HUB_DISABLE_TELEMETRY="1")
import numpy as np, soundfile as sf, torch, parselmouth
from parselmouth.praat import call
from chatterbox.mtl_tts import ChatterboxMultilingualTTS
sys.path.insert(0, str(Path(__file__).parent))
from lines import CAST, BASE, LINES
OUT = Path(__file__).parents[2] / "Logs/voices"; OUT.mkdir(parents=True, exist_ok=True)

def middle(x, sr):
    f = parselmouth.Sound(x.astype(np.float64), sr).to_pitch(pitch_floor=60, pitch_ceiling=400).selected_array["frequency"]
    return float(np.median(f[f > 0])) if (f > 0).any() else 0.

def bend(x, sr, who):
    s = parselmouth.Sound(x.astype(np.float64), sr)
    return call(s, "Change gender", 60, 400, who["throat"], who["pitch"], who["lively"], 1.0).values[0].astype(np.float32)

def main():
    t0 = time.time(); what = sys.argv[1]
    tts = ChatterboxMultilingualTTS.from_local(next(Path(HOME, "models/hub/models--ResembleAI--chatterbox/snapshots").iterdir()), "cuda", t3_model="v3"); sr = tts.sr
    print(f"loaded {time.time()-t0:.0f}s, {torch.cuda.memory_allocated()/1e9:.1f} GB", flush=True)
    if what == "cast":
        for k in range(3):
            torch.manual_seed(k); x = tts.generate(BASE, "ar", exaggeration=.5, cfg_weight=0.3 if k else 0.)[0].numpy()
            sf.write(OUT / f"base_{k}.wav", x, sr); print("base", k, f"{len(x)/sr:.1f}s middle {middle(x, sr):.0f} Hz", f"{time.time()-t0:.0f}s", flush=True)
        return
    takes = int(sys.argv[2]) if len(sys.argv) > 2 else 3
    base, bsr = sf.read(OUT / "base.wav", dtype="float32")
    chosen = sys.argv[3:] or list(CAST)      # a whole person (teta) or one line (teta_1)
    for name in dict.fromkeys(c.split('_')[0] for c in chosen):
        who = CAST[name]; ref = OUT / f"ref_{name}.wav"; sf.write(ref, bend(base, bsr, who), bsr)
        tts.prepare_conditionals(str(ref), exaggeration=who["feel"])
        for i, line in enumerate(LINES[name]):
            if name not in chosen and f"{name}_{i}" not in chosen: continue
            for k in range(takes):
                torch.manual_seed(100 * i + k); x = tts.generate(line, "ar", exaggeration=who["feel"], cfg_weight=who["hold"])[0].numpy()
                sf.write(OUT / f"{name}_{i}_{k}.wav", x, sr); print(name, i, k, f"{len(x)/sr:.1f}s {middle(x, sr):.0f} Hz", f"{time.time()-t0:.0f}s", flush=True)

main()
