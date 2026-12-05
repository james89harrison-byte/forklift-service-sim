# Economy numbers

Rounded real-world ballparks for the game. Change them in `scripts/economy.gd`. No shop, vendor, or customer names belong here. [DESIGN.md](../DESIGN.md) is the short version.

## Player-set rates

The player sets labor ($/hr), the service call (flat per visit), and travel ($/hr of drive time), and can change them any time. A new company starts cheap and raises rates as expenses grow.

| Rate | New company | Mature shop |
|---|---|---|
| Labor | $85/hr | $160/hr |
| Service call | $75 per visit | $180 per visit |
| Travel | $50/hr of drive time | $120/hr of drive time |

Higher rates mean fewer and pickier calls. Lower rates mean more calls and thin margins. Job-board frequency scales down when rates rise above what reputation and company size justify.

Raising rates too high or too quickly, compared with that same reputation and size, has a sharper result. Customers complain (a message or a phone-call event on the job board), satisfaction drops, and some regulars leave for a competitor. The player loses that work and those recurring PM accounts. Gradual increases that track growth are accepted: a better truck, a crane, more techs, or a shop. Keep the model small. Each customer has a price tolerance and a satisfaction value. A big jump in rate since their last visit adds a complaint chance. Below a satisfaction threshold they stop calling.

This is Milestone 3. Milestone 1 only stores the starting rates on the main scene. There is no rates screen yet.

## Rival shops

A handful of fictional shops in the city compete for the same calls. Each has a labor rate, a service call fee, a repair quality (callback rate), and a response time. Stats are fixed for a chapter, then can be replaced by the next chapter's set. Names below are made up.

| Shop | Labor | Service call | Callbacks | Response |
|---|---|---|---|---|
| Cedar Yard Repair | $90/hr | $80 | about 8% | same day |
| Lantern Lift | $70/hr | $60 | about 20% | next day |
| Mile Marker Service | $140/hr | $160 | about 4% | two days |
| South Lot Repair | $100/hr | $110 | about 12% | same day |

When a customer needs work, they score the player and each rival once. The score weighs price, repair quality and reputation, and response time. The highest score gets the job. A rival with a better price or fewer comebacks wins. The player's failed repairs and overcharging (rates above what reputation and size support, or a sharp jump since that customer's last visit) push the score toward the rivals. No other shops are simulated.

A return visit after Waiting on Parts bills the service call again. Travel is charged for the drive time on top of that.

## Fixed fees and goals

| Item | Value |
|---|---|
| Starting savings | $6,000, and no truck. The $4,500 pickup leaves about the price of a basic tool set |
| Beater pickup | $4,500. Old half-ton, high miles |
| Used crane truck | $75,000. Older, high-mile medium-duty truck with a service body and crane |
| New crane truck | $250,000 reference for Chapters 2–3. Not for sale in v1 |
| Storage unit | $200/month for a 10×20 drive-up. Taken on the last night of the month. $50/week is the same rent, not a second bill |
| Open lot | $150,000 for about 1 acre at the edge of town. Buying it ends Chapter 1 |
| Field supplies | $20 on every road call |
| Crane time | $40/hr, only once the player owns a crane truck |
| Fuel | gas $3.20/gal (pickup), diesel $3.80/gal (service truck) |
| Hand tools | $1,500. Already owned at the start. Later tools are bought from the tool truck |
| Forklift battery | $4,000–$8,000 part cost, then the tier below |
| Reputation | 0–100, start at 20. Good or fast job +2–5, late −3, callback −8 |

## Chapter 1 bills

A month is 28 days. These come out on the night the month changes. Fuel comes out when the day ends (sleep, or 6:00 PM).

| Bill | When | Amount |
|---|---|---|
| Storage rent | every month | $200 |
| Insurance | month, only after the used crane truck is owned | $250 |
| Phone | month, only after that truck is owned | $80 |
| Card processing | month, from invoices | 1% of invoice totals |
| Fuel | end of day | gas $3.20/gal at 14 mpg, diesel $3.80/gal at 8 mpg |

Insurance is a quarter of the mature per-truck amount ($4,000 / 4 = $1,000, then a quarter for one older truck). The phone is one business line.

Cash below zero is a warning. Cash still negative for 30 in-game days is game over.

Tool prices live in `data/tools`. Until the repair registry is on this branch, `catalog_stub.json` is the list (id, name, price, category). The store calls `has_tool` / `add_tool` on `scripts/repair/tool_inventory.gd` when that file exists. The stub ladder, after the hand set you already own: multimeter $180, hydraulic pressure gauge $260, torque wrench $320, impact gun $750, code reader $1,100.

## Parts

Sell price is cost times a tier. The multipliers are constants in `economy.gd`.

| Part cost | Multiplier |
|---|---|
| Under $25 | 1.9× |
| $25 to $250 | 1.6× |
| $250 to $1,000 | 1.45× |
| Over $1,000 | 1.3× |
| Major assemblies (tires, forks, reman engines or transmissions) | 1.25× |

Example costs, not a catalog and not sell prices: tune-up pieces $2–$15, an O-ring about $20, an axle seal about $280, a mast chain about $370, a brake-shoe set about $970.

Milestone 2 uses three of those costs: hydraulic hose $60, starter $250, battery $5,000. The hose and the starter ride on the truck. The battery is delivered to the site on a pallet. Buying and choosing stock is Milestone 3. Until then the hose and starter are put back on the truck after each invoice, and the invoice still subtracts their cost.

## Job mix

About 70% repair and 30% PM or inspection. Repairs, most common first: hydraulic leaks and cylinders, no-start and electrical, brakes, starter or alternator, cooling, steering, battery, tires, mast and chain, LPG and fuel.

Placeholder hours, not tuned yet:

| Job | Hours |
|---|---|
| PM / inspection | 1.5 |
| Hydraulic hose | 1.5 |
| Cylinder reseal | 4 |
| No-start diagnosis | 1.5 |
| Starter or alternator | 1.5 |
| Brakes | 3.5 |
| Mast chain | 3 |
| Cooling / water pump | 2.5 |
| Steering | 2.5 |
| Battery swap | 1 (a crane is needed for a big battery) |
| Tires | 1.5 |
| LPG regulator | 1.5 |

## Call flow

1. A request comes in.
2. Drive out, diagnose, and fix.
3. Each visit bills the player's service call, travel for the drive, and the $20 supplies fee.
4. If the part is not on the truck, the job becomes Waiting on Parts. The return trip is another service call.
5. A big job needs a quote the customer accepts before the work.
6. Finished work gets an invoice.
7. PM customers come back every 3 or 6 in-game months.

## Later chapters

A mature four-truck company, rounded, for Chapters 2–4. Not used in Chapter 1.

| Figure | Value |
|---|---|
| Average invoice | about $1,900 |
| Monthly revenue | about $100,000 |
| Labor vs parts | about half and half |
| Gross margin | about 40–45% |
| Insurance | about $4,000/month |
| Vehicle costs | about $1,250/month per truck |
| Truck payments | about $1,000–$2,700/month each |
| Card processing | about 1% of revenue |
| Payroll taxes | apply once there are employees |

Loans and financing for the crane truck, the lot, and new trucks are also later. Chapter 1 is cash only.
