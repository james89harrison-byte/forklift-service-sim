# AGENTS.md

Rules for changing this repo. The design lives in [DESIGN.md](DESIGN.md). This file is how to change the project without breaking it.

## Engine

- Godot **4.7.2 stable**, the standard GDScript build. Do not use the .NET build.
- Renderer is **Forward+**. **SDFGI off. Volumetric fog off.** The distance fog on the main scene stays. The Mobile renderer is only the `mobile` feature-tag fallback.
- Window is 1920×1080. Shadows stay on the single directional light already in `scenes/main.tscn`.

## Layout

| Path | What goes here |
|---|---|
| `scripts/` | Game rules. Prices, jobs, driving, crane. |
| `scenes/` | Scenes and their exports. Not formulas. |
| `data/` | Tables and other authored data. |
| `docs/` | Long notes. DESIGN.md stays short. |
| `tests/` | Headless scripts. See [tests/README.md](tests/README.md). |
| `audio/` | Sound files. |
| `assets/<source>/` | Third-party files, for example `assets/polyhaven/`. |
| `assets/CREDITS.md` | The credits log. |
| `tools/` | Verify, screenshots, and other project scripts. |
| `scenes/perf/` | The frame-time flythrough. |

## Names and space

- Files and folders are `snake_case`. Node names are `PascalCase`.
- Trucks face **+Z**. The driver side is **+X**. The passenger side is **-X**. The crane sits on the passenger rear.

## Art

Realistic PBR. The chosen lighting grade is ATS daylight: Poly Haven `lonely_road_afternoon` HDRI, one directional sun, soft shadows, SSAO, ACES, mild fog. No toon grade, and no SSR, SSIL, or glow. Poly Haven textures and that one HDRI for the sky. Kenney CC0 props are fine for repeated dressing (trees, fences, lights). Vehicle and prop meshes may be CC-BY Sketchfab files when `assets/CREDITS.md` lists the author, source, and license. In-game vehicle names stay fictional.

- Textures and the HDRI are **1024 max**, and 512 on small props. That is what keeps the RX 580 inside its VRAM budget.
- The target is a Ryzen 5 3600, 16 GB RAM, and a **Radeon RX 580 4 GB** at **1080p** and a **steady 60 fps**.
- Draw calls stay **under 1,500**. `scenes/perf/perf_test.tscn` measures this.

## Assets and names

Free and redistributable licenses only. No purchases, no accounts, no sign-ups. Poly Haven (CC0) is the source for textures and HDRIs. Log every third-party file in `assets/CREDITS.md` (name, author, source URL, license) before using it.

This is a public repo. Customers, shops, and places use fictional names. No real companies and no real people.

## Code

- Game rules live in plain scripts under `scripts/` that a test can run. Scenes place nodes and hold exports. They do not hide formulas.
- Keep scripts short. Remove a special case before adding one.
- Do not call the work ready until `bash tools/verify.sh` exits 0.
- Every PR attaches the screenshots in `artifacts/screenshots/` (storage unit, for-sale lot, job site, truck close-up, crane, road view, eye height, service rear, trees).

## Verify

From the repo root:

```bash
bash tools/verify.sh
```

On Windows, from the repo root:

```powershell
powershell -File tools/verify.ps1
```

The Linux script downloads Godot 4.7.2 stable (standard Linux x86_64 editor) into `~/.cache/godot/4.7.2` when that binary is missing. Godot 4.7.2 does not ship a separate headless editor; `--headless` on this binary is the headless run. Set `GODOT` to use a binary you already have. It must report `4.7.2`.

What it runs, in order:

1. Headless import.
2. `--check-only` on every `.gd` file outside `.godot/`, `addons/`, and `artifacts/`.
3. Every `tests/*.gd` script. Each must exit 0 and print a line like `MILESTONE1_OK`. **Zero tests is a failure.** Any failure is a failure.
4. gdUnit4, only when `addons/gdUnit4/bin/GdUnitCmdTool.gd` is present.
5. A short headless run of `scenes/main.tscn` (`--quit-after 120`).
6. A 2 second headless pass of the perf scene, so the scene loads. This does **not** judge the RX 580 budget.
7. Screenshots, written to `artifacts/screenshots/*.png`.

`artifacts/` is local output. Do not commit it.

## Screenshots

`tools/screenshot.gd` loads `scenes/main.tscn`, turns the gameplay cameras off, and saves five fixed shots. The camera offsets are fixed; the targets are the storage building, the two trucks, the site forklift and warehouse, the pickup, and the service-truck crane.

`tools/verify.sh` runs that script under **xvfb-run** when `DISPLAY` is unset, when `/dev/dri/card0` is missing, or when `VERIFY_FORCE_XVFB=1`. A machine with a display and a GPU uses the project renderer instead. This VM has `DISPLAY` set and no GPU node, so the run that was verified here is xvfb plus the **Compatibility renderer**: `--rendering-driver opengl3 --rendering-method gl_compatibility`, with llvmpipe (`LIBGL_ALWAYS_SOFTWARE=1`). Vulkan Forward+ cannot draw without a GPU. The game project is unchanged and stays Forward+. The window for these PNGs is **1280×720** so software GL finishes in reasonable time. James's play window stays 1920×1080.

`artifacts/screenshots/renderer.txt` records the adapter and the flags from the last capture. If OpenGL capture fails, `tools/verify.sh` tries Vulkan Forward+ once and records whichever command produced the PNGs.

Windows `tools/verify.ps1` has no Xvfb. It opens a window and uses the project renderer (Forward+ on the RX 580).

## Performance scene

Budget, measured on James's PC with Forward+ at 1920×1080:

- average FPS **at least 60**
- peak draw calls **under 1,500**

Min FPS, primitives, and VRAM are printed too. They are not a second gate. A headless or Compatibility capture will not hit this budget; do not treat those numbers as the RX 580 result.

How James runs it: open `scenes/perf/perf_test.tscn` and press **F6** (run current scene). A camera follows a fixed path for about 20 seconds, then the window closes. The Output panel prints one `PERF` line and one `PERF_JSON` line. The same object is written to `artifacts/perf/perf_test.json`. The first second is warmup and is not included in the averages.

## gdUnit4

Not vendored. The existing tests are `SceneTree` scripts that print `*_OK`, and gdUnit4 would not run them. Enabling it also means an `[editor_plugins]` entry in `project.godot`, which other work is editing. gdUnit4 stays out until someone needs its runner. It is MIT, from the official GitHub release of [godot-gdunit-labs/gdUnit4](https://github.com/godot-gdunit-labs/gdUnit4). If `addons/gdUnit4/bin/GdUnitCmdTool.gd` is added later, verify runs:

```bash
godot --headless --path . --script res://addons/gdUnit4/bin/GdUnitCmdTool.gd -- -a res://tests -c
```
