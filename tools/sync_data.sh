#!/usr/bin/env bash
# Keep the Unity copy of the job catalog equal to data/jobs/catalog.json.
# The repo-root file stays the source of truth until the Godot game is deleted.
# data/parts and data/tools are M3a and are not copied.
#   bash tools/sync_data.sh          # copy
#   bash tools/sync_data.sh --check  # exit 1 if the copy is missing or different
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
SRC="$ROOT/data/jobs/catalog.json"
DST="$ROOT/unity/Assets/Resources/Data/jobs/catalog.json"
if [ "${1:-}" = "--check" ]; then
  if [ ! -f "$DST" ]; then
    echo "sync_data: missing $DST" >&2
    exit 1
  fi
  if ! cmp -s "$SRC" "$DST"; then
    echo "sync_data: $DST differs from $SRC" >&2
    exit 1
  fi
  exit 0
fi
mkdir -p "$(dirname "$DST")"
cp "$SRC" "$DST"
