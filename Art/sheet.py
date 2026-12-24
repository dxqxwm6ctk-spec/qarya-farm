"""Pastes images into one sheet for review. Run: python Art/sheet.py out.png width a.png b.png ..."""
import sys
from PIL import Image
out, w, files = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
cols = max(1, min(len(files), 1600 // w)); ims = [Image.open(f).convert("RGBA") for f in files]; ims = [i.resize((w, round(i.height * w / i.width))) for i in ims]
h = max(i.height for i in ims); s = Image.new("RGBA", (cols * w, h * -(-len(ims) // cols)), (120, 150, 110, 255))
for k, i in enumerate(ims): s.alpha_composite(i, (k % cols * w, k // cols * h))
s.convert("RGB").save(out)
