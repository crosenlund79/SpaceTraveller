# M003: Echoes of the Frontier

Sound, atmosphere and the machinery behind them. No new gameplay. This page says what is in the build, how it is made,
how to change it, how it was checked and what it cannot do yet.

## What you hear

**The ships.** Each ship has its own engine, thrusters, reactor, clamps and creaks, and shares none of them with the
other. The *Wayfarer* is small and quick: its engine answers the throttle in a third of a second. The *Drayhorse* is
heavy: twin low engines that need about a second, deep blasts instead of short puffs, a hull that groans.

| What the ship does | What you hear |
| --- | --- |
| Rests, holds speed, accelerates | Three engine layers that cross-fade; pitch follows power |
| Boosts | Ignition, burn, and a chime when the booster is empty |
| Turns, slides | Thruster bursts when a movement starts or stops, a hiss while it is pushed |
| Brakes | Forward rockets, as loud as the braking is hard |
| Goes fast | The hull shakes; metal creaks after hard manoeuvres |
| Cruises | Charging that ends as the drive engages, a drone that rises with speed, the drop out |
| Is about to hit something | A collision alarm, by time to impact, so slow work among rocks stays quiet |

Aboard, the reactor, two air vents and the cockpit electronics stand where the model shows them. Doors in between muffle
them. Steps sound like the floor: grating, plate or rubber.

**Docking and landing.** Clamps (a click for the small ship, a boom for the freighter), the gangway running out, pressure
equalising, then the hatch can open. On a planet, air rushes past the hull on the way down and the engines fight the
fall. Departure runs the other way.

**Folded space.** Calculation, a build-up that grows for up to half a minute, a charge that is cut off by a short silence, the implosion, a slow
tunnel with rare strange tones, a crack, and a hull that settles.

**The ports.**

| Port | Continuous | Machines nearby | Now and then |
| --- | --- | --- | --- |
| Kessler 7 | Deep rumble through the floor | Ore conveyor | Rock drill behind walls, dropped iron |
| Anvil Landing | Furnace roar behind thick shielding, almost no echo | Coolant pump | Forge press, hot metal cracking |
| Emberline | Clean transformer hum, bright echo | Charging cells | Capacitor bank discharging, breakers |
| Farlight | Nearly nothing | Old heater fan | Cold hull, a failing lamp |

Each is faintly audible through the closed hatch, clearly through the open one, and fully past the inner door.

## Settings

Esc: master, effects, ambience, voices, music. Signals of the interface follow the effects slider.

## How it works

**One list.** [`Tools/audio/sounds.txt`](../Tools/audio/sounds.txt) has one line per sound: loudness, range, variation,
shortest repeat, mixer group, stand-in and the prompt it was made from. The project setup turns it into the asset
`Data/Sound/SoundBank`. Code says `Play("warn.caution")`; a test reads the code and fails if a name does not exist.

**Three data types.** `ShipSoundDefinition` (layers, pitch range, how fast the engine follows, echo of each room),
`SoundscapeDefinition` (bed, machine, events with their intervals, echo) and the music cues in the bank. A new ship or
port needs data and no code. They are written by `Editor/SoundData.cs`.

**One player.** `AudioDirector` owns all sources: 20 voices for single sounds, and loops that run only while they can be
heard. It never plays the same variation twice in a row, holds back repeats, limits one sound to four voices and fades
instead of cutting. `ShipAudio` reads the flight state, never the keys. `PlaceAudio` does ports and weather.

**Rooms and doors.** Ship, hatch, tunnel, hall door and hall form one chain. `Acoustics` counts the closed doors between
listener and sound; each costs loudness and treble, and a half open door half of that. Echo comes from two reverbs in the
mixer, which glide to the values of the room you are in.

**Outside view.** There is no sound in a vacuum. The outside view plays what the hull would carry, with the treble cut;
in an atmosphere the filter opens.

**Mixer.** `Data/Sound/Mixer.mixer`: Effects (Hull, Inside, Outside), Interface, Ambience (Rooms, World), Voice, Music,
and a gentle compressor on the sum.

### Prepared, but silent

- **Companion voice.** Every line the companion writes has an id (`fold_solved`, `course_set`). Add a sound named
  `voice.fold_solved` to the list and it is spoken; the rest steps back meanwhile, important lines interrupt, and lines
  that are no longer relevant are dropped. **No voice was generated.**
- **Music.** Cues exist for title, space, cruise, port and fold, with cross-fades. Only the drone of M001 is used; ports
  and folds have deliberate silence. **No music was generated.**

## The sounds and their licence

84 sounds were made with the ElevenLabs sound effects API (`eleven_text_to_sound_v3`) in 141 takes for **9,081 of the
10,000 credits** allowed; every take is in [`Tools/audio/credits.csv`](../Tools/audio/credits.csv). `Tools/audio.py` generates,
cuts, levels and closes the loops. It asks for a price first and stops at the budget.

