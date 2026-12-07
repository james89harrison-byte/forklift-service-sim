#!/bin/bash
# Rebuilds bakeoff/shared/buildings/*.glb from the original jimbogies Sketchfab downloads (CC BY 4.0).
#   bash bakeoff/tools/buildings/build_buildings.sh /path/to/sketchfab/glbs
# Steps per file: dedup + prune, textures resized (2048 max, 1024 for city_building_downtown_02) and re-encoded
# (JPEG q85; textures used by alpha-blended/masked materials stay PNG), then EXT_meshopt_compression
# (gltf-transform meshopt --level medium, which also quantizes with KHR_mesh_quantization).
# Unity needs com.unity.meshopt.decompress (in bakeoff/unity_urp/Packages/manifest.json) to read the result.
set -euo pipefail
SRC="${1:?folder with the original .glb downloads}"
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
OUT="$(cd "$HERE/../../shared" && pwd)/buildings"
TMP="$(mktemp -d)"
mkdir -p "$OUT"
(cd "$HERE" && npm ci --silent)
for n in apartment_complex_building city_building_downtown city_building_downtown_02 city_building_downtown_03 \
         downtown_brick_building downtown_city_building_04 fire_department_building graffiti_building; do
  max=2048; [ "$n" = city_building_downtown_02 ] && max=1024
  node "$HERE/optimize.mjs" "$SRC/$n.glb" "$TMP/$n.glb" "$max"
  npx -y @gltf-transform/cli meshopt "$TMP/$n.glb" "$OUT/$n.glb" --level medium
done
rm -rf "$TMP"
ls -la "$OUT"
