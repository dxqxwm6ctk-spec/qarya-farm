"""Golden versions of the crop icons: python Art/build_golden.py"""
import os, math
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
UI = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "UI")
for name in ("wheat", "tomato", "mint", "onion", "cucumber", "lentil", "watermelon"):
    im = Image.open(os.path.join(UI, f"icon_{name}.png")).convert("RGBA"); a = np.asarray(im).astype(float) / 255
    g = a[..., :3] @ [.35, .5, .15]; lo, hi = g[a[..., 3] > .5].min(), g[a[..., 3] > .5].max(); g = np.clip((g - lo) / max(.01, hi - lo), 0, 1)[..., None]
    dark, mid, light = np.array([.45, .2, .02]), np.array([.98, .66, .08]), np.array([1, .96, .62]); c = np.where(g < .5, dark + (mid - dark) * g * 2, mid + (light - mid) * (g - .5) * 2)
    out = np.dstack([c, a[..., 3]]); gold = Image.fromarray((out * 255).astype("uint8"), "RGBA")
    k = 4; W = im.width * k; glow = Image.new("RGBA", (W, W), (0, 0, 0, 0)); d = ImageDraw.Draw(glow)
    for x, y, r in ((.8, .2, .15), (.18, .32, .09), (.72, .8, .08)):
        pts = [(W * x + W * (r if i % 2 == 0 else r * .2) * math.cos(i * math.pi / 4), W * y + W * (r if i % 2 == 0 else r * .2) * math.sin(i * math.pi / 4)) for i in range(8)]; d.polygon(pts, fill=(255, 255, 235, 255))
    halo = gold.getchannel("A").filter(ImageFilter.GaussianBlur(7)); base = Image.new("RGBA", im.size, (255, 214, 90, 0)); base.putalpha(halo.point(lambda v: int(v * .6)))
    base.alpha_composite(gold); base.alpha_composite(glow.resize(im.size, Image.LANCZOS)); base.save(os.path.join(UI, f"icon_gold_{name}.png"))
