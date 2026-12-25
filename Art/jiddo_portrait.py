"""Portraits of grandpa and grandma for the talk window: python Art/jiddo_portrait.py [teta]. First: blender -b --factory-startup -P Art/build_real_jiddo.py -- portrait"""
import os, sys
WHO = sys.argv[1] if len(sys.argv) > 1 else "jiddo"
from PIL import Image, ImageDraw, ImageFilter
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."); S = 1536; m = Image.open(os.path.join(R, f"Logs/{WHO}/portrait.png")).convert("RGBA").resize((S, S), Image.LANCZOS)
c, r1, r0 = S * .5, S * .455, S * .405; cy = S * .53
def disc(r): d = Image.new("L", (S, S)); ImageDraw.Draw(d).ellipse((c - r, cy - r, c + r, cy + r), fill=255); return d
out = Image.new("RGBA", (S, S)); out.paste((112, 66, 32, 255), mask=disc(r1)); out.paste((150, 94, 48, 255), mask=disc(r1 - S * .012)); back = Image.new("RGBA", (S, S)); d = ImageDraw.Draw(back)
for y in range(S): t = y / S; d.line((0, y, S, y), fill=(int(252 - 30 * t), int(226 - 60 * t), int(170 - 70 * t), 255))
out.paste(back, mask=disc(r0))
# He stands in the ring: the head may rise over it, the body ends at it.
keep = disc(r0); ImageDraw.Draw(keep).rectangle((0, 0, S, cy - r0 * .35), fill=255); a = Image.new("L", (S, S)); a.paste(m.getchannel("A"), mask=keep); m.putalpha(a); out.alpha_composite(m)
out.resize((192, 192), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1, 60, 2)).save(os.path.join(R, f"Assets/UI/face_{WHO}.png")); print("portrait")
