# Testing

How this game is tested without spending the day on it. Applies to every milestone from M007 on.

## The short version

| When | Command | Takes about |
| --- | --- | --- |
| A rule or a number changed | `bash Tools/test.sh unit [Filter]` | 1 to 2 min |
| Looking into one failure | `FAILFAST=1 bash Tools/test.sh fast stealth:approach` | 1 to 2 min, half of it the build |
| Before a commit that matters | `bash Tools/test.sh unit && bash Tools/test.sh fast` | 10 min cool, 18 min hot |
| Something only real time shows | `bash Tools/test.sh real combat:duel` | as long as it plays |
| Release | `bash Tools/release-check.sh M009` | 80 min, 10 of them cooling down |

Run them in Git Bash with the project closed in the Unity Editor. They report to the GameDevTracker by themselves.
Exit code 0 means that everything asked for ran and passed. 3 means that something could not run.

## Where the time went

In the M005 to M007 session more than nine tenths of the testing time was playtests at normal speed. Every small fix was followed by one that lasted
5 to 19 minutes, and playing one release (M006) took 72. Builds and rule tests together were under an hour. Three habits made it worse:

- Rules were debugged by playing. The blind bow of the warships (M007) needs a second as a rule test and ten minutes as a playtest.
- A failure said what was wrong, but not in which situation. The whole part was then played again with more logging.
- Playtests shared one saved game, so only one could run at a time.

## Simulated time

`Tools/play.ps1 <mode> -Fast` starts the game with `-hsFast`. It works only together with an automated playtest, never for a player.

- Every frame is the same step of 1/30 s, however long it took to compute, and frames follow each other as fast as possible.
  `Time.timeScale` stays 1. The game moves its physics by hand, once per frame, so **flight, collisions and crews get exactly the
  step they get at 30 frames a second**. Raising `timeScale` would make the steps longer and let ships pass through walls.
- One frame in ten is drawn, small and at low quality. Rules, scripts, HUD and menus run in all of them.
- While something loads in the background, frames keep to real time. Otherwise the ship would be there before its surroundings are.
- Messages, fades and voices use `GameClock` instead of Unity's unscaled time. **New code must do the same**: `GameClock.Now` and
  `GameClock.Delta`, not `Time.unscaledTime` and `Time.unscaledDeltaTime`.
- Random numbers start from the same seed. A repeated run ends the same way unless loading takes different time.

| Setting | Meaning |
| --- | --- |
| `-Fast` | As fast as possible |
| `-Fast -Speed 4` | At most four times real time |
| `-hsStep 20` (argument of the game) | Step in milliseconds, up to 50 |
| `JOBS=3` | Playtests side by side in `test.sh fast`. Three suit 4 cores. Take 2 when less than about 5 GB of memory is free |
| `BUILD=<folder>` | Plays that build instead of making one |

`sound`, `bench`, `tour` and `views` refuse simulated time: they judge sound, frame times and pictures.

## Which test for what

1. **Rules without a scene** (`Assets/HumanityScattered/Tests`): prices, contracts, saved games, damage, sensors, guards, routes, collisions of single
   hulls, every way between the eleven stars. First choice. `SeasonTests` plays weeks of trade, contracts, deadlines and saving, and accounts for every credit.
2. **Parts of a playtest in simulated time**: anything where several systems meet.
3. **Real time**: sound, frame rate, pictures, and a sample of everything else on the release files.

When a playtest finds a fault in a rule, write the rule test first, see it fail, then fix it.

| Mode | Parts |
| --- | --- |
| `combat` | `traffic bounty duel run npc protection distress escort defeat` |
| `warship` | `scan blind parts propulsion sensors weapons destroy` |
| `stealth` | `broker signature approach retrieval caught sabotage derelict` |
| `evil` | `station menus companion mining cruise signal derelict facility anomaly gliese` |
| `worlds` | `map trade`, and one part for each system by its id: `sol alphacen lalande gliese887 gliese1061 yzceti teegarden wolf1061 gliese687 gliese876`. At normal speed it also takes pictures |
| `saves` | loads the saved games of earlier releases from `Tools/saves` (or the folder in `HS_SAVES`) and plays on |
| `play`, `work`, `ports` | Always whole |

Three things need an earlier part: the count of deliveries and attacks at the end of `combat` needs the time of the whole group, so `duel` alone fails it; the check of a captured gun at the end of `warship` needs `propulsion`, and the find in the saved game of `stealth` needs `derelict`.

## Builds

`test.sh` builds only when something the player is made of has changed; tests and documents do not count. It uses the development folder and
makes no zip. Only `release-check.sh` makes the release build and the package. A build cannot replace a game that is still running: the script says so and stops.

## When something fails

Each failed check writes, besides `FAIL`:

- `DIAG` lines: time, ship, speed, docking and boarding state, last message, tracked contract, the ships nearby and what they know;
- `fail-<n>.json`, the saved game at that moment, and `fail-<n>.png`, a picture.

They are in `Logs/fast-<mode>/` or `Logs/real-<mode>/`, with the first part in the name when only parts were played. Every check also
shows how much time passed since the one before, so slow stretches can be found.

**Time limits.** `play.ps1` has a limit for each mode, as a guard against runs that hang. It does not measure speed, so it leaves room for a hot laptop. The game ends itself shortly before, with the failure
"Finishes within its time" and the same diagnosis. `-TimeoutMinutes` changes it.

## Release

`release-check.sh` tests the rules, builds, zips, unpacks, and plays the unpacked files:

1. `bench` and `sound` at normal speed, before the laptop is hot;
2. every part of every playtest in simulated time;
3. at normal speed, one after the other: `play` (flight, docking, collision), `worlds:map,trade` (a contract from Sol to another star, with a landing on Mars), `evil:station,menus,companion,cruise`, `evil:derelict,facility`, `combat:bounty,duel`, `warship:propulsion,weapons`,
   `stealth:retrieval` (one whole mission).

Leave the computer alone meanwhile, on mains power. After about two minutes of load this laptop lowers its processor clock from 150 % to
between 35 and 80 % of the nominal one, up and down. A simulated run then takes up to four times as long, and frame times vary by more than the
checks allow. The script therefore waits five minutes before the frame times, and again before the sound (`COOL=0` does not).

A frame time check that fails is measured again after a pause, **together with the last published build**: M007 failed three times that
way, and was as fast as M006 when both were measured from a cool start.

`SKIP=test,build` repeats only the playing. `REAL="sound"` or `FAST="stealth"` choose others.

**A change after the check means a new build and a new check.** Do not publish files other than those that were played, and do not
write down a result that no log shows. A check may be changed when the game was meant to change, never to make a run pass.

## Limits

- Simulated time says nothing about frame rate, sound, stutter or how a fight feels.
- Its step is that of 30 frames a second. Faults that appear only at 144 or at 15 frames a second need real time.
- Scripts play well or badly, but not like people. **No automated run replaces a person playing.**
