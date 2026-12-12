#!/usr/bin/env bash
# Keep the Unity copies of data/jobs, data/parts, and data/tools equal to the
# repo-root files. The repo-root files stay the source of truth until the Godot
# game is deleted.
#   bash tools/sync_data.sh          # copy
#   bash tools/sync_data.sh --check  # exit 1 if a copy is missing or different
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CHECK=0
if [ "${1:-}" = "--check" ]; then
  CHECK=1
fi

fail() {
  echo "sync_data: $*" >&2
  exit 1
}

sync_tree() {
  local tree="$1"
  local src_dir="$ROOT/data/$tree"
  local dst_dir="$ROOT/unity/Assets/Resources/Data/$tree"
  [ -d "$src_dir" ] || fail "missing $src_dir"
  local src
  for src in "$src_dir"/*.json; do
    [ -f "$src" ] || continue
    local name
    name="$(basename "$src")"
    local dst="$dst_dir/$name"
    if [ "$CHECK" = 1 ]; then
      [ -f "$dst" ] || fail "missing $dst"
      cmp -s "$src" "$dst" || fail "$dst differs from $src"
    else
      mkdir -p "$dst_dir"
      cp "$src" "$dst"
    fi
  done
  if [ "$CHECK" = 1 ] && [ -d "$dst_dir" ]; then
    local dst
    for dst in "$dst_dir"/*.json; do
      [ -f "$dst" ] || continue
      local name
      name="$(basename "$dst")"
      [ -f "$src_dir/$name" ] || fail "$dst has no source in $src_dir"
    done
  fi
}

sync_tree jobs
sync_tree parts
sync_tree tools
