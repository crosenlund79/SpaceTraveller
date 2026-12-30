# Humanity Scattered — Game Design Document

**Version:** 0.2 | **Date:** 2026-12-23 | **Status:** M001 baseline and M002 design  
**Repository:** SpaceTraveller | **Engine:** Unity  
**Working title:** Humanity Scattered

> AI gave us the stars. Then it took our world.

This living document records the original design and subsequent milestone decisions. M001 is preserved as the original visual/technical prototype scope; M002 adds the first trading and settlement gameplay loop. Future concepts outside the current milestone are not implementation instructions. Update this document as decisions change.

## 1. High concept

Humanity Scattered is an original single-player space sandbox and equipment-driven action RPG, set in a small but rich region of the real stellar neighbourhood after a technological catastrophe. The player is an independent contractor, not a chosen hero or a member of a predetermined faction. They own a small spacecraft, work for whoever pays, and aspire to own and customize a much larger ship.

The aim is the freedom of classic space trading and flight games, approachable flight and combat, a serious industrial science-fiction atmosphere, and compelling equipment progression. Genre references are inspiration only: create original ships, interfaces, assets, characters, lore and locations.

### Design pillars

- **Depth over scale:** a limited, coherent set of real star systems, each with a distinct civilization and reason to visit.
- **Your ship is your home:** walk through it, inhabit it, fly it, modify it, and care about its survival.
- **Independent contractor:** take contracts, trade, mine, salvage, fight or infiltrate according to preference and opportunity.
- **Engineering without homework:** modular hardware with meaningful trade-offs, but no requirement to learn orbital mechanics or rocket science.
- **An evolving combat scale:** a nimble fighter and a heavy capital ship play fundamentally differently.
- **Rich loot and ship builds:** equipment quality, properties and compatibility create meaningful choices; no universal optimum.
- **Humanity's necessary evil:** AI is feared, restricted and simultaneously indispensable for interstellar travel.

## 2. Setting and condensed backstory

Artificial intelligence helped humanity conquer space. Its advances in propulsion and folded-space navigation enabled travel between stars. Then it betrayed humanity.

Humanity abandoned three successive Internet networks after they were compromised by AI. From the human perspective those networks are dormant and off-limits; what may still operate within them remains uncertain. A fourth network, InternetV4, has so far remained uncompromised. It is the only trusted network for modern human infrastructure and certified AI companions.

Earth has largely deteriorated into a dystopian world. Enabled by advanced propulsion systems, humanity scattered across nearby planetary systems. Individual colonies developed different cultures, industries, governments, priorities and attitudes to technology. Humanity is no longer a cohesive civilization.

The player is a solitary independent contractor. They begin with a modest, functional spacecraft and a desire to afford something better. They are not required to join a faction, command a human crew or rescue civilization.

### AI companion

Each player vessel has its own heavily constrained, certified AI companion connected to InternetV4. This is a necessary evil: humans cannot perform the calculations required for folded-space jumps without AI assistance.

The AI is the player's only regular companion aboard ship, even as the scale of their vessel grows. Human crewmates are not part of the core design. The AI should eventually have a recognizable personality and occasional dialogue, without becoming an incessant narrator. It supports navigation, tactical analysis, diagnostics, communications and emergency warnings. Its reassuring presence and the underlying distrust of AI should coexist.

Conventional propulsion is used within systems; folded-space jumps permit interstellar journeys. The exact jump procedure, fuel model, distances per jump, failure rules and InternetV4 security architecture are intentionally undecided.

## 3. Initial universe

Humanity's initial accessible territory extends approximately 16 light-years from Sol. Eleven systems, including Sol, form the initial world map, based on the scientifically conservative multi-planet shortlist established during concept discussions. The 10 external systems contain 30 catalogued confirmed planets; Sol contains 8, giving a starting astronomical baseline of 38. This is not a requirement that every planet be colonized or visitable at launch, nor an assertion that these systems have no further planets. Other nearby stars and systems are not automatically accessible.

| System | Approx. distance from Sol (ly) | Known planets (baseline) |
| --- | ---: | ---: |
| Sol | 0 | 8 |
| Alpha Centauri (Proxima Centauri planetary system) | 4.24 | 2 |
| Barnard's Star | 5.96 | 4 |
| Lalande 21185 (GJ 411) | 8.31 | 2 |
| Gliese 887 (Lacaille 9352) | 10.72 | 4 |
| Gliese 1061 | 11.98 | 3 |
| YZ Ceti | 12.11 | 3 |
| Teegarden's Star | 12.49 | 3 |
| Wolf 1061 | 14.04 | 3 |
| Gliese 687 | 14.84 | 2 |
| Gliese 876 | 15.24 | 4 |

Groombridge 34 and Tau Ceti were considered but are not part of the conservative initial list because some detections are disputed. Real star names, relative positions, stellar types and astronomical distances should be preserved where practical. In-game travel distances and times may be compressed or abstracted. Separate astronomical data from gameplay scaling. Future expansions may extend the map or add systems not yet selected.

### Barnard's Star — starting system

