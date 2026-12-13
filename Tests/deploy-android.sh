#!/bin/sh
set -eu
cd "$(dirname "$0")/.."

FIREBASE_PROJECT="prime-prototypes-2026"
FIREBASE_APP_ID="1:663414924167:android:afbc506855ff3d8812e922"
TESTERS="${FIREBASE_TESTERS:-brett.carrick@gmail.com}"
NOTES="${1:-Littoral Ops Android test build ($(date '+%Y-%m-%d %H:%M'))}"
UNITY_BIN="${UNITY_BIN:-/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity}"

echo "==> 1/3 Ensuring Firebase Android google-services.json is present..."
if [ ! -f "Assets/google-services.json" ]; then
  npx -y firebase-tools@latest apps:sdkconfig ANDROID "$FIREBASE_APP_ID" \
    --project "$FIREBASE_PROJECT" \
    -o "Assets/google-services.json" \
    --non-interactive
fi

echo "==> 2/3 Compiling Unity 6 Android APK (Builds/LittoralOps.apk)..."
"$UNITY_BIN" -batchmode -nographics -quit \
  -projectPath "$PWD" \
  -buildTarget Android \
  -executeMethod AndroidBuild.BuildApk \
  -logFile "$PWD/Builds/android-build.log"

if [ ! -f "Builds/LittoralOps.apk" ]; then
  echo "Android APK was not generated. Check Builds/android-build.log" >&2
  exit 1
fi

echo "==> 3/3 Deploying APK to Firebase App Distribution -> App Tester ($TESTERS)..."
npx -y firebase-tools@latest appdistribution:distribute "Builds/LittoralOps.apk" \
  --app "$FIREBASE_APP_ID" \
  --project "$FIREBASE_PROJECT" \
  --testers "$TESTERS" \
  --release-notes "$NOTES" \
  --non-interactive

echo "==> DONE! Open Firebase App Tester on your Android phone to install Littoral Ops."
