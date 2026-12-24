#!/bin/sh
# Builds models or icons whose names start with the given words, one Blender after the other.
# sh Art/run.sh models "house_ home_" "ruin spring" ...     (one Blender per quoted group)
cd "$(dirname "$0")/.." || exit 1
kind=$1; shift; case $kind in models) s=build_models; o=Models;; icons) s=build_icons; o=UI;; audio) s=build_audio; o=Audio;; photos) s=build_photos; o=UI;; esac
mkdir -p Logs/art; n=0
for g in "$@"; do n=$((n+1)); ( /e/blender.exe -b --factory-startup -P Art/$s.py -- "$(cygpath -m "$PWD")/Assets/$o" $g > Logs/art/$kind-$n.log 2>&1; grep -E 'Error|^  File' Logs/art/$kind-$n.log || true ); done
