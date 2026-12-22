#!/bin/bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
UNITY="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity}"
mkdir -p "$ROOT/local-reports"
if [[ ! -x "$UNITY" ]]; then echo "Unity not found: $UNITY"; exit 1; fi
echo "Close Unity Editor before running this check."
"$UNITY" -batchmode -nographics -projectPath "$ROOT/UnityProject" -runTests -testPlatform EditMode -testResults "$ROOT/local-reports/editmode.xml" -logFile "$ROOT/local-reports/editmode.log"
echo "Unity test runner finished. Inspect local-reports/editmode.xml and editmode.log."
