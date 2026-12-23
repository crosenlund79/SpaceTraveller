# M001: First Light

What the first prototype contains, the decisions behind it, how it was checked, and what it cannot do yet. Scope and
acceptance criteria are in section 11 of [GAME_DESIGN.md](GAME_DESIGN.md).

## What is in the build

You wake in the cabin of the *Wayfarer*, a 16 m contractor ship drifting 1.7 km from the mining outpost Kessler 7.
Walk to the cockpit, take the seat, fly. Dock at the outpost and walk out through the hatch, or cruise to the planets.

- **Barnard's Star**: the star, planets d, b, c and e in their real order, a fictional belt, Kessler 7.
- **The ship**: cockpit, cabin with berth and galley, cargo hold, engineering, docking hatch. One voxel model holds
  hull and rooms, so inside and outside always agree.
- **Hardware**: six mounts (dorsal weapon, engine bay, two boosters, utility, reactor bay) with modules plugged in.
  The bench (F2) detaches, attaches, swaps, rotates and fires. Removing boosters or the engine changes the handling.
- **Outpost**: landing pad, guided approach, docking computer, extending gangway. The station's inner door is sealed.
- **Reserved for later**: an empty "companion core" socket and display in the cockpit. It does nothing on purpose.

## Controls

| Flying | | Aboard and system | |
| --- | --- | --- | --- |
| Mouse | Steer (pitch, yaw) | W A S D, mouse | Walk, look |
| W / S | Throttle up / down, below zero reverses | F | Use, sit down, stand up |
| A / D, Space / C | Slide sideways, up / down | M | System map |
| Q / E | Roll | F1 | Controls |
| Left Shift | Boost | F2 | Hardware bench |
| X | Brake to a stop | F3 | Performance overlay |
| J | Cruise drive on / off | F4 | Flight tuning |
| Left / right mouse | Fire turret / look around | F12 | Screenshot |
| T / G | Next target / dock or depart | Esc | Pause and settings |
| L / V / wheel | Headlights / camera view / camera distance | | |

Bindings are a prototype and not remappable. No gamepad support.

## Decisions

**Voxels are a modelling method, not a runtime simulation.** A model is a list of solid operations (`VoxelRecipe`),
sampled into a grid (5 cm for the hull, 2 cm for small parts, 5 to 20 cm for the station) and meshed by Burst jobs with
selective smoothing: slopes are smoothed, machined edges stay hard. Faces are merged, lamps and corner shading are
baked per vertex, and lower detail levels are the same recipe sampled more coarsely. Models are built at load time, so
no meshes are stored in the repository. The hull's grid stays in memory: walking collides with the voxels themselves,
and later local damage can use the same grid.

**Real data and game data are separate.** `CelestialBodyDefinition.astronomy` holds published values, the game's radius
and the system's `kmPerAU` (60,000) are separate fields. Order and orbit proportions are real; distances are compressed
about 2,500 times, and bodies are drawn larger relative to their orbits than in reality. Planets do not move.

| | Orbit (AU) | Period (days) | Min. mass (Earth) | Orbit in game (km) | Radius in game (km) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Barnard d | 0.0188 | 2.34 | 0.26 | 1,128 | 99 |
| Barnard b | 0.0229 | 3.15 | 0.30 | 1,374 | 108 |
| Barnard c | 0.0274 | 4.12 | 0.34 | 1,644 | 110 |
| Barnard e | 0.0381 | 6.74 | 0.19 | 2,286 | 90 |
| Belt and Kessler 7 (fictional) | | | | 3,120 | |

**Precision.** World positions are doubles measured from the star; the scene shifts back to the origin whenever the
ship is 1,000 m away from it. Distant bodies are drawn on a compressed depth scale that keeps their exact apparent size.

**Flight is a pure function** (`FlightModel.Step`) of state, input, tuning and the installed hardware, so it is tested
without a scene and gives the same feel at any frame rate. Assistance cancels drift. Mass and hardware scale the
result; a heavier hull needs a new `ShipDefinition` and `FlightTuning`, not new code. Starter values: 140 m/s, 320 with
boost, 38 m/s² forward, turn rates 62 / 48 / 115 degrees per second.

