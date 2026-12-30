# Astronomy: what is known, what is invented

The game uses real stars and real planets, and invents everything nobody has measured. This page keeps the two apart.
The same split exists in the data: `CelestialBodyDefinition.astronomy` holds published values with their errors and
source; `unknown` says what has not been measured; `assumption` says what the game assumes; appearance, game radius and
settlements are separate fields. The Administration counters in the game show the same distinction to the player.

The values of the first two systems were read on 2026-12-23 from the [NASA Exoplanet Archive](https://exoplanetarchive.ipac.caltech.edu/)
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

# The nine systems of M009

Read on 2026-12-30 from the archive's tables `pscomppars` and `ps` (default parameter sets), and from NASA's planetary fact sheets for the
Solar System. The position (right ascension, declination) and distance of each star are in its data file; the distances between the systems
follow from them.

**The same for all nine:** none of these planets is seen to pass in front of its star. Their masses are minimum masses (Gliese 876 excepted), and nobody
has measured a radius, a surface, an atmosphere, a rotation or a moon. Every radius used in the game is an estimate from the mass. Every colour, sea, cloud, ice cap, lava
field, ring outside the Solar System, asteroid belt outside the Solar System, port and person is invented. The game draws circular orbits.

## Sol

Source: [NASA planetary fact sheets](https://nssdc.gsfc.nasa.gov/planetary/factsheet/). Real: masses, radii, orbits, periods, the order of the
planets, axial tilt and rings of Saturn, the length of a day on Mars (24.7 hours), its air (6.4 millibars, 95 % carbon dioxide) and its mean temperature (214 K).
The asteroid belt lies where the real one does, and Ceres (2.77 AU) is really in it.

**Shown differently:** orbits are drawn with the square root of their distance, or Mercury and Neptune would not fit in one place that can be
flown. The Moon stands far closer to Earth, compared with its size, than it does. Of all other moons the game shows none.

**Invented:** the state of Earth, the cordon, Ceres Breakers, Meridian Cordon and Hellas Depot. Earth cannot be landed on: there is no surface behind the picture, and the story does not want one.

## Alpha Centauri (Proxima Centauri)

[Archive](https://exoplanetarchive.ipac.caltech.edu/overview/Proxima%20Cen). Star: M5.5 V, 2900 K, 0.1221 and 0.141 of the Sun, 1.30119 pc (4.24 light-years).

| Planet | Orbit (AU) | Period (days) | Minimum mass (Earth) | From |
| --- | ---: | ---: | ---: | --- |
| d | 0.02881 ± 0.00017 | 5.12338 ± 0.00035 | 0.26 ± 0.04 | Suárez Mascareño et al. 2025 |
| b | 0.04848 ± 0.00029 | 11.18465 ± 0.00053 | 1.06 ± 0.06 | Suárez Mascareño et al. 2025 |

The ports stand at Proxima. The pair Alpha Centauri A (G2 V, 5748 K) and B (K1 V, 5154 K) is about 13,000 AU away, too far to fly to in
the game, and is drawn where it is: as two very bright stars. A planet has been suggested at A. It is not confirmed and not in the game. Light received at Proxima b is about two
thirds of Earth's; whether it kept any air under the star's flares is an open question.

## Lalande 21185

[Archive](https://exoplanetarchive.ipac.caltech.edu/overview/GJ-411). Star: M1.5 V, 3719 K, 0.3899 and 0.3685 of the Sun.

| Planet | Orbit (AU) | Period (days) | Minimum mass (Earth) | From |
| --- | ---: | ---: | ---: | --- |
| b | 0.07879 ± 0.00056 | 12.9394 ± 0.0014 | 2.69 ± 0.19 | Hurt et al. 2022, first Díaz et al. 2019 |
| c | 2.94 ± 0.14 | 2946 ± 210 | 13.6 ± 2.4 | Hurt et al. 2022, first Rosenthal et al. 2021 |

**The distance, settled:** the archive's table lists 5.68 pc (18.5 light-years), and in the same row a parallax of 392.4 milliarcseconds, which means 2.55 pc.
Gaia DR3 gives 392.753 ± 0.032 milliarcseconds, so **8.3044 ± 0.0007 light-years**. The value the game used before was right. A candidate with 215.7 days is not confirmed and not in the game. Orbits are drawn with the square root of their distance here as well.

## Gliese 887

[Archive](https://exoplanetarchive.ipac.caltech.edu/overview/GJ%20887). Star: M1 V, 3688 K, 0.495 and 0.468 of the Sun, 3.28679 pc (10.72 light-years).

| Planet | Orbit (AU) | Period (days) | Minimum mass (Earth) | From |
| --- | ---: | ---: | ---: | --- |
| e | 0.0417 ± 0.0014 | 4.4249 ± 0.0001 | 1.46 ± 0.19 | Hartogh et al. 2026 |
| b | 0.0683 ± 0.0022 | 9.2619 ± 0.0005 | 3.9 ± 0.5 | Hartogh et al. 2026, first Jeffers et al. 2020 |
| c | 0.121 ± 0.004 | 21.784 ± 0.004 | 6.5 ± 1.0 | the same |
| d | 0.212 ± 0.007 | 50.77 ± 0.05 | 6.1 ± 1.4 | Hartogh et al. 2026 |

At six Earth masses nobody knows whether c and d are rock or deep atmosphere, so both ports are in orbit.

## Gliese 1061

[Archive](https://exoplanetarchive.ipac.caltech.edu/overview/GJ-1061). Star: M5.5 V, 2953 K, 0.12 and 0.156 of the Sun, 3.67278 pc (11.98 light-years).

| Planet | Orbit (AU) | Period (days) | Minimum mass (Earth) | From |
| --- | ---: | ---: | ---: | --- |
| b | 0.0210 ± 0.0006 | 3.2073 ± 0.0002 | 1.11 ± 0.11 | Dreizler et al. 2025, first Dreizler et al. 2020 |
| c | 0.0342 ± 0.0009 | 6.6821 ± 0.0008 | 1.81 ± 0.13 | the same |
| d | 0.0540 ± 0.0020 | 13.066 ± 0.002 | 1.67 ± 0.17 | the same |

Planet d gets an amount of light with which water could be liquid, if there is air and if there is water. The shore at Greenhouse Shore, and its air that nobody can breathe, are a hope written as fiction.

## YZ Ceti

[Archive](https://exoplanetarchive.ipac.caltech.edu/overview/YZ+Cet). Star: M4.5 V, 3151 K, 0.142 and 0.157 of the Sun, 3.71207 pc (12.11 light-years).

| Planet | Orbit (AU) | Period (days) | Minimum mass (Earth) | From |
| --- | ---: | ---: | ---: | --- |
| b | 0.01634 ± 0.00035 | 2.02087 ± 0.00007 | 0.70 ± 0.09 | Stock et al. 2020, first Astudillo-Defru et al. 2017 |
| c | 0.02156 ± 0.00046 | 3.05989 ± 0.00010 | 1.14 ± 0.11 | the same |
| d | 0.02851 ± 0.00061 | 4.65626 ± 0.00028 | 1.09 ± 0.12 | the same |

A real flare star. The game tells of its flares and does not show one. Black sky by day: the game assumes the flares have taken the air away, which is likely and not known.

## Teegarden's Star

[Archive](https://exoplanetarchive.ipac.caltech.edu/overview/Teegarden%20d). Star: M7.0 V, 3034 K, 0.097 and 0.12 of the Sun, 3.83078 pc (12.49 light-years).

| Planet | Orbit (AU) | Period (days) | Minimum mass (Earth) | From |
| --- | ---: | ---: | ---: | --- |
| b | 0.0259 ± 0.0008 | 4.90634 ± 0.00041 | 1.16 ± 0.12 | Dreizler et al. 2024, first Zechmeister et al. 2019 |
| c | 0.0455 ± 0.0015 | 11.416 ± 0.003 | 1.05 ± 0.14 | the same |
| d | 0.0791 ± 0.0025 | 26.13 ± 0.03 | 0.82 ± 0.17 | Dreizler et al. 2024 |

Planet d gets so little light that ice is a fair guess. It is still a guess.

## Wolf 1061

[Archive](https://exoplanetarchive.ipac.caltech.edu/overview/Wolf-1061). Star: M3.5, 3342 K, 0.294 and 0.307 of the Sun, 4.30592 pc (14.04 light-years).

| Planet | Orbit (AU) | Period (days) | Minimum mass (Earth) | From |
| --- | ---: | ---: | ---: | --- |
| b | 0.0375 ± 0.0012 | 4.8869 ± 0.0005 | 1.91 ± 0.26 | Astudillo-Defru et al. 2017, first Wright et al. 2016 |
| c | 0.0890 ± 0.0029 | 17.8719 ± 0.0059 | 3.41 ± 0.43 | the same |
| d | 0.470 ± 0.015 | 217.21 ± 0.55 | 7.70 ± 1.12 | the same; eccentricity 0.55 |

The real orbit of d is strongly stretched. The game draws a circle at its mean distance.

## Gliese 876

[Archive](https://exoplanetarchive.ipac.caltech.edu/overview/GJ876). Star: M2.5 V, 3294 K, 0.32 and 0.30 of the Sun, 4.67517 pc (15.25 light-years).

| Planet | Orbit (AU) | Period (days) | Mass (Earth) | From |
| --- | ---: | ---: | ---: | --- |
| d | 0.02081 | 1.93778 ± 0.00002 | 6.83 ± 0.40 | Rivera et al. 2010 |
| c | 0.12959 | 30.0881 ± 0.0082 | 227.0 ± 1.2 | the same |
| b | 0.20832 | 61.1166 ± 0.0086 | 723.2 ± 1.4 | the same |
| e | 0.3343 ± 0.0013 | 124.26 ± 0.70 | 14.6 ± 1.7 | the same |

These are true masses: the giants pull at each other so strongly that the tilt of their orbits can be worked out. Periods of 30, 61 and 124 days are a real chain, each about twice the one
before. The ring of e is invented. Cloudmill draws gas from the haze high above b. There is no ground under it, and no landing.

## Scale in the game

Order of the orbits is real everywhere, and so are their proportions, except at Sol and Lalande 21185, whose outer planets are so far out that distances are drawn
as square roots. Every system has its own scale (`kmPerAU`): 60,000 km per AU at Barnard's Star, 6,000 at Gliese 687, 100,000 at YZ Ceti. Bodies are drawn larger relative to their orbits than they are, stars about six to
nine times as wide in the sky. Planets stay where they are; stations orbit them. The other ten systems stand in the sky where they really
stand, as bright and in the colour they would have from there. The rest of the stars are generated, not a catalogue.

## Environment profiles

Nine reusable profiles (`EnvironmentProfile`) describe ground, sky, weather and sound for a kind of place. They are art directions, not predictions.

| Profile | Used by | Air | What it claims about real planets |
| --- | --- | --- | --- |
| Hot, volcanic | Anvil Landing, Barnard d | thin haze | nothing: lava and haze are fiction |
| Orbital | every port in space | none | no sunrise colours, because there is no air |
| Mars | Hellas Depot | 6 millibars, dusty | pressure, temperature, day and pale sky are measured. The plain is not a map of Hellas |
| Dim shore | Greenhouse Shore, Gliese 1061 d | yes, not breathable | nothing. The planet gets a mild amount of light, that is all that is known |
| Flare plain | Flarewall, YZ Ceti d | none: black sky by day | nothing. That the star flares is measured |
| Rime | Rimewatch, Teegarden's Star d | thin | nothing. Little light reaches it, that is known |
| Frozen, barren, temperate | environment lab | thin, none, yes | nothing |

A locked world keeps its light for ever: the star stands 14 degrees above the horizon at Anvil Landing at any hour. A
turning world gets sunrise, day, sunset and night from the same code (`StarSystemDefinition.BodyTurn`). Mars does: a day there takes 24.7
minutes of play.
