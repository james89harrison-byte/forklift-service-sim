# Forklift Field Service

You start a forklift service company from nothing. v1 is Chapter 1: on foot, with some savings and a rented storage unit. The first truck you can buy is a worn-out pickup. A used crane truck and an open lot come later.

The design doc is the source of truth: [DESIGN.md](DESIGN.md).

## Open it in Unity

The playable build is the Unity project in `unity/`. The Godot project at the repo root is a frozen reference.

1. Install [Unity Hub](https://unity.com/download) and editor **6000.3.10f1**. Install the editor on the **D:** drive.
2. In Unity Hub, click **Add**, choose the `unity/` folder, and open the project.
3. The first open imports the art and bakes GPU textures. That takes a few minutes. The editor shows a progress bar (`Forklift > Bake Art` runs the same bake later).
4. Open `Assets/Scenes/Main.unity` and press **Play**.

You stand on the south sidewalk of a downtown street, looking toward a parked **Lightbody** utility truck. You have **$6,000**. The clock says **8:00 AM**.

## What you can do now

- Walk to the desk in the open south yard and press **E**. The job board shows 1 to 3 calls. Press **1**, **2**, or **3** to accept one. A gold marker appears over the forklift on the SITE pad.
- Walk to the Lightbody's driver door and press **E**. The prompt reads **[E] Buy Lightbody  $4,500**. Cash becomes **$1,500**. Then **F** gets in.
- Drive to the SITE pad. Get out, look at the forklift, and press **E**. **1** to **4** run the checks. **5** to **8** name the fault. A wrong pick costs 10 minutes and 2 reputation.
- Press **E** to swap the part, then **E** again for the test run. The invoice shows the quote. Cash goes up by the profit. **E** or **Esc** closes it.
- At **6:00 PM** the day ends on its own. **E** at the cot by the desk also ends the day. You wake at 8:00 AM the next morning.

- **WASD** walks, **Shift** runs, **Space** jumps, the mouse looks. **Esc** frees the mouse, and a click captures it again. **F3** toggles the FPS counter.
- After you own the truck, the prompt at the driver door reads **[F] Get in Lightbody**. **F** gets in. The engine is off and the parking brake is on.
- **I** starts the engine (it cranks, then runs). **Space** toggles the parking brake. **W** is throttle. **S** is the brake, not reverse. **A/D** steer.
- **K** is neutral. **Page Down** selects reverse. **Page Up** selects drive. **M** toggles automatic and manual. **H** is the horn (no sound yet). **L** toggles the headlights. **C** cycles cab, hood, and chase. The mouse looks around in the cab and hood views.
- **F** gets out from any of those cameras when the truck is slower than 2 m/s. Faster than that, the hint says **Slow down to get out**.

## Frozen reference: Godot

Milestone 1 in Godot is the greybox: a small city block, first-person walking, and two for-sale trucks. You start on foot. The raggedy pickup is the one you can afford. The F-750, with a rear-curbside crane, is the expensive listing.

Milestone 2 is one repair loop. A job terminal sits in front of the storage unit. You take a call at the SITE lot, diagnose the forklift, swap the part, and get an invoice.

## Open the frozen Godot reference on Windows

The Godot game stays until the Unity port reaches parity. It was verified with **Godot 4.7.2 stable**, the standard GDScript build. `bash tools/verify.sh` still checks it.

1. Install Godot 4.7.2 from the [stable archive](https://godotengine.org/download/archive/4.7.2-stable/). Choose the standard Windows editor (GDScript).
2. Open the Godot Project Manager.
3. Click **Import**, select `project.godot` in this folder, then **Import & Edit**.
4. Press **F5**. You start on foot at the storage unit (labeled **STORAGE**), with cash in the top-left. Both trucks are on the **FOR SALE** lot a short walk to the east.

The first open creates a local `.godot/` folder. Git ignores it. The window is 1920×1080. The renderer is Forward+, with SDFGI and volumetric fog off. The Mobile renderer is the fallback for the `mobile` feature tag. Directional shadows use a 2048 atlas, 16-bit depth, and a 48 m range. MSAA is 2x.

No editor setup is required. Press F5 and play. The block, trucks, forklift, and job terminal are built from code when the scene starts, so the editor shows the spawn markers, collision, and wheel nodes rather than every box.

## Play the greybox

1. Look with the mouse. Walk with WASD, hold Shift to run, and press Space to jump. You do not own a truck yet.
2. Walk east to the lot labeled **FOR SALE**. Stand at the pickup's driver door and look at the truck. A prompt by the crosshair reads **[E] Buy Pickup**. Press **E**. Cash drops and that truck becomes yours. The F-750 lists at **$75,000**; the prompt says **Not enough cash**, and **F** will not put you in it.
3. Press **F** at the pickup's door. The truck starts with the parking brake on and the engine off. Press **I** to start it, then **Space** to release the brake. It should feel lighter than the loaded service truck, and worn.
4. Drive with **W** and **A/D**. **S** is the brake, not reverse. **K** is neutral (**N** buys the next tool on the office book). **Page Down** selects reverse, **Page Up** returns to drive. You start in the cab. The service yard marked **SITE**, with the yellow forklift, is across the block. The speedometer reads mph.
5. Press **F** again to hop out beside the door. The parking brake comes back on.
6. Press **F4** to toggle debug drive on the F-750 without buying it (or check **Debug Drive** on the ServiceTruck node before you press F5). That counts as having the crane truck. Press **F3** to hide or show the FPS counter. Press **Esc** to free the mouse, and click the view to capture it again. F5–F8 are Godot editor run keys, so the game does not use them.

## Play a job

The clock in the top-left runs at one in-game minute per real second while you are not reading a panel. Cash and reputation sit next to it.

1. Walk to the desk in front of **STORAGE** (the sign says **JOBS**). Look at it and press **E**.
2. The board lists 1 to 3 calls: a fictional customer, the symptom, **SITE**, and an estimate. Press **1**, **2**, or **3** to accept one. **Esc** closes the board. A yellow marker appears over the forklift at SITE.
3. Buy the pickup with **E** if you have not already ($4,500), then drive it to SITE. **F** enters and exits. **I** starts the engine. **Space** toggles the parking brake.
4. Look at the forklift and press **E**. **R** opens the mechanic view from there.
5. Press **1** to **4** to run the checks (fluid, battery voltage, starter, leaks). Each one skips a few minutes and prints a finding.
6. Press **5** to **8** to name the fault: **5** hydraulic hose, **6** bad starter, **7** dead battery, **8** blown fuse. A wrong pick costs time and 2 reputation. You can pick again.
7. Hose or starter, on foot, at the highlighted point:
   - **E** removes the old part.
   - Walk to the highlighted parts bin on your truck and press **E**. You carry a small box.
   - **E** at the forklift installs it.
   - **E** at the forklift test-runs it.
8. Dead battery: the board and the diagnosis both say **needs a crane truck**. The pickup cannot lift it. Press **F4** to debug-drive the F-750 (you cannot afford the $75,000 listing yet). The board, the diagnosis, and the crane station then treat the F-750 as yours. Park it next to the forklift with the parking brake on (**Space**).
9. Walk to the yellow station on the passenger rear corner. Facing the same way as the truck, that is the right side, toward the back. Look at the station and press **E**. The outriggers come down. The crane keys are the same; mouse look stays first person so you can watch the hook.
10. Crane keys, while you stand at that station:
    - **A / D** slew the turret
    - **W / S** boom up / down
    - **X / Z** extend / retract
    - **F** lowers the hook, **R** raises it
    - **G** hooks or unhooks when the hook is close to a lift point
    - **E** or **Esc** leaves crane mode (unhook first)
11. Hook the old battery (the blue one on the forklift), set it on the ground, then hook the green battery off the pallet and lower it into the compartment. It snaps in when it is close and moving slowly. **Esc** out, then **E** at the forklift to test-run.
12. The invoice lists the service call, labor (diagnosis plus repair, billed in 0.25 hour steps), travel, $20 field supplies, the part at its tiered price, and a crane line at $40/hr if you used the crane. Cash goes up by the total minus the parts cost. Press **E** or **Esc** to close it. The forklift resets and the board has new jobs.

## Run the office

The date and clock sit in the top-left. A day runs from 8:00 AM to 6:00 PM. Look at the cot beside the storage unit and press **E** to sleep sooner. At 6:00 PM the day ends on its own.

You already own a basic hand tool set. Press **Tab** at the job desk for rates, the ledger, and parts. Look at the orange **TOOLS** truck and press **E**. The prompt reads **[E] Tool Store**, and that opens the store. **N** on this book opens the same store.

- **1 / 2** change labor by $5, **3 / 4** the service call, **5 / 6** travel. The page shows what established shops charge.
- The month lists income, expenses, and profit. Rent is $200 on the last night. Insurance ($250) and the phone ($80) start once you own the F-750. Fuel is charged when the day ends.
- **7 / 8 / 9** buy a hose, a starter, or a battery for the truck. If a job's part is not on the truck, it says **Waiting on Parts**. Buy it, go back, and the invoice adds another service call. A delivered battery's cost is on the invoice.
- **N** opens the tool store. Buy one item at a time. Save up for them the same way you save for the truck.
- **Y** saves and **U** loads the one slot (cash, day, trucks, stock, rates, customers, reputation, tools).
- At $150,000 the HUD says **Buy the open lot**. **E** at the open-lot sign, or **B** on this page, buys it and ends Chapter 1.

Cash below zero is a warning on the HUD. Still negative after 30 in-game days, the game ends.

Some board lines say **Lost to** a rival shop. A sharp rate jump draws a complaint, and a customer can leave.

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
| `scenes/player.tscn` | Capsule player, eye-level camera, and the interact ray |
| `scenes/pickup.tscn` | Worn half-ton. Same vehicle script, softer tuning |
| `scenes/truck.tscn` | F-750 service truck, wheels, door markers, chase camera |
| `scripts/economy.gd` | The only copy of the prices, rates, and part tiers |
| `docs/ECONOMY.md` | The long economy tables. [DESIGN.md](DESIGN.md) stays short |
| `scripts/main.gd` | Places the truck and captures the mouse |
| `scripts/city_block.gd` | Greybox roads, buildings, storage unit, and the customer site |
| `scripts/player.gd` | First-person walk, run, jump, and enter/exit |
| `scripts/truck.gd` | Truck body, enter/exit, cameras, and the box-built F-750 |
| `scripts/vehicle/powertrain.gd` | Engine, gearbox, and fuel for both trucks |
| `scenes/ui/dashboard.tscn` | Speedometer, tachometer, gear, fuel, and the F-750 air gauge |
| `scripts/orbit_camera.gd` | Shared mouse orbit with spring-arm collision |
| `scripts/hud.gd` | Cash, clock, job line, hints, and FPS counter |
| `scripts/job_loop.gd` | Job board, diagnosis, swap steps, invoice |
| `scripts/repair/` | Part tree, tools, diagnosis readings, repair view |
| `scripts/business/` | Calendar, bills, rates, customers, rivals, parts counter, tool truck, save |
| `data/jobs/` | Job cards: symptoms, bad parts, weights |
| `data/parts/` | Forklift systems, assemblies, bolts, fluids |
| `data/tools/` | Repair gate names and the tool store catalog. Prices stay in `scripts/economy.gd` |
| `docs/REPAIR.md` | Node names and the repair rules |
| `scenes/ui/office_screen.tscn` | Rates, ledger, parts, and tool catalog |
| `tests/repair_test.gd` | Headless part-tree check. Prints `REPAIR_OK` |
| `scripts/forklift_unit.gd` | The SITE forklift, batteries, and job marker |
| `scripts/crane_rig.gd` | Crane slew, boom, winch, and hook |
| `tests/first_person_test.gd` | Eye height, hidden body, center ray |
| `tests/milestone1_test.gd` | Headless enter/exit and driving check |
| `tests/milestone2_test.gd` | Headless repair loop and crane check |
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
| `interact` | On foot | E. Buy a truck, open the job board, diagnose, swap a part, sleep, or shop |
| `drop` | On foot | Q |
| `tablet` | On foot | Tab, at the job desk. Rates, ledger, parts, and tools |
| `tool_1` … `tool_4` | On foot | 1–4 |
| `look_left`, `look_right`, `look_up`, `look_down` | On foot | Unbound. Milestone 1 reads relative mouse motion. Milestone 4 binds the right stick here. |
| `throttle` | Truck | W |
| `brake` | Truck | S, service brake. The pickup is hydraulic. The F-750 air brake takes a moment to build |
| `steer_left` | Truck | A. Positive steer yaws left, toward +X |
| `steer_right` | Truck | D |
| `parking_brake` | Truck | Space, toggles. Also applied when you exit. The F-750 hisses |
| `enter_exit` | Truck | F. Enters at the driver's door. Exits only from the cab. At the crane station F lowers the hook instead |
| `horn` | Truck | H (flashes HONK on the hint) |
| `engine_toggle` | Truck | I, start or stop the engine. It stays off until you turn the key |
| `gearbox_neutral` | Truck | K. N stays the office book's "buy the next tool" key |
| `shift_up` | Truck | Page Up. In auto this selects Drive. In manual it shifts up one gear |
| `shift_down` | Truck | Page Down. In auto this selects Neutral, then Reverse. In manual it shifts down |
| `transmission_mode` | Truck | M, automatic or manual sequential. Pickup is a 4-speed, F-750 a 6-speed |
| `camera_cycle` | Truck | C, chase, then cab, then hood |
| `cruise_toggle` | Truck | V, hold speed above about 12 mph. Brake or the parking brake cancels it |
| `headlights` | Truck | L |
| `turn_left` | Truck | `[` |
| `turn_right` | Truck | `]` |
| `hazards` | Truck | B |
| `engine_brake` | Truck | J, F-750 exhaust brake. The pickup ignores it |
| `mouse_steer` | Truck | T. Mouse left/right steers and the wheel eases back to center |
| `mirrors_toggle` | Truck | F2. Off by default. Two 256×128 views, updated every other frame |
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

**Player → CameraPivot**: `mouse_sensitivity`, `eye_height` (1.64 m), `min_pitch_degrees`, `max_pitch_degrees`. The body mesh stays hidden. The crosshair and the `[key] action` prompt sit on the HUD.

**Truck** (`scenes/truck.tscn` and `scenes/pickup.tscn`): with `use_kind_preset` on, mass, gears, and suspension come from the kind. The pickup preset is 2,300 kg. The F-750 preset is 11,200 kg. Turn the preset off to edit `max_speed`, `max_reverse_speed`, `max_steer_degrees`, `steer_speed`, `high_speed_steer_ratio`, and the wheel group yourself. Damping mode is Replace so the project default does not stack on top.

The chase camera is `CameraPivot`. **C** adds `CabCamera` and `HoodCamera`. The cab camera sits just ahead of the solid greybox cab so the box does not fill the view. `Truck → CameraPivot` still has `mouse_sensitivity`, pitch limits, `recenter`, `recenter_yaw_degrees`, `recenter_pitch_degrees`, and `recenter_speed`. Set `recenter_speed` to 0 to keep the orbit where you leave it.

Side mirrors are off until **F2**. Each one is a 256×128 view, drawn every other frame, with MSAA and the positional shadow atlas off. They still render the scene, so leave them off on an RX 580. Headlights (**L**) are two spot lights with shadows off.

Prices live in `scripts/economy.gd`. A new company starts at $85/hr labor, a $75 service call, and $50/hr travel. Change them on the job-desk laptop. The page also shows what established shops charge. An override above 0 on Main replaces a starting rate. A `price_override` above 0 on a truck replaces its catalog price. `starting_cash_override` does the same for savings. The long tables are in [docs/ECONOMY.md](docs/ECONOMY.md). Repair gate names are in `data/tools/tools.json`. The store list is `data/tools/catalog.json`. The dollar amounts are `Economy.tool_price` and `Economy.catalog_price`.

`PlayerSpawn`, `PickupSpawn`, and `ServiceSpawn` in `scenes/main.tscn` place the player and the two listings. The storage unit and the FOR SALE pad stay where `scripts/city_block.gd` puts them. Wheel hardpoints are the Wheel nodes. The nose is +Z. Facing that way, the driver sits on +X and the passenger side is -X. The F-750 crane is the `Crane` node (Turret yaw, BoomPivot lift).

## Headless check

From the project folder, with Godot 4.7.2 on `PATH`:

```
godot --headless --path . --import
godot --headless --path . --quit-after 120
godot --headless --path . --script res://tests/first_person_test.gd
godot --headless --path . --script res://tests/milestone1_test.gd
godot --headless --path . --script res://tests/milestone2_test.gd
godot --headless --path . --script res://tests/repair_test.gd
godot --headless --path . --script res://tests/milestone3_test.gd
godot --headless --path . --script res://tests/driving_test.gd
godot --headless --path . --script res://tests/tool_store_test.gd
```

The first test spawns the block, walks, jumps, buys the pickup, starts it with **I**, drives, steers, and checks the crane side. It prints `MILESTONE1_OK`.

The second test accepts each job, diagnoses it, swaps the part, and checks the invoice against the formula. It also checks that the battery job is blocked without the crane truck, then drives the hook with the crane actions until the battery snaps in. It prints `MILESTONE2_OK`.

The repair test walks the part tree: covers and bolts in order, tools you have not bought, each diagnosis reading, a two-fault job, a comeback, cleaning a screen, and labor minutes on the invoice. It prints `REPAIR_OK`.

The business test checks month-end bills, rate changes, rival scoring, complaints, waiting on parts, buying a tool, and the save slot. It prints `MILESTONE3_OK`.

The driving test checks mass, the ignition key, neutral, manual shifts, an automatic upshift through the gears, stopping distance from 30 mph, steer-left, the parking brake on a slope, and that the shared miles fuel drops while driving. It prints `DRIVING_OK`.

The tool store test checks catalog prices, that every repair tool id is sold, and that the store screen can buy one item. It prints `TOOL_STORE_OK`.

On a job, look at the forklift and press **R** for the part-tree view. On the crane, **R** raises the hook. You start with a hand tool set only. A step you cannot do yet names the tool it needs. Buy that tool from the tool store at the orange truck, or press **N** on the office book. The day clock still runs in the corner, and fuel money is still the miles the office records.