**Cruise drive (an addition to the design).** Even compressed, planets are thousands of kilometres apart. J charges a
drive for three seconds and goes up to 40 km/s, slowing by itself near anything. It is ordinary travel inside one
system, not the folded-space jump, which is still out of scope.

**Mounts carry the rules, modules carry the parts.** `HardwareMount` accepts a module by type and size, a module is
assembled from components at named points, and mass, power and thrust are summed from what is installed. The same
types are meant for NPC ships and stations later.

**One explicit update order** in `Game.Update` (input, docking, ship, station, walker, camera, effects, displays), which
rules out one-frame lag between ship, camera and rooms.

**Look.** Hard light from a warm red dwarf, very little fill, practical lamps, worn paint, muted white and orange
against black. Bloom, tone mapping and vignette only.

## Checks

All on the development laptop (i7-8565U, **NVIDIA Quadro P520 with 2 GB**), with the Windows player at 1600x900.

- **Tests:** 25 of 25 EditMode tests pass: voxel meshing, every room and the hatch passable on foot, mounts, flight
  behaviour, orbital order and Kepler's third law, precision far from the star, asteroid placement.
- **End-to-end playtest:** 35 of 35 checks pass. A script plays through the normal controls: walks the ship, sits down,
  flies, boosts, brakes, strafes, rolls, changes view, fires, detaches and swaps the turret, flies the approach,
  docks, opens the hatch, walks the gangway, departs, cruises to Barnard e and back.
- **Precision:** after that journey the outpost moves less than 6 mm between frames, seen from 2.5 km.
- **Tour:** 35 screenshots, no errors.

The playtest first failed, and found real faults: the cargo bulge covered half of the docking hatch (fixed, now also a
test). Two failures were faults in the checks themselves, which now measure strafe and roll separately and follow the
turret through its whole sweep.

### Performance

Average frames per second, laptop on mains power, V-Sync off. This GPU is far below a gaming PC: read these as a floor,
not a target. Graphics cards under 3 GB start on Medium, others on High.

| View | Low | Medium | High |
| --- | ---: | ---: | ---: |
| Cabin | 163 | 103 | 89 |
| Cockpit, outpost ahead | 167 | 118 | 109 |
| Outside, at the outpost | 154 | 112 | 58 |
| Outside, in the belt | 138 | 93 | 66 |
| Docked, cockpit | 112 | 60 | 38 |
| Docked, outside | 121 | 64 | 32 |
| Docked, cabin with the hatch open | 95 | 57 | 43 |

- On battery, Medium gave 55 to 67 in the first four views.
- The pad is the heaviest place: High draws up to 7.9 million triangles there, mostly the finest detail level of the
  pad and hull in several shadow passes.
- Loading takes 7 to 10 seconds, and 25 to 29 when the laptop is hot: the processor then falls to about a quarter of
  its normal speed. All models are generated during loading.

## Known limits

- **No person has played it.** Flight feel, docking comfort, sound balance and motion comfort are judged only from
  numbers, code and screenshots. Nobody has listened to the sound mix.
- Tested on one computer and one GPU.
- Planets are scenery: the ship is stopped above the surface, and they do not orbit or turn.
- Rocks and the station cannot be damaged. The mining beam marks rock but collects nothing.
- Position, installed parts and cabin state are not saved. Settings and flight tuning are.
- Hull faces turned away from the star are very dark. Sunlight through the canopy leaves stepped shadows on its bars,
  and the edge of the dashboard looks wavy up close.
- From the starting point the outpost is small and partly lost among the rocks; its marker shows the way.
- No gamepad, no key remapping, English only.

## Recommendations for M002

1. **Play this first**, and settle flight speeds, assistance and the camera with F4 before building on them.
2. Give flying a reason: one small complete loop, such as mining ore with the beam and selling it at Kessler 7. It
   uses everything that exists and needs saving, cargo and a first bit of interface.
3. Save games, before there is more state to save.
4. Store finished models on disk after the first start, to remove most of the loading time.
5. Fewer shadow triangles on the pad (lower detail for shadow casting) before the station grows.
6. Only then the first other ship, built from the same mounts and modules, to prove they are not player-only.
