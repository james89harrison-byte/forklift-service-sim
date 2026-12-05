# Forklift Field Service — Design Doc (v1)

*Single source of truth. About one page. Numbers marked (T) are tuning placeholders. v1 is Chapter 1 only.*

## Pitch
Start a forklift service company from nothing. v1 is Chapter 1: on foot, with about $6,000 in savings and a rented storage unit, and no truck yet. The first buy is a raggedy half-ton pickup. A used crane truck comes later. The chapter ends when you can buy an open lot.

## Career roadmap
1. **Chapter 1 (this build):** start on foot with small savings and a storage unit. Buy a beater pickup, do small jobs, buy tools, then buy a first old used service truck. An F-750 with a service body and crane is that truck. Ends when you afford an open lot.
2. **Chapter 2:** build a shop on the lot in phases (pad, building, bays). It starts small and becomes upgradable and expandable, with more used trucks.
3. **Chapter 3:** hire techs and grow the fleet and customer base.
4. **Chapter 4:** become a new-forklift dealer (sales, rentals, parts counter).

Chapters 2–4 are not in the current build.

## Core loop (Chapter 1)
1. **Morning:** check the job board (customer, site, symptom, pay, deadline). Take jobs the vehicle you own can do.
2. **Drive** the pickup once you own it, or the used service truck after that. You start with neither. Fuel and time cost money.
3. **Diagnose:** read the symptoms, run tests, find the bad part.
4. **Repair:** parts and tools come from the storage unit until you own a service body. Heavy parts need that truck's crane.
5. **Get paid:** labor, the trip charge, and parts at the tiered sell price. Reputation rises for good or fast work and falls for callbacks or no-shows.
6. **End of day:** restock, buy tools, and save toward the used truck, then the lot. Storage-unit rent is due on Friday.

## Controls
- **On foot:** WASD move, mouse look, Shift run, Space jump, E interact or pick up, Q drop, Tab tablet (job board, map, money), 1–4 tool hotbar.
- **Vehicles:** the pickup and the service truck share one set of controls. W/S throttle and brake, A/D steer, Space toggles the parking brake, F enter or exit, H horn.
- **Crane (service truck only):** remote out, Q/E slew, R/F boom up/down, Z/X extend, C/V hook up/down, G hook or unhook.
- **Gamepad:** full support from milestone 4 via the input map (sticks for move and look, triggers for throttle and brake, crane on sticks and bumpers).

## Repair
- **Diagnose (duration still a placeholder):** a symptom ("won't start", "mast drifts down", "puddle under it"), then 1–3 tests (voltmeter, pressure gauge, chain gauge, spark or LPG, visual). A wrong guess wastes time and parts. A missed cause becomes a callback.
- **Swap:** grab the part and tool, hold to remove the old part, fit the new one, then test-start or test-lift.
- **Before the service truck:** pickup-and-storage jobs only. Battery, mast, engine, and counterweight wait until that truck is in crane range with the outriggers down.
- **v1 faults:** bad battery, hose or seal leak, stretched chain, bad starter, LPG valve, ignition no-start, chunked tires, brakes, blown fuse or bad contactor.

## Economy
Rounded real-world ballparks. Tables, part tiers, job mix, call flow, and later-chapter figures are in [docs/ECONOMY.md](docs/ECONOMY.md). The only copy in code is `scripts/economy.gd`.

The player sets three rates and can change them any time: labor ($/hr), service call (flat per visit), and travel ($/hr of drive time). A new company starts cheap: **$85/hr**, **$75** per call, **$50/hr** travel. A mature shop is the reference, not the start: **$160/hr**, **$180** per call, **$120/hr** travel. Higher rates bring fewer, pickier calls. Lower rates bring more calls and thin margins. Raising rates too high or too fast for the player's reputation and company size makes customers complain on the job board, drops satisfaction, and some regulars leave, including recurring PM accounts. Gradual raises that follow growth (a better truck, a crane, more techs, a shop) are accepted. Each customer has a price tolerance and a satisfaction value. A big jump since their last visit adds a complaint chance. Below a satisfaction threshold they stop calling.

A few fictional rival shops in the city each have a labor rate, a service call, a callback rate, and a response time. A customer who needs work scores the player against those shops on price, repair quality and reputation, and response time, and hires the best score. Comebacks and overcharging push work to the rivals. Rival stats are fixed for a chapter. Milestone 3 builds the rates screen, the complaints, and the rivals. Milestone 1 only stores the player's starting rates.

Chapter 1 cash goals: **$6,000** start, **$4,500** pickup, **$75,000** used crane truck, **$150,000** lot. Storage is $200/month, billed at **$50/week**. Each road visit also adds $20 for field supplies, and crane time is $40/hr once you own a crane truck. A return trip after Waiting on Parts is another service call. Chapter 1 is many in-game months of cash purchases. Pay is not inflated. There is no week deadline.

A shift is 8 in-game hours (about 12 real minutes, T). Five shifts make a week. Reputation is 0–100, starting at 20.

## Win / Lose
- **Win:** buy the open lot for cash.
- **Lose:** you can't pay the weekly storage rent. One grace week with a warning, then game over.

## Art & performance
Stylized, chunky, and colorful (World of Warcraft feel). Low-poly, simple lighting, distance fog, one sky. CC0 from Kenney, Quaternius, and Poly Haven is fine; log each asset in `CREDITS.md`. Target a Ryzen 5 3600, 16 GB RAM, and an RX 580 (4 GB) at 1080p and 60 fps. Godot 4.x Forward+, **SDFGI off and volumetric fog off**, Mobile as the fallback. Textures 1K max (512 on props), one directional shadow light, a small zone, a modest draw distance, about 1.5 GB VRAM.

## Milestones (Chapter 1)
1. **Greybox:** test zone and third-person movement. The player starts on foot at the storage unit. A beater pickup and the F-750 (rear-curbside crane, VehicleBody3D) sit on a used lot; E buys, F enters only an owned truck. A debug toggle can still drive the F-750.
2. **Repair + crane:** diagnose-then-swap for 3 faults (battery, chain, starter), parts inventory, a working crane on the service truck.
3. **Economy + job loop:** one city zone, job board, money, fuel, storage rent, reputation, the full fault list, buying the pickup then the used crane truck, and the lot as the win. Includes the rates screen, rate complaints, lost PM accounts, and rival shops.
4. **Polish:** art, audio, UI, gamepad, a save, and RX 580 performance tuning.

## Future milestones (not in this build)
1. **Chapter 2 — Shop:** build the shop in phases (pad, building, bays). Starts small; upgradable and expandable, with more used trucks.
2. **Chapter 3 — Crew:** hire techs and grow the fleet and customer base, including one AI tech who takes jobs and a second truck.
3. **Chapter 4 — Dealer:** new-forklift sales, rentals, and a parts counter.

Also later, not in v1: loans or financing for the used crane truck, the lot, and new trucks (about $250,000). More cities and multiplayer stay out.
