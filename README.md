# Forklift Field Service

You run a forklift repair business from the seat of an F-750 service truck with a crane. Take calls across one small city, diagnose and fix forklifts, pay the bills, and grow from one truck to a crew.

The design doc is the source of truth: [DESIGN.md](DESIGN.md).

This repository is the Godot project scaffold. Milestone 1 (greybox, third-person movement, and F-750 driving) comes next.

## Open it in Godot 4.x on Windows

This project was verified with **Godot 4.7.2 stable**, the standard GDScript build.

1. Install Godot 4.7.2 from the [stable archive](https://godotengine.org/download/archive/4.7.2-stable/). Choose the standard Windows editor (GDScript).
2. Open the Godot Project Manager.
3. Click **Import**, select `project.godot` in this folder, then **Import & Edit**.
4. Press **F5**. Godot runs `scenes/main.tscn`: a flat ground plane, one shadowed directional light, a sky, light distance fog, and a camera.

The first open creates a local `.godot/` folder. Git ignores it. The window is 1920×1080. The renderer is Forward+, with SDFGI and volumetric fog off. The Mobile renderer is the fallback for the `mobile` feature tag.

## Target hardware

- CPU: Ryzen 5 3600
- RAM: 16 GB
- GPU: Radeon RX 580, 4 GB VRAM
- Resolution: 1920×1080
- Frame rate: a steady 60 fps

Texture sizes, the VRAM budget, and the rest of the performance rules are in [DESIGN.md](DESIGN.md).

## Layout

| Path | Purpose |
|---|---|
| `project.godot` | Name, 1920×1080 window, Forward+ renderer, input map, main scene |
| `icon.svg` | Project icon |
| `scenes/main.tscn` | Scene that runs on F5 |
| `scripts/main.gd` | Root script, ready for Milestone 1 |
| `assets/CREDITS.md` | CC0 attributions (the credits log named in the design doc) |
| `DESIGN.md` | One-page design |

## Input map

The same physical keys are on more than one action when the design uses them in different modes. Gameplay code reads the action for the current mode (on foot, in the truck, or on the crane remote).

| Action | Mode | Binding |
|---|---|---|
| `move_forward` | On foot | W |
| `move_back` | On foot | S |
| `move_left` | On foot | A |
| `move_right` | On foot | D |
| `run` | On foot | Shift |
| `interact` | On foot | E (interact or pick up) |
| `drop` | On foot | Q |
| `tablet` | On foot | Tab |
| `tool_1` … `tool_4` | On foot | 1–4 |
| `look_left`, `look_right`, `look_up`, `look_down` | On foot | Unbound. Milestone 1 reads relative mouse motion. Milestone 4 binds the right stick here. |
| `throttle` | Truck | W |
| `brake` | Truck | S |
| `steer_left` | Truck | A |
| `steer_right` | Truck | D |
| `parking_brake` | Truck | Space |
| `enter_exit` | Truck | F |
| `horn` | Truck | H |
| `crane_slew_left` / `crane_slew_right` | Crane | Q / E |
| `crane_boom_up` / `crane_boom_down` | Crane | R / F |
| `crane_extend` / `crane_retract` | Crane | Z / X |
| `crane_hook_up` / `crane_hook_down` | Crane | C / V |
| `crane_hook_toggle` | Crane | G (hook or unhook) |

Gamepad support is Milestone 4: sticks for move and look, triggers for throttle and brake, crane on sticks and bumpers. The action names above are already in the input map.

## In the editor

Import the project and press F5. The main scene, window size, renderer, and keyboard actions are already set.

Milestone 1 is where on-foot movement, mouse look, and the truck get built. That code is not in this scaffold.
