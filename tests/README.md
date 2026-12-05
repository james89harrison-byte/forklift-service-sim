# Tests

`bash tools/verify.sh` is the run everyone uses. It imports, compiles every `.gd`, runs these tests, smokes `scenes/main.tscn`, and writes screenshots. See [AGENTS.md](../AGENTS.md).

## SceneTree tests

Each file in `tests/*.gd` (not in a subfolder) is a headless test:

```bash
godot --headless --path . --script res://tests/milestone1_test.gd
```

The script `extends SceneTree`. On success it prints one line that matches `*_OK` and quits 0. `milestone1_test.gd` prints `MILESTONE1_OK`. `milestone2_test.gd` prints `MILESTONE2_OK`. A missing line or a non-zero exit fails `tools/verify.sh`. Zero `tests/*.gd` files fails it too.

Add a new test as another `tests/<name>_test.gd` with its own token, such as `AUDIO_OK`. Do not change what an existing test asserts so that a new bug goes green.

Run one file the same way while you work. Run `bash tools/verify.sh` before you call the work ready.

## gdUnit4

Not vendored. gdUnit4 6.2.3 is MIT and free, and its published Godot list stops at 4.7.1. The addon is large, it wants plugin entries in `project.godot`, and these tests are not `GdUnitTestSuite`s, so it would not execute them. The SceneTree runner stays.

If you add `addons/gdunit4` and a test `extends GdUnitTestSuite`, `tools/verify.sh` fails until you point it at `addons/gdunit4/bin/GdUnitCmdTool.gd`.

## Screenshots

Not tests. `tools/screenshot.gd` writes five PNGs under `artifacts/screenshots/`. The verify workflow uploads that folder as the `screenshots` artifact. Download it from the check, drag the PNGs into the PR body, and name them there. Do not commit them. `artifacts/screenshots/renderer.txt` records Forward+ or the OpenGL Compatibility fallback. xvfb on the CI VM is a software GPU (lavapipe, or llvmpipe if Forward+ cannot start). Those frames are not an RX 580 measurement.

## Perf

`scenes/perf/perf_test.tscn` is a measurement, not a pass/fail test. verify.sh does not run it.

On your PC, open that scene and press F6. The camera flies for about 20 seconds. The Output panel prints `PERF_FPS`, `PERF_DRAW_CALLS`, `PERF_PRIMITIVES`, `PERF_VRAM_MB`, and `PERF_RESULT`. The same numbers land in `artifacts/perf/perf_test.json` (gitignored).

Budget for the RX 580 4 GB at 1920×1080: steady 60 fps, draw calls under 1,500, about 1.5 GB VRAM. `within_budget` looks at minimum fps and max draw calls. The scene exits 0 either way.

A shorter capture, only from the command line:

```bash
godot --path . --scene res://scenes/perf/perf_test.tscn -- --seconds 2
```

F6 ignores that and uses 20 seconds.
