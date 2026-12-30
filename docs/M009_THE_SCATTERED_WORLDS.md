# M009: The Scattered Worlds

All eleven stars of the map can be visited now. Each of them lives from something different, and none of them can live alone.

## Starting out

1. **Open the star map**: M, then STAR MAP. The list on the left is sorted by distance from where you are.
2. **Choose a star** with the mouse, or with the arrow keys and Enter. The right side says what is known about it, which ports it has, what they sell and what they want.
3. **SET FOLD COURSE**, get clear of the station or planet, and press K. Every star can be reached from every other, without fuel, range or permission.
4. **Look at the Administration counter** before you buy. It names the ports that pay most for what is made there, and the ones that sell what is missing.

## The systems

| System | Lives from | Ports | On the ground |
| --- | --- | --- | --- |
| Sol | Salvage and relics | Ceres Breakers, Meridian Cordon, Hellas Depot | Hellas Depot, Mars |
| Alpha Centauri | Trade and shipyards | Proxima Exchange, Keelhaven Yards | |
| Barnard's Star | Ore and energy cells | Kessler 7, Emberline Depot, Anvil Landing | Anvil Landing |
| Lalande 21185 | Ice and raw materials | Deep Tally | |
| Gliese 887 | Heavy industry | Crucible Row, Ninefold Works | |
| Gliese 1061 | Biotechnology | Greenhouse Shore | Greenhouse Shore |
| YZ Ceti | Energy and shielding | Flarewall | Flarewall |
| Teegarden's Star | Remote frontier | Rimewatch | Rimewatch |
| Wolf 1061 | Mining and export | Lower Claims, Halden Deep | |
| Gliese 687 | Remote freight stop | Farlight | |
| Gliese 876 | Gases and chemistry | Cloudmill | |

- Barnard's Star and Gliese 687 are as they were, except that their ports trade some of the new goods and know more names.
- Four belts can be mined: Barnard's Star, Sol, Lalande 21185 and Wolf 1061. Each has its own mixture of rock: ice at Lalande, metal at Wolf.
- Earth can be seen, not visited. Four people at Meridian Cordon tell you why, and they do not agree.

## Trade

Four goods are new: **machinery, volatiles, cultures and relics**. Every good is made somewhere and needed in at least two other systems, and every system has to import.

- **Prices** still follow from stock, stock from what a place makes and uses. No two ports make and use the same.
- **Freight between the stars** moves by itself: every six hours a little of each good goes where it is much dearer. It narrows a gap and never closes it. You can watch it at the counters.
- **Freight contracts** lead to all systems, more often to those that need what is made here. Time and pay grow with the distance.
- **Ships** cost 12 % less at Keelhaven, where they are built.

## Places

- 14 new ports, each with its own building, hall, light, signs, services and view. Four of them stand on the ground, in four different climates.
- 7 new wrecks, and four systems with something that is on no chart.
- The companion has a line for the first arrival at each star, as text, like all its lines.
- Traffic, patrols and raiders differ: many haulers at Alpha Centauri, hardly anybody at Teegarden's Star, and more raiders than patrols at Wolf 1061 and Lalande.

## Sky

The Sun is white, the red dwarfs are red, and Proxima has two bright companions. From every system, the other ten stand where they really stand, as bright as they would be. Saturn has its
rings, Earth has seas, clouds and a few lit cities.

What is measured and what is invented: [ASTRONOMY.md](ASTRONOMY.md).

## How it works

- **`Editor/NeighbourData.cs`**: the nine systems as data. Stars, planets, belts, ports, markets, traffic, wrecks and discoveries. A new port is an entry here, a layout in `StationModels` and a style in `ConcourseKit`.
- **`Economy/Market.cs`**: `Markets.Lanes`, the freight that moves by itself, in fixed steps of six hours on a saved clock; `TradeNews`, who pays most.
- **`Economy/Contracts.cs`**: `Abroad`, which star a contract leads to.
- **`Space/SolarSystemView.cs`** and the shaders `SpaceBake`, `Planet`, `Rings`: seas, clouds, city lights, rings, moons, neighbouring stars.
- **`Game/Game.World.cs`**: only the system the ship is in exists as a scene. The next one's models are prepared while the companion plots the fold, and halls and stations nobody needs any more are let go. Everywhere else only markets run, as numbers.
- **`UI/Menus.Services.cs`**: the star map.

## How it was checked

RESULTS

## Limits

- **No new sound.** The new ports use the recordings that exist, at other speeds and in other rooms. The sound budget of this project is spent.
- Planets do not move, and orbits are circles. Moons are not shown, except Earth's.
- Flares at YZ Ceti are told, not shown.
- Prices and pay were balanced by calculation and scripts, not by people playing.

## Where the hidden places are

<details><summary>Gives everything away</summary>

| Place | System | How to find it | What is there |
| --- | --- | --- | --- |
| The Register | Sol | Near Mars, by a survey or by itself from near enough | A message that names the Deposit |
| The Deposit | Sol | Copy the Register | Relics, cultures, an engine |
| Flare Watch Six | YZ Ceti | In the shadow of planet c, by a survey | A walkable station with a Legacy recovery beam |
| Six Pages | Teegarden's Star | Near planet d, by a survey or by itself from near enough | A message that names the Second Stove |
| The Second Stove | Teegarden's Star | Copy Six Pages | A scanner of the best kind sold, food, recordings |
| The Long Division | Wolf 1061 | Some 90 km from Lower Claims, by a survey | A ship that can be boarded, an engine in her cradle |

</details>
