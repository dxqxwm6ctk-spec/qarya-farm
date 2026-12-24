#!/bin/sh
# Rebuild scene and Windows player in one editor launch, then run the automated playtest.
cd "$(dirname "$0")/.." || exit 1
U="/c/Program Files/Unity/Hub/Editor/6000.5.0f1-x86_64/Editor/Unity.exe"; R="$(cygpath -m "$PWD")"
SUITES="${SUITES:-start shops life menus land village decor life2}"
rm -rf Logs/shots Logs/tests.xml
"$U" -batchmode -quit -projectPath "$R" -executeMethod Qarya.EditorTools.SceneBuilder.BuildAll -logFile "$R/Logs/build.log"; code=$?
echo "unity $code"; grep -v emory Logs/build.log | grep -E 'error CS|QARYA|^[A-Za-z.]*Exception:|Shader error' | sort -u | head -20
[ $code -eq 0 ] || exit $code
# The player does not lock the project, so the rule tests run beside it.
"$U" -batchmode -projectPath "$R" -runTests -testPlatform EditMode -testResults "$R/Logs/tests.xml" -logFile "$R/Logs/tests.log" &
# Suites have separate saves and run side by side.
for s in $SUITES; do
  ( timeout 150 Build/Windows/QaryaFarm.exe -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -autotest "$R/Logs/shots" $s -logFile "$R/Logs/play-$s.log"; echo "play $s $?" ) &
done
wait
for s in $SUITES; do
  echo "$s: $(grep -c '^AUTOTEST ok' Logs/play-$s.log) ok"; grep -E -A3 '^AUTOTEST (FAIL|info)|^[A-Za-z.]*Exception' Logs/play-$s.log | grep -E '^AUTOTEST|Exception|Qarya\.[A-Z].*\(at' | head -12
done
grep -oE '<test-run [^>]*' Logs/tests.xml | grep -oE '(total|passed|failed)="[0-9]+"'
grep -oE 'PACE [^<&]*' Logs/tests.xml | sort -u; grep -A4 '<failure>' Logs/tests.xml | head -40
