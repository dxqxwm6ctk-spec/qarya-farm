"""Header and search art for the App Store; logo and grandfather stay in Apple's safe area. Run: python Art/build_store_art.py"""
import os
from PIL import Image, ImageDraw, ImageFilter
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + "/"; os.makedirs(R + "Store/app-store-art", exist_ok=True)
logo = Image.open(R + "Assets/UI/logo.png").convert("RGBA"); logo = logo.crop(logo.getbbox())
for name, size, scale, off, box, safe, ext in (("header", (3840, 1646), 1.2, (700, 150), (1690, 500, 2730, 1150), (1097, 493, 2743, 1154), "png"), ("search", (3840, 2560), 1.15, (520, 130), (1830, 800, 2990, 1780), (836, 765, 3004, 1795), "jpg")):
    im = Image.open(R + f"Logs/store/{name}/9_wide.png").convert("RGB"); w, h = size
    im = im.resize((round(w * scale), round(h * scale)), Image.LANCZOS).crop((*off, off[0] + w, off[1] + h))
    k = min((box[2] - box[0]) / logo.width, (box[3] - box[1]) / logo.height); l = logo.resize((round(logo.width * k), round(logo.height * k)), Image.LANCZOS)
    x, y = (box[0] + box[2] - l.width) // 2, (box[1] + box[3] - l.height) // 2
    glow = Image.new("L", (w // 8, h // 8)); ImageDraw.Draw(glow).ellipse([v // 8 for v in (x - 60, y - 60, x + l.width + 60, y + l.height + 60)], fill=185); glow = glow.filter(ImageFilter.GaussianBlur(28)).resize(size)
    im.paste((38, 16, 4), (0, 0, w, h), glow)
    shade = Image.new("L", size); shade.paste(l.getchannel("A"), (x + 8, y + 18)); im.paste((20, 8, 2), (0, 0, w, h), shade.filter(ImageFilter.GaussianBlur(18)).point(lambda v: v * 7 // 10)); im.paste(l, (x, y), l)
    f = R + f"Store/app-store-art/{name}.{ext}"; im.save(f, **({"quality": 90, "subsampling": 0} if ext == "jpg" else {"optimize": True})); print(name, im.size, im.mode, os.path.getsize(f) // 1024, "KB")
    ImageDraw.Draw(im).rectangle(safe, outline="red", width=6); im.resize((1200, 1200 * h // w)).save(R + f"Logs/art-{name}.png")
