# Humanity Scattered

> AI gave us the stars. Then it took our world.

A single-player space sandbox set in the real stellar neighbourhood, made in Unity 2022.3.5f1 (URP). Working title;
the repository is called SpaceTraveller. The full vision is in [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md).

**Current state: M002, Ports of Call.** The first trading loop: two voxel ships you can live in and fly, four ports you
can walk into, markets with moving prices, and two real stars, Barnard's Star and Gliese 687, joined by folded space.
There is no combat, mining or mission work yet.

- Download: [releases](https://github.com/crosenlund79/SpaceTraveller/releases)
- What was built, how, test results and limits: [M002](docs/M002_PORTS_OF_CALL.md), [M001](docs/M001_FIRST_LIGHT.md)
- What is measured and what is invented about the stars: [docs/ASTRONOMY.md](docs/ASTRONOMY.md)

## Working on it

Open the project in Unity **2022.3.5f1** and play `Assets/HumanityScattered/Scenes/Main.unity`. Everything of the game
is in `Assets/HumanityScattered`. Command line (Windows), one at a time:

```powershell
powershell -ExecutionPolicy Bypass -File Tools/unity.ps1 check                      # compile
powershell -ExecutionPolicy Bypass -File Tools/unity.ps1 test                       # EditMode tests
powershell -ExecutionPolicy Bypass -File Tools/unity.ps1 build -Output <folder>     # Windows player
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 play  -Build <folder>       # M001 playtest: ship, flight, docking
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 ports -Build <folder>       # M002 playtest: the whole trading loop
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 views -Build <folder>       # screenshots of ports, windows and light
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 tour  -Build <folder>       # 35 screenshots
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 bench -Build <folder>       # frame times
```

`Tools/unity.ps1 setup` regenerates the data assets, pipelines and scene from `Editor/ProjectData.cs` and `Editor/WorldData.cs`; it also runs
before every build. **Edit values there, not in the generated assets**, or the next build overwrites them.
`Tools/make_textures.py` and `Tools/make_audio.py` regenerate the textures and sounds.
