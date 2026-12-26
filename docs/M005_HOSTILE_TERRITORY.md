# M005: Hostile Territory

Other people fly here now. Freighters, diggers, wardens and raiders go about their business whether you watch or not, and
some of that business is robbery. This page says what is in the build, how fighting works, what the numbers are, how it was
checked and what it cannot do yet.

## Starting out

Every ship now leaves the yard with a small shield, also ships from older saves. Around Barnard's Star you will see
freighters at the ports and diggers in the belt. Raiders may stop you between ports, never within 9 km of one.

- **Fight** with what you have: one raider is a fair match for a Wayfarer with a better gun and shield.
- **Sign on** at the Mercenary Office in Kessler 7 or Anvil Landing. The first bounties are open to anybody.
- **Save** for the *Shrike* (58,000), a fighter.
- **Or run.** Boost, get 3 km away, start the cruise drive.

## Controls added

| Key | Does |
| --- | --- |
| H | Pick the nearest hostile ship, then the next. Without hostiles: any ship |
| F6 | Developer options, now with a second panel for fights |

Colours: **red** hostile, **green** on your side, **pale** neutral. The ring ahead of a picked ship is where to shoot; it turns
green when a round fired now would hit. Inside 4 degrees the guns follow the ring by themselves. Own shield, hull and
capacitor stand left of the nose. An arc around the nose shows where a hit came from.

## Who is out there

| Ship | Does | Hull | Handles |
| --- | --- | ---: | --- |
| Lane freighter | Carries real goods between ports, and changes their stock and prices | 900 | Barely |
| Belt digger | Flies to the belt, cuts rock, brings ore home | 480 | Slow |
| Warden cutter | Patrols, answers calls for help | 480 | Quick |
| Raider | Waits off the lanes, robs whoever is alone | 200 | Quick |
| Gunboat | Raider with a cannon and armour | 560 | Heavy |

Barnard's Star has four freighters, three diggers, two patrols and two bands of raiders. The other system has one of each except
diggers. Losses are replaced from the ports, or from the dark for raiders, never beside you.

**Near and far.** A ship within 13 km flies, aims, shoots and collides like yours, at most 14 at a time. Further away it is a position and a
plan, advanced twice a second, and a fight is settled in numbers. The plan is the same in both cases.

**Encounters** need no contract: a robbery, a call for help that appears on the chart, a patrol that arrives, a fresh
wreck. All of them end without you too. Helping earns thanks, money and reputation.

## Fighting

- **Shield** first, then **hull**. The shield returns after some seconds without a hit, later if it broke. The hull does not heal.
- **Capacitor.** Guns draw from it, the reactor refills it. Hungry guns run dry.
- **Everything comes from modules.** There are no combat values outside equipment and hull.
- **Opponents** use the same flight model and the same guns. They attack, pass, reposition, dodge when hit and run when badly hurt.
  They aim with a delay and an error that depend on skill.
- **Losing** is not the end: a tug brings you to your last port. It costs 10 % of your money, 1,500 at most, the cargo, and leaves the hull at 40 %. Ship,
  equipment, contracts except freight, and the saved game stay.
- **Repairs** at any Ship Engineer: 3 credits per point.

### New equipment

| Module | Tier | Size | Price | What it gives |
| --- | --- | --- | ---: | --- |
| R1 repeater | Standard | S | 420 | 4 damage, 5.5 per second. Cheap and crooked |
| P2 pulse lance | Enhanced | S | 5,400 | 11 damage, 4 per second, very fast bolts. 170 % against shields, 55 % against hulls |
| H9 heavy cannon | Advanced | M | 12,800 | 64 damage, one per second, slow shells. 65 % against shields, 130 % against hulls |
| S1 / S2 shield | Std / Enh | S | 900 / 5,200 | 120 / 220 points |
| M1 bulwark | Advanced | M | 13,200 | 420 points |
| A1 / A2 plating | Std / Enh | S / M | 1,700 / 6,400 | 180 / 460 hull points, 1.1 / 2.9 tonnes |

The older guns: Mk 1 does 6 damage a round, Mk 2 does 14. Defences sit on new mounts: one on the Wayfarer and the Delver, two on
the Drayhorse and the Shrike.

## Four ships

| | Wayfarer | Drayhorse | Delver | Shrike |
| --- | --- | --- | --- | --- |
| For | Starting, travel | Freight | Mining | Fighting |
| Price | yours | 38,000 | 46,000 | 58,000 |
| Hold | 16 | 64 | 36 | 8 |
| Hull | 420 | 820 | 560 | 620 |
| Guns | 1 small | 1 medium | 2 medium | 2 medium |
| Best at | Cruise and the longest boost | Room, hull | Lasers, holding still | Speed, turning, guns |

The **Shrike** has two engines in one block, gun mounts on its wing roots, a cockpit, a cabin with a bunk and a tiny engine
room, all walkable. Its engines have recordings of their own.

## Mercenary Office

Six offers, new ones every eight hours. Payment comes by wire, once, wherever you are.

| Work | You | Pays about |
| --- | --- | ---: |
| Bounty | Find somebody and shoot them down. Harder ones have company | 1,350 to 2,650 |
| Escort | Meet a freighter, follow it, defend it when it is stopped, see it arrive | 1,700 to 2,600 |
| Protection | Guard two diggers through two attacks | 1,700 to 2,200 |
| Distress | Reach a freighter under attack before it breaks up. 14 hours | about 2,200 |

Scenes begin when you come near and start over when you leave, jump, load or are shot down, so no contract can get stuck.
Losing the ship you protect fails it.

**Reputation** is kept per star system, from -60 to 100. Finished work, dead raiders and rescues raise it; broken contracts
and attacks on honest ships lower it, and wardens then shoot back. Harder contracts want a better name. Simple bounties are open to anybody, so
there is always a way back.

## Salvage from fights

A destroyed ship leaves a wreck for 30 hours, at most six at a time: plating, part of its cargo, sometimes a module that still
works. It uses the scanner, recovery beam and rules of M004, so nothing can be taken twice.

## How it works

- **`Combat/`** knows no scenes: `Combatant` (shield, hull, capacitor), `Lead`, `Pilot` (decides and steers), `Missions` (plays contracts).
- **`Space/Traffic`** holds every `Vessel`; `NpcShip` is the object in the scene while one is near.
- **Contracts** are the same class, board and journal as in M004, with four more kinds.
- **All numbers** are in `Editor/CombatData.cs`, reputation in `Economy/Standing.cs`, distances of the simulation in `Space/Traffic.cs`.
- **Saves** gain hull damage, reputation and fresh wrecks. Saves from M001 to M004 load.

@@CHECKS@@

## Limits

- No factions, no surrender, no trade with ships in flight, no voices.
- Ships of the traffic are not saved. After loading, the system is populated anew.
- A fight far away uses averages: it knows neither position nor aim.
- Ordinary raiders have no system damage; they lose shield and hull.
- Balance comes from calculation and scripted fights. **No person has played it yet.**
