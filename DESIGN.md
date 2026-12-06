# Forklift Field Service — Design Doc (v1)

*Single source of truth. About one page. Numbers marked (T) are tuning placeholders. v1 opens on Chapter 0 and plays Chapter 1.*

## Pitch
Start on the clock at Pellam Lift, a large fictional forklift dealer. Chapter 0 is that job: hourly pay, a shop bay, and a personal toolbox. Save the paychecks, buy tools and a used service truck, pay the startup costs, and open your own company. Chapter 1 is that company. It ends when you can buy an open lot.

## Career roadmap
0. **Chapter 0 (the opening):** employed at Pellam Lift. Clock in, work dealer tickets with the shop's basic tools, buy your own tools from the Dorrin store, and buy a truck off the for-sale lot. A Start Your Business screen at the shop office or the apartment quits the job once you own a service truck, a minimum tool set, and the startup cash.
1. **Chapter 1:** the company. Rates, bills, rivals, and PM accounts. Buy a beater pickup if you do not have one, then the used F-750 with a service body and crane. Ends when you afford an open lot.
2. **Chapter 2:** build a shop on the lot in phases (pad, building, bays). It starts small and becomes upgradable and expandable, with more used trucks.
3. **Chapter 3:** hire techs and grow the fleet and customer base.
4. **Chapter 4:** become a new-forklift dealer (sales, rentals, parts counter).

Chapters 2–4 are not in the current build.

## Chapter 0
A new game starts outside the Pellam Lift shop, west of the block. The for-sale lot stays where it is. The shop interior is greybox: two bays, a parts window, a time clock, a service manager, a personal toolbox, and an office desk. An apartment door and a city office sign open the same startup screen.

Clock in and out at the time clock. The service manager hands a hose or starter ticket for a bay forklift. The parts window supplies the dealer part. Press **R** for the mechanic view. Pay is not per ticket.

**Bench rule.** While you are clocked in, the dealer bench loans hand tools, a ratchet, a drain pan, a grease gun, and a multimeter, so basic steps work without owning them. The loan ends at clock-out. Torque wrenches, gauges, code readers, and the other specialty tools are never loaned. Bought Dorrin tools stay in your toolbox.

Payday is the morning the week rolls. Gross is the hourly wage times hours clocked. One flat withholding line comes off, then the net hits your cash. Rent, food, and a personal phone come out the same morning. The figures live in `data/employer/opening.json`.

The startup screen lists filing and license, liability insurance down payment, commercial truck insurance down payment, a business phone line, starting parts stock, and a cash cushion that stays in the account. Confirming is allowed only when the service truck, the minimum tool set, and the cash are all there. It sets the chapter to 1. The first company month does not bill those insurance and phone lines again. Later months use the same amounts.

## Core loop (Chapter 1)
1. **Morning:** check the job board (customer, site, symptom, pay, deadline). Take jobs the vehicle you own can do.
2. **Drive** the pickup once you own it, or the used service truck after that. You start with neither. Fuel and time cost money.
3. **Diagnose:** read the symptoms, run tests, find the bad part.
4. **Repair:** a hose or starter comes from stock on the truck. Buy that stock at the parts counter. If it is not on the truck, the job waits on parts and the return is another service call. A battery is delivered and its cost is charged. Heavy parts need the crane truck. You start with a basic hand tool set. Individual tools and small sets are bought from the tool store. A repair step that needs a tool you do not own cannot be done.
5. **Get paid:** labor, the trip charge, and parts at the tiered sell price. Reputation rises for good or fast work and falls for callbacks or no-shows.
6. **End of day:** sleep at the cot by the storage unit, or the day ends at 6:00 PM. Then buy parts and tools, and save toward the used truck, then the lot.

