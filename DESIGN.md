# Forklift Field Service — Design Doc (v1)

*Single source of truth. About one page. Numbers marked (T) are tuning placeholders. v1 is Chapter 1 only.*

## Pitch
Start a forklift service company from nothing. v1 is Chapter 1: on foot, with about $6,000 in savings and a rented storage unit, and no truck yet. The first buy is a raggedy half-ton pickup. A used crane truck comes later. The chapter ends when you can buy an open lot.

## Career roadmap
1. **Chapter 1 (this build):** start on foot with small savings and a storage unit. Buy a beater pickup, do small jobs, buy tools, then buy a first old used service truck. An Hart 70 with a service body and crane is that truck. Ends when you afford an open lot.
2. **Chapter 2:** build a shop on the lot in phases (pad, building, bays). It starts small and becomes upgradable and expandable, with more used trucks.
3. **Chapter 3:** hire techs and grow the fleet and customer base.
4. **Chapter 4:** become a new-forklift dealer (sales, rentals, parts counter).

Chapters 2–4 are not in the current build.

## Core loop (Chapter 1)
1. **Morning:** check the job board (customer, site, symptom, pay, deadline). Take jobs the vehicle you own can do.
2. **Drive** the pickup once you own it, or the used service truck after that. You start with neither. Fuel and time cost money.
3. **Diagnose:** read the symptoms, run tests, find the bad part.
4. **Repair:** a hose or starter comes from stock on the truck. Buy that stock at the parts counter. If it is not on the truck, the job waits on parts and the return is another service call. A battery is delivered and its cost is charged. Heavy parts need the crane truck. You start with a basic hand tool set. Individual tools and small sets are bought from the tool store. A repair step that needs a tool you do not own cannot be done.
5. **Get paid:** labor, the trip charge, and parts at the tiered sell price. Reputation rises for good or fast work and falls for callbacks or no-shows.
6. **End of day:** sleep at the cot by the storage unit, or the day ends at 6:00 PM. Then buy parts and tools, and save toward the used truck, then the lot.

## Controls
- **On foot:** WASD move, mouse look, Shift run, Space jump, E interact or pick up, Q drop, Tab at the job desk (rates, ledger, parts, tools), 1–4 tool hotbar. E at the cot sleeps. E at the parts counter opens the book. **Y** saves and **U** loads. E at the tool truck opens the tool store, and **N** on the book opens that same store. You buy one item at a time. **R** opens the part-tree view on a job.
- **Vehicles:** both trucks drive toward the nose (+Z). The cab view is the camera you get when you sit down. W throttle, S service brake, A/D steer, Space parking brake, H horn. **F** enters at the door and exits only from the cab. The engine is off until you turn the key with **I**. Automatic is the default (pickup 4-speed, Hart 70 6-speed). **K** is neutral, **Page Up / Page Down** move the range (auto) or shift one gear (manual), **M** toggles manual. **C** cycles cab, hood, and chase. **V** cruise, **L** headlights, **[** / **]** turn signals, **B** hazards, **J** engine brake on the Hart 70, **T** mouse steering, **F2** side mirrors (off by default).
- **Crane (service truck only):** park with the brake on and press E at the passenger-rear station. A/D slew, W/S boom, X extends, Z retracts, F lowers the hook, R raises it, G hooks or unhooks. E or Esc leaves. Outriggers come down on their own. Driving keys are ignored here, and F does not exit the truck.
- **Gamepad:** full support from milestone 4 via the input map (sticks for move and look, triggers for throttle and brake, crane on sticks and bumpers).

The pickup is about 2,300 kg with worn hydraulic brakes. The Hart 70 is about 11,200 kg with air brakes (a short build-up) and a parking-brake hiss. Speed on the dash is mph. The fuel needle uses the same miles-per-gallon as the day-end fuel bill. That bill stays in the ledger. Mirrors are a low-resolution extra view and stay off unless you press F2.

## Repair
Work on the forklift is step by step, like a mechanic. The part tree, jobs, and tools are data. Details and node names are in [docs/REPAIR.md](docs/REPAIR.md).

- **Forklift:** electric or LPG. Systems (hydraulics, mast, electrical, drive, steering, cooling, fuel, engine or traction motor) break into assemblies and parts. A part lists its bolts, what has to come off first, and which fluid to drain.
- **Open it:** press **R** while looking at the forklift on a job. The close-up has its own crosshair. Look at a bolt and hold **E**, or left-click a part, then use Inspect, Remove, Install, Clean, Torque, Drain, or Fill. Parts and bolts leave the model and sit in the tray until they go back. The hood or seat deck will not close while something under it is still out.
- **Tools:** you start with the basic hand tool set. Every other tool is bought later. A step you cannot do says **Requires:** and stays grey. No ratchet, no bolts. No torque wrench, and the bolts can only be snugged, which risks a comeback.
- **Diagnose:** multimeter, hydraulic gauge, visual check, chain gauge, fault-code reader (electric), soapy-water LPG check, brake gauge. Readings land on a sheet. You pick the bad parts. Some symptoms have more than one cause, and some jobs have two bad parts.
- **Finish:** labor minutes are the steps you actually did, plus the diagnosis time, and they feed the invoice. A test run fails if a bad part in that system is still bad, fluid is out, or a cover is open. That miss is a callback. A drained hose that you pull anyway makes a mess and does not come off. The traction battery still uses the crane, and only after the cables and the retainer are off and you own a battery lifting beam.
- **Parts:** replacements come off the truck. If the bin is empty the job flags waiting on parts for the shop code to fill. A dirty screen or connector can be cleaned and reused. New gaskets go on where the part asks for them.
- **Board:** jobs are weighted hydraulics, then PM, then no-start, brakes, starter, cooling, steering, battery, tires, mast chain, LPG. LPG jobs only roll for an LPG truck. Battery jobs only roll for an electric one. A card lists tools you do not own yet.

