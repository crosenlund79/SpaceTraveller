# Humanity Scattered

> AI gave us the stars. Then it took our world.

A single-player space sandbox set in the real stellar neighbourhood, made in Unity 2022.3.5f1 (URP). Working title;
the repository is called SpaceTraveller. The full vision is in [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md).

**Current state: M001, First Light.** The first visual and technical prototype: one small voxel ship you can live in,
walk through and fly, Barnard's Star with its four planets, an asteroid belt and the mining outpost Kessler 7.
There is no economy, combat, mission or AI companion yet.

- Download: [releases](https://github.com/crosenlund79/SpaceTraveller/releases)
- What was built, how, test results and limits: [docs/M001_FIRST_LIGHT.md](docs/M001_FIRST_LIGHT.md)

## Working on it

Open the project in Unity **2022.3.5f1** and play `Assets/HumanityScattered/Scenes/Main.unity`. Everything of the game
is in `Assets/HumanityScattered`. Command line (Windows), one at a time:

```powershell
powershell -ExecutionPolicy Bypass -File Tools/unity.ps1 check                      # compile
powershell -ExecutionPolicy Bypass -File Tools/unity.ps1 test                       # EditMode tests
powershell -ExecutionPolicy Bypass -File Tools/unity.ps1 build -Output <folder>     # Windows player
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 play  -Build <folder>       # end-to-end playtest of that player
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 tour  -Build <folder>       # 35 screenshots
powershell -ExecutionPolicy Bypass -File Tools/play.ps1 bench -Build <folder>       # frame times
```

`Tools/unity.ps1 setup` regenerates the data assets, pipelines and scene from `Editor/ProjectData.cs`; it also runs
before every build. **Edit values there, not in the generated assets**, or the next build overwrites them.
`Tools/make_textures.py` and `Tools/make_audio.py` regenerate the textures and sounds.
