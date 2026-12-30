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

Release check on 2026-12-30, Unity 6000.7.0f1, on a laptop with a Quadro P520 on mains power. **No person has played the build.** Every playtest ran on the
unzipped release files. The 185 recordings in the build are byte for byte the originals; none was made again.

| Check | Simulated time | Normal speed |
| --- | --- | --- |
| Rule tests | | 231 of 231 passed |
| Star map, all eleven systems, 14 new ports, a contract between two stars (`worlds`) | 78 of 78, in four parts | Star map and contract: 22 of 22 |
| Flight, docking, collision (`play`) | 36 of 36 | 36 of 36 |
| Companion, stations, mining, cruise, discoveries (`evil`) | 71 of 71, in three parts | 47 of 47, without `mining`, `signal`, `anomaly` and `gliese` |
| Stealth and boarding (`stealth`) | 44 of 44, in three parts | One whole retrieval: 15 of 15 |
| Fights and security contracts (`combat`) | 43 of 43, in two parts | Bounty and duel: 19 of 19 |
| Warships (`warship`) | 25 of 25 | Stop her and disarm her: 11 of 11 |
| Work (`work`) | 45 of 45 | Not repeated |
| Trading (`ports`) | 34 of 34 | Not repeated |
| Saved games of earlier versions (`saves`) | 31 of 31 | Not repeated |
| Frame times (`bench`) | Not possible | 55 of 55 |
| Sound (`sound`) | Not possible | 35 of 35 |

**Not every journey was flown.** There are 110 between eleven stars. Rule tests go through all of them as numbers: distance, hours, a clear point of arrival. Playtests fold to each system at least once.
The nine new systems were also visited at normal speed, with pictures of every new port and hall looked at, on development builds shortly before the release.

**What the first release check missed.** It passed, but its log named a sound that does not exist: there was no wind on Mars, at Greenhouse Shore and at Rimewatch. They now have the wind synthesised for M002.
A rule test and the playtest at each port listen for it, and the whole release check was run again on the new build. The numbers here are from that second run.

Frame times at Medium, 1600 x 900, Quadro P520:

| Scene | Average |
| --- | ---: |
| Arrival at Sol, Alpha Centauri, Lalande 21185 | 91, 106, 96 fps |
| On the pad of Ceres Breakers, Meridian Cordon, Hellas Depot | 71, 62, 64 fps |
| On the pad of Proxima Exchange, Deep Tally | 60, 72 fps |
| Fight with six other ships | 56 fps |
| Warship and two raiders | 76 fps |

The next system is built behind the fold in 2.4 to 6.8 s. The game uses 477 MB of memory.

## Limits

- **No new sound.** The new ports use the recordings that exist, at other speeds and in other rooms. The sound budget of this project is spent.
- Planets do not move, and orbits are circles. Moons are not shown, except Earth's.
- Flares at YZ Ceti are told, not shown.
- **Now and then a picture stands still for about half a second**, in fights and elsewhere: 21 times in nine minutes of measuring, 0.7 s at most. The game's own work takes 3 to 60 ms in those frames; the rest is
  waiting for the picture to be shown. M005 and M006 noted the same on this laptop. Whether it happens on other computers is not known.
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
