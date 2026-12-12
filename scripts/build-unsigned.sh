#!/bin/sh
# Run from the extracted standalone Xcode archive on macOS with Xcode 26+.
set -eu
cd "$(dirname "$0")"
build=$(mktemp -d)
xcodebuild -project App.xcodeproj -scheme App -configuration Release \
  -sdk iphoneos -destination 'generic/platform=iOS' -derivedDataPath "$build" \
  CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY="" DEVELOPMENT_TEAM="" build
mkdir "$build/Payload"
cp -R "$build/Build/Products/Release-iphoneos/App.app" "$build/Payload/"
ditto -c -k --keepParent "$build/Payload" "$PWD/Ibrahim-unsigned.ipa"
shasum -a 256 Ibrahim-unsigned.ipa