## Controls
- **On foot:** WASD move, mouse look, Shift run, Space jump. Look at a thing and press E. Tab at the job desk (rates, ledger, parts, tools) once you run the company. E at the time clock punches in or out. E at the service manager takes a shop ticket. E at the toolbox or the tool truck opens the Dorrin store. E at the shop office, the city office sign, or the apartment opens Start Your Business. E at the locker ends the day. E at the cot sleeps. **Y** saves and **U** loads on those screens. **N** on the book opens the store. **R** opens the part-tree view on a job.
- **Vehicles:** both trucks drive toward the nose (+Z). The cab view is the camera you get when you sit down. W throttle, S service brake, A/D steer, Space parking brake, H horn. **F** enters at the door and exits only from the cab. The engine is off until you turn the key with **I**. Automatic is the default (pickup 4-speed, F-750 6-speed). **K** is neutral, **Page Up / Page Down** move the range (auto) or shift one gear (manual), **M** toggles manual. **C** cycles cab, hood, and chase. **V** cruise, **L** headlights, **[** / **]** turn signals, **B** hazards, **J** engine brake on the F-750, **T** mouse steering, **F2** side mirrors (off by default).
- **Crane (service truck only):** park with the brake on and press E at the passenger-rear station. A/D slew, W/S boom, X extends, Z retracts, F lowers the hook, R raises it, G hooks or unhooks. E or Esc leaves. Outriggers come down on their own. Driving keys are ignored here, and F does not exit the truck.
- **Gamepad:** full support from milestone 4 via the input map (sticks for move and look, triggers for throttle and brake, crane on sticks and bumpers).

The pickup is about 2,300 kg with worn hydraulic brakes. The F-750 is about 11,200 kg with air brakes (a short build-up) and a parking-brake hiss. Speed on the dash is mph. The fuel needle uses the same miles-per-gallon as the day-end fuel bill. That bill stays in the ledger. Mirrors are a low-resolution extra view and stay off unless you press F2.

## Repair
Work on the forklift is step by step, like a mechanic. The part tree, jobs, and tools are data. Details and node names are in [docs/REPAIR.md](docs/REPAIR.md).

- **Forklift:** electric or LPG. Systems (hydraulics, mast, electrical, drive, steering, cooling, fuel, engine or traction motor) break into assemblies and parts. A part lists its bolts, what has to come off first, and which fluid to drain.
- **Open it:** press **R** while looking at the forklift on a job. The close-up has its own crosshair. Look at a bolt and hold **E**, or left-click a part, then use Inspect, Remove, Install, Clean, Torque, Drain, or Fill. Parts and bolts leave the model and sit in the tray until they go back. The hood or seat deck will not close while something under it is still out.
- **Tools:** the starter hand set is in the toolbox from the first day. At Pellam Lift the bench also covers the basic gates while you are clocked in. Every specialty tool is bought. A step you cannot do says **Requires:** and stays grey. No ratchet of your own, and no bolts once you have left the bench. No torque wrench, and the bolts can only be snugged, which risks a comeback.
- **Diagnose:** multimeter, hydraulic gauge, visual check, chain gauge, fault-code reader (electric), soapy-water LPG check, brake gauge. Readings land on a sheet. You pick the bad parts. Some symptoms have more than one cause, and some jobs have two bad parts.
- **Finish:** labor minutes are the steps you actually did, plus the diagnosis time, and they feed the invoice. A test run fails if a bad part in that system is still bad, fluid is out, or a cover is open. That miss is a callback. A drained hose that you pull anyway makes a mess and does not come off. The traction battery still uses the crane, and only after the cables and the retainer are off and you own a battery lifting beam.
- **Parts:** replacements come off the truck. If the bin is empty the job flags waiting on parts for the shop code to fill. A dirty screen or connector can be cleaned and reused. New gaskets go on where the part asks for them.
- **Board:** jobs are weighted hydraulics, then PM, then no-start, brakes, starter, cooling, steering, battery, tires, mast chain, LPG. LPG jobs only roll for an LPG truck. Battery jobs only roll for an electric one. A card lists tools you do not own yet.

## Economy
Rounded real-world ballparks. Tables, part tiers, job mix, call flow, and later-chapter figures are in [docs/ECONOMY.md](docs/ECONOMY.md). The only copy in code is `scripts/economy.gd`.

The player sets three rates and can change them any time: labor ($/hr), service call (flat per visit), and travel ($/hr of drive time). A new company starts cheap: **$85/hr**, **$75** per call, **$50/hr** travel. A mature shop is the reference, not the start: **$160/hr**, **$180** per call, **$120/hr** travel. Higher rates bring fewer, pickier calls. Lower rates bring more calls and thin margins. Raising rates too high or too fast for the player's reputation and company size makes customers complain on the job board, drops satisfaction, and some regulars leave, including recurring PM accounts. Gradual raises that follow growth (a better truck, a crane, more techs, a shop) are accepted. Each customer has a price tolerance and a satisfaction value. A big jump since their last visit adds a complaint chance. Below a satisfaction threshold they stop calling.