**The generated files are not in this repository.** The ElevenLabs terms allow them as part of a game, also a
commercial one, but not as separate audio files, and this repository is public. The builds contain them. The originals
are kept on the development machine in `C:\FrogBox\Assets\SpaceTraveller\audio`. **Back that folder up:** Git does not.
Without them the project still builds, and plays the synthesised sounds of M001 and M002 instead.

## Steam Audio

Tried in this project, measured, and **left out for now**. Version 4.8.1 with binaural (HRTF) placement of every sound
in space, compared with Unity's own panning on the development laptop:

| | Without | With |
| --- | ---: | ---: |
| Frame time, cockpit at full power | 14.7 ms | 14.7 ms |
| Frame time, inside Kessler 7 | 56.5 ms | 56.0 ms |
| Processor load of the whole game, inside Kessler 7 | 44 % of a core | 54 % of a core |
| Size of the build | 80 MB | 133 MB |

It works with this Unity version and costs no frames. The reasons to wait:

- Its gain is direction on headphones. Whether it sounds better here needs a person with headphones, not a measurement.
- Its other half, walls that block and reflect, wants fixed scene geometry. Our rooms are voxel models inside a ship that
  moves, in a world whose origin moves too. The chain of doors above gives the blocking for almost nothing.
- It adds two thirds to the download.

If you want it after listening, the right form is a "headphones" switch in the settings. Everything passes through
`AudioDirector.Configure`, so it is a small change there, plus the plugin (Apache 2.0).

## Checks

**Nobody has listened to it.** The developer agent cannot hear. Instead, the game records its own final mix
(`Tools/play.ps1 sound`) in every situation, and `Tools/audio.py mix` measures loudness and timbre and draws
spectrograms. All on the development laptop (i7-8565U, **NVIDIA Quadro P520 with 2 GB**).

- **Tests:** 68 of 68 pass, 13 of them new: the list, bank and mixer agree, every sound named in code exists, the ships
  share no engine sound, doors muffle, the engine follows the ship, warnings need real danger.
- **Sound run:** all checks pass for both ships, four ports, landing, fold, sliders and the voice channel. No sample
  reached full scale; at most 17 sounds played at once.
- **Older playtests:** the flight playtest of M001 passes. The trading playtest of M002 passes all
  34 checks on the unzipped release files.

Loudness of the mix in the cockpit (K-weighted, dB) and where its energy lies:

| | At rest | Accelerating, peak | Holding speed | Boost, peak | Energy below 150 Hz at boost |
| --- | ---: | ---: | ---: | ---: | ---: |
| Wayfarer | -29 | -22 | -27 | -17 | 14 % |
| Drayhorse | -28 | -18 | -24 | -15 | 83 % |

Halls: Anvil -28, Kessler 7 -29, Emberline -30 (the brightest), Farlight -38.

The recordings found faults that no other check showed: hot wind playing in deep space, full thrust no louder than idle,
the small ship sounding deeper than the freighter, thrusters that fired once and then never again, and a false terrain
warning during guided landings, which M002 already showed as text. All are fixed.

### Performance

Same view, same build, sound switched on and off in turn, Medium unless noted:

| View | With sound | Without |
| --- | ---: | ---: |
| Cockpit at full power (High) | 14.2 ms | 14.7 ms |
| Inside Kessler 7 (High) | 55.9 ms | 56.0 ms |
| Inside Anvil | 28.0 ms | 28.0 ms |

Sound costs no measurable frame time. Its code takes 0.14 to 0.24 ms per frame, and mixing up to about a tenth of one core on
other threads. The clips add 9 MB to the project.

**The frame rates themselves cannot be compared with the M002 table.** During these measurements the laptop ran on battery
and its graphics chip was throttled to about half speed. A direct comparison with the M002 build was tried and gave no
result. Nothing in drawing was changed.

## Known limits

- **Nobody has listened to it.** Balance, taste, and whether something becomes annoying after an hour can only be judged
  by ear. All of it can be changed in `sounds.txt` without code.
- Loops are 4 to 18 seconds long. A trained ear may notice the repeat in quiet places.
- A few creaks and hisses are recorded with some noise around them.
- Traders and clerks are still silent, and the companion writes instead of speaking.
- Sounds are placed left, right and by distance, not above or behind (see Steam Audio).
- Tested on one computer. On battery, the first start of a version took about a minute.

## Recommendations for M004

1. **Play this with headphones and with speakers**, both ships and all four ports, and note what is too loud, dull or tiresome.
2. Decide on the companion's character and voice; the channel is ready.
3. Then open one closed counter as a small complete loop, as proposed after M002. Mining fits best.
