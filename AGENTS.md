# AGENTS.md

Rules for changing this repo. The design lives in [DESIGN.md](DESIGN.md). This file is how to change the project without breaking it.

## Engine

- **Unity 6000.3.10f1**, **URP 17.3.0**, **Linear** color space, Windows target **DirectX 11**. The version is pinned in `unity/ProjectSettings/ProjectVersion.txt`. Do not upgrade it without James's yes.
- Input is the **legacy Input Manager**, read in one place (`GameInput`). Do not add the Input System package yet.
- The Unity project is the folder **`unity/`**. Open that folder in Unity Hub.
- The Godot game at the repo root (`project.godot`, `scripts/`, `scenes/`, `tests/`) is **frozen**. It stays until the Unity port reaches parity and James says to delete it. Only fix bugs there when James asks. It is the reference for rules and numbers when porting.
- Budget machine: Ryzen 5 3600, 16 GB RAM, **Radeon RX 6800 16 GB**, 1080p, steady **60 fps**.

## Layout (inside `unity/`)

| Path | What goes here |
|---|---|
| `Assets/Core/` | **Game rules in plain C#.** Assembly `Forklift.Core`, `noEngineReferences: true`. No `UnityEngine`, no MonoBehaviour. Prices, jobs, economy, driving math, boarding. |
| `Assets/Game/` | MonoBehaviours, scene wiring, UI, input, cameras. Assembly `Forklift.Game`, references Core. Thin: it reads and writes Core objects and does not hide formulas. |
| `Assets/Editor/` | Editor-only tools: `GlbBake`, `ProjectBootstrap`, `Verify`. Assembly `Forklift.Editor`. |
| `Assets/Tests/EditMode/Core/` | NUnit tests of Core. Also compiled by `dotnet test`, so they must not use UnityEngine. |
| `Assets/Tests/EditMode/Unity/` | EditMode tests that need UnityEngine. |
| `Assets/Tests/PlayMode/` | Physics and scene tests. |
| `Assets/Art/Source/` | Third-party `.glb` / `.gltf` as downloaded (meshopt-compressed copies). Committed. |
| `Assets/Art/Sky/` | HDRI sky and its material. |
| `Assets/Resources/Baked/` | **Generated, git-ignored.** GPU-compressed prefabs made from `Art/Source` by `GlbBake`. |
| `Assets/Scenes/` | `Main.unity`, `Perf.unity`. Scenes stay small; the world is built by code. |
| `Assets/Settings/` | URP asset, renderer, volume profile. Generated once by Unity and committed. Do not hand-edit. |
| `Assets/Resources/Data/` | Copy of the repo-root `data/*/*.json` (M2+). `tools/sync_data.sh` keeps it equal. |
| `CoreTests~/` | `dotnet test` project for Core. The `~` makes Unity ignore the folder. |
| `tools/` (repo root) | `verify_unity.sh`, `gen_meta.py`, other scripts. |
| `docs/shots/<milestone>/` | Screenshots for PRs (committed, small). |
| `CREDITS.md` (repo root) | Every third-party file Unity uses: name, author, source URL, license. |

## Names and space

- C#: types, methods, properties and public fields `PascalCase`. Private fields `_camelCase`. Constants `PascalCase`. One top-level type per file, file name = type name. Namespaces `Forklift.Core`, `Forklift.Game`, `Forklift.EditorTools`.
- Unity is left-handed, **Y up, meters, kilograms, seconds**. Show speed as mph (`Units.MpsToMph`).
- **Trucks face +Z. The driver side is -X (US left-hand drive). The passenger side is +X.** The Godot docs say driver = +X because Godot is right-handed; when porting Godot numbers, mirror X (`x -> -x`). glTF files loaded by glTFast also arrive mirrored in X.
- Scene objects are `PascalCase`. Layers: 8 `Player`, 9 `Vehicle`, 10 `World`.

## Art