A few fictional rival shops in the city each have a labor rate, a service call, a callback rate, and a response time. Each new request is scored once for the player and once for one rival, on price, repair quality and reputation, and response time. The higher score gets the job. A loss shows on the board as lost to that shop. Rival stats are fixed for a chapter. A jump of more than 20% that also lands above what reputation and trucks justify draws a complaint. A pickup justifies about $15/hr more labor, the crane truck about $40/hr, plus a little for reputation. Raises inside that line are accepted.

Chapter 0 cash starts at **$200** in your pocket. The wage, withholding, living costs, and startup lines are in `data/employer/opening.json`. Chapter 1 goals stay **$4,500** pickup, **$75,000** used crane truck, **$150,000** lot. Storage is **$200** on the last night of the month once you run the company (the same money as four $50 weeks, not a second bill). General liability is **$100** a month. Truck insurance is **$250** a month and the business phone is **$80**. The startup down payments are those first months, so the first company month does not bill them again. Card processing is 1% of invoices, taken with that bill. Fuel is gallons from miles, gas $3.20 and diesel $3.80, taken when the day ends. Each road visit also adds $20 for field supplies, and crane time is $40/hr once you own a crane truck. A return trip after Waiting on Parts is another service call. The tool store sells sockets, wrenches, meters, and the rest one item at a time. Pay is not inflated.

A day runs from 8:00 AM to 6:00 PM (about 10 real minutes, T). Seven days make a week. Four weeks make a month. Reputation is 0–100, starting at 20. One JSON save slot stores cash, the day, the chapter, employment, the time clock, trucks, stock, rates, customers, reputation, and tools.

## Win / Lose
- **Win:** cash reaches $150,000 and you buy the open lot. The HUD says **Buy the open lot**, then a Chapter 1 complete screen.
- **Lose:** cash below zero is a warning. Still negative for 30 in-game days is game over.

## Art & performance
Stylized, chunky, and colorful (World of Warcraft feel). Low-poly, simple lighting, distance fog, one sky. CC0 from Kenney, Quaternius, and Poly Haven is fine; log each asset in `CREDITS.md`. Target a Ryzen 5 3600, 16 GB RAM, and an RX 580 (4 GB) at 1080p and 60 fps. Godot 4.x Forward+, **SDFGI off and volumetric fog off**, Mobile as the fallback. Textures 1K max (512 on props), one directional shadow light, a small zone, a modest draw distance, about 1.5 GB VRAM.

## Milestones (Chapter 1)
1. **Greybox:** test zone and first-person movement. The player starts on foot outside Pellam Lift. A beater pickup and the F-750 (rear-curbside crane, VehicleBody3D) sit on a used lot; look at a truck and E buys it, F enters only an owned truck. F4 toggles a debug drive on the F-750, and that counts as having the crane truck. Debug drive does not satisfy the startup gate. The truck has to be bought.
2. **Repair loop:** job terminal at the storage unit, one SITE forklift, and the Chapter 1 job list in `data/jobs/catalog.json`. Hose, starter, and battery still have the simple on-foot swap. **R** opens the part-tree repair. The battery needs the crane truck and is delivered on a pallet. Invoice uses the starting rates, quarter-hour labor, travel, the $20 supplies fee, tiered parts, and $40/hr crane time. A missing part emits `waiting_on_parts`. Tool steps ask `ToolInventory`.
3. **Business systems:** calendar, month-end bills, the rates screen, customers, rivals, the parts counter, the tool store, the lot goal, and one save. The tool store grants `ToolInventory` ids. The parts counter stocks a part the repair is waiting on. The rest of the city is still open.
4. **Polish:** art, audio, UI, gamepad, a save, and RX 580 performance tuning.

## Future milestones (not in this build)
1. **Chapter 2 — Shop:** build the shop in phases (pad, building, bays). Starts small; upgradable and expandable, with more used trucks.
2. **Chapter 3 — Crew:** hire techs and grow the fleet and customer base, including one AI tech who takes jobs and a second truck.
3. **Chapter 4 — Dealer:** new-forklift sales, rentals, and a parts counter.

Also later, not in v1: loans or financing for the used crane truck, the lot, and new trucks (about $250,000). More cities and multiplayer stay out.
