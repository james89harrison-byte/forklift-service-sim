#!/usr/bin/env bash
# One verify command for the Unity project. Runs on the box (needs a Unity 6000.3.10f1 editor with a Personal license,
# xvfb-run, python3). Cloud VMs have no Unity, so they run only the dotnet stage: `bash tools/verify_unity.sh --core-only`.
# Fails if zero tests ran at any stage.
#   bash tools/verify_unity.sh                # everything
#   bash tools/verify_unity.sh --core-only    # dotnet tests + static checks (no Unity)
#   SKIP_RENDER=1 bash tools/verify_unity.sh  # compile + tests only (no screenshots / perf)
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJ="${PROJ:-$ROOT/unity}"
OUT="${OUT:-$ROOT/artifacts/verify}"
CORE_ONLY=0; [ "${1:-}" = "--core-only" ] && CORE_ONLY=1
mkdir -p "$OUT/shots" "$OUT/logs"
say() { printf '\n== %s\n' "$*"; }
fail() { echo "VERIFY_FAIL: $*" >&2; exit 1; }

# --- 1. static checks (no Unity) -------------------------------------------------------------
say "static checks"
python3 "$ROOT/tools/gen_meta.py" "$PROJ" | tee "$OUT/logs/gen_meta.txt"
grep -q "wrote 0 new" "$OUT/logs/gen_meta.txt" || fail "a hand-authored file has no .meta (gen_meta.py just wrote them; commit them)"
if grep -rn --include='*.cs' -E 'using UnityEngine|using UnityEditor' "$PROJ/Assets/Core"; then fail "Assets/Core must not reference UnityEngine"; fi
for f in "$ROOT"/data/*/*.json; do python3 -c "import json,sys; json.load(open(sys.argv[1]))" "$f" || fail "bad json $f"; done
bash "$ROOT/tools/sync_data.sh" --check || fail "unity job catalog is out of date with data/jobs/catalog.json (run tools/sync_data.sh)"

# --- 2. plain C# tests with dotnet (works in the cloud and on the box) ------------------------
say "dotnet tests (Assets/Core)"
DOTNET="$(command -v dotnet || true)"; [ -z "$DOTNET" ] && [ -x "$HOME/dotnet-sdk/dotnet" ] && DOTNET="$HOME/dotnet-sdk/dotnet"
if [ -n "$DOTNET" ]; then
  rm -rf "$PROJ/CoreTests~/bin" "$PROJ/CoreTests~/obj"
  "$DOTNET" test "$PROJ/CoreTests~/Forklift.Core.Tests.csproj" --logger "trx;LogFileName=$OUT/dotnet.trx" 2>&1 | tee "$OUT/logs/dotnet_test.txt"
  grep -Eq 'Passed!.*Total: +[1-9]' "$OUT/logs/dotnet_test.txt" || fail "dotnet ran zero tests or some failed"
elif [ "$CORE_ONLY" = 1 ]; then fail "no dotnet SDK (install one: https://dot.net/v1/dotnet-install.sh --channel 8.0)"
else echo "dotnet not found, skipping (Unity EditMode run below covers the same tests)"; fi
[ "$CORE_ONLY" = 1 ] && { echo VERIFY_OK_CORE_ONLY; exit 0; }

# --- 3. Unity ----------------------------------------------------------------------------------
UNITY="${UNITY:-}"
for c in "$HOME/Unity/Hub/Editor/6000.3.10f1/Editor/Unity" /opt/unity-editors/6000.3.10f1/Editor/Unity; do
  [ -z "$UNITY" ] && [ -x "$c" ] && UNITY="$c"
done
[ -x "${UNITY:-/nonexistent}" ] || fail "Unity 6000.3.10f1 not found (set UNITY=/path/to/Editor/Unity)"
grep -q "6000.3.10f1" "$PROJ/ProjectSettings/ProjectVersion.txt" || fail "ProjectVersion.txt is not 6000.3.10f1"
AVAIL_MB=$(free -m | awk '/^Mem:/{print $7}')
[ "$AVAIL_MB" -ge 6000 ] || fail "only ${AVAIL_MB} MB RAM available; the render stages need about 6 GB free (an earlier run was OOM-killed at 6.8 GB)"

say "compile"
"$UNITY" -batchmode -nographics -quit -projectPath "$PROJ" -logFile "$OUT/logs/compile.log" || { grep -m10 'error CS' "$OUT/logs/compile.log" || true; fail "compile failed (see logs/compile.log)"; }

say "EditMode tests"
rm -f "$OUT/editmode.xml"
"$UNITY" -batchmode -nographics -projectPath "$PROJ" -runTests -testPlatform EditMode -testResults "$OUT/editmode.xml" -logFile "$OUT/logs/editmode.log" || fail "EditMode tests failed (see editmode.xml)"
python3 - "$OUT/editmode.xml" <<'PY' || fail "EditMode: zero tests ran or some failed"
import re,sys
head=open(sys.argv[1]).read(2000)
total=int(re.search(r'total="(\d+)"',head).group(1)); failed=int(re.search(r'failed="(\d+)"',head).group(1))
print("EditMode total=%d failed=%d"%(total,failed)); sys.exit(0 if total>0 and failed==0 else 1)
PY

say "PlayMode tests (physics, no rendering)"
rm -f "$OUT/playmode.xml"
"$UNITY" -batchmode -nographics -projectPath "$PROJ" -runTests -testPlatform PlayMode -testResults "$OUT/playmode.xml" -logFile "$OUT/logs/playmode.log" || fail "PlayMode tests failed (see playmode.xml)"
python3 - "$OUT/playmode.xml" <<'PY' || fail "PlayMode: zero tests ran or some failed"
import re,sys
head=open(sys.argv[1]).read(2000)
total=int(re.search(r'total="(\d+)"',head).group(1)); failed=int(re.search(r'failed="(\d+)"',head).group(1))
print("PlayMode total=%d failed=%d"%(total,failed)); sys.exit(0 if total>0 and failed==0 else 1)
PY

if [ "${SKIP_RENDER:-0}" = 1 ]; then echo VERIFY_OK_NO_RENDER; exit 0; fi

# --- 4. screenshots + perf (software GL on the box; llvmpipe, so FPS is NOT the RX 6800 number) ---------
XV=(xvfb-run -a -s "-screen 0 1920x1080x24")
need_bake=0
if [ ! -d "$PROJ/Assets/Resources/Baked" ]; then
  need_bake=1
else
  while IFS= read -r src; do
    base=$(basename "$src")
    name="${base%.*}"
    if [ ! -f "$PROJ/Assets/Resources/Baked/${name}.prefab" ]; then
      need_bake=1
      break
    fi
  done < <(find "$PROJ/Assets/Art/Source" -type f \( -iname '*.glb' -o -iname '*.gltf' \))
fi
if [ "$need_bake" = 1 ]; then
  say "bake art (GPU-compress glb/gltf sources that are not in Assets/Resources/Baked yet)"
  "${XV[@]}" "$UNITY" -batchmode -force-glcore -quit -projectPath "$PROJ" -executeMethod Forklift.EditorTools.GlbBake.BakeMissing -logFile "$OUT/logs/bake.log" || fail "bake failed (see logs/bake.log)"
fi
say "smoke + screenshots"
export FORKLIFT_OUT="$OUT"
"${XV[@]}" "$UNITY" -batchmode -force-glcore -projectPath "$PROJ" -executeMethod Forklift.EditorTools.Verify.Screenshots -logFile "$OUT/logs/screenshots.log" || fail "screenshot stage failed"
[ "$(ls "$OUT"/shots/*.png 2>/dev/null | wc -l)" -ge 4 ] || fail "fewer than 4 screenshots in $OUT/shots"
grep -q 'FORKLIFT_SHOTS_OK' "$OUT/logs/screenshots.log" || fail "no FORKLIFT_SHOTS_OK in log"

say "perf (draw calls, triangles, texture MB; FPS here is llvmpipe, not the RX 6800)"
"${XV[@]}" "$UNITY" -batchmode -force-glcore -projectPath "$PROJ" -executeMethod Forklift.EditorTools.Verify.Perf -logFile "$OUT/logs/perf.log" || fail "perf stage failed"
grep -h '^PERF ' "$OUT/logs/perf.log" | tail -1 | tee "$OUT/perf.txt"
[ -s "$OUT/perf.txt" ] || fail "no PERF line"

pkill -u "$(id -u)" -f 'DotNetSdkRoslyn/VBCSCompiler' 2>/dev/null || true   # Unity leaves Roslyn servers (about 1 GB each) behind
echo VERIFY_OK
