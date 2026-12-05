# Forklift Field Service — Design Doc (v1)

*Single source of truth. About one page. Numbers marked (T) are tuning placeholders. v1 is Chapter 1 only.*

## Pitch
Start a forklift service company from nothing. v1 is Chapter 1: nearly broke, a small beat-up pickup, and a rented storage unit. Small jobs pay for tools and then a used service truck. The chapter ends when you can buy an open lot.

## Career roadmap
1. **Chapter 1 (this build):** start broke with a pickup and a storage unit. Do small jobs, buy tools, and buy a first old used service truck. An F-750 with a service body and crane is one such truck. Ends when you afford an open lot.
2. **Chapter 2:** build a shop on the lot in phases (pad, building, bays). It starts small and becomes upgradable and expandable, with more used trucks.
3. **Chapter 3:** hire techs and grow the fleet and customer base.
4. **Chapter 4:** become a new-forklift dealer (sales, rentals, parts counter).

Chapters 2–4 are not in the current build.

## Core loop (Chapter 1)
1. **Morning:** check the job board (customer, site, symptom, pay, deadline). Take jobs the vehicle you own can do.
2. **Drive** the pickup, or the used service truck once you own one. Fuel and time cost money.
3. **Diagnose:** read the symptoms, run tests, find the bad part.
4. **Repair:** parts and tools come from the storage unit until you own a service body. Heavy parts need that truck's crane.
5. **Get paid:** labor plus parts markup. Reputation rises for good or fast work and falls for callbacks or no-shows.
6. **End of day:** restock, buy tools, and save toward the used truck, then the lot. Storage-unit rent is due on Friday.

## Controls
- **On foot:** WASD move, mouse look, Shift run, Space jump, E interact or pick up, Q drop, Tab tablet (job board, map, money), 1–4 tool hotbar.
- **Vehicles:** the pickup and the service truck share one set of controls. W/S throttle and brake, A/D steer, Space toggles the parking brake, F enter or exit, H horn.
- **Crane (service truck only):** remote out, Q/E slew, R/F boom up/down, Z/X extend, C/V hook up/down, G hook or unhook.
- **Gamepad:** full support from milestone 4 via the input map (sticks for move and look, triggers for throttle and brake, crane on sticks and bumpers).

## Repair
- **Diagnose (about 1 minute):** a symptom ("won't start", "mast drifts down", "puddle under it"), then 1–3 tests (voltmeter, pressure gauge, chain gauge, spark or LPG, visual). A wrong guess wastes time and parts. A missed cause becomes a callback.
- **Swap:** grab the part and tool, hold to remove the old part, fit the new one, then test-start or test-lift.
- **Before the service truck:** pickup-and-storage jobs only. Battery, mast, engine, and counterweight wait until that truck is in crane range with the outriggers down.
- **v1 faults:** bad battery, hose or seal leak, stretched chain, bad starter, LPG valve, ignition no-start, chunked tires, brakes, blown fuse or bad contactor.

## Economy (all numbers T)
| Item | Value |
|---|---|
| Starting cash | $500 |
| Labor | $80/hr of in-game work, plus a $50 service-call fee |
| Parts | cost plus 30% (hose $40, tire $120, chain $180, starter $220, battery $4,500) |
| Fuel | about $4/gal. Pickup ~18 mpg, service truck ~8 mpg. A small pickup job is about $6–15 |
| Weekly bill | storage-unit rent **$200**. The pickup is paid off. The used truck is bought for cash, not financed |
| Used service truck | $12,000 for an old F-750 with a service body and crane |
| Open lot | $24,000. Buying it ends Chapter 1 |
| Reputation | 0–100, start at 20. Good or fast job +2–5, late −3, callback −8. Higher reputation brings better calls |
| Tools | hand tools $150–600, diagnostic tools $400–1,500 |

A shift is 8 in-game hours (about 12 real minutes, T). Five shifts make a week.

## Win / Lose
- **Win:** buy the open lot.
- **Lose:** you can't pay the storage rent. One grace week with a warning, then game over.

## Art & performance
Stylized, chunky, and colorful (World of Warcraft feel). Low-poly, simple lighting, distance fog, one sky. CC0 from Kenney, Quaternius, and Poly Haven is fine; log each asset in `CREDITS.md`. Target a Ryzen 5 3600, 16 GB RAM, and an RX 580 (4 GB) at 1080p and 60 fps. Godot 4.x Forward+, **SDFGI off and volumetric fog off**, Mobile as the fallback. Textures 1K max (512 on props), one directional shadow light, a small zone, a modest draw distance, about 1.5 GB VRAM.

## Milestones (Chapter 1)
1. **Greybox:** test zone, third-person movement, and driving the F-750 placeholder (the future used service truck, VehicleBody3D), including enter and exit. Home base is a storage-unit lot. No pickup model yet.
2. **Repair + crane:** diagnose-then-swap for 3 faults (battery, chain, starter), parts inventory, a working crane on the service truck.
3. **Economy + job loop:** one city zone, job board, money, fuel, storage rent, reputation, the full fault list, the pickup as the starting vehicle, the used F-750 as a purchase, and the lot as the win.
4. **Polish:** art, audio, UI, gamepad, a save, and RX 580 performance tuning.

## Future milestones (not in this build)
1. **Chapter 2 — Shop:** build the shop in phases (pad, building, bays). Starts small; upgradable and expandable, with more used trucks.
2. **Chapter 3 — Crew:** hire techs and grow the fleet and customer base, including one AI tech who takes jobs and a second truck.
3. **Chapter 4 — Dealer:** new-forklift sales, rentals, and a parts counter.

More cities and multiplayer stay out.
