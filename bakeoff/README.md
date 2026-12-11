# Engine bake-off

Same repair-bay scene in Godot, Unity, and Unreal, so the three can be compared from screenshots. The game under the repo root is not part of this test. `bakeoff/.gdignore` keeps the game project from importing this folder.

The Unity art now lives in `unity/Assets/Art/Source` (street, Lightbody, downtown buildings, Poly Haven kit) and `unity/Assets/Art/Sky` (the daytime HDRI). The Godot, HDRP, and Unreal engine projects were removed after that move. The screenshots under `bakeoff/shots/` stay. Source textures, props, and the shop-bay files that the bake scripts still read stay under `bakeoff/shared` and `bakeoff/assets`.

The scene was one shop bay: stained concrete floor, painted metal walls, an open roll-up door, a wood bench, a metal tool chest, and one forklift with the engine cover open. Units are meters, Y is up, the door is on the -Z wall, and the bench wall is +X.

## What rendered

| Engine | Status | Shots |
|---|---|---|
| Godot 4.7.2 Forward+ | Rendered on this machine with Vulkan lavapipe (software). | `shots/godot_1_wide.png`, `shots/godot_2_three_quarter.png`, `shots/godot_3_engine.png` |
| Unity 6.3 LTS (6000.3.10f1) HDRP | Editor downloaded. It exited immediately with no license. The HDRP project was removed when the URP project moved to `unity/`. | not rendered |
| Unreal Engine 5 | Not installed. The Unreal project was removed with the other bake-off engine folders. | not rendered |

There is no side-by-side of three engines. Unity and Unreal did not draw a frame, and those frames were not invented. `shots/godot_contact.png` is only the three Godot frames, labeled, on one sheet.

`shots/renderer.txt` is the adapter from the Godot capture: llvmpipe, Vulkan 1.4, Forward+, 1920×1080, AgX, SSAO, SSR, SDFGI, glow, volumetric fog.

Lavapipe is a CPU Vulkan driver. It is darker in the doorway, slower, and less sharp than the same scene on an RX 6800. The project settings are the ones intended for that GPU (Forward+, 4K shadows, 4× MSAA, SDFGI). The PNGs are the lavapipe result, not an RX 6800 result.

## Godot, again

The Godot bake-off project (`bakeoff/project.godot`, `bakeoff/godot/`) was removed. The PNGs it wrote are still in `shots/`. Rebuild the shared glTF files that remain here with `python3 bakeoff/tools/build_assets.py`.

## Truck city

A second scene: the Lightbody '90 MD utility pickup (CC BY 4.0, Daniel Zhabotinsky) parked on a PBR commercial street. Buildings are simple masses with Poly Haven brick, plaster, and concrete, framed glass, parapets, and awnings. Taller blocks sit further north. The sky is the Poly Haven Kloofendal daytime HDRI. Godot tonemaps with ACES. Shots:

| Shot | Path |
|---|---|
| Wide street | `shots/godot_truck_city_1.png` |
| Low front 3/4 | `shots/godot_truck_city_2.png` |
| Box body | `shots/godot_truck_city_3.png` |

Those truck-city captures used the bake-off engine projects, which are gone. The playable street is the Unity project at the repo-root `unity/` folder.

## Credits

Credits for files that stayed in this folder are in [CREDITS.md](CREDITS.md). The Unity project's copy of the art is in the repo-root [CREDITS.md](../CREDITS.md).
