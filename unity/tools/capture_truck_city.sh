#!/bin/bash
# Renders the plain truck_city shots (no real buildings) with the URP project. Writes bakeoff/shots_urp_city/unity_truck_city_{1,2,3}.png
set -euo pipefail
PROJ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY="${UNITY:-/opt/unity-editors/6000.3.10f1/Editor/Unity}"
mkdir -p "$PROJ/Logs"
xvfb-run -a -s "-screen 0 1920x1080x24" "$UNITY" -batchmode -force-glcore -projectPath "$PROJ" \
  -executeMethod BakeoffBuildUrp.BuildTruckCityBatch -logFile "$PROJ/Logs/capture_truck_city.log"
