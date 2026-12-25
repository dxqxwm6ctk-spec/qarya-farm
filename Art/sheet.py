"""Puts pictures side by side: python Art/sheet.py out.jpg columns width height a.jpg b.jpg ...
Or one after the other as a film: python Art/sheet.py out.gif milliseconds width height a.png b.png ..."""
import sys
from PIL import Image
out, n, w, h, *names = sys.argv[1:]; n, w, h = int(n), int(w), int(h); pics = (Image.open(p).convert("RGB").resize((w, h), Image.LANCZOS) for p in names)
if out.endswith(".gif"):
    pics = list(pics); same = pics[0].quantize(200, Image.Quantize.MEDIANCUT); film = [p.quantize(palette=same, dither=Image.Dither.FLOYDSTEINBERG) for p in pics]; film[0].save(out, save_all=True, append_images=film[1:], duration=n, loop=0, optimize=True)
else:
    W = Image.new("RGB", (n * w, (len(names) + n - 1) // n * h))
    for i, p in enumerate(pics): W.paste(p, (i % n * w, i // n * h))
    W.save(out, quality=92)
