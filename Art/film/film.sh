#!/bin/sh
# Films the shots for the store video with the player from store.sh (no development mark), without a sound from the loudspeakers.
#   sh Art/film/film.sh iphone [shot,shot]    1920x886      sh Art/film/film.sh ipad [shot,shot]    1600x1200
cd "$(dirname "$0")/../.." || exit 1
case $1 in ipad) W=1600; H=1200;; *) W=1920; H=886;; esac
O="${FILM:-C:/Users/USER/voice-tools/film}/$1"; mkdir -p "$O"
[ -n "$2" ] && export SHOTS="$2"
timeout 580 Build/Store/QaryaFarm.exe -screen-width $W -screen-height $H -screen-fullscreen 0 -popupwindow -autotest "$O" film -logFile "$(cygpath -m "$PWD")/Logs/film-$1.log" > /dev/null 2>&1
grep -E '^AUTOTEST|^[A-Za-z.]*Exception' Logs/film-$1.log | head -40
