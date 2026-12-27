# M006: Guns for Hire

Large warships, over a hundred metres long and full of guns, and work for people who go up against them in something the size
of a bus. A warship is not a fighter with more hull. It is a place with strong sides, blind sides and parts you can shoot off.

## Starting out

Take bounties until the Mercenary Office knows your name (reputation 10). It then offers warship contracts, two on every board. Go with
a shield, a gun you trust and, if you can, a better scanner. Then:

1. **Pick her** with H and **scan her** with R. The companion reads out what the scanner finds.
2. **Pick a system** with U: a turret, an engine, the sensors. The ring moves to it.
3. **Find the side** where few guns reach. The Harrow has none below.
4. **Shoot the shield down**, then the system. The shield goes first, always; its generator is a good first target.
5. **Salvage** what you did not shoot. A captured gun fits your own ship.

## Controls added

| Key | Does |
| --- | --- |
| U | Next known system of the picked large ship, then the ship as a whole |
| R | With a large ship picked: scan her hardware |

On the hull, known systems carry marks: red turrets, blue everything else, orange the picked one. A faint mark means the
hull is in the way. The list on the right shows what is known and in what condition.

## Three warships

Two hulls, put together from shared sections, in three fits.

| | Raider frigate *Harrow* | Refitted frigate | Siege monitor *Palisade* |
| --- | --- | --- | --- |
| Length | 115 m | 115 m | 135 m |
| Hull / shield | 3,600 / 520 | 3,600 / 520 | 6,200 / 1,040 |
| Guns | 3 flak in front, heavy battery behind | 2 pulse and 1 flak in front, 1 pulse under the chin, 2 chain cannon behind | 2 heavy batteries in front, 4 chain cannon at the sides, 1 flak behind |
| Engines, vents | 2, 2 | 2, 2 | 3, 2 |
| Sensors | 1, on the belly | 2, belly and mast | 1, mast |
| Shield generators | 1 | 1 | 2 |
| Weak side | Below | Below and behind | Straight below and behind |
| Turns | 5 to 6 degrees per second | the same | 3 to 4 |

For comparison: a Shrike turns 84 degrees per second and accelerates ten times as fast.

## Guns with a mind of their own

Every turret has a place, a sector, a turning speed, a range and a gunner who picks targets alone. It cannot shoot through its
own ship. Turrets on two sides can fight two opponents.

| Gun | Fires | Damage | Range | Turns |
| --- | --- | ---: | ---: | --- |
| Quad flak (M) | Bursts of ten, then a pause of 1.7 s | 5 | 1.7 km | 95 degrees/s |
| Pulse battery (M) | Steadily, four per second | 11 | 2.1 km | 75 |
| Chain cannon (M) | In turn with the others of its kind | 13 | 2.3 km | 58 |
| Heavy battery (L) | One shell every two seconds | 44 | 3.4 km | 22 |

Close and fast beats the heavy batteries. Distance beats the flak.

## What damage does

| System | When it is damaged or gone |
| --- | --- |
| Turret | Turns slower, then stops for good |
| Main engine | Less thrust and turning. Without any, she drifts |
| Drive vent | The reactor is throttled: less thrust, slower shield and capacitor |
| Sensor array | Guns are laid slower and worse, and see less far. Without any, five times the error and half the reach |
| Shield generator | Its part of the shield is gone and does not come back |

A hit on a system wears down the system and passes a quarter on to the hull. Damaged systems smoke and spark; destroyed ones explode
and leave a burning stump. With no guns and no engines left, the crew gives up.

## Scanning

| Scanner | Finds |
| --- | --- |
| S1 | What it can see. Tells what kind of gun it is only within 700 m |
| S2 | What it can see, completely, from 5 km |
| S3 | Everything, through the hull, from 9 km |

What it reports is put together from the hardware that is fitted, for example: *"Three forward rapid-fire turrets. One rear
heavy turret. Two rear main engines. ..."* Another fit gives another text. An S1 or S2 has to be flown around the ship to find the rest.

## Contracts

| Job | Done when | Pays about |
| --- | --- | ---: |
| Blind her | All sensors out | 3,900 to 4,600 |
| Stop her | All main engines out | 4,700 to 5,500 |
| Disarm her | All turrets out | 6,000 to 11,000 |
| Destroy her | She is gone, or the crew has left | 6,100 to 9,800 |

