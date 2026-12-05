# Agent guide

Godot **4.7.2** stable, GDScript. Not the .NET build. The project feature tag is `4.7`.

Before you call work ready, run:

```bash
bash tools/verify.sh
```

On Windows:

```powershell
powershell -File tools/verify.ps1
```

That is the only verify command. It must pass. It fails if no test runs or any test fails. Do not report ready on a run you did not execute.

`GODOT_BIN` overrides the binary. Otherwise the script uses a cached 4.7.2 editor, then `godot` on `PATH` if that binary is 4.7.2, then downloads the official build. The 4.7.2 release has no separate headless zip. The Linux editor binary is the one that runs `--headless`. Cache path: `~/.cache/forklift-godot/4.7.2/` (Windows: `%LOCALAPPDATA%\forklift-godot\4.7.2`).

## Renderer

Forward+. SDFGI off. Volumetric fog off. The mobile renderer is only the `mobile` feature fallback. The window is 1920×1080. Distance fog in the main scene stays; that is not volumetric fog.

Do not turn SDFGI or volumetric fog on. The target PC is a Ryzen 5 3600, 16 GB RAM, and a Radeon RX 580 4 GB, at 1080p, holding a steady 60 fps.

## Layout

| Path | What goes there |
|---|---|
| `scripts/` | Rules and behavior. Prices, rates, faults, driving. |
| `scenes/` | Scenes. The perf flyover is `scenes/perf/`, not a gameplay scene. |
| `data/` | Tables and resources that are not code. Create it when you have some. |
| `docs/` | Notes. `DESIGN.md` at the repo root stays the short design. |
| `tests/` | Headless SceneTree tests. See `tests/README.md`. |
| `audio/` | Sound. Create it when you add a clip. |
| `assets/<source>/` | Art, one subfolder per source (`assets/kenney/`, `assets/quaternius/`, `assets/polyhaven/`). |
| `assets/CREDITS.md` | The credits log. Every third-party file is listed before it is used. |
| `tools/` | `verify.sh`, `verify.ps1`, the script check, the screenshot runner. |

## Names

Files and folders are `snake_case`: `job_loop.gd`, `perf_test.tscn`. Nodes are `PascalCase`: `ServiceTruck`, `ForSaleSign`.

## Axes

The nose points at **+Z**. That is forward for trucks (`VehicleBody3D` model front in this project). Facing +Z, the driver sits on **+X** and the passenger side is **-X**. The crane is on the passenger side, behind the cab.

Cameras still look down their own local **-Z**. That is Godot's camera. Do not flip a camera to +Z to match the truck.

## Art

Stylized, chunky, low-poly, one palette. Use one CC0 family for the whole scene, plus one shared toon shader. Do not mix Kenney, Quaternius, and Poly Haven meshes in the same view, and do not add a new shader per prop.

Textures are 1024 at most. Small props stay at 512. Draw calls stay under 1,500. VRAM stays around 1.5 GB. Measure with `scenes/perf/perf_test.tscn` (open it, press F6).

## Assets and the public repo

Assets are free CC0 only. Record the name, author, source URL, and license in `assets/CREDITS.md`. No purchases, no accounts, no license keys, no "free if you sign up" downloads.

New names you add (customers, shops, streets, companies) are fictional. The repo is public. Do not paste a real customer, dealer, or employer into a script or a data file.

## Code

Game rules live in plain scripts under `scripts/`, separate from the scenes, so a headless test can call them. `scripts/economy.gd` is the only copy of the prices and rates. Scenes place nodes. They do not hide the only copy of a rule.

Keep the code simple. Subtract before you add: delete a special case before you add a flag, a helper, or a second system. Match the file you are editing (tabs, types, short functions).

Do not change an existing test to make a new failure pass. Fix the game, or add a new `tests/*.gd` that prints its own `*_OK` line. `tests/README.md` is the contract.

## What verify runs

1. Headless import.
2. Compile every `.gd` file (`tools/check_scripts.gd`).
3. Every `tests/*.gd`. Each must exit 0 and print one line like `MILESTONE1_OK`.
4. A short headless smoke run of `scenes/main.tscn` (`--quit-after 120`).
5. Five screenshots.

gdUnit4 is not in the repo. The existing tests are SceneTree scripts, and gdUnit4 6.2.3's published Godot list stops at 4.7.1. Adding it means a large addon plus `project.godot` plugin entries, and it would not run the tests we have. If you vendor it later and a test `extends GdUnitTestSuite`, `tools/verify.sh` fails until you wire `addons/gdunit4/bin/GdUnitCmdTool.gd`.

## Screenshots

`tools/screenshot.gd` loads `scenes/main.tscn`, waits for the trucks to settle, and saves five PNGs. It is not part of the game. The HUD is hidden in the shots so the block is visible.

| File | View |
|---|---|
| `artifacts/screenshots/storage_unit.png` | Storage unit and the job desk |
| `artifacts/screenshots/for_sale_lot.png` | For-sale lot |
| `artifacts/screenshots/job_site.png` | SITE yard and the forklift |
| `artifacts/screenshots/truck_closeup.png` | Pickup, from the driver side of the nose |
| `artifacts/screenshots/crane.png` | F-750 crane, from the passenger rear |

`artifacts/` is gitignored. Do not commit the PNGs.

The Linux script runs them under `xvfb-run` at 1920×1080. It tries **Forward+ / Vulkan** first. On a machine with no `/dev/dri/renderD128` it pins lavapipe (`lvp_icd.json`) so a dead hardware ICD is not selected. If Forward+ does not write all five PNGs, it retries **Compatibility / OpenGL 3** through llvmpipe. `artifacts/screenshots/renderer.txt` and the `SCREENSHOT_RENDERER` log line say which one produced the files. The project setting stays Forward+.

Limits under xvfb: this is a software GPU, not the RX 580. Frame time in CI is not a performance result. Lavapipe is missing optional Vulkan extensions (variable rate shading, fragment density map). SDFGI and volumetric fog are already off. The Compatibility fallback does not honor a V-Sync change. Shadows and MSAA still draw, but they do not represent the target card.

### Putting shots on a pull request

`.github/workflows/verify.yml` runs `tools/verify.sh` on every pull request and every push to `main`. It caches Godot and uploads `artifacts/screenshots/` as a workflow artifact named `screenshots`.

On the PR, open the verify check, download the `screenshots` artifact, and drag the PNGs into the PR description so they render inline. In the body, name the five shots and point at the workflow run. Do not commit the files.

## Perf scene

`scenes/perf/perf_test.tscn` instances the main scene and flies a camera along a fixed path for about 20 seconds (1 second warmup, not counted). It prints average and minimum FPS, draw calls, primitives, and VRAM from `Performance` monitors, and writes `artifacts/perf/perf_test.json`.

James, on your PC: open `scenes/perf/perf_test.tscn` in Godot 4.7.2 and press **F6** (Run Current Scene). F5 runs the game and does not fly this camera. The budget line is 60 fps at 1920×1080 on the RX 580, draw calls under 1,500, VRAM about 1.5 GB. `PERF_RESULT within_budget=false` means the fps or draw-call target was missed. The scene still exits 0, because a software GPU in CI is not that card. `tools/verify.sh` does not run this flyover.
