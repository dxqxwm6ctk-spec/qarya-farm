"""Puts the store videos on the App Store page of the version that is being prepared. Submits nothing.
  python ci/app_preview.py <bundle id> <locale> IPHONE_67=<file.mp4> IPAD_PRO_3GEN_129=<file.mp4>
Env: ASC_KEY_ID, ASC_ISSUER_ID, ASC_KEY_P8"""
import base64, hashlib, json, os, sys, time, urllib.error, urllib.request
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import ec
from cryptography.hazmat.primitives.asymmetric.utils import decode_dss_signature

API = "https://api.appstoreconnect.apple.com"; POSTER = "00:00:24:15"
b64 = lambda b: base64.urlsafe_b64encode(b).rstrip(b"=").decode()

def token():
    key = serialization.load_pem_private_key(os.environ["ASC_KEY_P8"].encode(), None); now = int(time.time())
    text = b64(json.dumps({"alg": "ES256", "kid": os.environ["ASC_KEY_ID"].strip(), "typ": "JWT"}).encode()) + "." + b64(json.dumps({"iss": os.environ["ASC_ISSUER_ID"].strip(), "iat": now, "exp": now + 900, "aud": "appstoreconnect-v1"}).encode())
    r, s = decode_dss_signature(key.sign(text.encode(), ec.ECDSA(hashes.SHA256())))
    return text + "." + b64(r.to_bytes(32, "big") + s.to_bytes(32, "big"))

def call(method, path, kind=None, id=None, attributes=None, **links):
    body = None
    if kind:
        data = {"type": kind}
        if id: data["id"] = id
        if attributes: data["attributes"] = attributes
        if links: data["relationships"] = {k: {"data": {"type": t, "id": i}} for k, (t, i) in links.items()}
        body = json.dumps({"data": data}).encode()
    q = urllib.request.Request(API + path, body, {"Authorization": "Bearer " + token(), "Content-Type": "application/json"}, method=method)
    try:
        with urllib.request.urlopen(q, timeout=60) as r: raw = r.read(); return json.loads(raw)["data"] if raw else None
    except urllib.error.HTTPError as e: sys.exit(f"{method} {path.split('?')[0]}: {e.code} {e.read().decode()[:900]}")

bundle, locale, *videos = sys.argv[1:]
app = call("GET", f"/v1/apps?filter[bundleId]={bundle}")[0]["id"]
versions = call("GET", f"/v1/apps/{app}/appStoreVersions?filter[platform]=IOS")
for v in versions: print("version", v["attributes"]["versionString"], v["attributes"]["appStoreState"])
open_ = [v for v in versions if v["attributes"]["appStoreState"] in ("PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED")]
if not open_: sys.exit("no version that can be changed")
pages = call("GET", f"/v1/appStoreVersions/{open_[0]['id']}/appStoreVersionLocalizations"); print("languages", [p["attributes"]["locale"] for p in pages])
page = next((p for p in pages if p["attributes"]["locale"] == locale), None) or sys.exit(f"no page in {locale}")
sent = []
for video in videos:
    kind, file = video.split("=", 1); name = os.path.basename(file); data = open(file, "rb").read()
    sets = call("GET", f"/v1/appStoreVersionLocalizations/{page['id']}/appPreviewSets")
    group = next((s for s in sets if s["attributes"]["previewType"] == kind), None) or call("POST", "/v1/appPreviewSets", "appPreviewSets", attributes={"previewType": kind}, appStoreVersionLocalization=("appStoreVersionLocalizations", page["id"]))
    # Only an earlier copy of the same file makes room; anything else on the page stays.
    for old in call("GET", f"/v1/appPreviewSets/{group['id']}/appPreviews"):
        print("already there:", old["attributes"]["fileName"])
        if old["attributes"]["fileName"] == name: call("DELETE", f"/v1/appPreviews/{old['id']}")
    p = call("POST", "/v1/appPreviews", "appPreviews", attributes={"fileName": name, "fileSize": len(data), "mimeType": "video/mp4", "previewFrameTimeCode": POSTER}, appPreviewSet=("appPreviewSets", group["id"]))
    for op in p["attributes"]["uploadOperations"]:
        part = data[op["offset"]:op["offset"] + op["length"]]
        with urllib.request.urlopen(urllib.request.Request(op["url"], part, {h["name"]: h["value"] for h in op["requestHeaders"]}, method=op["method"]), timeout=300) as r: assert r.status < 300
    call("PATCH", f"/v1/appPreviews/{p['id']}", "appPreviews", p["id"], {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()})
    print("sent", kind, name, len(data)); sent.append((kind, p["id"]))
bad = False; left = dict(sent); until = time.time() + 1200
while left and time.time() < until:
    time.sleep(20)
    for kind, id in list(left.items()):
        s = (call("GET", f"/v1/appPreviews/{id}")["attributes"].get("assetDeliveryState") or {}); print(kind, s.get("state"), s.get("errors") or "", s.get("warnings") or "", flush=True)
        if s.get("state") in ("COMPLETE", "FAILED"): bad |= s["state"] == "FAILED"; del left[kind]
if left: print("::warning::Apple still works on", list(left))
sys.exit(1 if bad else 0)
