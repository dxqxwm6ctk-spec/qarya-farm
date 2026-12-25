"""Lays titles over the pictures from store_shots.sh, one browser run after the other. Run: python Art/build_store.py"""
import os, subprocess, tempfile, shutil
from PIL import Image
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/"); OUT = ROOT + "/Store"; CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
SHOTS = [("1_farm", "أرض جدّك بتستنّاك", "رجّع الحياة لمزرعة العيلة", "#7a3b16,#d98a32"), ("3_press", "من الزيتونة لجرّة الزيت", "والحمار بلفّ حجر المعصرة", ""),
    ("2_field", "ازرع واحصد على كيفك", "قمح وبندورة ونعنع وبطيخ", ""), ("5_square", "رمّم القرية حجر حجر", "العين والمدرسة والدكّانة والساحة", ""),
    ("6_wedding", "وافرح بعرس القرية", "زينة ودبكة وأكل للكل", ""), ("4_book", "وصفات من مطبخ التيتا", "منسف ومجدّرة ومناقيش وكعك", "#5c2a12,#b4622a"),
    ("7_valley", "اكتشف الوادي والتلّة", "شلال وبركة سمك وماعز", ""), ("8_ramadan", "رمضان والعيد بالقرية", "فوانيس وقطايف وعيديات", "")]
CSS = """*{margin:0;box-sizing:border-box}body{width:%(w)dpx;height:%(h)dpx;overflow:hidden;font-family:'Segoe UI',Tahoma;direction:rtl;text-align:center;position:relative;color:#fff8e4;background:#3a1d0c}
.full{position:absolute;inset:0;background-size:cover;background-position:center 35%%}.shade{position:absolute;inset:0 0 auto 0;height:42%%;background:linear-gradient(rgba(38,16,4,.88),rgba(38,16,4,.62) 45%%,rgba(38,16,4,0))}
.words{position:absolute;top:%(t)dpx;left:0;right:0}.a{font-weight:800;font-size:%(a)dpx;line-height:1.25;text-shadow:0 .04em 0 #6b2f0e,0 .08em .22em rgba(0,0,0,.6)}.b{font-weight:600;font-size:%(b)dpx;color:#ffd98a;line-height:1.4;text-shadow:0 .05em .2em rgba(0,0,0,.7)}
.card{position:absolute;bottom:%(m)dpx;left:50%%;transform:translateX(-50%%);border-radius:%(r)dpx;border:%(e)dpx solid #f5dba4;box-shadow:0 %(r)dpx %(z)dpx rgba(0,0,0,.45);display:block}"""
def page(html, w, h, path):
    d = tempfile.mkdtemp(); f = d + "/p.html"; open(f, "w", encoding="utf8").write(html); os.makedirs(os.path.dirname(path), exist_ok=True)
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--mute-audio", "--hide-scrollbars", "--allow-file-access-from-files", "--force-device-scale-factor=1", "--user-data-dir=" + d + "/u", f"--window-size={w},{h}", "--screenshot=" + d + "/o.png", "file:///" + f.replace("\\", "/")], check=True, capture_output=True, timeout=90)
    im = Image.open(d + "/o.png").convert("RGB"); assert im.size == (w, h), im.size; im.save(path, quality=88, subsampling=0) if path.endswith("jpg") else im.save(path); shutil.rmtree(d, ignore_errors=True)
def poster(src, w, h, shot, path):
    name, a, b, colors = shot; k = h / 1320 if w / h > 1.5 else h / 1700
    css = CSS % dict(w=w, h=h, t=34 * k, a=112 * k, b=60 * k, m=44 * k, r=34 * k, e=7 * k, z=80 * k); img = f"file:///{ROOT}/Logs/store/{src}/{name}.png"
    words = f'<div class=words><div class=a>{a}</div><div class=b>{b}</div></div>'
    if colors:
        ratio = 2868 / 1320 if src == "iphone" else 4 / 3; ch = h - 320 * k; cw = min(ch * ratio, w * .94)
        body = f'<div class=full style="background:radial-gradient(circle at 50% 30%,{",".join(colors.split(",")[::-1])})"></div>{words}<img class=card src="{img}" style="width:{cw:.0f}px">'
    else: body = f'<div class=full style="background-image:url({img})"></div><div class=shade></div>{words}'
    page(f"<!doctype html><meta charset=utf8><style>{css}</style><body>{body}", w, h, path)
for i, s in enumerate(SHOTS, 1):
    poster("iphone", 2868, 1320, s, f"{OUT}/iphone-6.9/{i}.jpg"); poster("ipad", 2752, 2064, s, f"{OUT}/ipad-13/{i}.jpg"); poster("iphone", 1920, 1080, s, f"{OUT}/google-play/phone/{i}.jpg")
Image.open(ROOT + "/Assets/UI/appicon.png").convert("RGB").resize((512, 512), Image.LANCZOS).save(OUT + "/google-play/icon-512.png")
page(f"""<!doctype html><meta charset=utf8><style>*{{margin:0}}body{{width:1024px;height:500px;overflow:hidden;background:url(file:///{ROOT}/Logs/store/iphone/6_wedding.png) 50% 40%/cover;position:relative}}div{{position:absolute;inset:0;background:linear-gradient(90deg,rgba(38,16,4,.9) 25%,rgba(38,16,4,.1) 75%)}}img{{position:absolute;left:36px;top:95px;width:490px;filter:drop-shadow(0 6px 14px rgba(0,0,0,.6))}}</style><div></div><img src="file:///{ROOT}/Assets/UI/logo.png">""", 1024, 500, OUT + "/google-play/feature-1024x500.png")
os.makedirs(OUT + "/iphone-6.3", exist_ok=True)
for i in range(1, 9): Image.open(f"{OUT}/iphone-6.9/{i}.jpg").resize((2622, 1206), Image.LANCZOS).save(f"{OUT}/iphone-6.3/{i}.jpg", quality=88, subsampling=0)
sheet = Image.new("RGB", (1600, 2430), "#222")
for i in range(8): sheet.paste(Image.open(f"{OUT}/iphone-6.9/{i+1}.jpg").resize((796, 366)), (i % 2 * 802, i // 2 * 372)); sheet.paste(Image.open(f"{OUT}/ipad-13/{i+1}.jpg").resize((396, 297)), (i % 4 * 401, 1490 + i // 4 * 303))
sheet.paste(Image.open(f"{OUT}/google-play/feature-1024x500.png").resize((655, 320)), (0, 2100)); sheet.paste(Image.open(f"{OUT}/google-play/phone/1.jpg").resize((569, 320)), (665, 2100)); sheet.save(ROOT + "/Docs/shots/store.png"); print("STORE ok")