When the job is done the crew leaves, and **everything that still works stays on board**: guns, sensors, generators. If she
blows up instead, the client pays 60 % and about a third of the intact equipment survives. Captured medium guns fit the Shrike,
the Drayhorse and the Delver. Large ones can only be sold.

Like the contracts of M005, a scene starts over when you leave it, so she is repaired when you come back.

## Developer options

F6, right-hand panel: put any warship in front of you, sign a warship contract, show all systems, halve or knock out the picked
one, or all guns, engines, sensors or generators at once.

## How it works

- **`Combat/Warship.cs`** has the rules, without a scene: `ShipSystems` (what works and what that means), `FireArc` (sectors and the ship in its own
  way), `Gunner` (targets, error, fire pattern), `Tactical` (scan and readout).
- **`Space/WarshipCrew`** is the visible side: gunners, a hit box per system, stumps, smoke.
- **A warship is a `ShipDefinition`** with hull sections and the same mounts and modules as any ship. A new fit is a new list of modules in
  `Editor/WarshipData.cs`. No code knows a warship by name.
- **Damage lives in the module** (`condition`, `online`), so flight, shield and power calculations of the small ships notice it by themselves.
- **No voxels are cut.** Losing a system replaces its model and adds effects. That keeps the cost of a damaged ship equal to that of a whole one.

## How it was checked

The release build was made from `897b7b6` with 0 errors, zipped, and unzipped again for the playtests.
SHA-256 of the zip: `2fc8e5600bee64e8642a6feb08c2ac27569c494a34fcad3d83784341fa63cdfb`.

All of this is automated, on a laptop with a Quadro P520 on mains power. **No person has played the build.**

| Check | Result |
| --- | --- |
| Rules (EditMode tests, on the source of the build) | 124 of 124 passed |
| Warships: scanning, damage, contracts, salvage (`warship`) | 25 of 25 passed |
| Traffic, fights, security contracts, defeat (`combat`) | 31 of 31 passed |
| Flight (`play`) | 36 of 36 passed |
| Work (`work`) | 45 of 45 passed |
| Trading (`ports`) | 34 of 34 passed |
| Sound (`sound`) | 35 of 35 passed |

**What the scripted pilot measured**, in a well equipped Shrike:

| Contract | Time | Paid |
| --- | ---: | ---: |
| Stop her | 62 s | 5,370 credits |
| Blind her | 42 s | 4,220 credits |
| Disarm her | 113 s | 6,750 credits |
| Destroy her | 150 s | 6,310 credits |

- **The pilot had help in two of the four:** when its hull ran low, the script repaired it, once while disarming and once while destroying. A
  person has to break off instead. So these fights are proven to work, but not proven to be fair.
- In front of the Harrow 3 guns took 225 points off a ship in 20 seconds. Below her no gun could fire.
- The S1 scanner found 7 of 15 systems of a Palisade from one side, the S3 all 15.
- A warship fight ran at 70 fps on average on the Quadro P520, with one frame of 546 ms.

**Faults found by playtests and fixed before this build:**

- The hull of a warship could not be damaged: shots stopped at it as at a station. A contract to destroy one could not be finished.
- The game did not start with the new hulls, which are made of several sections, and drew errors every frame while a warship was near.
- Long scan reports ran off the screen, and the list of systems lay on the cockpit's own screens.
- The title screen still named M005. A test now compares it with the changelog and the version.

**Two earlier builds were not released.** The first had the wrong title screen, and `work` missed a freight deadline by minutes. The nine
hours were spent on mining, a reload and a wreck before the delivery; the game was right to close the contract. The script now
delivers first. In the second build that changed script forgot to undock, and `work` failed again. All other playtests passed in both.

## Limits

- No boarding, no interiors, no large ships for the player, no factions.
- Warships appear only in contracts and developer options, not in the ordinary traffic.
- Nothing hits hull sections separately; between the systems there is one hull value.
- Warships do not avoid obstacles. Contracts place them in open space.
- Flak, chain cannon and the engine drone reuse older recordings, to stay inside the sound budget.
- Balance comes from calculation and scripted fights. **No person has played it yet.**
