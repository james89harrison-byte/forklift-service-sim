#!/bin/bash
# Renders the truck_city "real buildings" shots with the URP project on a CPU (llvmpipe) GL context.
# Needs: Unity 6000.3.10f1 with an activated (Personal) license, xvfb-run, Mesa llvmpipe.
#   UNITY=/path/to/Editor/Unity bash bakeoff/unity_urp/tools/capture_truck_city_bld.sh
# Writes bakeoff/shots/unity_truck_city_bld_{1,2,3,4}.png (1-3 = truck_city.json cameras, 4 = raised overview).
# Expects bakeoff/shared/buildings/*.glb and the Poly Haven kit under bakeoff/shared/kit (see bakeoff/shared/kit/README.md).
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJ="$(cd "$HERE/.." && pwd)"
BAKEOFF="$(cd "$PROJ/.." && pwd)"
UNITY="${UNITY:-/opt/unity-editors/6000.3.10f1/Editor/Unity}"
LOG="${LOG:-$PROJ/Logs/capture_truck_city_bld.log}"
mkdir -p "$(dirname "$LOG")" "$BAKEOFF/shots"
export BAKEOFF_CITY_MODE=buildings
export BAKEOFF_BUILDINGS_DIR="${BAKEOFF_BUILDINGS_DIR:-$BAKEOFF/shared/buildings}"
export BAKEOFF_KIT_DIR="${BAKEOFF_KIT_DIR:-$BAKEOFF/shared/kit}"
xvfb-run -a -s "-screen 0 1920x1080x24" "$UNITY" \
  -batchmode -force-glcore -projectPath "$PROJ" \
  -executeMethod BakeoffBuildUrp.BuildTruckCityBatch -logFile "$LOG"
for i in 1 2 3 4; do
  cp "$BAKEOFF/shots_urp_city/unity_truck_city_bld_$i.png" "$BAKEOFF/shots/unity_truck_city_bld_$i.png"
done
grep "BAKEOFF STATS" "$LOG" || true
echo "BAKEOFF_UNITY_BLD_OK"
