# Repair

The mechanic view is data. Art can replace the grey boxes. Driving code does not need to change.

Press **R** during a job, when you are not on the crane. On the crane, **R** still raises the hook and **F** lowers it. Esc closes the view. The view has its own crosshair. The part or fastener under it gets a rim, and a tooltip shows the name, the condition percent, and the tool. A tool you do not own reads **Requires:**. Left click still selects. Right-drag orbits the truck. The grey boxes use a plain material so a realistic PBR model can replace them. Node names stay the same.

Hold **E** on a fastener. It spins out, a tick fires, and the hold moves to the next fastener in that part's list. Spinning them back in is the same hold. Torque is one bolt at a time. The part counts as torqued only when every torque bolt is torqued. `RepairAudio.play_tick` is the sound hook. The audio branch assigns the stream on the `Tick` player.

Removed parts and fasteners are meshes on the bench beside the truck. Inspect on a removed part picks it up in front of the camera. Left-drag turns it. Wear is a texture: a scored seal, a burnt contact, or a cracked hose, from the part's condition. Clicking confirms a real fault onto the sheet. A sound part does not.

`WorkKey` and `WorkFill` exist only while this view is open. `WorkKey` casts a shadow only when the scene has no other shadow light, so a repair stays on one shadow map. The fill light never casts.

You start with the basic hand tool set. `ToolInventory.has_tool` and `ToolInventory.add_tool` are what the store calls. The store sells catalog items. Each item grants one or more of these ids.

## Node names

Built under `Model` on the repair view. A real forklift can use the same names.

| Node | Meaning |
|---|---|
| `Part_<id>` | The part mesh. Hidden while it is off the truck. |
| `Bolt_<id>_<fastener>` | One bolt, latch, clamp, or connector. Hidden while it is in the tray. |
| `Hotspot_<id>` | Click target. Meta `part_id` is the id. |

Example: `Part_seat_deck`, `Bolt_seat_deck_latch_l`, `Hotspot_mast_hose`.

## Data

| File | What it is |
|---|---|
| `data/parts/shared.json` | Hoses, cylinder, chain, brakes, tire, steering. Fluids too. |
| `data/parts/electric.json` | Seat deck, floorplate, battery, contactor, traction motor. |
| `data/parts/lpg.json` | Hood, starter, water pump, LPG regulator. |
| `data/parts/diagnosis.json` | Meter, gauge, chain gauge, code reader, soapy water, brake tool. |
| `data/jobs/catalog.json` | Symptoms, bad parts, other plausible causes, tools the card should warn about. |
| `data/tools/tools.json` | Tool name and category. The price is checked against `Economy.TOOL_PRICES`. |

A part names `blocked_by` (what must already be off), `drain` (fluid that must be in the pan), `fasteners`, and `remove_tools`. Covers will not go back on while a part that sits under them is still out.

Pulling a hose before the oil is drained adds a few minutes and leaves the hose on.

## Tools

Prices live in `scripts/economy.gd`.

| Id | Name | Price |
|---|---|---|
| `hand_tools` | Basic hand tool set | $1,500 |
| `ratchet` | Ratchet / socket set | $65 |
| `impact` | Impact gun | $240 |
| `multimeter` | Multimeter | $150 |
| `hyd_gauge` | Hydraulic pressure gauge kit | $400 |
| `code_reader` | Fault-code reader | $1,200 |
| `jack` | Floor jack and jack stands | $400 |
| `torque_wrench` | Torque wrench | $200 |
| `grease_gun` | Grease gun | $50 |
| `hose_crimper` | Hose crimper | $2,500 |
| `chain_gauge` | Chain wear gauge | $60 |
| `lpg_detector` | LPG leak detector | $100 |
| `battery_beam` | Battery lifting beam | $900 |
| `drain_pan` | Fluid drain pan | $35 |
| `brake_gauge` | Brake measuring tool | $85 |
| `tire_press` | Tire press access | $1,800 |

The hose crimper is for making a hose. A hose that is already on the truck does not need it. Lug nuts take the ratchet, or the impact gun. The tire press is the expensive outside step for a press-on tire.

The $65 ratchet row is the 3/8 drive ratchet. Socket sets, wrench sets, and the breaker bar grant that same id. The $240 impact row is the cordless gun. Other store prices are `Economy.catalog_price`. A small set can grant more than one id. The catalog is `data/tools/catalog.json`. The unlock line is what that one item can do by itself. A step that still needs another tool says so, for example drive axle bolts also need a 1/2 breaker bar.

## Diagnosis

Each tool writes a line on the sheet. The player then picks parts. A job can list two bad parts (`hyd_combo` is the hose and the lift cylinder). The test run looks at every part in those systems. One left bad is a callback (`callback` on the result). Snug bolts without the torque wrench also set that flag. The truck can still run.

`waiting_on_parts` fires when a new part is not in `stock`. The shop code can listen. This side does not buy anything.

Labor minutes are the steps. Diagnosis minutes are separate. Both go to the existing invoice through `Jobs.note_session`.

## Crane battery

`ready_for_crane` is true when the cables and the retainer are off, the lifting beam is owned, and the crane truck counts as yours. The hook work is still the crane already on the Hart 70.
