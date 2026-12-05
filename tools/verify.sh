#!/usr/bin/env bash
# One command for every agent, before calling work ready.
# Headless import, compile every .gd, run tests/*.gd, smoke main.tscn, then screenshots.
# Fails if zero tests ran or any test fails.
#
# Godot 4.7.2 has no separate headless zip. This downloads the Linux editor build
# and passes --headless for everything except screenshots.
# Screenshots need a display: xvfb-run, Forward+ on lavapipe when no GPU is present,
# Compatibility/OpenGL if Forward+ cannot start.
#
#   bash tools/verify.sh
#   GODOT_BIN=/path/to/godot bash tools/verify.sh

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

GODOT_VERSION="4.7.2"
GODOT_TAG="4.7.2-stable"
GODOT_ZIP="Godot_v${GODOT_VERSION}-stable_linux.x86_64.zip"
GODOT_SHA256="cadd3204e728a35d3f13adb7fd0d7902636b79f6b95c40c265eb73b6c35329e4"
GODOT_URL="https://github.com/godotengine/godot-builds/releases/download/${GODOT_TAG}/${GODOT_ZIP}"
CACHE_DIR="${GODOT_CACHE_DIR:-${XDG_CACHE_HOME:-$HOME/.cache}/forklift-godot/${GODOT_VERSION}}"
CACHED_BIN="${CACHE_DIR}/Godot_v${GODOT_VERSION}-stable_linux.x86_64"

fail() {
	echo "FAIL: $*" >&2
	exit 1
}

run_tool() {
	if command -v stdbuf >/dev/null 2>&1; then
		stdbuf -oL -eL "$@"
	else
		"$@"
	fi
}

version_ok() {
	local reported
	reported="$("$1" --version 2>/dev/null || true)"
	[[ "$reported" == "${GODOT_VERSION}"* ]]
}

ensure_godot() {
	if [[ -n "${GODOT_BIN:-}" ]]; then
		version_ok "$GODOT_BIN" || fail "GODOT_BIN is not Godot ${GODOT_VERSION}: $("$GODOT_BIN" --version 2>&1 || true)"
		GODOT="$GODOT_BIN"
		return
	fi
	if [[ -x "$CACHED_BIN" ]] && version_ok "$CACHED_BIN"; then
		GODOT="$CACHED_BIN"
		return
	fi
	if command -v godot >/dev/null 2>&1 && version_ok "$(command -v godot)"; then
		GODOT="$(command -v godot)"
		return
	fi
	mkdir -p "$CACHE_DIR"
	local zip="${CACHE_DIR}/${GODOT_ZIP}"
	echo "Downloading Godot ${GODOT_VERSION} Linux editor (${GODOT_URL})"
	curl -fL --retry 3 --retry-delay 2 -o "$zip" "$GODOT_URL"
	echo "${GODOT_SHA256}  ${zip}" | sha256sum -c -
	unzip -o "$zip" -d "$CACHE_DIR"
	chmod +x "$CACHED_BIN"
	[[ -x "$CACHED_BIN" ]] || fail "Godot binary missing after unzip: $CACHED_BIN"
	version_ok "$CACHED_BIN" || fail "downloaded Godot is not ${GODOT_VERSION}"
	GODOT="$CACHED_BIN"
}

log_has_script_error() {
	grep -E 'SCRIPT ERROR|Parse Error|Failed to load script' "$1"
}

ensure_godot
echo "GODOT $($GODOT --version)"
echo "GODOT_BIN $GODOT"

echo "== import =="
import_log="$(mktemp)"
if ! run_tool "$GODOT" --headless --path "$ROOT" --audio-driver Dummy --import >"$import_log" 2>&1; then
	cat "$import_log"
	fail "Godot import failed"
fi
if log_has_script_error "$import_log"; then
	cat "$import_log"
	fail "Godot import reported a script error"
fi

echo "== script check =="
check_log="$(mktemp)"
if ! run_tool "$GODOT" --headless --path "$ROOT" --audio-driver Dummy --script res://tools/check_scripts.gd >"$check_log" 2>&1; then
	cat "$check_log"
	fail "script check failed"
fi
cat "$check_log"
grep -q '^SCRIPT_CHECK_OK$' "$check_log" || fail "script check did not print SCRIPT_CHECK_OK"
check_count="$(awk '/^SCRIPT_CHECK_COUNT / { print $2 }' "$check_log" | tail -n 1)"
[[ "${check_count:-0}" -ge 1 ]] || fail "script check compiled zero files"

echo "== tests =="
mapfile -t test_files < <(find tests -maxdepth 1 -type f -name '*.gd' | sort)
if [[ "${#test_files[@]}" -eq 0 ]]; then
	fail "zero tests ran (no tests/*.gd)"
fi
ran=0
for test_path in "${test_files[@]}"; do
	echo "TEST ${test_path}"
	test_log="$(mktemp)"
	if ! run_tool "$GODOT" --headless --path "$ROOT" --audio-driver Dummy --script "res://${test_path}" >"$test_log" 2>&1; then
		cat "$test_log"
		fail "${test_path} failed"
	fi
	if ! grep -Eq '^[[:alnum:]]+_OK$' "$test_log"; then
		cat "$test_log"
		fail "${test_path} did not print a *_OK line"
	fi
	grep -E '^[[:alnum:]]+_OK$' "$test_log"
	ran=$((ran + 1))
