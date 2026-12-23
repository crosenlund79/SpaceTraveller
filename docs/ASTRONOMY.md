# Astronomy: what is known, what is invented

The game uses real stars and real planets, and invents everything nobody has measured. This page keeps the two apart.
The same split exists in the data: `CelestialBodyDefinition.astronomy` holds published values with their errors and
source; `unknown` says what has not been measured; `assumption` says what the game assumes; appearance, game radius and
settlements are separate fields. The Administration counters in the game show the same distinction to the player.

All values were read on 2026-12-23 from the [NASA Exoplanet Archive](https://exoplanetarchive.ipac.caltech.edu/)
(system overview pages and the `pscomppars`, `ps` and `stellarhosts` tables). The archive collects published papers and
can change; the paper named with a value is the one it came from.

## Barnard's Star (implemented)

Source page: <https://exoplanetarchive.ipac.caltech.edu/overview/Barnards%20star>

| Star | Value | From |
| --- | --- | --- |
| Distance | 1.82655 pc (5.96 light-years) | archive |
| Type, temperature | M3.5-4 V, 3195 K | González Hernández et al. 2024 |
| Mass, radius | 0.162 and 0.185 of the Sun | González Hernández et al. 2024 |

| Planet | Orbit (AU) | Period (days) | Minimum mass (Earth) | Radius |
| --- | ---: | ---: | ---: | --- |
| d | 0.0188 ± 0.0003 | 2.3402 ± 0.0003 | 0.263 ± 0.024 | not measured |
| b | 0.0229 ± 0.0003 | 3.1542 ± 0.0004 | 0.299 ± 0.026 | not measured |
| c | 0.0274 ± 0.0004 | 4.1244 ± 0.0006 | 0.335 ± 0.030 | not measured |
| e | 0.0381 ± 0.0005 | 6.7392 ± 0.0030 | 0.193 ± 0.033 | not measured |

Planets: Basant et al. 2025, by radial velocity. None is seen to pass in front of its star, so only a minimum mass is
known.

**Not known:** radius, density, surface, atmosphere, rotation, of any of the four.

**Assumed by the game:** all four are rocky and always turn the same side to the star. That is expected so close to a
star, but nobody has observed it. The archive lists an equilibrium temperature of 483 K (210 °C) for d; that is a
calculation, not a measurement, and it is where the "210 degrees at the pad" comes from.

**Invented:** the look of every planet, the lava, smoke and thin sulphurous haze on d, the asteroid belt, Kessler 7,
Emberline Depot and Anvil Landing. An atmosphere on Barnard d is a visual choice, not a claim: a planet this small and
this hot may well have none.

## Gliese 687 (implemented)

Source page: <https://exoplanetarchive.ipac.caltech.edu/overview/GJ-687>

| Star | Value | From |
| --- | --- | --- |
| Distance | 4.54939 pc (14.84 light-years) | archive |
| Type, temperature | M3.0 V, 3413 K | Turnbull 2015, Burt et al. 2014 |
| Mass, radius | 0.413 and 0.4183 of the Sun | Burt et al. 2014 |

| Planet | Orbit (AU) | Period (days) | Minimum mass (Earth) | Eccentricity |
| --- | ---: | ---: | ---: | ---: |
| b | 0.163 ± 0.003 | 38.142 ± 0.007 | 17.2 ± 1.0 | 0.17 |
| c | 1.165 ± 0.023 | 727.562 ± 12.198 | 16.0 ± 4.1 | 0.40 ± 0.22 |

Planets: Feng et al. 2020; b was first reported by Burt et al. 2014.

**Not known:** radius, composition, clouds, moons, rotation. The orbit of c is uncertain.

**Assumed by the game:** both are giants like Neptune, without a surface to land on. Their minimum mass suggests it; it
is not proven. The game draws circular orbits.

**Invented:** cloud colours and bands, the length of a day, and Farlight. That Farlight cannot charge its own cells is
fiction with a real core: at 1.165 AU from this star, starlight is roughly 1.6 % of what reaches Earth. A large enough
solar farm would still work. The game says nobody built one.

The two stars are 13.3 light-years apart, calculated from their catalogue positions and distances.

## The rest of the map (not implemented)

The star map shows eleven systems: Sol and the ten of the design document. Nine of them can be read about, not visited.
Their catalogue entries carry the archive page they came from:
[Alpha Centauri](https://exoplanetarchive.ipac.caltech.edu/overview/alpha%20centauri),
[Lalande 21185](https://exoplanetarchive.ipac.caltech.edu/overview/GJ-411),
[Gliese 887](https://exoplanetarchive.ipac.caltech.edu/overview/GJ%20887),
[Gliese 1061](https://exoplanetarchive.ipac.caltech.edu/overview/GJ-1061),
[YZ Ceti](https://exoplanetarchive.ipac.caltech.edu/overview/YZ+Cet),
[Teegarden's Star](https://exoplanetarchive.ipac.caltech.edu/overview/Teegarden%20d),
[Wolf 1061](https://exoplanetarchive.ipac.caltech.edu/overview/Wolf-1061),
[Gliese 876](https://exoplanetarchive.ipac.caltech.edu/overview/GJ876).

**One value to check:** the archive's table lists Lalande 21185 at 5.68 pc (18.5 light-years), which contradicts its
known place among the nearest stars. The game uses the 8.31 light-years of the design document. An attempt to confirm
the distance with SIMBAD failed, so this number has not been verified against a second catalogue.

## Scale in the game

Order and proportions of the orbits are real. Distances are compressed (60,000 km per AU at Barnard's Star, 6,000 at
Gliese 687, whose orbits are far wider), and bodies are drawn larger relative to their orbits than they are. Planets
stay where they are; stations orbit them. The stars in the sky are generated, not a catalogue.

## Environment profiles

Five reusable profiles (`EnvironmentProfile`) describe ground, sky, weather and sound for a kind of place. They are art
directions, not predictions, and only two are used by a port that can be visited.

| Profile | Used by | Air | What it claims about real planets |
| --- | --- | --- | --- |
| Hot, volcanic | Anvil Landing, Barnard d | thin haze | nothing: lava and haze are fiction |
| Orbital | Kessler 7, Emberline, Farlight | none | no sunrise colours, because there is no air |
| Frozen | environment lab | thin | nothing |
| Barren | environment lab | none: black sky by day | nothing |
| Temperate | environment lab | yes | nothing, and deliberately tied to no exoplanet: none is known to be habitable |

A locked world keeps its light for ever: the star stands 14 degrees above the horizon at Anvil Landing at any hour. A
turning world gets sunrise, day, sunset and night from the same code (`StarSystemDefinition.BodyTurn`). No turning
rocky world is implemented yet, so this is shown in the environment lab (F5) and covered by a test.
