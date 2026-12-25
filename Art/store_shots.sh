#!/bin/sh
# Pictures for the stores: a build without the development mark, then one window per size, one after the other.
cd "$(dirname "$0")/.." || exit 1
U="/c/Program Files/Unity/Hub/Editor/6000.5.0f1-x86_64/Editor/Unity.exe"; R="$(cygpath -m "$PWD")"
[ "$1" = shots ] || { "$U" -batchmode -quit -buildTarget Win64 -projectPath "$R" -executeMethod Qarya.EditorTools.SceneBuilder.BuildStoreShots -logFile "$R/Logs/store-build.log"; grep -E "error CS|QARYA store" Logs/store-build.log | sort -u; }
for s in ${SIZES:-iphone:1434:660 ipad:1376:1032 header:1920:823 search:960:640}; do n=${s%%:*}; w=$(echo $s | cut -d: -f2); h=$(echo $s | cut -d: -f3)
  timeout 200 Build/Store/QaryaFarm.exe -screen-width $w -screen-height $h -screen-fullscreen 0 -popupwindow -autotest "$R/Logs/store/$n" store -logFile "$R/Logs/store-$n.log" >/dev/null 2>&1
  grep -E "AUTOTEST (PASS|FAIL)|^[A-Za-z.]*Exception" Logs/store-$n.log; done
python -c "import glob;from PIL import Image;[print(f,Image.open(f).size) for f in sorted(glob.glob('Logs/store/*/*.png'))]"
