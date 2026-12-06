#!/usr/bin/env bash
# Import, check every GDScript, run tests, smoke the main scene, capture screenshots.
# Exit 0 only when all of that passes. Zero tests is a failure.
#
# Godot 4.7.2 has no separate headless editor download. The standard Linux
# x86_64 editor is cached under ~/.cache/godot/4.7.2 and run with --headless.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

GODOT_VERSION="4.7.2"
BIN_NAME="Godot_v${GODOT_VERSION}-stable_linux.x86_64"
CACHE="${GODOT_CACHE_DIR:-$HOME/.cache/godot/${GODOT_VERSION}}"
ZIP_URL="https://github.com/godotengine/godot-builds/releases/download/${GODOT_VERSION}-stable/${BIN_NAME}.zip"
ZIP_SHA256="cadd3204e728a35d3f13adb7fd0d7902636b79f6b95c40c265eb73b6c35329e4"

SHOTS=(storage_unit for_sale_lot job_site truck_closeup crane eye_height dealer_shop paycheck_stub startup_screen)

log() { printf '%s\n' "$*"; }
die() { printf 'FAIL: %s\n' "$*" >&2; exit 1; }

version_ok() {
  case "$1" in
    "${GODOT_VERSION}"*) return 0 ;;
    *) return 1 ;;
  esac
}

ensure_godot() {
  if [[ -n "${GODOT:-}" ]]; then
    GODOT_BIN="$GODOT"
  elif command -v godot >/dev/null 2>&1 && version_ok "$(godot --version 2>/dev/null || true)"; then
    GODOT_BIN="$(command -v godot)"
  else
    GODOT_BIN="${CACHE}/${BIN_NAME}"
    if [[ ! -x "$GODOT_BIN" ]]; then
      command -v curl >/dev/null 2>&1 || die "curl is required to download Godot ${GODOT_VERSION}"
      command -v unzip >/dev/null 2>&1 || die "unzip is required to download Godot ${GODOT_VERSION}"
      command -v sha256sum >/dev/null 2>&1 || die "sha256sum is required to check the Godot download"
      mkdir -p "$CACHE"
      local zip="${CACHE}/${BIN_NAME}.zip"
      if [[ ! -f "$zip" ]] || ! echo "${ZIP_SHA256}  ${zip}" | sha256sum -c - >/dev/null 2>&1; then
        log "Downloading Godot ${GODOT_VERSION} from ${ZIP_URL}"
        curl -fL --retry 3 --retry-delay 2 -o "${zip}.partial" "$ZIP_URL"
        mv "${zip}.partial" "$zip"
        echo "${ZIP_SHA256}  ${zip}" | sha256sum -c -
      fi
      unzip -o -q "$zip" -d "$CACHE"
      if [[ ! -x "$GODOT_BIN" ]]; then
        local found
        found="$(find "$CACHE" -type f -name "$BIN_NAME" -print -quit)"
        [[ -n "$found" ]] || die "Godot binary ${BIN_NAME} was not in the zip"
        chmod +x "$found"
        if [[ "$found" != "$GODOT_BIN" ]]; then
          mv "$found" "$GODOT_BIN"
        fi
      fi
      chmod +x "$GODOT_BIN"
    fi
  fi
  [[ -x "$GODOT_BIN" ]] || die "Godot binary is not executable: ${GODOT_BIN}"
  local ver
  ver="$("$GODOT_BIN" --version)"
  version_ok "$ver" || die "expected Godot ${GODOT_VERSION}, got ${ver}"
  log "Godot ${ver} (${GODOT_BIN})"
}

run_godot() {
  log "+ godot $*"
  "$GODOT_BIN" "$@"
}

import_project() {
  log "== Import =="
  run_godot --headless --path "$ROOT" --import
}