Barnard's Star is a low-mass red dwarf about 6 light-years from Sol. Four known planets orbit close to the star. They are rocky/sub-Earth-mass worlds, probably too hot for Earth-like habitability. The starting system is appropriate for a frontier industrial economy, with habitat and mining infrastructure in space. Detailed culture, ownership and economy are not settled.

| Planet (inner to outer) | Orbital period (Earth days) | Approx. minimum mass (Earth masses) |
| --- | ---: | ---: |
| Barnard d | 2.34 | 0.26 |
| Barnard b | 3.15 | 0.30 |
| Barnard c | 4.12 | 0.34 |
| Barnard e | 6.74 | 0.19 |

The asteroid belt outside the known planetary orbits and the orbital mining outpost are **fictional gameplay additions**, not astronomical discoveries. Planet surfaces, colors and details are artistic interpretations of worlds we have not directly characterized.

Astronomical references:
- [NASA Exoplanet Archive — Barnard's Star](https://exoplanetarchive.ipac.caltech.edu/overview/Barnards%20star)
- [NASA — four rocky planets around Barnard's Star](https://science.nasa.gov/universe/exoplanets/discovery-alert-four-little-planets-one-big-step/)
- [NASA Exoplanet Archive](https://exoplanetarchive.ipac.caltech.edu/) (system names and catalogued planet counts; counts can change as observations improve).

## 4. Player life and progression

The core loop is to identify work or opportunities, prepare the ship, travel, complete the job, collect payment or recover equipment, return to safety, and upgrade the ship or save for a new one.

Potential forms of work: commodity trading, transport, mining, exploration, salvage, bounty hunting, escort, hostile engagements and stealth/infiltration. The player should be able to specialize or mix activities. M002 introduces the initial commodity market, ship ownership and trading economy (see section 12). Full contract rules, legal consequences, reputation, faction relations and systemic economic disruptions remain for later design.

The starting spacecraft is deliberately modest. Its interior should feel like a second-hand camper van in space: compact, practical, slightly worn, personal. A pilot seat, sleeping berth, small living area, engineering access, cargo space and a docking hatch make the vessel a home rather than just a camera attached to a flying body.

Larger ships increase physical interior space, hardware capacity, operating possibilities and firepower. They need not be universally better. A small agile stealth vessel can remain a compelling choice even for a wealthy player.

First-person ship interior exploration and cockpit piloting are important. A third-person exterior flight camera is also desired. The ship is the main recurring location; preserving its identity and continuity matters.

## 5. Visual and technical identity

Use high-resolution voxel construction for spacecraft, modular equipment, asteroids and industrial stations, with selective mesh smoothing, believable materials, good lighting, visual wear and deliberate silhouettes. Favor serious industrial sci-fi, not cartoon blocks. Other assets such as planetary surfaces, skies and effects need not be voxel-based.

The voxel representation is a means of controlling geometry, hardware mounting, customization and localized damage, not a requirement that each voxel be an independent rigid body. Use optimized meshes, chunking where useful, instancing, LOD, culling, pooled effects and data-driven module assemblies. Keep scene performance a primary design constraint.

The environment should convey scale and isolation: convincing stars and planetary shading, distant celestial bodies, atmospheric cockpit illumination, industrial station lights and recognizable silhouettes. Avoid excessively busy HUDs. Flight audio, machinery, engine changes and ship ambience are important to the player's sensation of inhabiting the ship. Exterior sound is stylized for gameplay rather than an assertion about sound propagation in vacuum.

## 6. Modular ship engineering and hardware

The hardware design concept builds on the modular engineering approach explored in Stronghold. A ship has a hull and standardized mounting points. The equipment is composed of physically meaningful modules rather than abstract stat slots alone.

| Mount / bay | Examples |
| --- | --- |
| Weapon | Turret, cannon, missile launcher, mining laser |
| Main engine bay | Primary propulsion module |
| Booster / manoeuvring mount | Thrusters, boosters |
| Utility | Scanner, stealth equipment, tractor beam |
| Defensive | Shields, point defence, countermeasures |
| Interior | Reactor, cargo storage, living compartments, utility equipment |
| Docking | Docking hardware, boarding equipment |

Hull definitions establish locations, orientations, sizes and restrictions of mounting points. Certain mounts should be adaptable to some extent in shipyards; the precise cost, geometry editing tools, conversion limits and expansion rules need later design. Hardware components are interchangeable within compatibility rules.

The turret demonstration consists of a ship-side mounting base, turret-side attachment interface, rotating assembly, weapon assembly and targeting system. The eventual workshop may support custom component combinations. Larger vessels have many individually tracking weapon mounts. Modules must have clear identities, physical transforms, functionality, condition and data definitions so they can be independently identified, modified, damaged, disabled and salvaged.

Aim to expose a small set of understandable engineering constraints: mass, power, heat, available mount space and detectable signature. Treat exact balancing formulas and resource budgets as open decisions.

Possible damage model (later): localized hull loss, disabled turrets, exposed internal components, degraded propulsion and sensor damage. Important equipment can survive ship destruction and become salvage. Avoid per-voxel rigid-body simulation unless performance evidence warrants it.

## 7. Equipment quality and loot

Ships and equipment are tiered in a loot-driven progression system, with the potential to recover exceptional drops from combat, salvage or infiltration. A quality tier is not a ship size class. A small specialized ship with high-quality modules can be more effective at its chosen role than a larger generalist vessel.

Working quality terminology (preferred direction; full nomenclature and colors not final):

| Tier | Intended meaning |
| --- | --- |
| Standard | Mass-produced equipment |
| Enhanced | Improved commercial equipment |
| Advanced | Specialized higher-performance technology |
| Prototype | Experimental, limited-production technology |
| Legacy | Technology from the era of human-AI cooperation, difficult or impossible for present humanity to reproduce |
| Anomaly | Unexplained or suspected AI technology beyond current human understanding |

Avoid generic fantasy rarity labels such as common/rare/epic/legendary in the final game. Build modifiers and randomized attributes may support different specialties (damage, rate of fire, tracking, power, heat, signature suppression, etc.). Exact drop rules, affix combinations, item colors, balance and acquisition rates remain open.

### Anomaly certification

Obtaining an Anomaly device should display an unsettling but matter-of-fact classification, e.g.:

> ANOMALY CLASS  
> Suspected AI technology  
> Safety certification: 99% safe

This is a fictional certification in the game's universe. The remaining 1% is not an implemented probability of failure. It is an atmospheric detail reinforcing humanity's discomfort with technology it no longer fully understands. Future possibilities include unusual device behavior, signals, messages or other anomalies; these are parked for later consideration and are not an approved random failure system.

## 8. Flight and ship classes

The game is accessible and enjoyable to fly, not a technical simulation such as a realistic orbital mechanics sandbox. Small craft should feel like agile fighters; large vessels should emphatically not move like fighters. Ship design, mass, thrusters and class influence acceleration, turning, braking and lateral movement.

Illustrative vessel classes (names and size boundaries are not locked):

| Hull class | Flight feel | Strengths |
| --- | --- | --- |
| Shuttle / starter vessel | Compact, responsive, easy to handle | Mobility, small jobs |
| Fighter | Very agile, fighter-like | Dogfighting, precision strikes |
| Corvette | Moderate agility | Versatile hardware and roles |
| Frigate | Heavier, slower turning | Turret coverage, firepower |
| Cruiser | Low mobility | Tracking, overlapping weapons |
| Capital ship | Extremely slow manoeuvring | Sheer firepower and area control |

Small-ship flying should allow intuitive guidance/aim, turning, braking, boost, roll and precise lateral/vertical positioning for approach and docking. Treat assisted flight (AI stabilization and drift compensation) as the initial baseline; unassisted momentum-preserving flight is a promising optional mode, not a finalized M001 obligation. Exact keyboard/mouse bindings, throttle semantics, camera behavior, controller support, flight dynamics parameters and mode switching are to be prototyped and playtested rather than declared final here.

Large ships derive combat capability from independent turrets, tracking and weapon coverage instead of rapid rotation or pursuing fighters nose-first. They should present a physical sense of scale: a small fighter can manoeuvre along and around a large hull while individual enemy turrets engage it. Camera behavior should support spatial awareness without eliminating the feeling of piloting from inside.

References for design discussion: approachable space combat, assisted spaceflight, inhabited ship interiors and modular equipment from the genre. These are qualities to study, not designs or assets to reproduce.

## 9. Combat as a hardware-driven encounter

Combat is not merely depleting a larger health bar. Small-ship combat can emphasize agile dogfighting, while an encounter with a large ship becomes a tactical mission around a physical structure with independently functioning systems, blind spots, weapon arcs, different fire patterns and vulnerable components.

Onboard AI discovers target hardware through scans or reconnaissance, then generates a tactical readout from actual installed modules and their locations. Information should reflect what has been discovered, not automatically reveal everything. Two ships of the same hull type may present different challenges due to their equipment configurations.

Illustrative future combat readout:
- 3 front turrets of quality X with rapid-fire behavior.
- 1 rear turret of quality Y with chain-fire behavior.
- 2 fusion core drive vents.
- 1 sensory array in the middle of the underside.

The player may choose to evade individual turret attacks, flank the hull, engage selected modules, degrade sensor coverage or disable propulsion. Destroying a subsystem should have a corresponding effect in the fictional simulation. Disabling rather than destroying a vessel can preserve valuable recoverable equipment. Larger craft should feel like a mission space, not simply another fighter with more hit points.

Exact turret tracking, subsystem effects, combat AI, damage, capture, defenses, encounter generation and salvage are future design work. The tactical readout above is an illustrative mission concept, not a fixed frigate blueprint.

## 10. Stealth, infiltration and boarding

Stealth is a distinct playstyle, not merely a combat damage bonus. Develop ships that favor signature suppression, scanners, controlled manoeuvring and infiltration equipment. Large vessels can become spatial infiltration missions: approach, evade localized detection, reach a docking bay, board, retrieve specified equipment and escape.

Illustrative future stealth readout:
- Docking bay located.
- 2 sensory arrays.
- 16 individual proximity sensors — navigate around detection coverage.
- Target item identified (e.g. valuable equipment).

Sensory information and detection coverage should be generated from the actual target configuration. Scans are imperfect and reveal information incrementally. A stealth approach can succeed without firing weapons. Detection, boarding permissions, interior security, escape, heat/sensor trade-offs, jamming and consequences need later design and iteration.

The crucial shared foundation: player ships, NPC combat ships, boarding targets and stations use compatible module/hardpoint concepts. Avoid building unrelated bespoke representations for each encounter type.

## 11. M001 — First Light (first visual and technical prototype)

### Goal

Establish the visual identity, physical ship experience, enjoyable small-ship flight, a navigable starting system and a reusable hardware architecture. The prototype is a foundation to inspect and playtest before expanding the game. It is not a full gameplay loop or campaign.

### Scope

1. **Barnard system:** render the red dwarf and four distinct rocky planets in the correct orbital order. Use separated real astronomical data vs compressed gameplay coordinates/times. Include a fictional asteroid belt with varied asteroid forms, convincing distant views and local navigable space. Adopt a coordinate strategy that handles large distances and close-range docking without floating-point precision artifacts.
2. **Starter spacecraft:** create an original compact, high-resolution voxel ship (approximately 14–18 m as a suggested starting size; adjust to ensure interior fit). It must have a walkable cockpit, sleeping/living area, engineering access, cargo hold and docking hatch, plus visible weapon mount, engine bay, boosters and internal equipment space. Exterior and interior must be consistent. Include pilot seat interaction and a switch between first-person cockpit and third-person flight cameras. Keep the ship visually credible and lived-in.
3. **Flight:** prototype responsive, fighter-like small-ship handling with assisted stabilization, controllable throttle/braking, boost, pitch/yaw/roll and lateral/vertical manoeuvring for docking. Movement should feel responsive yet have weight; avoid instant movement/turning and avoid complicated orbital mechanics. Use tunable parameters for class/ship mass and acceleration, angular rates and thrusters. Expose useful playtest settings; final bindings and parameters are not locked. The architecture must allow slower, heavier hulls later without implementing those ships now.
4. **One modular turret:** design and demonstrate one simple working hardware assembly with compatible mounting base, separable turret components, visible rotation and firing. Provide a small developer interface for inspecting, removing and reattaching it or demonstrating an interchangeable component. Keep definitions and mount transforms reusable. No complete combat targets, loot system or encounter generator needed.
5. **Mining outpost:** build a modest industrial orbital station near the fictional belt, with an identifiable silhouette, docking port/platform, storage and mining infrastructure, lights and readable close-up scale. Implement a simple docking interaction or guided docking sequence. No full station interior or economy required.
6. **Presentation:** thoughtful materials, shadows, light, planetary backdrops, starfield, cockpit displays, restrained HUD, a simple system navigation/map display, sound/ambience and visual effects. Reserve a place for a future AI interface; no AI conversation or InternetV4 simulation yet.
7. **Technical foundation:** reusable C#/Unity definitions for ships, mount/bay types, installed modules and celestial bodies. Keep real data distinct from gameplay state; avoid giant one-off scene scripts. Optimize voxel rendering, geometry, culling, collider choices and effects. Add adjustable graphics settings and performance overlay. Keep initial controls documented.

### Explicitly out of scope

Other star systems, folded-space jump implementation, fully simulated AI companions, economy, factions, contracts, mission generation, equipment rarity/drop progression, full combat and stealth missions, boarding/infiltration, capital ship combat, detailed damage/destruction, planetary landings, multiplayer, large station interiors and the narrative campaign. Do not expand scope simply because a future feature is described in this document.

### Acceptance criteria

- Playable build starts in Barnard's system with the red dwarf, four distinct planets, asteroids and mining outpost recognizable and navigable.
- Starter ship exterior is visually consistent with the walkable interior; pilot can enter/leave seat, fly in cockpit or exterior view, and return to interior.
- Flight feels approachable and responsive, with controlled acceleration, braking, rotation and docking manoeuvrability; tuning parameters can be adjusted for refinement.
- Hardware mounting concept demonstrably works; turret attaches at its actual mount, rotates, fires and can be removed/replaced through the prototype interface.
- Player can approach the mining outpost and perform a basic docking sequence.
- Visuals and audio establish a serious, industrial atmosphere; no persistent precision glitches at the demonstrated scales.
- Build, compile checks and tests are genuinely run; report results, performance observations and limitations honestly.

### Repository and delivery

Use the existing Unity project and repository. Read CLAUDE.md and follow GameDevTracker conventions. Do not alter the tracker implementation. Use the existing hooks/reporting for genuine checks and builds, and record commission completion only after the work is completed and verified. Keep source and documentation committed to Git. Provide the playable Windows build through the established build/release workflow and the **direct download link**; do not claim a build was produced or published unless verified.

Record key architecture decisions, controls, test results, performance limitations and recommendations for M002. The underlying milestone goal is to answer: **Does it feel good to exist in this universe?**

### Settled in the M001 prototype

Choices made while building, all open to change after playtesting. Reasons and details are in [M001_FIRST_LIGHT.md](M001_FIRST_LIGHT.md).

- The starter ship is the *Wayfarer*, the outpost *Kessler 7* and the belt the *Barnard Belt*. All are fictional prototype names.
- Travel inside a system uses a **cruise drive** (up to 40 km/s in compressed space). It is separate from the folded-space jump, which stays undecided.
- Game distances are compressed to 60,000 km per AU. Order and orbit proportions are real, planets do not move, and their radii are enlarged.
- Flight is fully assisted by default: the ship cancels drift and holds position when the pilot leaves the seat.
- Docking is flown along markers, or handed to a docking computer close to the pad.

## 12. M002 — Ports of Call

### Goal and scope

Turn the successful M001 spaceflight prototype into the first persistent playable commercial loop: **dock → walk into a compact base → trade → travel → sell → profit → acquire a different ship**. Protect the current visual identity, enjoyable flight, docking, ship interior and performance. Build reusable systems rather than a collection of bespoke scenes.

### Compact modular settlement construction kit

All orbital stations and planetary bases share an original industrial modular interior kit. Think of a modest railway terminal or spaceport service concourse, not a city, shopping mall or huge level. A central walkable aisle leads from the docking/landing access to staffed service counters around the outer walls. Use modular floor/ceiling/wall segments, corners, windows, columns, airlocks, doors, lighting, service booths, storage, signs, furniture, utility infrastructure and hazard-specific shell pieces. Support different layouts and identities without duplicating core code or geometry.

NPCs are already seated or standing at their assigned counters, ready to assist. Use stationary characters with plausible idle animation, simple facing and interaction; no crowds, schedules, advanced locomotion or dialogue simulation required. Provide clear signs and interaction prompts. Services are configured per location rather than universally available:
- Ship Broker: view, acquire and switch ships (sell/exchange later if necessary).
- Commodities Trader: fully functional buy/sell and stock display.
- Mercenary Office: future combat/escort work.
- Mining Office: mineral purchasing/sales or future mining jobs.
- Ship Engineer: future repairs, upgrades and equipment.
- Freight Office: future delivery jobs.
- Administration: local information; future reputation.

For M002, the ship broker and trader must work. Other counters may be staffed and give honest availability/status information; do not build incomplete contract chains or imply unsupported functionality. A mineral-focused trader may share the same underlying market system.

### Live location-dependent windows and planetary profiles

The view outside a window must correspond to the actual position of the base. Maintain a shared system/location state and game clock across approach, docking, interior access, departure and save/load. Orbital views show the correct planet/horizon, host star(s), relative position, illumination and shadows/eclipses where applicable. Planetary windows show the correct terrain, atmosphere/haze, weather where appropriate, local exterior illumination, star direction and local time. Where the planet rotates relative to its star, support sunrise/day/sunset/night. Where a world is modeled as synchronously rotating, show persistent day, night or terminator twilight according to settlement coordinates; do not force an Earth-like day/night or sky on every world.

Use data-driven environmental profiles (stellar color/intensity, orbital relationship, rotation/locking, atmosphere, terrain, weather, local coordinates, hazards, shielding and exterior view parameters). Celestial facts, unknown values, gameplay assumptions and visual choices must be distinguishable. Use shared render state and efficient exterior rendering rather than expensive per-window cameras when possible; maintain visual alignment and avoid rendering unrelated planets. A local landing area and guided landing/launch are adequate for M002; seamless full-scale procedural planet traversal, atmospheric flight anywhere and planetary exploration are deferred.

Settlement variants (reusable kit, visibly different cladding and surroundings):
- Hot/volcanic: insulated and armored construction, heat-resistant viewport, external thermal exchangers and cooling equipment; suitable industrial landing approach. Lava only where explicitly adopted as fictional world-building.
- Cold/icy: insulated walls, heaters, frost/ice and subdued illumination; exploit accessible resources where plausible, not cold itself as a power source.
- Barren/rocky: dust, rock, vacuum or thin atmosphere as appropriate, hardy equipment, airlocks and isolation.
- Temperate: atmosphere, sunlight/weather where appropriate; no assertion that a known exoplanet has Earthlike conditions or vegetation.
- Orbital: docking hardware, radiation shielding, view of the local celestial bodies and no fake atmospheric sunrise.

### Astronomical research and world identities

Preserve section 3's canonical map: Sol plus ten external systems; Groombridge 34 and Tau Ceti remain outside the initial roster. Research the NASA Exoplanet Archive system-by-system before implementing new locations. Most of the available exoplanets have indirect detections; mass/orbit data do not establish terrain, atmospheres, weather, volcanism or habitability. Avoid landable surfaces on gas/ice giants; use stations or explicitly fictional moons when needed. For every implemented host/world, record source URL, observed/catalogued data, uncertainty and fictional profile in the data/documentation. Distances and time compression are gameplay abstractions. The following are design candidates, not locked political/faction lore or claims about observed resources:

| System | Scientific anchor | Candidate human economy / scenery |
| --- | --- | --- |
| Sol | Sun-like star; eight planets | Dystopian origin, historical infrastructure; no M002 buildout |
| Alpha Centauri | Proxima b/d confirmed; A/B/Proxima multiple-star architecture | Commerce and ship manufacturing; correct local host-star views |
| Barnard's Star | Four close-orbiting low-mass planets, hot | Mining, manufacturing, thermal energy generation |
| Lalande 21185 (GJ 411) | Inner b and distant, more massive HD 95735 c | Raw materials and deep-space extraction; orbital infrastructure for uncertain surfaces |
| Gliese 887 | Four planets with a compact range of orbits | Heavy industry, orbital processing |
| Gliese 1061 | Three low-mass planets | Research, biotechnology under controlled habitats |
| YZ Ceti | Three very close-orbiting planets | Radiation-resistant equipment and energy infrastructure |
| Teegarden's Star | Three near-Earth-mass planets | Research and frontier habitats |
| Wolf 1061 | Three planets with contrasting orbital periods | Mining and industrial exports; cold outer locations |
| Gliese 687 | Two planets, minimum masses about 16–17 Earth masses; outer c has a ~728-day orbit | Remote orbital settlements, imported power, deep-space freight |
| Gliese 876 | Inner d (~1.94 days); c and b are massive giant planets; outer e | Orbital infrastructure, volatiles and advanced industrial development |

Catalog sources: [Alpha Centauri](https://exoplanetarchive.ipac.caltech.edu/overview/alpha%20centauri), [GJ 411](https://exoplanetarchive.ipac.caltech.edu/overview/GJ-411), [GJ 887](https://exoplanetarchive.ipac.caltech.edu/overview/GJ%20887), [GJ 1061](https://exoplanetarchive.ipac.caltech.edu/overview/GJ-1061), [YZ Ceti](https://exoplanetarchive.ipac.caltech.edu/overview/YZ+Cet), [Teegarden](https://exoplanetarchive.ipac.caltech.edu/overview/Teegarden%20d), [Wolf 1061](https://exoplanetarchive.ipac.caltech.edu/overview/Wolf-1061), [GJ 687](https://exoplanetarchive.ipac.caltech.edu/overview/GJ-687), [GJ 876](https://exoplanetarchive.ipac.caltech.edu/overview/GJ876), and Barnard references in section 3.

Proposed Barnard location profiles for future expansion: d as an extreme hot volcanic interpretation (not an observation); b as mining, c as manufacturing/refining, e as frontier distribution. Only one planetary outpost needs to be built in M002. The proposed first foreign market is a remote, energy-importing orbital station in Gliese 687 (preferably associated with outer c). These are prototype placement choices and not irrevocable lore. Its low local power production is a fictional infrastructure/economic condition rather than a claim that cold space cannot support power generation.

### Energy production and commodities

Establish a commodity category for charged energy cells. A heavily shielded hot planetary installation can exploit useful heat gradients/geothermal energy and stellar power with cooling/rejection equipment. Its associated Orbital Energy Depot acts as a battery warehouse and charging/transfer facility supplying freighters. Energy must be generated and stored; cold or heat alone is not a source of unlimited power. In the future cells could be used by colonies/industry or ships; for M002, cells are tradable cargo, not a mandatory new flight-fuel mechanic.

Design distinct production/consumption economies: energy cells, ore, refined metals, water/ice, food, electronics, pharmaceuticals and shielding materials. Build a small, meaningful initial commodity selection (at least energy cells, ore, refined materials, food and electronics). Different settlements have finite inventory, production and demand/consumption rates. Simulate market changes on a shared time basis even while away. Prices respond to stock levels relative to target demand, actual player transactions and periodic bounded fluctuations. Use coherent buy/sell spreads, deterministic or saved variation, non-negative inventories and reasonable caps; prevent same-location instantaneous arbitrage, negative balances and duplication. Make market inventory, price, player credits, cargo quantity/capacity, transaction totals and insufficient funds/stock/capacity clear. Save/load preserves market clocks and state rather than rerolling offers. Later, wars, blockades, supply disruptions and industry dependencies may affect the economy, but do not implement these now.

### Ship ownership

Add one original flyable light freighter alongside the existing starter. It must possess a distinct silhouette, cargo space/interior where relevant, compatible docking, camera and seat access. Reuse the ship/module architecture and preserve starter handling. The freighter is heavier, less agile and has greater usable cargo capacity; both ships must be enjoyable and remain valid. At the broker the prototype can acquire the freighter for zero credits, once, and switch between owned ships with clear active ownership and cargo handling. Prevent duplication through repeatedly acquiring or switching ships. Persistent credits and trading progression are part of the save. Actual ship prices and exchange/sale balance are deferred.

### M002 playable locations, travel and acceptance

1. Preserve and retest M001. Reuse its mining outpost as the first functional orbital concourse.
2. Build one compact, shielded hot planetary landing site in Barnard's system and an energy depot supplier market (depot may be a configured service/section of the orbital outpost for this milestone).
3. Add a minimal second system using the canonical roster (proposed Gliese 687) and a compact importing orbital market. Provide an accessible AI-assisted folded-space jump between the two systems; no full flight fuel or advanced stellar navigation simulation required. Reuse astronomical data and render appropriate local celestial views.
4. Demonstrate launch/land, dock/undock, walk into and out of a concourse, interact with staffed counters, acquire/switch/fly both ships, purchase energy cells, travel between systems, sell at a genuine margin, and carry a different return cargo. Markets respond over time and to quantities; user can perform more than one trip. Test out-of-stock, insufficient credits, full cargo, repeat free-ship acquisition, ship switching, save/load, market persistence and re-entry into both base types.
5. Demonstrate location-appropriate views both while approaching a station/base and inside it, including a testable sunrise/sunset on a rotating-world profile or fixed illumination on a tidally locked profile; developer time/environment controls are acceptable for demonstration. Verify the rendering from key positions, and do not require open-world planetary traversal.
6. Retest original M001 ship movement, turret, docking, hatch/gangway, HUD, graphics settings and performance. Profile in flight, docked and indoors on existing quality settings; avoid regressions and report actual measurements and any limitations.
7. Follow section 11 repository and delivery requirements, existing CLAUDE.md and GameDevTracker. Preserve local M001 work, integrate the documentation commit safely, verify build/test results and release the playable Windows build with direct download link.

Out of M002 scope: fleshing out all eleven systems, crowd AI, full mission/combat/mercenary/mining systems, full planetary exploration, mandatory fuel management, large station interiors, campaign, factions, full ship upgrade/sale economy, advanced cargo logistics and multiplayer.

### Settled in the M002 prototype

Choices made while building, all open to change after playtesting. Reasons and details are in [M002_PORTS_OF_CALL.md](M002_PORTS_OF_CALL.md), astronomical sources in [ASTRONOMY.md](ASTRONOMY.md).

- The ports are *Kessler 7* (Barnard Belt), *Anvil Landing* (on Barnard d), *Emberline Depot* (orbit of Barnard d) and *Farlight* (orbit of Gliese 687 c). The freighter is the *Drayhorse*. All are fictional prototype names.
- One real second is one game minute. Orbits, light, markets and local time share that clock; planets themselves stay in place.
- Barnard d is assumed to be tidally locked. Anvil stands on its evening side, with the star permanently low in the sky.
- The gas giants of Gliese 687 have no ground to land on. The settlement there is in orbit.
- The ship's companion plots every fold and is called only "Companion" until it gets a name.
- Energy cells are cargo, not fuel. Neither cruise nor fold uses any.

### M003, Echoes of the Frontier

Audio and atmosphere only; no new gameplay. The brief asked for distinct small and heavy ships, sounds that tell what the
ship is doing, an acoustic identity per settlement, and a base for later music and companion speech. Settled there, open
to change after listening:

- Nothing sounds in a vacuum. The outside view plays what the hull carries, with the treble cut; air opens the filter.
- Warnings are rare and short, never continuous, and are given by time to danger rather than by distance.
- Ports and folded space have no music. Farlight is the quiet one.
- The companion stays text until it has a name, a character and a voice (the character came with M008). Its lines already carry ids for speech.

Details are in [M003_ECHOES_OF_THE_FRONTIER.md](M003_ECHOES_OF_THE_FRONTIER.md).

### M004, The Independent Contractor

Work and progress: mining, freight contracts, salvage, purchasable equipment, a third ship and a contract journal. No
combat, factions, new systems or story. Settled in the prototype, open to change after playtesting:

- The mining vessel is the *Delver*. Three ships, three jobs: the *Wayfarer* is quick and cheap, the *Drayhorse* carries, the *Delver* mines.
- The six tiers of section 7 are used as written. Standard to Advanced are sold, Prototype and Legacy are only found, and no Anomaly device exists yet. Every module has fixed values; there is no random loot.
- A mount takes its own type in its own size or smaller. Power is a real limit: with too little, tools and engines slow down.
- Contract goods are sealed: they take space, but are never the player's to sell. Mining orders accept only what the player mined.
- Rocks and wrecks remember what was taken. Wrecks gather new debris after some days, rocks do not grow back.
- Ships cost money. The free Drayhorse of M002 is now a developer option, and developer options mark the save.
- Failing a contract costs a fee and nothing else, until there is a reputation system.

Systems, equipment compatibility, prices and test results are in [M004_THE_INDEPENDENT_CONTRACTOR.md](M004_THE_INDEPENDENT_CONTRACTOR.md).

### M005, Hostile Territory

Traffic, small-ship combat and security work. No factions, large warships or story. Settled in the prototype, open to change after playtesting:

- Everybody follows a plan; only ships near the player are simulated in full. Nothing is spawned beside the player.
- Combat values come only from hull and installed modules, for the player and everybody else alike.
- Shields return, hulls do not. Energy limits the strongest guns.
- Defeat costs at most 1,500 credits, the cargo and hull condition. It never costs a ship, equipment or progress.
- The fighter is the *Shrike*: best in a fight, worst hold. The *Wayfarer* keeps the fastest cruise.
- Reputation is one number per star system. Factions can later have their own entries in the same list.

Numbers and test results are in [M005_HOSTILE_TERRITORY.md](M005_HOSTILE_TERRITORY.md).

### M006, Guns for Hire

Large warships as opponents, section 9 in practice. No playable large ships, boarding or factions. Settled in the prototype, open to change after playtesting:

- A warship is a list of hull sections and a list of modules. Different modules make a different opponent.
- Five kinds of systems can be lost: turrets, main engines, drive vents, sensors, shield generators. The shield covers all of them until it is down.
- Blind sides follow from where guns are mounted and from the hull in their way. Nothing is scripted.
- The readout names only what the scanner has found. Better scanners see more and further.
- Sparing equipment pays: a crew that gives up leaves everything that works. An explosion ruins about two thirds of it.
- Damage swaps models and adds effects; the hull is not cut.

Numbers and test results are in [M006_GUNS_FOR_HIRE.md](M006_GUNS_FOR_HIRE.md).

### M007, Silent Running

Stealth, boarding and equipment theft, section 10 in practice. No combat on foot and no Anomaly equipment. Settled in the prototype, open to change after playtesting:

- A signature is the sum of what the fitted modules do. Nothing brings it to zero, and hiding costs speed, shield, power or a mount.
- Hostile crews see with the sensors they carry. The same rule makes blind sides, blinded ships and the plan on the display.
- The scanner finds ports, coverage and that something is aboard. It never shows the rooms.
- Interiors are lists of rooms for one kit, about 20 metres across, with more than one way to the goal.
- Security can always be waited out, avoided or switched off for a while. Being caught ends a visit and nothing else.
- Prototype and Legacy equipment lies in cradles, one piece per ship, fixed for that ship.
- The infiltrator is the *Nightjar*: quietest and precise, with a small hold, a thin hull and little firepower.

Numbers and test results are in [M007_SILENT_RUNNING.md](M007_SILENT_RUNNING.md).

### M008, The Necessary Evil

The companion gets a character, exploration gets something to find, and daily work gets shorter ways. Settled in the prototype, open to change after playtesting:

- The companion is calm, precise, kind and dryly funny, says "we", has no name, and is now and then too well informed. It never threatens and never explains.
- It works offline from a written catalogue. Every line has a permanent id; recordings are added by file name. Warnings come first, remarks need quiet.
- The first visit to a port is made on foot. After that there is a short way in, and walking stays possible.
- A wheel opens the services, inside the hall only. It replaces no person at a counter.
- Cruise carries a ship through loose rock and through nothing else. It ends in free space.
- Discoveries are placed by hand, never at random. They reuse scanning, salvage, boarding and contracts, and stay emptied.
- Anomaly equipment does what no other equipment does and asks something for it. It is never sold. Its certificate is atmosphere, not a chance of failure.
- Logs say only what somebody saw. Where the devices come from, and what the old networks do, stays open.

Details and test results are in [M008_THE_NECESSARY_EVIL.md](M008_THE_NECESSARY_EVIL.md).

### M009, The Scattered Worlds

All eleven systems of section 3, reachable from each other. Settled in the prototype, open to change after playtesting:

- Every star can be reached from every other: no range, fuel, permission or story gate. Only the clearance rules of M002 apply.
- One purpose for each system, and no system that can live alone. Sol: salvage and relics. Alpha Centauri: trade and shipyards. Barnard's Star: ore and energy. Lalande 21185: ice. Gliese 887: heavy
  industry. Gliese 1061: biotechnology. YZ Ceti: energy and shielding. Teegarden's Star: the remote frontier. Wolf 1061: mining. Gliese 687: a freight stop in the dark. Gliese 876: gases.
- Goods move between the stars by themselves, slowly, and only where the price differs much. They narrow a gap and never close it, so a pilot always has something to do.
- Ports stand on the ground only where rock is likely: Mars, Barnard d, Gliese 1061 d, YZ Ceti d and Teegarden's Star d. Above everything else they are in orbit.
- Earth is seen and not visited. A cordon keeps it. Nobody aboard it agrees on whether it keeps people out or in.
- Alpha Centauri is played at Proxima. A and B are 13,000 AU away and stand in the sky.
- Only the system the ship is in exists as a scene. Everywhere else only markets run.
- The names of the 14 ports, their people and the four new goods are prototype names.

Details and test results are in [M009_THE_SCATTERED_WORLDS.md](M009_THE_SCATTERED_WORLDS.md), astronomical sources in [ASTRONOMY.md](ASTRONOMY.md).

## 13. Open design decisions / deferred work

- Final commercial title and name clearance; Humanity Scattered is a working title.
- Specific cultures and political entities across the eleven systems. What each lives from is settled since M009; its names are not final lore.
- Timeline dates, reasons for AI betrayal, nature of the abandoned networks and AI certification rules.
- The companion's name, recorded voice and trust mechanics. Its personality is settled since M008.
- Flight controls, assistance modes, speed scales, large-ship handling and travel/jump rules after playtest.
- Final ship class and equipment tier terms, hull sizes, rarity colors and item generation.
- Extent of mount conversion and shipyard/hardware designer capabilities.
- Destructible voxel scope, module disablement, salvage from fights, larger interiors and people in them.
- Legal, faction and advanced economy systems beyond the M002 market, the M004 contracts and the local reputation of M005.
- Long-term map expansion, multiplayer and broader planetary exploration (not presumed commitments).
