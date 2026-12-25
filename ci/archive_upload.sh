#!/usr/bin/env bash
# Archive, cloud-sign and upload an iOS app to App Store Connect using an API key (no certificates needed).
# Usage: bash ci/archive_upload.sh <path/to/X.xcworkspace|X.xcodeproj> <scheme> [EXTRA_BUILD_SETTING=value ...]
# Env: TEAM_ID, ASC_KEY_ID, ASC_ISSUER_ID, ASC_KEY_P8 (contents of the .p8)
set -euo pipefail

CONTAINER="$1"; SCHEME="$2"; shift 2
case "$CONTAINER" in
  *.xcworkspace) SRC=(-workspace "$CONTAINER") ;;
  *.xcodeproj)   SRC=(-project "$CONTAINER") ;;
  *) echo "::error::Not an Xcode container: $CONTAINER"; exit 1 ;;
esac

KEY_DIR="$RUNNER_TEMP/asc-keys"
mkdir -p "$KEY_DIR"
trap 'rm -rf "$KEY_DIR"' EXIT
printf '%s' "$ASC_KEY_P8" > "$KEY_DIR/AuthKey.p8"

AUTH=(-allowProvisioningUpdates
      -authenticationKeyPath "$KEY_DIR/AuthKey.p8"
      -authenticationKeyID "$ASC_KEY_ID"
      -authenticationKeyIssuerID "$ASC_ISSUER_ID")
ARCHIVE="$RUNNER_TEMP/App.xcarchive"

echo "::group::Archive $SCHEME"
xcodebuild "${SRC[@]}" -scheme "$SCHEME" -configuration Release \
  -destination 'generic/platform=iOS' -archivePath "$ARCHIVE" \
  "${AUTH[@]}" \
  DEVELOPMENT_TEAM="$TEAM_ID" CODE_SIGN_STYLE=Automatic "$@" \
  archive
echo "::endgroup::"

cat > "$RUNNER_TEMP/ExportOptions.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>method</key><string>app-store-connect</string>
  <key>destination</key><string>upload</string>
  <key>teamID</key><string>${TEAM_ID}</string>
  <key>signingStyle</key><string>automatic</string>
  <key>uploadSymbols</key><true/>
  <key>manageAppVersionAndBuildNumber</key><false/>
</dict></plist>
EOF

echo "::group::Export & upload"
xcodebuild -exportArchive -archivePath "$ARCHIVE" \
  -exportOptionsPlist "$RUNNER_TEMP/ExportOptions.plist" \
  -exportPath "$RUNNER_TEMP/export" "${AUTH[@]}"
echo "::endgroup::"
echo "Uploaded. The build shows up in App Store Connect > TestFlight after Apple finishes processing (~10-30 min)."
