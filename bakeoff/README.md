# Engine bake-off

Same repair-bay scene in Godot, Unity, and Unreal, so the three can be compared from screenshots. The game under the repo root is not part of this test. `bakeoff/.gdignore` keeps the game project from importing this folder.

The scene is one shop bay: stained concrete floor, painted metal walls, an open roll-up door, a wood bench, a metal tool chest, and one forklift with the engine cover open. Cameras, lights, and placement are in `scene.json`. Units are meters, Y is up, the door is on the -Z wall, and the bench wall is +X.

## What rendered

| Engine | Status | Shots |
|---|---|---|
| Godot 4.7.2 Forward+ | Rendered on this machine with Vulkan lavapipe (software). | `shots/godot_1_wide.png`, `shots/godot_2_three_quarter.png`, `shots/godot_3_engine.png` |
| Unity 6.3 LTS (6000.3.10f1) HDRP | Editor downloaded. It exits immediately with no license. Project and capture script are in `unity/`. | not rendered |
| Unreal Engine 5 | Not installed. A Linux build needs an Epic account linked to GitHub, and a GPU. Setup notes are in `unreal/README.md`. | not rendered |

There is no side-by-side of three engines. Unity and Unreal did not draw a frame, and those frames were not invented. `shots/godot_contact.png` is only the three Godot frames, labeled, on one sheet.

`shots/renderer.txt` is the adapter from the Godot capture: llvmpipe, Vulkan 1.4, Forward+, 1920×1080, AgX, SSAO, SSR, SDFGI, glow, volumetric fog.

Lavapipe is a CPU Vulkan driver. It is darker in the doorway, slower, and less sharp than the same scene on an RX 6800. The project settings are the ones intended for that GPU (Forward+, 4K shadows, 4× MSAA, SDFGI). The PNGs are the lavapipe result, not an RX 6800 result.

## Godot, again

From the repo root, with Godot 4.7.2 on `PATH` or in `~/.cache/godot/4.7.2`:

```bash
export VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json
xvfb-run -a -s "-screen 0 1920x1080x24" \
  godot --path bakeoff --rendering-driver vulkan --rendering-method forward_plus \
  --script res://godot/capture.gd
```

Do not pass `--headless`. That flag does not draw. `BAKEOFF_PREVIEW=1` skips SDFGI, SSR, and fog so a framing check is faster.

Rebuild the shared glTF files with `python3 bakeoff/tools/build_assets.py`.

## Truck city

A second scene: an original medium-duty box truck (fictional NORTHLINE marking, no badges) parked on a PBR commercial street. Buildings are simple masses with Poly Haven brick, plaster, and concrete, framed glass, parapets, and awnings. Taller blocks sit further north. The sky is the Poly Haven Kloofendal daytime HDRI. Godot tonemaps with ACES. Shots:

| Shot | Path |
|---|---|
| Wide street | `shots/godot_truck_city_1.png` |
| Low front 3/4 | `shots/godot_truck_city_2.png` |
| Box body | `shots/godot_truck_city_3.png` |

Godot:

```bash
export VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json
xvfb-run -a -s "-screen 0 1920x1080x24" \
  godot --path bakeoff --rendering-driver vulkan --rendering-method forward_plus \
  --script res://godot/capture_truck_city.gd
```

Unity uses the same Play-mode path as the bay: menu **Bakeoff → Build Truck City And Capture**, then Play. That writes `shots/unity_truck_city_1.png`, `_2`, and `_3`. It still needs a Unity license. This machine does not have one, so those PNGs are not in the repo.

Unreal, on Windows, from `bakeoff/unreal/ForkliftBakeoff`:

```powershell
.\run_bakeoff.ps1 -Scene truck_city
```

That sets `BAKEOFF_RUN=1` and `BAKEOFF_SCENE=truck_city`. The default scene is still the bay. The editor closes itself after `shots/unreal_truck_city_1.png`, `_2`, and `_3`.

## Unity and Unreal

See [unity/README.md](unity/README.md) and [unreal/README.md](unreal/README.md). Credits are in [CREDITS.md](CREDITS.md).
