# Forklift Field Service

You start a forklift service company from nothing. v1 is Chapter 1: on foot, with some savings and a rented storage unit. The first truck you can buy is a worn-out pickup. A used crane truck and an open lot come later.

The design doc is the source of truth: [DESIGN.md](DESIGN.md).

Milestone 1 is a playable greybox: a small city block, third-person walking, and two for-sale trucks. You start on foot. The raggedy pickup is the one you can afford. The F-750, with a rear-curbside crane, is the expensive listing.

## Open it in Godot 4.x on Windows

This project was verified with **Godot 4.7.2 stable**, the standard GDScript build.

1. Install Godot 4.7.2 from the [stable archive](https://godotengine.org/download/archive/4.7.2-stable/). Choose the standard Windows editor (GDScript).
2. Open the Godot Project Manager.
3. Click **Import**, select `project.godot` in this folder, then **Import & Edit**.
4. Press **F5**. You start on foot at the storage unit (labeled **STORAGE**), with cash in the top-left. Both trucks are on the **FOR SALE** lot a short walk to the east.

The first open creates a local `.godot/` folder. Git ignores it. The window is 1920×1080. The renderer is Forward+, with SDFGI and volumetric fog off. The Mobile renderer is the fallback for the `mobile` feature tag. Directional shadows use a 2048 atlas, 16-bit depth, and a 48 m range. MSAA is 2x.

No editor setup is required for Milestone 1. Press F5 and play. The block, truck body, and forklift are built from code when the scene starts, so the editor shows the spawn marker, collision, and wheel nodes rather than every box.

## Play the greybox

1. Look with the mouse. Walk with WASD, hold Shift to run, and press Space to jump. You do not own a truck yet.
2. Walk east to the lot labeled **FOR SALE**. Stand at the pickup's driver door. The hint reads **E: Buy Pickup $4,500**. Press **E**. Cash drops and that truck becomes yours. The F-750 lists at **$75,000**; the hint says **Not enough cash**, and **F** will not put you in it.
3. Press **F** at the pickup's door. The truck starts with the parking brake on. Press **Space** to release it. It should feel lighter and sloppier than a loaded service truck, and slower.
4. Drive with W/S and A/D. The service yard marked **SITE**, with the yellow forklift, is across the block.
5. Press **F** again to hop out beside the door. The parking brake comes back on.
6. Press **F8** to toggle debug drive on the F-750 without buying it (or check **Debug Drive** on the ServiceTruck node before you press F5). Press **F3** to hide or show the FPS counter. Press **Esc** to free the mouse, and click the view to capture it again.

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
| `scenes/main.tscn` | Scene that runs on F5. Storage-unit spawn marker, sun, sky, fog |
| `scenes/player.tscn` | Capsule player and orbit camera |
| `scenes/pickup.tscn` | Worn half-ton. Same vehicle script, softer tuning |
| `scenes/truck.tscn` | F-750 service truck, wheels, door markers, chase camera |
| `scripts/economy.gd` | The only copy of the prices, rates, and part tiers |
| `docs/ECONOMY.md` | The long economy tables. [DESIGN.md](DESIGN.md) stays short |
| `scripts/main.gd` | Places the truck and captures the mouse |
| `scripts/city_block.gd` | Greybox roads, buildings, storage unit, and the customer site |
| `scripts/player.gd` | Walk, run, jump, and enter/exit |
| `scripts/truck.gd` | Truck driving and the box-built F-750 |
| `scripts/orbit_camera.gd` | Shared mouse orbit with spring-arm collision |
| `scripts/hud.gd` | Enter/exit hint and FPS counter |
| `tests/milestone1_test.gd` | Headless enter/exit and driving check |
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
| `jump` | On foot | Space |
| `interact` | On foot | E, buy the for-sale truck you are standing next to |
| `drop` | On foot | Q |
| `tablet` | On foot | Tab |
| `tool_1` … `tool_4` | On foot | 1–4 |
| `look_left`, `look_right`, `look_up`, `look_down` | On foot | Unbound. Milestone 1 reads relative mouse motion. Milestone 4 binds the right stick here. |
| `throttle` | Truck | W |
| `brake` | Truck | S (brakes while rolling forward, then reverse) |
| `steer_left` | Truck | A |
| `steer_right` | Truck | D |
| `parking_brake` | Truck | Space, toggles. Also applied when you exit |
| `enter_exit` | Truck | F, near the driver's door of a truck you own, or from the seat |
| `horn` | Truck | H (flashes HONK on the hint) |
| `crane_slew_left` / `crane_slew_right` | Crane | Q / E |
| `crane_boom_up` / `crane_boom_down` | Crane | R / F |
| `crane_extend` / `crane_retract` | Crane | Z / X |
| `crane_hook_up` / `crane_hook_down` | Crane | C / V |
| `crane_hook_toggle` | Crane | G (hook or unhook) |
| `toggle_fps` | Any | F3 |
| `debug_drive` | Any | F8, toggles test-driving the F-750 without buying it |
| `ui_cancel` | Any | Esc, releases or captures the mouse |

Gamepad support is Milestone 4: sticks for move and look, triggers for throttle and brake, crane on sticks and bumpers. The action names above are already in the input map.

## Tuning in the inspector

Select the node and edit the script exports. Changes apply the next time you press F5. Wheel exports on the truck are copied onto every wheel when the scene starts.

**Player** (`scenes/player.tscn`): `walk_speed`, `run_speed`, `acceleration`, `deceleration`, `jump_velocity`, `gravity`.

**Player → CameraPivot**: `mouse_sensitivity`, `initial_pitch_degrees`, `min_pitch_degrees`, `max_pitch_degrees`. Spring length and collision margin are on the SpringArm3D child.

**Truck** (`scenes/truck.tscn`): `engine_force_max`, `reverse_force`, `brake_force`, `parking_brake_force`, `coast_brake`, `max_speed`, `max_reverse_speed`, `max_steer_degrees`, `steer_speed`, `high_speed_steer_ratio`, `enter_distance`, `start_with_parking_brake`. The wheel group is `wheel_radius`, `wheel_rest_length`, `suspension_travel`, `suspension_stiffness`, `suspension_max_force`, `damping_compression`, `damping_relaxation`, `wheel_friction_slip`, `wheel_roll_influence`.

The same Truck node also has the rigid-body values `mass` (4500 kg), `linear_damp`, `angular_damp`, and `center_of_mass`.

**Truck → CameraPivot**: `mouse_sensitivity`, pitch limits, `recenter`, `recenter_yaw_degrees`, `recenter_pitch_degrees`, `recenter_speed`. Set `recenter_speed` to 0 to keep the orbit where you leave it.

Prices live in `scripts/economy.gd`. A new company starts at $85/hr labor, a $75 service call, and $50/hr travel. The Main node copies those into `labor_rate`, `service_call_fee`, and `travel_rate` at start. An override above 0 on Main replaces one of them. There is no rates screen until Milestone 3. A `price_override` above 0 on a truck replaces its catalog price. `starting_cash_override` does the same for savings. The long tables are in [docs/ECONOMY.md](docs/ECONOMY.md).

`PlayerSpawn`, `PickupSpawn`, and `ServiceSpawn` in `scenes/main.tscn` place the player and the two listings. The storage unit and the FOR SALE pad stay where `scripts/city_block.gd` puts them. Wheel hardpoints are the Wheel nodes. The nose is +Z. Facing that way, the driver sits on +X and the passenger side is -X. The F-750 crane is the `Crane` node (Turret yaw, BoomPivot lift).

## Headless check

From the project folder, with Godot 4.7.2 on `PATH`:

```
godot --headless --path . --quit-after 120
godot --headless --path . --script res://tests/milestone1_test.gd
```

The test spawns the block, walks, jumps, enters the truck, drives, steers, exits beside the door, and checks that the orbit camera shortens against a building. It prints `MILESTONE1_OK` when every check passes.