## Economy
Rounded real-world ballparks. Tables, part tiers, job mix, call flow, and later-chapter figures are in [docs/ECONOMY.md](docs/ECONOMY.md). The only copy in code is `scripts/economy.gd`.

The player sets three rates and can change them any time: labor ($/hr), service call (flat per visit), and travel ($/hr of drive time). A new company starts cheap: **$85/hr**, **$75** per call, **$50/hr** travel. A mature shop is the reference, not the start: **$160/hr**, **$180** per call, **$120/hr** travel. Higher rates bring fewer, pickier calls. Lower rates bring more calls and thin margins. Raising rates too high or too fast for the player's reputation and company size makes customers complain on the job board, drops satisfaction, and some regulars leave, including recurring PM accounts. Gradual raises that follow growth (a better truck, a crane, more techs, a shop) are accepted. Each customer has a price tolerance and a satisfaction value. A big jump since their last visit adds a complaint chance. Below a satisfaction threshold they stop calling.

A few fictional rival shops in the city each have a labor rate, a service call, a callback rate, and a response time. Each new request is scored once for the player and once for one rival, on price, repair quality and reputation, and response time. The higher score gets the job. A loss shows on the board as lost to that shop. Rival stats are fixed for a chapter. A jump of more than 20% that also lands above what reputation and trucks justify draws a complaint. A pickup justifies about $15/hr more labor, the crane truck about $40/hr, plus a little for reputation. Raises inside that line are accepted.

Chapter 1 cash goals: **$6,000** start, **$4,500** pickup, **$75,000** used crane truck, **$150,000** lot. Storage is **$200** on the last night of the month (the same money as four $50 weeks, not a second bill). Once the crane truck is owned, insurance is **$250** a month and the phone is **$80** (a quarter of the mature $1,000 per truck, plus one line). Card processing is 1% of invoices, taken with that bill. Fuel is gallons from miles, gas $3.20 and diesel $3.80, taken when the day ends. Each road visit also adds $20 for field supplies, and crane time is $40/hr once you own a crane truck. A return trip after Waiting on Parts is another service call. You already own the $1,500 hand tool set. The tool store sells sockets, wrenches, meters, and the rest one item at a time. Chapter 1 is many in-game months. Pay is not inflated.

A day runs from 8:00 AM to 6:00 PM (about 10 real minutes, T). Seven days make a week. Four weeks make a month. Reputation is 0–100, starting at 20. One JSON save slot stores cash, the day, trucks, stock, rates, customers, reputation, and tools.

## Win / Lose
- **Win:** cash reaches $150,000 and you buy the open lot. The HUD says **Buy the open lot**, then a Chapter 1 complete screen.
- **Lose:** cash below zero is a warning. Still negative for 30 in-game days is game over.

## Art & performance
Realistic PBR, in the vein of American Truck Simulator. The chosen grade is ATS daylight: one Poly Haven HDRI (`lonely_road_afternoon`), a directional sun with soft shadows, SSAO, an ACES tonemap, and mild distance fog. Not a toon. SSR, SSIL, and glow stay off. CC0 textures from Poly Haven. Vehicle and prop meshes may be CC-BY when the license allows a public repo and `assets/CREDITS.md` names the author. No paid assets. The Hart 70 is the crane truck: a swappable body scene (`scenes/vehicles/crane_truck_body.tscn`) with the crane on the rear passenger corner. The yard reads as worn gravel, with tire tracks and dark wet spots. That is a look only. There is no mud simulation. In-game names stay fictional. Target a Ryzen 5 3600, 16 GB RAM, and an RX 580 (4 GB) at 1080p and 60 fps. Godot 4.x Forward+, **SDFGI off and volumetric fog off**, Mobile as the fallback. Textures 1024 max (512 on small props), one directional shadow light, a small zone, a modest draw distance, about 1.5 GB VRAM. Draw calls stay under 1,500.

## Milestones (Chapter 1)
1. **Greybox:** test zone and first-person movement. The player starts on foot at the storage unit. A beater pickup and the Hart 70 (rear-curbside crane, VehicleBody3D) sit on a used lot; look at a truck and E buys it, F enters only an owned truck. F4 toggles a debug drive on the Hart 70, and that counts as having the crane truck.
2. **Repair loop:** job terminal at the storage unit, one SITE forklift, and the Chapter 1 job list in `data/jobs/catalog.json`. Hose, starter, and battery still have the simple on-foot swap. **R** opens the part-tree repair. The battery needs the crane truck and is delivered on a pallet. Invoice uses the starting rates, quarter-hour labor, travel, the $20 supplies fee, tiered parts, and $40/hr crane time. A missing part emits `waiting_on_parts`. Tool steps ask `ToolInventory`.
3. **Business systems:** calendar, month-end bills, the rates screen, customers, rivals, the parts counter, the tool store, the lot goal, and one save. The tool store grants `ToolInventory` ids. The parts counter stocks a part the repair is waiting on. The rest of the city is still open.
4. **Polish:** art, audio, UI, gamepad, a save, and RX 580 performance tuning.

## Future milestones (not in this build)
1. **Chapter 2 — Shop:** build the shop in phases (pad, building, bays). Starts small; upgradable and expandable, with more used trucks.
2. **Chapter 3 — Crew:** hire techs and grow the fleet and customer base, including one AI tech who takes jobs and a second truck.
3. **Chapter 4 — Dealer:** new-forklift sales, rentals, and a parts counter.

Also later, not in v1: loans or financing for the used crane truck, the lot, and new trucks (about $250,000). More cities and multiplayer stay out.
