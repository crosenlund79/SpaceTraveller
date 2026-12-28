# M008: The Necessary Evil

The computer aboard starts to talk. Somewhere out there lies equipment that nobody can explain. And the daily work gets easier.

## Starting out

1. **Dock, and walk in once.** The first visit to a port goes through hatch, tunnel and lock. From then on the port is known.
2. **Press Q.** Docked at a known port it takes you straight into the hall. In the hall it opens the wheel of services.
3. **Survey the space around you** with R, some way from the port. Unknown signals are heard before they are seen.
4. **Scan what you find from close by.** Some of it can be read. Some of it names another place.

## Controls added

| Key | Does |
| --- | --- |
| Q | Docked at a known port: into the station. In the hall: wheel of services. Otherwise it still rolls the ship |
| 1 to 8, or the mouse | Choose on the wheel |
| Left / Right | Turn the pages of the pause menu and of F1 |

## Station access

| | First visit | After that |
| --- | --- | --- |
| Way in | On foot | On foot, or Q |
| Wheel of services | Once you are through the hall door | The same |
| Way back | On foot, or RETURN TO SHIP on the wheel | The same |

The wheel shows only what the port really offers, and works only inside the hall. The people at the counters are still there and still
do the same. A saved game from before M008 knows no port yet, so its first visit to each is on foot again.

## Mining

While the laser cuts, a panel shows the rock, every mineral in it with a bar that fills until the next unit, how many units were taken from this
rock, how much is left, and the hold. The ring around the reticle closes when the next unit is ready. Each unit rings as it is stowed, rarer
minerals higher.

## Cruise

In cruise the ship passes through asteroids. Planets, stations and wrecks still end it. When cruise ends among rocks, the ship comes out in the nearest
place with 60 m of free space, never inside one. Outside cruise every rock is as solid as before.

## Menus

The pause menu has four pages: picture, handling, sound and companion, controls. The controls are sorted into eight groups: on foot, spaceflight,
navigation and docking, mining and salvage, combat, stealth and boarding, interface, developer options. F1 shows the group that fits the moment
beside the game. The developer options (F6) are permanent, and still mark the save.

## The companion

It is calm, precise and kind, jokes without waiting for a laugh, and is now and then a little too well informed. It says "we" for ship and pilot
and has no name.

- 201 lines for 110 events, in [companion.txt](../Assets/HumanityScattered/Data/Dialogue/companion.txt), each with a permanent id and a note for whoever performs it.
- Four levels: a **warning** interrupts everything, something **important** ends a remark, **info** goes with what just happened, a **remark** waits
  for a quiet moment. No remarks within 25 seconds of something serious.
- It says what you have not heard yet, and after that what you heard longest ago. The saved game remembers.
- COMPANION TALKS sets how much: only if needed, rarely, normally, often. Warnings always come through. Subtitles and voice volume are separate settings.
- Everything is on your disk. The game asks no service for anything.

**There are no recorded voices yet.** The sound budget agreed for this project is spent, so the companion speaks in subtitles.
`python Tools/dialogue.py script lines.csv` writes the script for a recording session (10,264 characters). A file named after its line, such as `fold_arrived.2.ogg`, in
`Assets/HumanityScattered/Audio/Voice` is played from the next build on, and sets how long its subtitle stays.

## Discoveries

Six places that are on nobody's chart, four at Barnard's Star and two at Gliese 687, and four kinds of them: transmissions, hidden
caches, a derelict and an abandoned station. They use the scanner, the recovery beam, boarding and contracts that were already there. The journal has a new page for
them where logs can be read again. They never fill up again: what was taken is gone.

Where they are and how they hang together is at the end of this page.

## The anomaly class

> ANOMALY CLASS
> Suspected AI technology
> Safety certification: 99% safe

Three devices, for no money anywhere and in no warship's cradle. Each does something nothing else does, and each asks for something. The certificate is only a certificate: nothing fails at random.

| Device | Mount | Does | Asks for |
| --- | --- | --- | --- |
| Echo keel | Defence | When the ship would be destroyed, she is back where she was 5 seconds before instead | The place of the shield. Empties the capacitor, then rests 6 hours |
| Listener | Utility | Hears signals and scans the rock ahead by itself | Answers what it hears, loudly, also in silent running |
| Cold lantern | Utility | Below 10 % drive it hides nine tenths of the ship | Under way she is 35 % louder than without it |

Where they come from is not explained, in the game or here.

## How it works

- **`Player/StationAccess.cs`**, **`Space/CruisePassage.cs`**, **`Economy/Extraction.cs`**, **`Economy/Discoveries.cs`**, **`Combat/Echo.cs`**: rules without a scene, all with tests.
- **`Audio/Dialogue.cs`**: the catalogue and the director, who decides what is said. **`Game.Companion.cs`** tells it what happens.
- **`Editor/DiscoveryData.cs`**: places, logs and devices. A new place is an entry here. An abandoned facility is a list of rooms in `Models/InteriorKit.cs`.
- **`UI/Menus.Wheel.cs`**, **`UI/Menus.Pause.cs`**, **`UI/Hud.Mining.cs`**, **`UI/Hud.Speech.cs`**, **`UI/Hud.Discovery.cs`**: what is seen of it.
- The game is now built with Unity 6000.7, see [UNITY_6_MIGRATION.md](UNITY_6_MIGRATION.md).

## How it was checked

Development build, Unity 6000.7.0f1, 2026-12-28, on a desktop with an RTX 3070 Ti:

| Check | Result |
| --- | --- |
| Rule tests | 194 of 194 |
| All playtests of M001 to M008 in simulated time | 329 of 329 |
| `evil` at normal speed, without `gliese` | 81 of 81, pictures looked at |
| Frame times (`bench`), without the recordings | 44 of 44 |

**No release has been made yet.** The recorded sound effects are not on the computer this was built on, and without them the release check
refuses to run. How M008 sounds, and its release files, are therefore not checked.

## Limits

- No recorded voice, see above.
- The three devices have been balanced by calculation and scripts, not by people playing.
- Two systems, six places. Nothing appears at random and nothing new appears later.

## Where the places are

<details><summary>Gives everything away</summary>

| Place | System | How to find it | What is there |
| --- | --- | --- | --- |
| The Murmur | Barnard's Star | Heard by itself from near enough, or by a survey | A message that names the Blind Drop |
| Blind Drop | Barnard's Star | Scan the Murmur | The Listener |
| The Patience | Barnard's Star | Survey within reach of her | A log that names the Unlisted Station, a Legacy lining |
| Unlisted Station | Barnard b | Copy the log aboard the Patience | A walkable station, the Echo keel |
| The Answer | Gliese 687 c | Survey, or by itself from near enough | A message that names the Cold Cellar, and a request |
| Cold Cellar | Gliese 687 c | Scan the Answer | The Cold lantern |

</details>