check_scripts() {
  log "== Script check =="
  local files=()
  local rel
  while IFS= read -r rel; do
    files+=("$rel")
  done < <(find . -type f -name '*.gd' \
    -not -path './.godot/*' \
    -not -path './addons/*' \
    -not -path './artifacts/*' \
    | sed 's|^\./||' | sort)
  [[ ${#files[@]} -gt 0 ]] || die "no .gd files to check"
  local rel_path log_file
  for rel_path in "${files[@]}"; do
    log_file="$(mktemp)"
    if ! "$GODOT_BIN" --headless --path "$ROOT" --check-only --script "res://${rel_path}" >"$log_file" 2>&1; then
      cat "$log_file"
      rm -f "$log_file"
      die "script check failed: ${rel_path}"
    fi
    if grep -E 'Parse Error|SCRIPT ERROR|Failed to load script|Compile Error' "$log_file" >/dev/null; then
      cat "$log_file"
      rm -f "$log_file"
      die "script check reported an error: ${rel_path}"
    fi
    rm -f "$log_file"
    log "ok ${rel_path}"
  done
  log "Script check passed (${#files[@]} files)"
}

run_tests() {
  log "== Tests =="
  shopt -s nullglob
  local files=(tests/*.gd)
  shopt -u nullglob
  [[ ${#files[@]} -gt 0 ]] || die "no tests ran (tests/*.gd is empty)"
  local f log_file base
  for f in "${files[@]}"; do
    base="$(basename "$f")"
    log_file="$(mktemp)"
    log "-- ${f}"
    if ! "$GODOT_BIN" --headless --path "$ROOT" --script "res://${f}" >"$log_file" 2>&1; then
      cat "$log_file"
      rm -f "$log_file"
      die "${base} exited non-zero"
    fi
    cat "$log_file"
    if ! grep -E '(^|[[:space:]])[A-Za-z0-9_]+_OK([[:space:]]|$)' "$log_file" >/dev/null; then
      rm -f "$log_file"
      die "${base} did not print a *_OK line"
    fi
    rm -f "$log_file"
  done
  if [[ -f addons/gdUnit4/bin/GdUnitCmdTool.gd ]]; then
    log "== gdUnit4 =="
    run_godot --headless --path "$ROOT" --script res://addons/gdUnit4/bin/GdUnitCmdTool.gd -- -a res://tests -c
  else
    log "gdUnit4 not installed; tests/*.gd only (see tests/README.md)"
  fi
  log "Tests passed (${#files[@]} scripts)"
}

smoke_main() {
  log "== Smoke: scenes/main.tscn =="
  local log_file
  log_file="$(mktemp)"
  if ! "$GODOT_BIN" --headless --path "$ROOT" --quit-after 120 >"$log_file" 2>&1; then
    cat "$log_file"
    rm -f "$log_file"
    die "main scene smoke exited non-zero"
  fi
  if grep -E 'SCRIPT ERROR|Parse Error|Failed to load script' "$log_file" >/dev/null; then
    cat "$log_file"
    rm -f "$log_file"
    die "main scene smoke hit a script error"
  fi
  rm -f "$log_file"
  log "Smoke passed"
}

smoke_perf() {
  log "== Perf scene load (headless, not a budget gate) =="
  local log_file
  log_file="$(mktemp)"
  if ! env PERF_SECONDS=2 "$GODOT_BIN" --headless --path "$ROOT" res://scenes/perf/perf_test.tscn -- --seconds 2 >"$log_file" 2>&1; then
    cat "$log_file"
    rm -f "$log_file"
    die "perf scene exited non-zero"
  fi
  cat "$log_file"
  if ! grep -E '(^|[[:space:]])PERF_OK([[:space:]]|$)' "$log_file" >/dev/null; then
    rm -f "$log_file"
    die "perf scene did not print PERF_OK"
  fi
  rm -f "$log_file"
}

shot_pngs_ok() {
  local name path bytes
  for name in "${SHOTS[@]}"; do
    path="${ROOT}/artifacts/screenshots/${name}.png"
    [[ -f "$path" ]] || return 1
    bytes="$(stat -c%s "$path")"
    [[ "$bytes" -ge 8000 ]] || return 1
  done
  return 0
}

capture_screenshots() {
  log "== Screenshots =="
  rm -rf "${ROOT}/artifacts/screenshots"
  mkdir -p "${ROOT}/artifacts/screenshots"
  local log_file how
  log_file="$(mktemp)"

  try_shot() {
    local how="$1"
    shift
    local code=0
    log "Screenshot attempt: ${how}"
    set +e
    timeout --kill-after=15 180 "$@" >"$log_file" 2>&1
    code=$?
    set -e
    cat "$log_file"
    if [[ $code -ne 0 ]]; then
      log "Screenshot attempt failed (${how}, exit ${code})"
      return 1
    fi
    if ! grep -q 'SCREENSHOT_OK' "$log_file"; then
      log "Screenshot attempt did not print SCREENSHOT_OK (${how})"
      return 1
    fi
    if ! shot_pngs_ok; then
      log "Screenshot attempt did not write the screenshot set (${how})"
      return 1
    fi
    printf 'command=%s\n' "$how" >> "${ROOT}/artifacts/screenshots/renderer.txt"
    return 0
  }

  # xvfb when there is no display, no GPU node, or the caller forces it.
  # A desktop with DISPLAY and /dev/dri/card0 uses the project renderer (Forward+).
  # This VM sets DISPLAY but has no /dev/dri card, so capture goes through xvfb.
  local use_xvfb=0
  if [[ -n "${VERIFY_FORCE_XVFB:-}" || -z "${DISPLAY:-}" || ! -e /dev/dri/card0 ]]; then
    use_xvfb=1
  fi
  if [[ "$use_xvfb" -eq 0 ]]; then
    try_shot "display project-renderer" \
      "$GODOT_BIN" --path "$ROOT" --audio-driver Dummy --resolution 1280x720 \
      --script res://tools/screenshot.gd \
      && { rm -f "$log_file"; log "Screenshots passed"; return; }
    log "Project renderer failed on DISPLAY. Falling back to xvfb + OpenGL3."
    rm -rf "${ROOT}/artifacts/screenshots"
    mkdir -p "${ROOT}/artifacts/screenshots"
  fi

  command -v xvfb-run >/dev/null 2>&1 || die "xvfb-run is required for screenshots (apt install xvfb)"

  local xvfb=(xvfb-run -a --server-args="-screen 0 1600x900x24")
  if try_shot "xvfb-run opengl3 gl_compatibility (llvmpipe)" \
    env -u WAYLAND_DISPLAY LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=llvmpipe \
    "${xvfb[@]}" \
    "$GODOT_BIN" --path "$ROOT" \
      --display-driver x11 \
      --audio-driver Dummy \
      --rendering-driver opengl3 \
      --rendering-method gl_compatibility \
      --resolution 1280x720 \
      --script res://tools/screenshot.gd
  then
    rm -f "$log_file"
    log "Screenshots passed (Compatibility / OpenGL3 under xvfb)"
    return
  fi

  rm -rf "${ROOT}/artifacts/screenshots"
  mkdir -p "${ROOT}/artifacts/screenshots"
  if try_shot "xvfb-run vulkan forward_plus" \
    env -u WAYLAND_DISPLAY \
    "${xvfb[@]}" \
    "$GODOT_BIN" --path "$ROOT" \
      --display-driver x11 \
      --audio-driver Dummy \
      --rendering-driver vulkan \
      --rendering-method forward_plus \
      --resolution 1280x720 \
      --script res://tools/screenshot.gd
  then
    rm -f "$log_file"
    log "Screenshots passed (Forward+ / Vulkan under xvfb)"
    return
  fi

  rm -f "$log_file"
  die "screenshots failed. See the log above. OpenGL3/llvmpipe and Vulkan Forward+ both failed."
}

main() {
  ensure_godot
  import_project
  check_scripts
  run_tests
  smoke_main
  smoke_perf
  capture_screenshots
  capture_mechanic_shots
  log "VERIFY_OK"
}

mechanic_pngs_ok() {
  local name path bytes
  for name in mechanic_highlight mechanic_tray mechanic_inspect; do
    path="${ROOT}/artifacts/screenshots/${name}.png"
    [[ -f "$path" ]] || return 1
    bytes="$(stat -c%s "$path")"
    [[ "$bytes" -ge 8000 ]] || return 1
  done
  return 0
}

capture_mechanic_shots() {
  log "== Mechanic screenshots =="
  mkdir -p "${ROOT}/artifacts/screenshots"
  local log_file
  log_file="$(mktemp)"
  local use_xvfb=0
  if [[ -n "${VERIFY_FORCE_XVFB:-}" || -z "${DISPLAY:-}" || ! -e /dev/dri/card0 ]]; then
    use_xvfb=1
  fi
  local xvfb=(xvfb-run -a --server-args="-screen 0 1600x900x24")

  try_mech() {
    local how="$1"
    shift
    local code=0
    log "Mechanic shot attempt: ${how}"
    set +e
    timeout --kill-after=15 180 "$@" >"$log_file" 2>&1
    code=$?
    set -e
    cat "$log_file"
    if [[ $code -ne 0 ]]; then
      log "Mechanic shot failed (${how}, exit ${code})"
      return 1
    fi
    if ! grep -q 'MECHANIC_SHOT_OK' "$log_file"; then
      log "Mechanic shot did not print MECHANIC_SHOT_OK (${how})"
      return 1
    fi
    if ! mechanic_pngs_ok; then
      log "Mechanic shot did not write three PNGs (${how})"
      return 1
    fi
    return 0
  }

  if [[ "$use_xvfb" -eq 0 ]]; then
    if try_mech "display project-renderer" \
      "$GODOT_BIN" --path "$ROOT" --audio-driver Dummy --resolution 1280x720 \
      --script res://tools/mechanic_shot.gd
    then
      rm -f "$log_file"
      log "Mechanic screenshots passed"
      return
    fi
    log "Project renderer failed for the mechanic view. Falling back to xvfb."
  fi

  command -v xvfb-run >/dev/null 2>&1 || die "xvfb-run is required for mechanic screenshots"

  if try_mech "xvfb-run opengl3 gl_compatibility (llvmpipe)" \
    env -u WAYLAND_DISPLAY LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=llvmpipe \
    "${xvfb[@]}" \
    "$GODOT_BIN" --path "$ROOT" \
      --display-driver x11 \
      --audio-driver Dummy \
      --rendering-driver opengl3 \
      --rendering-method gl_compatibility \
      --resolution 1280x720 \
      --script res://tools/mechanic_shot.gd
  then
    rm -f "$log_file"
    log "Mechanic screenshots passed"
    return
  fi

  rm -f "$log_file"
  die "mechanic screenshots failed"
}

main "$@"
