#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
app="$PWD/Builds/Dustfall Atlas Studio.app/Contents/MacOS/Dustfall Atlas"
if [ ! -x "$app" ]; then
  app="$PWD/Builds/Dustfall Atlas Studio.app/Contents/MacOS/Dustfall"
fi
if [ ! -x "$app" ]; then
  echo 'Build the Mac app with Unity first.' >&2
  exit 1
fi
output=$(mktemp -d "$PWD/Builds/Verification.XXXXXX")
echo "Writing test output to $output"
"$app" -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile "$output/Player.log" -dustfallVerify "$output"
grep 'DUSTFALL VERIFICATION COMPLETE' "$output/Player.log"
if grep -E 'VERIFY FAILED|Exception:|Shader error' "$output/Player.log"; then exit 1; fi
test "$(find "$output" -name '*.png' | wc -l | tr -d ' ')" = 52