Realistic and grounded, like American Truck Simulator and Farming Simulator. PBR materials, one HDRI sky, URP lit shaders. Do not mix in a stylized or toon look. One asset family (jimbogies buildings, Poly Haven kit and textures, Lightbody truck). New art needs James's yes first.

- Textures are baked to **DXT1/DXT5 with mips**: vehicles up to 2048, everything else 1024. Never ship glTFast's uncompressed textures (one 2K building is 336 MB uncompressed; 56 MB baked at 1024).
- Draw calls stay **under 1,500**. `Perf.unity` measures it.
- Keep texture memory under about **2 GB** in the street scene (RX 6800 has 16 GB, James's editor also needs RAM).

## Assets and names

Free and redistributable licenses only (CC0 or CC BY 4.0). No purchases, no accounts, no sign-ups, no Asset Store, no Fab Standard License files in the repo. Log every third-party file in `CREDITS.md` before committing it. This is a **public repo**: customers, shops, brands and places use fictional names. No real companies, no real people, no real logos.

## Code

- Game rules live in `Assets/Core` as plain C# a test can run with `dotnet test`. MonoBehaviours place objects and call Core. They do not hide formulas.
- Use C# 9 features only that Unity supports. Avoid `record` and `init`.
- Keep files short. Remove a special case before adding one.
- **Never hand-write `.meta` files.** Run `python3 tools/gen_meta.py unity` after adding scripts, folders, asmdefs, scenes or text assets. It writes a deterministic GUID per path and never overwrites an existing `.meta`. Meta files for imported art (glb, png, hdr) come from Unity on the box and are committed as-is.
- No new packages, no Asset Store, no plugins. The manifest is `unity/Packages/manifest.json`. A new package needs James's yes.
- Do not call the work ready until `bash tools/verify_unity.sh` exits 0 on the box. Cloud agents cannot run Unity (no license). They run `bash tools/verify_unity.sh --core-only` and write C# carefully; Forge checks the rest on the box and sends back errors.

## Verify

```bash
bash tools/verify_unity.sh              # box: everything
bash tools/verify_unity.sh --core-only  # cloud and GitHub Actions: static checks + dotnet tests of Core
SKIP_RENDER=1 bash tools/verify_unity.sh  # box: compile + EditMode + PlayMode only
```

What it runs, in order:
1. Static checks: every hand-authored file has a `.meta`; `Assets/Core` has no UnityEngine; every `data/**/*.json` parses.
2. `dotnet test unity/CoreTests~` (needs a .NET 8 SDK).
3. Unity compile (`-batchmode -nographics -quit`).
4. EditMode tests. **Zero tests is a failure.**
5. PlayMode tests. **Zero tests is a failure.**
6. Smoke run of `Main.unity` and screenshots to `artifacts/verify/shots/*.png` (software GL on the box).
7. `Perf`: prints one `PERF` line (draw calls, triangles, texture MB, FPS).

`artifacts/` is local output. Do not commit it. FPS from the box is software rendering (llvmpipe) and says nothing about the RX 6800. James runs `Perf.unity` on his PC for the real number.

## Performance scene

Budget on James's PC at 1920x1080: average FPS **at least 60**, peak draw calls **under 1,500**. Open `Assets/Scenes/Perf.unity` and press Play. A camera follows a fixed path for about 20 seconds, prints one `PERF` line and writes `perf.json` under `Application.persistentDataPath`, then stops Play mode. The first second is warm-up.

## Screenshots

Every PR attaches the screenshots from `artifacts/verify/shots/` (committed under `docs/shots/<milestone>/`). Fixed cameras: street wide, truck close-up, on-foot eye height, driver cab view, chase view. Forge renders them on the box.

## Pull requests

Draft PR from a branch off the last merged `main`. One owner per file set (see the milestone brief). Merge one PR at a time and re-run verify after each merge. Say plainly what James must do in the editor or on his PC.
