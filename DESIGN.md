# Forklift Field Service — Design Doc (v1)

*Single source of truth. Keep this to about one page. Numbers marked (T) are tuning placeholders.*

## Pitch
Run your own forklift repair business from the seat of an F-750 service truck with a crane. Take calls across one small city, diagnose and fix forklifts, pay the bills, and grow from one truck to a crew.

## Core loop
1. **Morning:** check the job board (customer, site, symptom, pay, deadline). Accept jobs.
2. **Drive** the F-750 to the site. Fuel and time cost money.
3. **Diagnose:** read the symptoms, run tests, find the bad part.
4. **Repair:** pull parts and tools from the service body, use the crane for heavy parts, swap the part, and test.
5. **Get paid:** labor plus parts markup. Reputation goes up for good or fast work and down for callbacks or no-shows.
6. **End of day:** restock parts, buy upgrades. Weekly bills are due on Friday.

## Controls
- **On foot:** WASD to move, mouse to look, Shift to run, Space to jump, E to interact or pick up, Q to drop, Tab for the tablet (job board, map, money), 1–4 for the tool hotbar.
- **Truck:** W/S throttle and brake, A/D steer, Space toggles the parking brake, F to enter or exit, H for the horn.
- **Crane:** with the remote out, Q/E slew, R/F boom up/down, Z/X extend, C/V hook up/down, G to hook or unhook.
- **Gamepad:** full support from milestone 4 through Godot's input map (sticks for move and look, triggers for throttle and brake, crane mapped to sticks and bumpers).

## Repair mechanic
- **Diagnose (about 1 minute):** symptom text from the customer ("won't start", "mast drifts down", "puddle under it"), then 1–3 tests with tools: battery hydrometer or voltmeter, hydraulic pressure gauge, chain wear gauge, spark or LPG check, visual inspection. Each test narrows down the cause. A wrong guess costs time and wasted parts, and a missed real cause leads to a callback.
- **Swap (hands-on):** walk to the service body, grab the part and tool, remove the old part (hold-to-work prompts), fit the new one, and run a test lift or start.
- **Heavy parts need the truck crane:** battery, mast, engine, counterweight. Park within crane reach and set the outriggers.
- **v1 fault list:** dead or bad-cell battery, hydraulic hose or cylinder seal leak, worn or stretched mast chain, bad starter, LPG regulator or tank valve, ignition or engine no-start, worn or chunked tires, brakes, a blown fuse or bad contactor (electric trucks).

## Economy (all numbers T)
| Item | Starting value |
|---|---|
| Starting cash | $8,000 |
| Labor rate | $95/hr of in-game work time, plus a $75 service-call fee |
| Parts | bought at cost, sold at +30% (e.g. chain $250, starter $300, hose $60, battery $4,500, tire $180) |
| Fuel | about $4/gal, roughly 8 mpg; a typical job costs $10–25 in fuel |
| Weekly bills | truck payment $450, insurance $200, shop/yard rent $350 = **$1,000/wk** |
| Reputation | 0–100, start at 40. Good or fast job +2–5, late −3, callback −8. Higher reputation brings more calls, better-paying customers, and fleet contracts. |
| Upgrades | better diagnostic tools ($400–1,500), on-truck parts stock ($1,000+), crane capacity ($6,000), truck engine or fuel tank ($2,500) |

A shift runs 8 in-game hours (about 12 real minutes, T). Five shifts make a week.

## Win / Lose
- **Win:** by the end of week 8, reach $25,000 cash **or** 80 reputation (T).
- **Lose:** you can't cover the weekly bills. One grace week with a warning, then game over.

## Art style & performance budget
- **Look:** stylized, hand-painted, chunky, and colorful (World of Warcraft feel). Low-poly models, gradient or hand-painted textures, toon or simple lit shaders, distance fog, a nice sky.
- **Assets:** free CC0 assets from Kenney, Quaternius, and Poly Haven are fine. Log each one in `CREDITS.md`.
- **Target:** Ryzen 5 3600, 16 GB RAM, RX 580 (4 GB VRAM), 1080p, a steady 60 fps.
- **Renderer:** Godot 4.x Forward+ with **SDFGI off and volumetric fog off**. Use the Mobile renderer as a fallback.
- **Rules:** textures 1K max (512 for props), one directional shadow light, LODs and visibility ranges, a small zone and a modest draw distance, baked lighting where possible, about 1.5 GB VRAM budget.

## Milestones
1. **Greybox:** test zone, third-person movement, and F-750 driving (VehicleBody3D), with entering and exiting the truck.
2. **Repair + crane:** the diagnose-then-swap flow for 3 faults (battery, chain, starter), service body inventory, a working crane.
3. **Economy + job loop:** one complete city zone, job board, money, fuel, bills, reputation, the full fault list, win and lose conditions.
4. **Polish:** art pass, audio, UI, gamepad support, a save game, performance tuning on the RX 580.
5. **Grow:** hire one tech (an AI who takes jobs on their own) and buy a second truck.

## Later list (NOT in scope)
More cities, a full fleet, multiple employees, a shop building, parts sales, rentals, multiplayer.
