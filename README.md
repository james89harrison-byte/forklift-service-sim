# Forklift Field Service

You start a forklift service company from nothing. v1 is Chapter 1: on foot, with some savings and a rented storage unit. The first truck you can buy is a worn-out pickup. A used crane truck and an open lot come later.

The design doc is the source of truth: [DESIGN.md](DESIGN.md).

Milestone 1 is the greybox: a small city block, third-person walking, and two for-sale trucks. You start on foot. The raggedy pickup is the one you can afford. The F-750, with a rear-curbside crane, is the expensive listing.

Milestone 2 is one repair loop. A job terminal sits in front of the storage unit. You take a call at the SITE lot, diagnose the forklift, swap the part, and get an invoice.

## Open it in Godot 4.x on Windows

This project was verified with **Godot 4.7.2 stable**, the standard GDScript build.

1. Install Godot 4.7.2 from the [stable archive](https://godotengine.org/download/archive/4.7.2-stable/). Choose the standard Windows editor (GDScript).
2. Open the Godot Project Manager.
3. Click **Import**, select `project.godot` in this folder, then **Import & Edit**.
4. Press **F5**. You start on foot at the storage unit (labeled **STORAGE**), with cash in the top-left. Both trucks are on the **FOR SALE** lot a short walk to the east.

The first open creates a local `.godot/` folder. Git ignores it. The window is 1920×1080. The renderer is Forward+, with SDFGI and volumetric fog off. The Mobile renderer is the fallback for the `mobile` feature tag. Directional shadows use a 2048 atlas, 16-bit depth, and a 48 m range. MSAA is 2x.

No editor setup is required. Press F5 and play. The block, trucks, forklift, and job terminal are built from code when the scene starts, so the editor shows the spawn markers, collision, and wheel nodes rather than every box.

## Play the greybox

1. Look with the mouse. Walk with WASD, hold Shift to run, and press Space to jump. You do not own a truck yet.
2. Walk east to the lot labeled **FOR SALE**. Stand at the pickup's driver door. The hint reads **E: Buy Pickup $4,500**. Press **E**. Cash drops and that truck becomes yours. The F-750 lists at **$75,000**; the hint says **Not enough cash**, and **F** will not put you in it.
3. Press **F** at the pickup's door. The truck starts with the parking brake on. Press **Space** to release it. It should feel lighter and sloppier than a loaded service truck, and slower.
4. Drive with W/S and A/D. The service yard marked **SITE**, with the yellow forklift, is across the block.
5. Press **F** again to hop out beside the door. The parking brake comes back on.
6. Press **F4** to toggle debug drive on the F-750 without buying it (or check **Debug Drive** on the ServiceTruck node before you press F5). That counts as having the crane truck. Press **F3** to hide or show the FPS counter. Press **Esc** to free the mouse, and click the view to capture it again. F5–F8 are Godot editor run keys, so the game does not use them.

## Play a job

The clock in the top-left runs at one in-game minute per real second while you are not reading a panel. Cash and reputation sit next to it.

1. Walk to the desk in front of **STORAGE** (the sign says **JOBS**). Press **E**.
2. The board lists 1 to 3 calls: a fictional customer, the symptom, **SITE**, and an estimate. Press **1**, **2**, or **3** to accept one. **Esc** closes the board. A yellow marker appears over the forklift at SITE.
3. Buy the pickup with **E** if you have not already ($4,500), then drive it to SITE. **F** enters and exits. **Space** toggles the parking brake.
4. At the forklift, press **E**.
5. Press **1** to **4** to run the checks (fluid, battery voltage, starter, leaks). Each one skips a few minutes and prints a finding.
6. Press **5** to **8** to name the fault: **5** hydraulic hose, **6** bad starter, **7** dead battery, **8** blown fuse. A wrong pick costs time and 2 reputation. You can pick again.
7. Hose or starter, on foot, at the highlighted point:
   - **E** removes the old part.
   - Walk to the highlighted parts bin on your truck and press **E**. You carry a small box.
   - **E** at the forklift installs it.
   - **E** at the forklift test-runs it.
8. Dead battery: the board and the diagnosis both say **needs a crane truck**. The pickup cannot lift it. Press **F4** to debug-drive the F-750 (you cannot afford the $75,000 listing yet). The board, the diagnosis, and the crane station then treat the F-750 as yours. Park it next to the forklift with the parking brake on (**Space**).
9. Walk to the yellow station on the passenger rear corner. Facing the same way as the truck, that is the right side, toward the back. Press **E**. The outriggers come down.
10. Crane keys, while you stand at that station:
    - **A / D** slew the turret
    - **W / S** boom up / down
    - **X / Z** extend / retract
    - **F** lowers the hook, **R** raises it
    - **G** hooks or unhooks when the hook is close to a lift point
    - **E** or **Esc** leaves crane mode (unhook first)
11. Hook the old battery (the blue one on the forklift), set it on the ground, then hook the green battery off the pallet and lower it into the compartment. It snaps in when it is close and moving slowly. **Esc** out, then **E** at the forklift to test-run.
12. The invoice lists the service call, labor (diagnosis plus repair, billed in 0.25 hour steps), travel, $20 field supplies, the part at its tiered price, and a crane line at $40/hr if you used the crane. Cash goes up by the total minus the parts cost. Press **E** or **Esc** to close it. The forklift resets and the board has new jobs.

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
| `scripts/hud.gd` | Cash, clock, job line, hints, and FPS counter |
| `scripts/job_loop.gd` | Job board, diagnosis, swap steps, invoice |
| `scripts/forklift_unit.gd` | The SITE forklift, batteries, and job marker |
| `scripts/crane_rig.gd` | Crane slew, boom, winch, and hook |
| `tests/milestone1_test.gd` | Headless enter/exit and driving check |
| `tests/milestone2_test.gd` | Headless repair loop and crane check |
| `assets/CREDITS.md` | CC0 attributions (the credits log named in the design doc) |
| `audio/` | CC0 sound files (ogg) |
| `audio/default_bus_layout.tres` | Master, Music, SFX, Ambience, and UI buses |
| `scripts/audio/` | AudioManager plus the rigs it attaches to the player, trucks, crane, and job loop |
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
| `interact` | On foot | E. Buy a truck, open the job board, diagnose, or swap a part |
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
| `horn` | Truck | H. Pickup horn or the F-750 air horn, and HONK on the hint |
| `crane_slew_left` / `crane_slew_right` | Crane | A / D |
| `crane_boom_up` / `crane_boom_down` | Crane | W / S |
| `crane_extend` / `crane_retract` | Crane | X / Z |
| `crane_hook_down` / `crane_hook_up` | Crane | F lowers the hook, R raises it |
| `crane_hook_toggle` | Crane | G (hook or unhook) |
| `interact` | Crane | E, also leaves crane mode |
| `toggle_fps` | Any | F3 |
| `debug_drive` | Any | F4, toggles test-driving the F-750 without buying it. Counts as having the crane truck |
| `ui_cancel` | Any | Esc. Leaves crane mode first. Otherwise releases or captures the mouse |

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

## What to test

Headphones on. The city bed (birds, distant traffic) starts with the scene. Walk off the grass onto a road or the pads and the footsteps change. Buy the pickup, press **F**, and the door opens and shuts. The gas engine idles, then rises with the throttle and with speed. **H** is the pickup horn. Press **F4**, get in the F-750. That engine is a recorded medium-duty diesel (Iveco Daily 3.0), lower than the Ford Courier gas loop in the pickup. **H** is a truck air horn. Braking at speed, and toggling the parking brake with **Space**, hiss. **F** out plays the door again.

At the job board, opening it clicks. Accepting a job plays a short confirm. A wrong fault, or buying a truck you cannot afford, plays the error. On a hose job, the leak check hisses. Removing the old part and taking the new one are a ratchet. Installing it is an impact gun. **Test run** cranks, then the forklift catches, and the invoice plays a cash-register sting (bell and coins).

On the crane, the outriggers whine on the way down and clack when they lock. Slewing, booming, and **X** / **Z** (extend / retract) keep the hydraulic whine going. **F** pays the winch out and **R** reels it in. **G** clanks the hook. The new battery thunks when it seats in the compartment.

Volumes are linear 0–1 in `user://audio.cfg` under `volume`: `master`, `music`, `sfx`, `ambience`, `ui`. The file is written the first time you play, if it is missing. Music is a bus with nothing on it. There is no slider screen. Esc still only frees or captures the mouse.

The headless checks below still have to pass. They stay silent, because the dummy audio driver leaks playback objects if anything is actually mixed, and they must not print script errors. A normal Godot window plays the sounds.

## Headless check

From the project folder, with Godot 4.7.2 on `PATH`:

```
godot --headless --path . --import
godot --headless --path . --quit-after 120
godot --headless --path . --script res://tests/milestone1_test.gd
godot --headless --path . --script res://tests/milestone2_test.gd
```

The first test spawns the block, walks, jumps, buys the pickup, drives, steers, and checks the crane side. It prints `MILESTONE1_OK`.

The second test accepts each job, diagnoses it, swaps the part, and checks the invoice against the formula. It also checks that the battery job is blocked without the crane truck, then drives the hook with the crane actions until the battery snaps in. It prints `MILESTONE2_OK`.
