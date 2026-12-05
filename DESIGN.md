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
US, Texas, 2026 ballparks. James may replace them with his own shop numbers. The only copy in code is `scripts/economy.gd`.

| Item | Value |
|---|---|
| Starting savings | $6,000. No truck yet. The pickup costs $4,500, which leaves about the price of a basic tool set |
| Beater pickup | $4,500. Old half-ton, high miles, worn out |
| Used crane truck | $75,000. Older, high-mile F-750 with a service body and crane |
| New crane truck | $250,000 reference for Chapters 2–3 (new medium-duty truck, service body, big crane). Not for sale in v1 |
| Storage unit | $200/month for a 10×20 drive-up. The game bills **$50/week** |
| Open lot | $150,000 for about 1 acre at the edge of town. Buying it ends Chapter 1 |
| Labor | $110/hr, still a placeholder |
| Service call | $180 flat per visit. A return trip after waiting on parts bills it again |
| Field supplies | $20 on every road call |
| Crane time | $40/hr, only once you own a crane truck |
| Fuel | gas $3.20/gal (pickup), diesel $3.80/gal (service truck) |
| Tools | basic hand tool set $1,500 |
| Forklift battery | $4,000–$8,000 part cost, then the tier below |
| Reputation | 0–100, start at 20. Good or fast job +2–5, late −3, callback −8. Higher reputation brings better calls |

**Parts.** Sell price is cost times a tier: under $25 is 1.9×, $25–$250 is 1.6×, $250–$1,000 is 1.45×, over $1,000 is 1.3×. Tires, forks, and reman engines or transmissions are 1.25×. Example costs, not a catalog: tune-up pieces $2–$15, an O-ring about $20, an axle seal about $280, a mast chain about $370, a brake-shoe set about $970.

**Job mix.** About 70% repair and 30% PM or inspection. Repairs, most common first: hydraulic leaks and cylinders, no-start and electrical, brakes, starter or alternator, cooling, steering, battery, tires, mast and chain, LPG and fuel. How long each job takes is still a placeholder.

**Call flow.** A request comes in, you drive out, diagnose, and fix. Each visit is a service call plus the supplies fee. If the part is not on the truck, the job is Waiting on Parts and the return trip is another service call. A big job needs a quote the customer accepts first. Finished work gets an invoice. PM customers come back every 3 or 6 in-game months.

A shift is 8 in-game hours (about 12 real minutes, T). Five shifts make a week. Chapter 1 runs for many in-game months, not one season: the crane truck and the lot are cash purchases, and pay is not inflated to rush them. There is no week deadline.

## Win / Lose
- **Win:** buy the open lot for cash.
- **Lose:** you can't pay the weekly storage rent. One grace week with a warning, then game over.

## Art & performance
Stylized, chunky, and colorful (World of Warcraft feel). Low-poly, simple lighting, distance fog, one sky. CC0 from Kenney, Quaternius, and Poly Haven is fine; log each asset in `CREDITS.md`. Target a Ryzen 5 3600, 16 GB RAM, and an RX 580 (4 GB) at 1080p and 60 fps. Godot 4.x Forward+, **SDFGI off and volumetric fog off**, Mobile as the fallback. Textures 1K max (512 on props), one directional shadow light, a small zone, a modest draw distance, about 1.5 GB VRAM.

## Milestones (Chapter 1)
1. **Greybox:** test zone and third-person movement. The player starts on foot at the storage unit. A beater pickup and the F-750 (rear-curbside crane, VehicleBody3D) sit on a used lot; E buys, F enters only an owned truck. A debug toggle can still drive the F-750.
2. **Repair + crane:** diagnose-then-swap for 3 faults (battery, chain, starter), parts inventory, a working crane on the service truck.
3. **Economy + job loop:** one city zone, job board, money, fuel, storage rent, reputation, the full fault list, buying the pickup then the used F-750, and the lot as the win.
4. **Polish:** art, audio, UI, gamepad, a save, and RX 580 performance tuning.

## Future milestones (not in this build)
1. **Chapter 2 — Shop:** build the shop in phases (pad, building, bays). Starts small; upgradable and expandable, with more used trucks.
2. **Chapter 3 — Crew:** hire techs and grow the fleet and customer base, including one AI tech who takes jobs and a second truck.
3. **Chapter 4 — Dealer:** new-forklift sales, rentals, and a parts counter.

Also later, not in v1: loans or financing for the used crane truck, the lot, and new trucks (about $250,000). More cities and multiplayer stay out.
