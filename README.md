# Humanity Scattered

> AI gave us the stars. Then it took our world.

A single-player space sandbox set in the real stellar neighbourhood, made in Unity 6000.7.0f1 (URP). Working title;
the repository is called SpaceTraveller. The full vision is in [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md).

**Current state: M009, The Scattered Worlds.** Eleven real star systems joined by folded space, 18 ports you can walk into, five voxel
ships you can live in and fly, and markets that depend on each other. You can earn money by trading, mining asteroids, hauling freight, salvaging
wrecks and fighting for pay, and spend it on equipment and better ships. Freighters, diggers, wardens and raiders live in the same space,
and large warships can be scanned, taken apart gun by gun and salvaged, or approached unseen, boarded and robbed. The ship's companion comments on all of it, and
some places that are on no chart hold equipment nobody can explain.

- Download: [releases](https://github.com/crosenlund79/SpaceTraveller/releases)
- What was built, how, test results and limits: [M009](docs/M009_THE_SCATTERED_WORLDS.md), [M008](docs/M008_THE_NECESSARY_EVIL.md), [M007](docs/M007_SILENT_RUNNING.md), [M006](docs/M006_GUNS_FOR_HIRE.md), [M005](docs/M005_HOSTILE_TERRITORY.md), [M004](docs/M004_THE_INDEPENDENT_CONTRACTOR.md), [M003](docs/M003_ECHOES_OF_THE_FRONTIER.md), [M002](docs/M002_PORTS_OF_CALL.md), [M001](docs/M001_FIRST_LIGHT.md)
- What is measured and what is invented about the stars: [docs/ASTRONOMY.md](docs/ASTRONOMY.md)

## Working on it

Open the project in Unity **6000.7.0f1** and play `Assets/HumanityScattered/Scenes/Main.unity`. Everything of the game
is in `Assets/HumanityScattered`.

**Testing: start with [docs/TESTING.md](docs/TESTING.md).** In Git Bash, `bash Tools/test.sh unit` checks the rules, `bash Tools/test.sh fast` plays
everything in simulated time, and `bash Tools/release-check.sh M009` does all a release needs.

The single steps behind that (Windows), one at a time:

```powershell
powershell -ExecutionPolicy Bypass -File Tools/unity.ps1 check                      # compile
powershell -ExecutionPolicy Bypass -File Tools/unity.ps1 test                       # EditMode tests
powershell -ExecutionPolicy Bypass -File Tools/unity.ps1 build -Output <folder>     # Windows player
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 play  -Build <folder>       # M001 playtest: ship, flight, docking
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 ports -Build <folder>       # M002 playtest: the whole trading loop
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 work  -Build <folder>       # M004 playtest: mining, salvage, freight, equipment, ships
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 combat -Build <folder>      # M005 playtest: traffic, fights, security contracts, defeat
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 warship -Build <folder>     # M006 playtest: scans, blind sides, system damage, warship contracts
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 stealth -Build <folder>     # M007 playtest: signature, detection, boarding, infiltration contracts
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 evil  -Build <folder>       # M008 playtest: station wheel, menus, companion, cruise, discoveries, anomalies
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 worlds -Build <folder>      # M009 playtest: star map, all eleven systems and their ports, a contract between two stars
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 views -Build <folder>       # screenshots of ports, windows and light
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 tour  -Build <folder>       # 35 screenshots
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 sound -Build <folder>       # M003: checks sound and records the mix
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 bench -Build <folder>       # frame times
```

`Tools/unity.ps1 setup` regenerates the data assets, pipelines and scene from `Editor/ProjectData.cs`, `Editor/WorldData.cs`, `Editor/NeighbourData.cs`, `Editor/WorkData.cs` , `Editor/CombatData.cs`, `Editor/WarshipData.cs`, `Editor/StealthData.cs` and `Editor/DiscoveryData.cs`; it also runs
before every build. **Edit values there, not in the generated assets**, or the next build overwrites them.
`Tools/make_textures.py` and `Tools/make_audio.py` regenerate the textures and the synthesised sounds.

**Sound:** `Tools/audio/sounds.txt` lists every sound with its loudness, range and prompt; run `setup` after changing it.
The generated clips are not in Git for licence reasons, so a fresh clone plays simpler synthesised ones. See
[ASSETS.md](docs/ASSETS.md) and `Tools/audio.py`.
