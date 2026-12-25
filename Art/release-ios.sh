#!/bin/sh
# Sends the exported Xcode project to a draft GitHub release and starts the TestFlight upload.
#   sh Art/release-ios.sh owner/repo ios-1
# Export first, see Assets/Editor/PhoneBuild.cs
set -e; cd "$(dirname "$0")/.."; R=${1:?owner/repo}; T=${2:?tag}
tar -czf Build/iOS/xcode-project.tgz -C Build/iOS --transform 's,^QaryaFarm,iOS,' --exclude='*BurstDebug*' --exclude='*BackUpThisFolder*' QaryaFarm
gh release view "$T" -R "$R" >/dev/null 2>&1 || gh release create "$T" -R "$R" --draft --title "iOS $T" --notes "Xcode project for the TestFlight job."
gh release upload "$T" Build/iOS/xcode-project.tgz -R "$R" --clobber
gh workflow run ios-testflight.yml -R "$R" -f tag="$T"
