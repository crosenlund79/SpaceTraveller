# M002: Ports of Call

What the second prototype contains, the decisions behind it, how it was checked, and what it cannot do yet. Scope and
acceptance criteria are in section 12 of [GAME_DESIGN.md](GAME_DESIGN.md). What is measured and what is invented about the
stars and planets is in [ASTRONOMY.md](ASTRONOMY.md).

## What is in the build

One complete loop: dock, walk into the port, trade, fly to another star, sell at a profit, bring something else back.

| Port | Where | Makes | Needs |
| --- | --- | --- | --- |
| Kessler 7, mining outpost | Barnard Belt | ore, water | cells, food, electronics, metals |
| Anvil Landing, foundry on the ground | Barnard d, evening side | metals, shielding | cells, ore, water, food, electronics |
| Emberline Depot, power station | orbit of Barnard d | energy cells | water, food, electronics, shielding, medicine |
| Farlight, remote station | orbit of Gliese 687 c | electronics, medicine, water | energy cells, metals, ore, food |

- **Ports** are compact halls with staffed counters. Commodities, Ship Broker and Administration work. Mercenary,
  Mining, Engineer and Freight are staffed, and say that they are not open yet.
- **Ships**: the *Wayfarer* (16 units) and the new light freighter *Drayhorse* (64 units, heavier, slower to turn),
  free at any Ship Broker. Change between owned ships at the same counter.
- **Trade**: eight goods, limited stock, prices that move with time and with what you buy and sell.
- **Folded space**: the ship's companion plots a jump to the other system. People cannot calculate one.
- **Saving**: automatic on docking, trading, changing ships and arriving, or from the pause menu.

## Your first run

1. From the start, fly to Kessler 7 and dock (G). Leave the seat (F), open the hatch, walk through the tunnel.
2. Ship Broker: acquire the Drayhorse, switch to it.
3. Fly to Emberline Depot (T selects, J is the cruise drive). Buy energy cells.
4. Depart, fly 2 km clear, open the map (M), choose Gliese 687, press K.
5. Dock at Farlight, sell the cells, buy electronics, go back.

## Controls

New in M002: **K** folds to the plotted star, **M** also shows the star map, **F** uses counters and the bunk,
**F5** opens the environment lab. All others are unchanged.

| Flying | | Aboard and system | |
| --- | --- | --- | --- |
| Mouse | Steer (pitch, yaw) | W A S D, mouse | Walk, look |
| W / S | Throttle up / down, below zero reverses | F | Use, sit down, stand up |
| A / D, Space / C | Slide sideways, up / down | M | System map, star map |
| Q / E | Roll | F1 | Controls |
| Left Shift | Boost | F2 | Hardware bench |
| X | Brake to a stop | F3 | Performance overlay |
| J | Cruise drive on / off | F4 | Flight tuning |
| K | Fold to the plotted star | F5 | Environment lab |
| Left / right mouse | Fire turret / look around | F12 | Screenshot |
| T / G | Next target / dock, land or depart | Esc | Pause, save and settings |
| L / V / wheel | Headlights / camera view / camera distance | N, then Y (title) | New game |

## Decisions

**One kit, many ports.** A concourse is a list of bays (counter, window, machinery, door) in a `SettlementDefinition`,
and a `KitStyle` decides walls, floor, lamps, windows and armour. `ConcourseKit` builds the voxel model from the two.
The same kit makes the industrial hall of Kessler 7, the 0.6 m thick ceramic one of Anvil, the white battery hall of
Emberline and the half-lit one of Farlight; frozen, barren and temperate styles exist without a port using them. A new
port is data plus a layout of outside modules.

**Windows are windows.** There is no picture behind the glass and no extra camera. The hall stands in the same scene as
the station, the planet and the star, so what you see from a bench is what you flew past. It costs nothing per window.

**One clock.** One real second is one game minute. Station orbits, light, eclipses, markets and the local time on the
signs all read `SaveData.clock`. A bunk aboard passes hours. A docked ship moves along with its station.

**Ground is a function.** `SurfaceShape` gives the height of any point near a settlement. Mesh, boulders, terrain safety
and tests ask the same function. The patch reaches 16 km and sinks into the painted globe at its rim. Landing is guided
from a gate 37 km up; it is not a planet to explore.

**A market is a store, not a price list.** Production, consumption and other traders move the stock in fixed
15-minute steps; the price follows from the stock and a small swing that depends only on the clock. So prices are the
same however often one looks, and loading never rerolls them. Each unit has its own price: a big order costs more per
unit, and buying and selling back always loses money.

**Ships cannot be copied.** Owned ships are a list of names. Acquiring one twice is refused; cargo belongs to the
player and moves with the switch, or the switch is refused when it does not fit.

**Two kinds of travel.** The cruise drive works inside a system, up to three times faster on long open stretches than
in M001; it slows only for what is in its path. The fold drive joins systems, needs 2 km of
clearance, and takes game hours. The other system is built while the ship is in the fold.

**Saves** are readable JSON in `%USERPROFILE%\AppData\LocalLow\FrogBox Games\Humanity Scattered`, written to a temporary
file first, with the previous version kept beside it. A new game keeps the old one as `save-previous.json`.

**Finished models are kept on disk** in the folder `models` beside the save. The first start of a version builds them,
later starts read them. Deleting the folder is safe.

