#!/bin/sh
set -eu
cd "$(dirname "$0")/.."

if [ -n "${UNITY_BIN:-}" ]; then
  UNITY="$UNITY_BIN"
elif [ -x "/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity" ]; then
  UNITY="/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity"
elif [ -x "/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity" ]; then
  UNITY="/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity"
else
  echo "Unity editor binary not found. Set UNITY_BIN=/path/to/Unity" >&2
  exit 1
fi

mkdir -p Builds
echo "==> 1/2 Exporting Apple TV (tvOS) Xcode project (Builds/DustfallAtlas-tvOS)..."
"$UNITY" -batchmode -nographics -quit \
  -projectPath "$PWD" \
  -buildTarget tvOS \
  -executeMethod TvOSBuild.BuildXcodeProject \
  -logFile "$PWD/Builds/tvos-build.log"

XCODE_PROJ="$PWD/Builds/DustfallAtlas-tvOS/Unity-iPhone.xcodeproj"
if [ ! -d "$XCODE_PROJ" ]; then
  echo "tvOS Xcode project was not generated. Check Builds/tvos-build.log" >&2
  exit 1
fi

echo "==> 2/2 Apple TV (tvOS) Xcode project ready: $XCODE_PROJ"
echo "    - Pair your PS5 DualSense controller in Apple TV Settings -> Remotes and Devices -> Bluetooth."
echo "    - Open the Xcode project, select your Signing Team + Apple TV device, and click Run (or Product -> Archive for TestFlight)."
if [ "${OPEN_XCODE:-0}" = "1" ]; then
  open "$XCODE_PROJ"
fi
