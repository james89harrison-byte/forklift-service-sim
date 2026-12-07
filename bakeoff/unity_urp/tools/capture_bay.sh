#!/bin/bash
# Renders the repair-bay shots with the URP project. Writes bakeoff/shots_urp/unity_*.png
set -euo pipefail
PROJ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY="${UNITY:-/opt/unity-editors/6000.3.10f1/Editor/Unity}"
mkdir -p "$PROJ/Logs"
xvfb-run -a -s "-screen 0 1920x1080x24" "$UNITY" -batchmode -force-glcore -projectPath "$PROJ" \
  -executeMethod BakeoffBuildUrp.BuildSceneBatch -logFile "$PROJ/Logs/capture_bay.log"
