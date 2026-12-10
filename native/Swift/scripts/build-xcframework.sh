#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PACKAGE="$ROOT/native/Swift"
ARTIFACTS="$PACKAGE/artifacts"
DERIVED="$ARTIFACTS/DerivedData"
DEVICE="$DERIVED/Debug-iphoneos/Build/Products/Release-iphoneos/TranslateBasicSpeech.framework"
SIMULATOR="$DERIVED/Debug-iphonesimulator/Build/Products/Release-iphonesimulator/TranslateBasicSpeech.framework"

if ! command -v xcodebuild >/dev/null 2>&1; then
  echo "xcodebuild is required. Run this script on macOS with Xcode installed." >&2
  exit 1
fi

rm -rf "$ARTIFACTS"
mkdir -p "$ARTIFACTS"
cd "$PACKAGE"
xcodebuild -scheme TranslateBasicSpeech -destination 'generic/platform=iOS' -configuration Release -derivedDataPath "$DERIVED" build
xcodebuild -scheme TranslateBasicSpeech -destination 'generic/platform=iOS Simulator' -configuration Release -derivedDataPath "$DERIVED" build

if [[ ! -d "$DEVICE" || ! -d "$SIMULATOR" ]]; then
  echo "Expected SwiftPM framework products were not produced. Check the Xcode scheme and build output." >&2
  exit 1
fi
xcodebuild -create-xcframework \
  -framework "$DEVICE" \
  -framework "$SIMULATOR" \
  -output "$ARTIFACTS/TranslateBasicSpeech.xcframework"
echo "Created $ARTIFACTS/TranslateBasicSpeech.xcframework"
