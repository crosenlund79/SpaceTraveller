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

## Checks

All on the development laptop (i7-8565U, **NVIDIA Quadro P520 with 2 GB**), with the Windows player at 1600x900.

- **Tests:** 55 of 55 EditMode tests pass. New ones cover both ships' rooms and hatches, the settlement kit, markets,
  buying, selling and every refusal, ownership, saving, astronomy data, the model files on disk and the cruise limiter.
- **Trading playtest** (`Tools/play.ps1 ports`): 34 of 34 checks pass. One run through the normal controls: dock at
  Kessler 7, walk in, buy ore until the hold is full, take the free freighter, switch ships with cargo aboard, land at
  Anvil, sell ore, buy cells, leave, save, reload the game, fold to Gliese 687, dock at Farlight, sell the cells, buy
  electronics, fold back, sell them at Emberline and buy a larger load of cells. 2,500 credits became 4,998.
- **Refused, with nothing changed:** too little money, a full hold, too little stock, selling what is not aboard,
  acquiring the freighter twice, switching back and forth.
- **Save and reload:** ship, credits, cargo, position to the centimetre and every market came back.
- **Light:** Anvil's star stands at the same height before and after hours pass. At Farlight the star is visible, then
  hidden by the planet eight hours later. Day, sunset and night were photographed for four kinds of ground in the lab.
- **M001 playtest:** still 35 of 35: walking, flying, turret, bench, docking, hatch, gangway, cruise and back.
- **Pictures:** the 35 of M001 and about 50 of the ports, looked at by the developer agent. No errors logged.

The trading playtest first failed and found real faults: cruise crept past the star at 240 m/s although the path was
clear, cruise ended 60 km short of a port above a planet, the globe was drawn over the ground around a base, and a star behind the ship
glared on the cockpit glass straight through the hull.

### Performance

Average frames per second, laptop on mains power and cool, V-Sync off. In brackets: M001. Read these as a floor; this GPU
is far below a gaming PC.

| View | Low | Medium | High |
| --- | ---: | ---: | ---: |
| Cabin | 174 (163) | 116 (103) | 99 (89) |
| Cockpit, outpost ahead | 180 (167) | 127 (118) | 117 (109) |
| Outside, at the outpost | 166 (154) | 119 (112) | 70 (58) |
| Outside, in the belt | 154 (138) | 97 (93) | 76 (66) |
| Docked, cockpit | 130 (112) | 72 (60) | 48 (38) |
| Docked, outside | 130 (121) | 67 (64) | 32 (32) |
| Docked, cabin with the hatch open | 101 (95) | 51 (57) | 39 (43) |
| Inside Kessler 7 | 96 | 61 | 43 |
| Landed at Anvil, outside | 76 | 42 to 57 | 32 |
| Inside Anvil | 87 | 71 | 61 |

- Measured one small shader fix before the released commit. A short repeat on the released files, on a hot laptop, showed
  the same graphics time.
- **A hot laptop is much slower.** Its processor then slows down, and flight on Medium fell to between 33 and 93. The
  M001 release, measured again under the same conditions, fell just as far.
- The game's own code takes about 1 ms per frame in most views. The graphics card sets the limit in most views.
- With the hatch open the hall behind it is drawn too, which costs about a tenth of the speed.
- **Loading:** 24 to 50 seconds on the first start of a version, 6 to 15 after that. Folding to the other system builds
  it in 3 to 16 seconds, hidden by the journey.

## Known limits

- **No person has played it.** Handling of the freighter, prices, walking distances and the sound mix are judged from
  numbers and pictures. Nobody has listened to the new sounds.
- Tested on one computer and one GPU.
- One landing site. Landing and take-off are guided; there is no free flight near the ground.
- Planets stay in place on their orbits; stations move around them. Frozen, barren and temperate ground exists only in
  the environment lab (F5), not as a place to visit.
- Mercenary, Mining, Engineer and Freight offices have staff but no service yet.
- The first trips earn quickly: a full hold of cells nearly doubles the money. Not balanced for a long game.
- Installed parts and flight tuning belong to the ship type, and installed parts are not saved.
- People sit or stand and look at you. They do not walk or speak aloud.
- The freighter's cockpit is dark, and the upper edge of its side windows looks slightly ragged.
- Lava lakes near Anvil have hard edges seen from low altitude.
- No gamepad, no key remapping, English only.

## Recommendations for M003

1. **Play this first**, above all the freighter's handling, the length of trips and the first hour's income.
2. Open one closed counter with a small complete loop. Mining fits best: the beam, the rocks and an ore market exist.
3. Let installed parts be bought, sold and saved, so money has a use.
4. Draw less in the shadow passes on the pads and through the open hatch, the heaviest places on High.
5. A second landing site on frozen or barren ground needs only data and a layout, and would prove the kit.
