# Handover

State of 27 December 2026. Work is paused at a safe point, not finished. Temporary file: delete it when the commission is done.

## Where things stand

| Milestone | Branch | Status |
| --- | --- | --- |
| M001 to M004 | `milestone/m001-...` to `milestone/m004-independent-contractor` | Released. [M004](https://github.com/crosenlund79/SpaceTraveller/releases/tag/m004) is the newest release |
| **M005 Hostile Territory** | `milestone/m005-hostile-territory` | **Current.** Complete in code, **not released**: one playtest check fails, and the release run must be repeated |
| M006 Guns for Hire | `milestone/m006-guns-for-hire` | Code and docs written, compiled earlier. Its tests, playtests and release build have **never been run**. Not released |
| M007 Silent Running | none yet | **Not started**, no code. Commission at the end of this file |

Branches are stacked: each one starts from the one before, and fixes are merged upward (M005 into M006). Nothing goes into `main`.

## Done in M005 since its code was written

- First run in Unity: generated data and `.meta` files committed (09e0d20), three faults fixed (contract places near Farlight,
  drain of the pulse lance, rounding of saved places).
- Faults found by the first playtest on release files, fixed in 910036b:

| Fault | Change | Proven by playtest |
| --- | --- | --- |
| Every reload took goods out of the markets | `Traffic.Load`: ships already under way do not draw on the store | In `combat`. `work` and `ports`, where it was found, **not repeated yet** |
| Freighters stopped short of their berth | `NpcShip`: stops within 20 m, mooring needs 30 | Yes |
| Raiders hunted for ever | `Traffic`: a chase into cruise ends after 15 s | Yes |
| An escorted freighter left the player behind | `Missions`: she slows down beyond 80 km | Yes, escort completed and paid |
| A ship in cruise could circle its target for ever | `Game.TurnSpeed`, with a unit test | In `combat` only. It touches **every** cruise flight, so all modes must be repeated |
| Distress calls could not be won | Two raiders instead of three; all but one turn on the player | **No, still fails** |

## Test results

All on a cloud PC: RTX 2000 Ada, 4 cores of an EPYC 9354, Unity 2022.3.5f1.

**Unit tests, M005 with all fixes:** 111 of 111 passed.

**Playtests of the M005 release files, built from 09e0d20, before the fixes above:**

| Mode | Result |
| --- | --- |
| `play` | Passed, 36 checks |
| `sound` | Passed, 35 checks |
| `work` | 1 of 45 failed: stock of water at Kessler 7 differed after loading |
| `ports` | 1 of 34 failed: stock of shielding at Anvil differed after loading |
| `combat` | Timed out after 25 min in the escort; mooring, breaking away and distress had failed |

**`combat` on development builds with the fixes, selected parts only:**

- `traffic,run,distress,escort,defeat`: everything passed except distress (player shot down) and escort (could not start, the ship was still wrecked).
- `distress,escort`, after the last change: escort passed, **distress failed**, no errors logged.
- `bounty`, `duel`, `npc` and `protection` passed in the first run and have not been repeated with the fixes.

`bench` has not been run for M005.

## Unresolved failure

**Distress contract, M005.** The freighter is lost while the player is still fighting; the player ends with full hull and shield.
Reproduce with `HS_PART=distress` and mode `combat` (see below).

Not investigated yet. Where to look: `Combat/Missions.cs`, `Play`, the `default` case. She is only kept above 55 % hull while the
player is more than 12 km away, and starts with no shield and 75 % hull. Ideas, untested: keep protecting her until the player
is within gun range, or give her more hull. It may also be that the scripted pilot goes for the raider that attacks it first and leaves the other alone.

## Outstanding

**M005**
1. Fix the distress contract, then run the unit tests.
2. Repeat the whole release run (`combat play work ports sound`). `combat` ran into its 25 minutes; raise `-TimeoutMinutes` if it is only slow.
3. Replace `@@CHECKS@@` in `docs/M005_HOSTILE_TERRITORY.md` with the real results, and mention the faults fixed and the stand-in sounds. Check README and CHANGELOG.
4. Commit, push, publish pre-release `m005` with the zip, its SHA-256 and the known limits.

**M006**
1. Merge M005 into it. A trial merge of 910036b conflicts in `Game/Economy/Contracts.cs` (keep M005's rule for the number of raiders and its rounded places, and M006's warship line) and `Game/Space/NpcShip.cs` (keep the 20 m stop for arriving ships).
2. Run `rebuild`. Commit the generated data and the missing `.meta` files of its own scripts (`WarshipData`, `Warship`, `AutoPlaytest.Warship`, `WarshipModels`, `WarshipCrew`, `WarshipTests`).
3. Unit tests, then the release run with `combat play work ports sound warship`. Expect faults: it has never been played.
4. Replace `@@CHECKS@@` in `docs/M006_GUNS_FOR_HIRE.md`, commit, push, publish pre-release `m006`.

**M007:** everything.

## What is on this computer only

| What | Where | In Git? |
| --- | --- | --- |
| Unity 2022.3.5f1, unpacked | `C:\FrogBox\Unity\2022.3.5f1`. Needs `MSVCP120.dll` and `MSVCR120.dll` beside `Unity.exe` (Visual C++ 2013), already there | No, install it with Unity Hub elsewhere |
| 159 generated sounds | `Assets/HumanityScattered/Audio/Generated`, copy in `C:\FrogBox\Assets\SpaceTraveller\audio\from-M004-build` | **No, on purpose:** the licence allows them only inside the game |
| Builds | `C:\FrogBox\Builds\SpaceTraveller` | No. **The M005 zip there is out of date** (built before the fixes); do not publish it |
| Logs and screenshots of the runs | `Logs/` | No |

- The sounds here were recovered from the M004 build, so they have been compressed once. The originals should be on the laptop that made them.
- **15 sounds are missing here** and play as synthesised stand-ins. M005: `ship.shrike.idle/thrust/boost/ignite`, `turret.pulse`, `turret.heavy`,
  `shield.hit`, `shield.down`, `hull.hit`, `explosion.small`, `explosion.large`. M006: `turret.battery`, `system.destroyed`, `vent.blowout`, `warship.groan`.
  They were paid for already. Copy them from the laptop into the `Generated` folder rather than buying them again; otherwise say so in the release notes.
- A clone without the `Generated` folder builds and runs, with stand-ins for every sound effect.
- Sound budget: 9,991 of the project's 10,000 credits are used, about 708 were left on the plan. New M007 sounds need a higher limit given to `Tools/audio.py`,
  the variable `ELEVENLABS_API_KEY`, and `ffmpeg`, which is not on the path here.
- No source file is uncommitted. Unity rewrites `ProjectSettings/BurstAotSettings_StandaloneWindows.json` and `CommonBurstAotSettings.json` on every
  build; discard that with `git checkout -- ProjectSettings/BurstAotSettings_StandaloneWindows.json ProjectSettings/CommonBurstAotSettings.json`.

## How to resume

In Git Bash, in the project folder, with the project closed in the Unity Editor:

```bash
git fetch && git checkout milestone/m005-hostile-territory && git pull
# only where Unity is not in the Hub's default folder:
export FROGBOX_UNITY_EDITOR='C:\FrogBox\Unity\2022.3.5f1\Editor\Unity.exe'
PS="powershell -NoProfile -ExecutionPolicy Bypass -File"; DEV=C:/FrogBox/Builds/SpaceTraveller/dev

# unit tests, about half a minute
bash .claude/gdt/gdt.sh run --kind test -- $PS Tools/unity.ps1 test
# development build, then one part of one playtest
bash .claude/gdt/gdt.sh run --kind build -- $PS Tools/unity.ps1 build -Output $DEV
HS_PART=distress bash .claude/gdt/gdt.sh run --kind test -- $PS Tools/play.ps1 combat -Build $DEV -Out Logs/distress
# release: tests, build, zip, playtests on the unpacked zip. More than an hour
bash Tools/release-check.sh M005 "combat play work ports sound"
```

- After changing a number in `Editor/*Data.cs`, run `Tools/unity.ps1 rebuild`; existing assets are not overwritten otherwise.
- Run playtests one after another: they share a save file and measure frame times.
- Parts of `combat`: `traffic bounty duel run npc protection distress escort defeat`. Results are in the `-Out` folder: `combat-results.json`, `player.log`, pictures.
- The release run writes `C:/FrogBox/Builds/SpaceTraveller/HumanityScattered-M005-Windows.zip` and prints its SHA-256.
- Publish with `gh release create m005 <zip> --prerelease --target milestone/m005-hostile-territory --title "M005: Hostile Territory" --notes-file <file>`.
  The download is then `https://github.com/crosenlund79/SpaceTraveller/releases/download/m005/HumanityScattered-M005-Windows.zip`.
- Order: finish and release M005, then M006, then branch `milestone/m007-silent-running` from M006 and build M007.
- When all of it is finished and verified, and not before: `bash .claude/gdt/gdt.sh commission completed`.

## The commission for M007, word for word

> Extend the current overnight commission with M007 — Silent Running.
>
> Complete and release M004–M006 as already commissioned before beginning M007. Do not pause between milestones.
>
> 1. STEALTH SYSTEM
> Introduce detectable ship signatures based on engines, heat, power consumption, active sensors and installed equipment.
>
> Hostile vessels possess localized detection coverage generated from their actual sensor configurations.
>
> Implement progressive detection states: undetected, suspicious, investigating and detected.
>
> Allow reduced-power flight, passive scanning and specialized signature-suppression equipment. Stealth must require meaningful trade-offs rather than provide invisibility.
>
> 2. FIFTH PLAYABLE SPACECRAFT
> Create an original compact infiltration vessel with excellent signature suppression, precision manoeuvrability, limited cargo capacity and modest offensive capability.
>
> Integrate it with the Ship Broker, modular equipment system and persistent ownership.
>
> 3. BOARDING
> Allow the player to approach and dock with suitable hostile, abandoned or disabled spacecraft.
>
> Create a reusable modular ship interior construction kit supporting corridors, airlocks, engineering compartments, cargo rooms, security checkpoints and equipment chambers.
>
> Use compact interiors with meaningful layouts rather than unnecessarily enormous levels.
>
> Maintain consistency between exterior docking position and interior access.
>
> 4. INFILTRATION
> Introduce basic internal security systems, surveillance sensors, locked doors and stationary or patrolling security drones.
>
> Provide readable detection behaviour and opportunities to avoid or temporarily disable security.
>
> Do not implement an extensive first-person combat system yet.
>
> Allow retreat, escape and recoverable mission failure.
>
> 5. EQUIPMENT EXTRACTION
> Allow the player to locate, disconnect, recover and transport valuable ship equipment.
>
> Integrate recovered modules with existing equipment storage, compatibility and loot tiers.
>
> Introduce the first opportunities to recover Prototype and Legacy technology through infiltration. Defer Anomaly technology.
>
> 6. MERCENARY CONTRACTS
> Add representative missions involving:
> - Equipment retrieval.
> - Intelligence gathering.
> - Internal sabotage.
> - Recovery from abandoned vessels.
>
> Integrate with the existing journal, navigation, reputation and reward systems.
>
> 7. AI COMPANION
> Extend tactical scanning to identify possible boarding points, sensor coverage and known mission objectives.
>
> Generate information from actual target configurations. Do not reveal undiscovered interior layouts automatically.
>
> 8. VALIDATION
> Demonstrate an entire infiltration mission: reconnaissance, stealth approach, docking, boarding, objective completion, extraction, escape and reward.
>
> Also test detected approaches, aborted missions, save/load, recovered equipment integrity and previous milestone compatibility.
>
> Reuse existing architecture and audio. Use ElevenLabs for essential new sound effects where necessary.
>
> Document, test, commit, push and publish M007 independently. Follow GameDevTracker conventions and provide the direct Windows download link.
>
> Stop after M007. Do not merge into main.
