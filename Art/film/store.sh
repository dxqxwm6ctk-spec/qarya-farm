#!/bin/sh
# Builds the player for store pictures and videos from the scene as it is.
cd "$(dirname "$0")/../.." || exit 1
"/c/Program Files/Unity/Hub/Editor/6000.5.0f1-x86_64/Editor/Unity.exe" -batchmode -quit -projectPath "$(cygpath -m "$PWD")" -executeMethod Qarya.EditorTools.SceneBuilder.BuildStoreShots -logFile Logs/store.log > /dev/null 2>&1
grep -E "QARYA store|error CS" Logs/store.log | sort -u
