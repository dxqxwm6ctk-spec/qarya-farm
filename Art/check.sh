#!/bin/sh
# Rebuilds the game and checks it. Everything runs one after the other, never side by side, so the computer stays usable.
#   sh Art/check.sh                 all of it
#   sh Art/check.sh build           scene and Windows player
#   sh Art/check.sh rules           rule tests in the editor
#   sh Art/check.sh play far year   only these playtests, with the last build
cd "$(dirname "$0")/.." || exit 1
U="/c/Program Files/Unity/Hub/Editor/6000.5.0f1-x86_64/Editor/Unity.exe"; R="$(cygpath -m "$PWD")"
ALL="start shops life menus land village decor life2 year far"
# Lets other heavy programs finish first, ten minutes at most.
quiet() {
  n=0
  while [ $n -lt 60 ] && powershell -NoProfile -Command "if (Get-Process Unity, blender, QaryaFarm -ErrorAction SilentlyContinue) { exit 0 }; exit 1"; do
    [ $n = 0 ] && echo "waiting for another Unity, Blender or game to finish"; sleep 10; n=$((n+1))
  done
}
build() {
  quiet
  "$U" -batchmode -quit -projectPath "$R" -executeMethod Qarya.EditorTools.SceneBuilder.BuildAll -logFile "$R/Logs/build.log"; code=$?
  echo "unity $code"; grep -v emory Logs/build.log | grep -E 'error CS|QARYA|^[A-Za-z.]*Exception:|Shader error' | sort -u | head -20
  return $code
}
rules() {
  quiet
  rm -f Logs/tests.xml
  "$U" -batchmode -projectPath "$R" -runTests -testPlatform EditMode -testResults "$R/Logs/tests.xml" -logFile "$R/Logs/tests.log"
  grep -oE '<test-run [^>]*' Logs/tests.xml | grep -oE '(total|passed|failed)="[0-9]+"'
  grep -oE 'PACE [^<&]*' Logs/tests.xml | sort -u; grep -A4 '<failure>' Logs/tests.xml | head -60
}
play() {
  quiet
  for s in "$@"; do
    timeout 200 Build/Windows/QaryaFarm.exe -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -autotest "$R/Logs/shots" $s -logFile "$R/Logs/play-$s.log"
    echo "$s: exit $?, $(grep -c '^AUTOTEST ok' Logs/play-$s.log) ok"
    grep -E -A3 '^AUTOTEST (FAIL|info)|^[A-Za-z.]*Exception' Logs/play-$s.log | grep -E '^AUTOTEST|Exception|Qarya\.[A-Z].*\(at' | head -12
  done
}
case "$1" in
  build) build;;
  rules) rules;;
  play) shift; play ${*:-$ALL};;
  *) build && rules && play $ALL;;
esac