done
if [[ "$ran" -lt 1 ]]; then
	fail "zero tests ran"
fi
echo "TESTS_OK ${ran}"

if [[ -d addons/gdunit4 ]]; then
	if grep -Rqs --include='*.gd' -e 'extends GdUnitTestSuite' tests; then
		fail "tests extend GdUnitTestSuite, but this runner does not execute gdUnit4. Wire addons/gdunit4/bin/GdUnitCmdTool.gd or keep using SceneTree tests."
	fi
	echo "GDUNIT4 addon is present and no test extends GdUnitTestSuite. SceneTree tests are the runner."
else
	echo "GDUNIT4 skipped. Not added. SceneTree tests in tests/*.gd are the runner."
fi

echo "== smoke scenes/main.tscn =="
smoke_log="$(mktemp)"
if ! run_tool "$GODOT" --headless --path "$ROOT" --audio-driver Dummy --quit-after 120 >"$smoke_log" 2>&1; then
	cat "$smoke_log"
	fail "main scene smoke run failed"
fi
if log_has_script_error "$smoke_log"; then
	cat "$smoke_log"
	fail "main scene smoke run reported a script error"
fi
echo "SMOKE_OK"

echo "== screenshots =="
if ! command -v xvfb-run >/dev/null 2>&1; then
	fail "xvfb-run is not installed. Install xvfb (Ubuntu: sudo apt-get install -y xvfb mesa-vulkan-drivers libgl1-mesa-dri)."
fi
shot_dir="${ROOT}/artifacts/screenshots"
rm -rf "$shot_dir"
mkdir -p "$shot_dir"

# No GPU render node: pin lavapipe so Godot does not pick a dead hardware ICD.
if [[ -z "${VK_ICD_FILENAMES:-}" && ! -e /dev/dri/renderD128 && -f /usr/share/vulkan/icd.d/lvp_icd.json ]]; then
	export VK_ICD_FILENAMES="/usr/share/vulkan/icd.d/lvp_icd.json"
	echo "SCREENSHOT_GPU software lavapipe (no /dev/dri/renderD128)"
fi

run_shots() {
	local method="$1"
	local driver="$2"
	local log="$3"
	local timeout_bin=()
	if command -v timeout >/dev/null 2>&1; then
		timeout_bin=(timeout 180)
	fi
	echo "SCREENSHOT_TRY method=${method} driver=${driver}"
	run_tool "${timeout_bin[@]}" xvfb-run -a --server-args="-screen 0 1920x1080x24" \
		"$GODOT" --path "$ROOT" \
		--display-driver x11 \
		--rendering-driver "$driver" \
		--rendering-method "$method" \
		--audio-driver Dummy \
		--resolution 1920x1080 \
		--windowed \
		--disable-vsync \
		--script res://tools/screenshot.gd -- --out "$shot_dir" >"$log" 2>&1
}

shots_ok() {
	local log="$1"
	grep -q '^SCREENSHOTS_OK$' "$log" || return 1
	local name
	for name in storage_unit for_sale_lot job_site truck_closeup crane; do
		[[ -s "${shot_dir}/${name}.png" ]] || return 1
		local bytes
		bytes="$(stat -c%s "${shot_dir}/${name}.png")"
		[[ "$bytes" -ge 8000 ]] || return 1
	done
}

shot_log="$(mktemp)"
shot_method="forward_plus"
shot_driver="vulkan"
if ! run_shots "$shot_method" "$shot_driver" "$shot_log" || ! shots_ok "$shot_log"; then
	echo "Forward+ screenshots did not succeed. Falling back to Compatibility / OpenGL."
	cat "$shot_log" || true
	rm -rf "$shot_dir"
	mkdir -p "$shot_dir"
	shot_method="gl_compatibility"
	shot_driver="opengl3"
	shot_log="$(mktemp)"
	export LIBGL_ALWAYS_SOFTWARE=1
	export MESA_LOADER_DRIVER_OVERRIDE=llvmpipe
	export GALLIUM_DRIVER=llvmpipe
	if ! run_shots "$shot_method" "$shot_driver" "$shot_log" || ! shots_ok "$shot_log"; then
		cat "$shot_log" || true
		fail "screenshots failed on Forward+ and on Compatibility"
	fi
fi
grep -E '^(SCREENSHOT_|SCREENSHOTS_)' "$shot_log" || true
{
	echo "method=${shot_method}"
	echo "driver=${shot_driver}"
	echo "display=xvfb 1920x1080"
	if [[ -n "${VK_ICD_FILENAMES:-}" ]]; then
		echo "vk_icd=${VK_ICD_FILENAMES}"
	fi
	grep -E '^SCREENSHOT_(RENDERER|DEVICE) ' "$shot_log" || true
} >"${shot_dir}/renderer.txt"
echo "SCREENSHOT_RENDERER_FILE ${shot_dir}/renderer.txt"
echo "VERIFY_OK tests=${ran} renderer=${shot_method} screenshots=5"
