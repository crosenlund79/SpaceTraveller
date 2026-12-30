using System;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using UnityEditor;
using UnityEngine;

namespace HumanityScattered.EditorTools
{
    /// <summary>
    /// The nine systems of M009. Every number that stands in an AstronomicalData comes from a catalogue and is named in
    /// docs/ASTRONOMY.md; everything else on these pages is fiction. Kilometres are gameplay kilometres.
    /// </summary>
    public static partial class ProjectSetup
    {
        // ---------------------------------------------------------------- short forms
        static BayDefinition Desk(ServiceKind s, string clerk, int look, bool seated, string hello) => new BayDefinition { kind = BayKind.Counter, service = s, clerk = clerk, look = look, seated = seated, greeting = hello };
        static readonly BayDefinition View = new BayDefinition { kind = BayKind.Window }, Machines = new BayDefinition { kind = BayKind.Utility };
        static CommodityDefinition Ware(GameAssets g, string id) => g.commodities.First(c => c.id == id);
        /// <summary>One line of a market: what the store aims at, what it can hold, what is made and used in an hour.</summary>
        static MarketEntry Line(GameAssets g, string id, float target, float capacity, float make, float use, float traffic = 0.06f) => new MarketEntry { commodity = Ware(g, id), target = target, capacity = capacity, production = make, consumption = use, traffic = traffic };

        const string Unmeasured = "Radius, density, surface, atmosphere and rotation have not been measured.";
        const string Locked = "Rocky, and turned so that one side always faces the star. Expected so close in, but not observed.";
        const string Velocity = " NASA Exoplanet Archive. Radial velocity: minimum mass only, no measured radius.";

        /// <summary>Where a planet's numbers come from, and which system's folder its asset lies in.</summary>
        sealed class PlanetSource { public string folder, id, name, source, url; }
        static CelestialBodyDefinition World(PlanetSource p, string letter, double au, double eau, double days, double edays, double mass, double emass, double ecc, double radius, double km, float phase, string text, BodyAppearance look, string source = null, string unknown = null, string assumption = null, float giantDay = 0)
            => Data<CelestialBodyDefinition>(p.folder + "/Planet " + letter, b =>
            {
                b.id = p.id + "_" + letter; b.displayName = p.name + " " + letter; b.kind = BodyKind.Planet; b.surface = giantDay > 0 ? SurfaceClass.Giant : SurfaceClass.Rocky; b.synchronous = giantDay <= 0; b.dayHours = giantDay;
                b.astronomy = new AstronomicalData { semiMajorAxisAU = au, axisError = eau, periodDays = days, periodError = edays, minMassEarth = mass, massError = emass, eccentricity = ecc, radiusEarthEstimate = radius, source = source ?? p.source, url = p.url };
                b.radiusKm = km; b.phaseDeg = phase; b.description = text; b.look = look; b.unknown = unknown ?? Unmeasured; b.assumption = assumption ?? (giantDay > 0 ? "A giant without a surface to land on, judging by its mass. The game draws a circular orbit and an invented day." : Locked);
            });
        static CelestialBodyDefinition Sun(string folder, string id, string name, string type, double kelvin, double mass, double radius, double parsec, double ra, double dec, double km, string url, string source, string text, string unknown)
            => Data<CelestialBodyDefinition>(folder + "/Star", b => { b.id = id; b.displayName = name; b.kind = BodyKind.Star; b.astronomy = new AstronomicalData { massSun = mass, radiusSun = radius, temperatureK = kelvin, distanceLightYears = parsec * Ly, spectralType = type, rightAscensionDeg = ra, declinationDeg = dec, source = source, url = url }; b.radiusKm = km; b.description = text; b.unknown = unknown; });
        static BodyAppearance Look(string low, string high, string accent, string air, float airStrength, float seed, float craters = 0, float ridges = 0, float frost = 0, float bands = 0, float lava = 0) => new BodyAppearance { lowland = Hex(low), highland = Hex(high), accent = Hex(accent), atmosphere = Hex(air), atmosphereStrength = airStrength, seed = seed, craters = craters, ridges = ridges, frost = frost, bands = bands, lava = lava };
        static SettlementDefinition Port(string file, string id, string name, string kind, int seed, Action<SettlementDefinition> fill) => Data<SettlementDefinition>(file, s => { s.id = id; s.displayName = name; s.shortName = name.ToUpperInvariant(); s.kind = kind; s.marketSeed = seed; fill(s); });
        static void Around(SettlementDefinition s, CelestialBodyDefinition body, double km, float phase, float hours, float heading) { s.placement = SitePlacement.PlanetOrbit; s.body = body; s.orbitKm = km; s.phaseDeg = phase; s.orbitHours = hours; s.heading = heading; }
        static void On(SettlementDefinition s, CelestialBodyDefinition body, float fromStar, float heading) { s.placement = SitePlacement.Surface; s.body = body; s.heightKm = 0.6; s.fromSubstellarDeg = fromStar; s.heading = heading; }
        /// <summary>A place given as kilometres outwards, up and along the belt from the first port, so that a distant field is still in the belt.</summary>
        static Vector3 Along(StarSystemDefinition s, float outwards, float up, float along) { var o = (Vector3)(Unity.Mathematics.float3)Unity.Mathematics.math.normalize(s.OutpostPosition * new Unity.Mathematics.double3(1, 0, 1)); return o * outwards + Vector3.up * up + Vector3.Cross(Vector3.up, o) * along; }

        static void InBelt(SettlementDefinition s, double km, float phase) { s.placement = SitePlacement.StarOrbit; s.orbitKm = km; s.phaseDeg = phase; s.heightKm = 0.4; s.forward = Quaternion.Euler(0, -30, 0) * Vector3.forward; }

        // ---------------------------------------------------------------- goods and ground
        static void NeighbourGoods(GameAssets g)
        {
            CommodityDefinition C(string id, string name, string unit, float price, float mass, string model, string color, string text) => Data<CommodityDefinition>("Trade/" + name, c => { c.id = id; c.displayName = name; c.unit = unit; c.basePrice = price; c.mass = mass; c.model = model; c.color = Hex(color); c.description = text; });
            g.commodities = g.commodities.Concat(new[]
            {
                C("machinery", "Machinery", "crate", 260, 360, "cargo_machinery", "#E0A24A", "Pumps, drives and machine tools. Every colony can repair them. Few can make them."),
                C("volatiles", "Separated gases", "rack", 90, 240, "cargo_gas", "#9FD0B0", "Hydrogen, nitrogen and helium in bottles. Air, fuel for furnaces, and cold for magnets."),
                C("cultures", "Living cultures", "case", 380, 60, "cargo_cultures", "#7FD08A", "Seed, soil bacteria and vat strains. They have to arrive alive."),
                C("relics", "Earth relics", "crate", 620, 90, "cargo_relics", "#D8B48A", "Books, instruments, a door from a house. Things from before, with papers that say so."),
            }).ToArray();
        }

        static EnvironmentProfile mars, shore, glare, rime;
        static void NeighbourEnvironments(GameAssets g)
        {
            mars = Data<EnvironmentProfile>("Environments/Mars", e =>
            {
                e.id = "mars"; e.displayName = "Mars"; e.kind = EnvironmentKind.Barren; e.kitStyle = "barrack"; e.weather = WeatherKind.Dust; e.weatherAmount = 0.6f; e.ambience = "amb_wind"; e.terrain = new TerrainLook { low = Hex("#5A2F1E"), high = Hex("#A8623C"), accent = Hex("#7A4A34"), rockTint = Hex("#8A5A44"), relief = 0.75f, craters = 0.7f, smoothness = 0.12f, seed = 63 }; e.sky = new SkyLook { density = 0.42f, horizon = Hex("#C49468"), zenith = Hex("#6E4A38"), sunset = Hex("#8FB4DC"), haze = 0.085f };
                e.hazards = "Air at less than a hundredth of Earth's pressure, fine dust that gets into everything, nights below minus eighty degrees."; e.shielding = "Vaulted barracks under a skin of concrete, seals changed every week."; e.known = "Pressure about 6 millibar of carbon dioxide, 214 K on average, a day of 24.7 hours, dust storms, and sunsets that are blue around the Sun. NASA Mars fact sheet."; e.assumed = "Which valley the depot stands in."; e.styled = "The shapes of the hills, and a sky a little brighter than cameras on Mars have shown it.";
            });
            shore = Data<EnvironmentProfile>("Environments/Shore", e =>
            {
                e.id = "shore"; e.displayName = "Dim shore"; e.kind = EnvironmentKind.Temperate; e.kitStyle = "garden"; e.weather = WeatherKind.Rain; e.weatherAmount = 0.45f; e.ambience = "amb_wind"; e.terrain = new TerrainLook { low = Hex("#2E3234"), high = Hex("#6E675E"), accent = Hex("#3E4C46"), rockTint = Hex("#77736A"), relief = 0.55f, craters = 0.05f, smoothness = 0.5f, seed = 71 }; e.sky = new SkyLook { density = 0.9f, horizon = Hex("#C99C80"), zenith = Hex("#4C5470"), sunset = Hex("#FF7E48"), haze = 0.075f };
                e.hazards = "Rain without end, flares, air nobody can breathe."; e.shielding = "Ordinary walls, large windows, glass that filters flares."; e.known = "The planet's orbit and mass. It receives somewhat less starlight than Earth."; e.assumed = "A dense atmosphere and liquid water on the day side. Possible, but nobody has observed either."; e.styled = "Everything you see: the wet stone, the clouds and their colour.";
            });
            glare = Data<EnvironmentProfile>("Environments/Glare", e =>
            {
                e.id = "glare"; e.displayName = "Flare plain"; e.kind = EnvironmentKind.Barren; e.kitStyle = "vault"; e.ambience = "amb_hall"; e.terrain = new TerrainLook { low = Hex("#2B2729"), high = Hex("#82705F"), accent = Hex("#9A5E34"), rockTint = Hex("#8C7C70"), relief = 0.85f, craters = 0.65f, smoothness = 0.45f, seed = 83 }; e.sky = new SkyLook { density = 0, horizon = Color.black, zenith = Color.black, sunset = Hex("#FFB080"), haze = 0 };
                e.hazards = "No air, no field, and a star that flares. A bad hour outside is a year's dose."; e.shielding = "Two metres of ground on the roof, slit windows, a shelter below the shelter."; e.known = "Orbit and minimum mass of YZ Ceti d; the star is a flare star, and radio bursts point to planets that disturb its magnetic field."; e.assumed = "A bare surface. So close to a flare star an atmosphere may not have lasted."; e.styled = "Ground that looks half melted.";
            });
            rime = Data<EnvironmentProfile>("Environments/Rime", e =>
            {
                e.id = "rime"; e.displayName = "Rime"; e.kind = EnvironmentKind.Frozen; e.kitStyle = "lodge"; e.weather = WeatherKind.Snow; e.weatherAmount = 0.4f; e.ambience = "amb_wind"; e.terrain = new TerrainLook { low = Hex("#46424C"), high = Hex("#8C8A92"), accent = Hex("#6E6478"), rockTint = Hex("#B0A6AE"), frost = 1, relief = 0.9f, craters = 0.3f, smoothness = 0.55f, seed = 97 }; e.sky = new SkyLook { density = 0.45f, horizon = Hex("#B8908C"), zenith = Hex("#26263E"), sunset = Hex("#FF8A5A"), haze = 0.06f };
                e.hazards = "About minus 110 degrees in the open. Metal breaks, seals crack, tempers go."; e.shielding = "Everything stands on legs, so that the warmth of the rooms does not melt the ground under them."; e.known = "Orbit and minimum mass of Teegarden's Star d; about 160 K if dark and without air."; e.assumed = "Thin air and frozen carbon dioxide at the surface."; e.styled = "Snow, colours and hills.";
            });
            g.environments = g.environments.Concat(new[] { mars, shore, glare, rime }).ToArray();
        }

        // ---------------------------------------------------------------- the systems
        static StarSystemDefinition[] BuildNeighbours(GameAssets g)
        {
            var orbital = g.environments.First(e => e.id == "orbital"); MarketEntry K(string id, float target, float capacity, float make, float use, float traffic = 0.06f) => Line(g, id, target, capacity, make, use, traffic);
            TrafficPlan T(int h, int m, int p, int r) => new TrafficPlan { haulers = h, miners = m, patrols = p, raiders = r };

            // ======== Sol: where everybody came from, and nobody goes back to
            const string sheet = "https://nssdc.gsfc.nasa.gov/planetary/factsheet/"; const string fact = "NASA Planetary Fact Sheet. Measured, not estimated.";
            CelestialBodyDefinition Known(string file, string id, string name, double au, double days, double mass, double radius, double ecc, double km, float phase, bool giant, float day, string text, string unknown, string fiction, BodyAppearance look) => Data<CelestialBodyDefinition>("Sol/" + file, b => { b.id = id; b.displayName = name; b.kind = BodyKind.Planet; b.surface = giant ? SurfaceClass.Giant : SurfaceClass.Rocky; b.synchronous = false; b.dayHours = day; b.astronomy = new AstronomicalData { semiMajorAxisAU = au, periodDays = days, minMassEarth = mass, measured = true, eccentricity = ecc, radiusEarthEstimate = radius, source = fact, url = sheet }; b.radiusKm = km; b.phaseDeg = phase; b.description = text; b.unknown = unknown; b.assumption = fiction; b.look = look; });
            var sun = Sun("Sol", "sol", "The Sun", "G2 V", 5772, 1, 1, 0, 0, 0, 90, sheet, "NASA Sun Fact Sheet, IAU nominal values.", "White, steady and too bright to look at. People born under red dwarfs find it rude.", "Nothing the game needs. It is the one star people know well.");
            const string round = "The game draws a circular orbit and a globe that is far too large for its distance.";
            var earthLook = Look("#4A5A34", "#8E7C58", "#2C6E8C", "#7EB4F0", 0.75f, 3, 0, 0.35f, 0.75f); earthLook.ocean = 0.62f; earthLook.clouds = 0.52f; earthLook.lights = 0.55f; earthLook.tilt = 23.4f;
            var jupiterLook = Look("#8A5E40", "#E0CDB0", "#B0542E", "#E8CFA8", 0.5f, 17, 0, 0, 0, 1); jupiterLook.tilt = 3.1f; var saturnLook = Look("#A88A5E", "#E8D5A6", "#C9AE7E", "#F0DDB0", 0.55f, 29, 0, 0, 0, 0.55f); saturnLook.tilt = 26.7f; saturnLook.rings = new Vector2(1.24f, 2.27f);
            var uranusLook = Look("#8FC4CC", "#B4DCE0", "#A0D0D6", "#B8E8F0", 0.65f, 41, 0, 0, 0, 0.12f); uranusLook.tilt = 97.8f; var neptuneLook = Look("#4E7EC0", "#86B4E4", "#A8CCF0", "#8FC0FF", 0.7f, 47, 0, 0, 0, 0.35f); neptuneLook.tilt = 28.3f;
            var mercury = Known("Mercury", "mercury", "Mercury", 0.387, 88.0, 0.0553, 0.383, 0.206, 60, 25, false, 4222.6f, "Grey, cratered and stripped. The great collectors on its day side went dark in one afternoon, and nobody has been sent to look.", "How much ice lies in its polar craters.", round + " The collectors are fiction.", Look("#4A4642", "#8C8478", "#A89E90", "#FFFFFF", 0, 5, 1, 0.3f));
            var venus = Known("Venus", "venus", "Venus", 0.723, 224.7, 0.815, 0.949, 0.007, 124, -70, false, 2802, "Cloud from pole to pole, and an oven under it. Even the company towns gave up on Venus.", "Whether its volcanoes are active today is still being studied.", round, Look("#B89A62", "#EAD9A8", "#D8C088", "#FFF0C0", 0.9f, 9, 0, 0, 0, 0.35f));
            var earth = Known("Earth", "earth", "Earth", 1, 365.2, 1, 1, 0.017, 130, 160, false, 24, "Nine billion people were promised an assistant that would never lie to them. Three networks were burned to get rid of it, and the cities never quite recovered. From here you still see the lights. Fewer every year.", "What goes on under the clouds. The Cordon says it does not know either.", round + " Its history after our own time is fiction. Nobody lands: that is the law, and there is no port.", earthLook);
            var moon = Known("Moon", "moon", "The Moon", 0.00257, 27.3, 0.0123, 0.273, 0.055, 35, 40, false, 655.7f, "The first place anybody built away from home. The old mirrors still face Earth.", "Nothing that matters to a pilot.", "Its distance to Earth is compressed, like everything else.", Look("#5C5A58", "#A29E98", "#C2BEB6", "#FFFFFF", 0, 13, 1, 0.2f)); if (moon.parent != earth) { moon.parent = earth; moon.moonOrbitKm = 470; EditorUtility.SetDirty(moon); }
            var red = Known("Mars", "mars", "Mars", 1.52, 687.0, 0.107, 0.532, 0.094, 85, 118, false, 24.7f, "Rust, dust and old barracks. The companies left Mars when Earth stopped paying. Most of the people did not have the fare.", "Whether anything ever lived there.", round, Look("#6E3420", "#C07A4C", "#D89A6A", "#E8A878", 0.28f, 7, 0.6f, 0.65f, 0.35f));
            var jupiter = Known("Jupiter", "jupiter", "Jupiter", 5.20, 4331, 317.8, 11.21, 0.049, 420, -30, true, 9.9f, "The largest of them. The helium barges are still in orbit, tied together, empty.", "What its core is made of.", round + " The barges are fiction.", jupiterLook);
            var saturn = Known("Saturn", "saturn", "Saturn", 9.57, 10747, 95.2, 9.45, 0.052, 350, 75, true, 10.7f, "Pilots who have never been to Sol know this one from the backs of playing cards.", "How old the rings are.", round, saturnLook);
            var uranus = Known("Uranus", "uranus", "Uranus", 19.17, 30589, 14.5, 4.01, 0.047, 190, -120, true, 17.2f, "Lies on its side and is seldom visited.", "Why it is tipped over.", round, uranusLook);
            var neptune = Known("Neptune", "neptune", "Neptune", 30.18, 59800, 17.1, 3.88, 0.010, 185, 10, true, 16.1f, "The last planet. The first folding drive was tested out here, far away from anybody who could have objected.", "What drives its winds.", round + " The test is fiction.", neptuneLook);
            var breakers = Port("Sol/Ceres Breakers", "breakers", "Ceres Breakers", "SHIPBREAKING YARD", 503, s =>
            {
                s.description = "A yard in the belt, in the company of Ceres. It cuts up the fleet that carried people out of Sol and sells the pieces to their grandchildren."; InBelt(s, 3661, 96); s.environment = orbital; s.layout = "breakers"; s.kitStyle = "breaker"; s.administration = "Breakers is a cooperative of 340. We cut hulls. Some of them are ours by law and some by patience.\n\nIf you find a working machine from before the networks fell, do not switch it on in here. Bring it to the bench with its battery out. We are not superstitious. We have simply read the accident reports.";
                s.left = new[] { Desk(ServiceKind.Commodities, "Marek Oyelaran", 4, false, "Plate, wire, boards, and a piano, if you know somebody. We need food more than we need money."), View, Desk(ServiceKind.Engineer, "Tove Castellanos", 1, false, "Second hand, tested, no papers. If it was good enough for the evacuation it is good enough for you."), Machines, View };
                s.right = new[] { Machines, Desk(ServiceKind.Mining, "Ilse Baptiste", 5, false, "The belt is thin here. People expect a wall of rocks and find a lot of nothing. I sell charts."), Desk(ServiceKind.Freight, "Amadou Kerr", 0, true, "Everything on this board goes away from here. That tells you something about the place."), View, Machines };
                s.market = new[] { K("metals", 150, 420, 6, 0.5f), K("electronics", 40, 130, 1.4f, 0.2f), K("shielding", 40, 140, 1.5f, 0), K("relics", 14, 50, 0.5f, 0), K("ore", 60, 220, 3, 0.5f), K("food", 60, 180, 0, 3.0f), K("water", 60, 200, 1, 2.6f), K("energy_cells", 60, 190, 0, 2.4f), K("machinery", 24, 80, 0, 1.0f), K("pharma", 14, 46, 0, 0.6f) };
            });
            var meridian = Port("Sol/Meridian Cordon", "meridian", "Meridian Cordon", "QUARANTINE STATION", 509, s =>
            {
                s.description = "The customs post that keeps Earth in and visitors out. What does come up is searched, stamped and sold."; Around(s, earth, 235, 52, 12, -74); s.environment = orbital; s.layout = "cordon"; s.kitStyle = "cordon"; s.shipPrices = 1.08f; s.administration = "You are above Earth. You will not land. No beacon answers, no pad is lit, and the Cordon will not come to fetch you.\n\nHistory, for the form: first we were helped. Then we were managed. The first three networks were shut down by hand, by people who did not come back from doing it. The fourth is ours and it is slow, and that is how we like it.\n\nAnything that offers advice without being asked is to be reported at this desk.";
                s.left = new[] { Desk(ServiceKind.Administration, "Inspector Noor Vasquez", 6, true, "Papers. Purpose of visit. Has anything aboard your ship ever spoken to you first?"), View, Desk(ServiceKind.Commodities, "Callum Adeyemi", 0, false, "Relics with a certificate. Without a certificate I never saw them, and neither did you."), View, Desk(ServiceKind.Mercenary, "Major Edda Sorrel", 3, true, "People run the Cordon in both directions. I pay for either."), Machines };
                s.right = new[] { View, Desk(ServiceKind.Freight, "Pilar Nakagawa", 5, true, "Relief goods come in, sealed crates go out. I do not discuss the crates."), Machines, Desk(ServiceKind.ShipBroker, "Dmitri Hale", 2, false, "Impounded hulls, mostly. Previous owners will not be calling."), View, View };
                s.market = new[] { K("relics", 26, 80, 1.3f, 0), K("pharma", 24, 80, 0, 1.2f), K("food", 120, 340, 0, 6), K("electronics", 40, 120, 0, 1.6f), K("energy_cells", 90, 260, 0, 4), K("water", 70, 200, 0, 2.6f), K("cultures", 20, 70, 0, 1.0f), K("shielding", 30, 100, 0, 0.8f), K("metals", 60, 200, 2, 0.5f) };
            });
            var hellas = Port("Sol/Hellas Depot", "hellas", "Hellas Depot", "SURFACE DEPOT", 521, s =>
            {
                s.description = "Barracks, a landing ground and a refinery nobody has closed down, on the floor of the deepest valley on Mars."; On(s, red, 38, 24); s.environment = mars; s.layout = "marsport"; s.kitStyle = "barrack"; s.administration = "Hellas lies lower than anywhere else on Mars, so we have the thickest air there is. You still cannot breathe it. Please stop asking.\n\nThe companies built this for six thousand. We are nine hundred, and we have all kept our own keys. The day is 24 hours and 40 minutes long. Everybody here is always slightly late, and nobody minds.";
                s.left = new[] { View, Desk(ServiceKind.Commodities, "Beatriz Lund", 1, false, "Rare earths from the old pits. Nitrogen, if you have any, at nearly any price: the tomatoes breathe it."), Machines, Desk(ServiceKind.Administration, "Old Kwame Ferreira", 6, true, "Sit down. You have the look of somebody who has never seen a blue sunset."), View };
                s.right = new[] { Desk(ServiceKind.Engineer, "Yara Lindgren", 5, false, "Dust in the bearings. It is always dust in the bearings."), View, Desk(ServiceKind.Freight, "Jonah Petrescu", 4, true, "Everything we want is on the other side of the Cordon, and the forms are in triplicate."), Machines, View };
                s.market = new[] { K("rare_earths", 60, 190, 2.2f, 0.1f), K("ore", 80, 260, 4, 1), K("relics", 10, 36, 0.3f, 0), K("volatiles", 40, 130, 0, 2.0f), K("food", 70, 200, 0.5f, 3), K("water", 60, 180, 0.8f, 2.6f), K("energy_cells", 60, 180, 0.4f, 2.4f), K("machinery", 24, 80, 0, 1.0f), K("cultures", 16, 56, 0, 0.7f) };
            });
            var sol = Data<StarSystemDefinition>("Sol/System", s =>
            {
                s.id = "sol"; s.displayName = "Sol"; s.starClass = "YELLOW DWARF"; s.kmPerAU = 2200; s.orbitPower = 0.5; s.star = sun; s.planets = new[] { mercury, venus, earth, moon, red, jupiter, saturn, uranus, neptune }; s.sites = new[] { breakers, meridian, hellas }; s.arrivalSite = meridian; s.arrivalOffsetKm = new Vector3(-26, 12, 62);
                s.belt = new BeltDefinition { displayName = "Main belt", orbitKm = 3661, halfWidthKm = 190, halfHeightKm = 16, seed = 1801, mixture = new BeltMixture { stony = 3, stonyIron = 1, metallic = 1, carbonaceous = 4, icy = 1 }, description = "The real asteroid belt between Mars and Jupiter, 2.1 to 3.3 astronomical units from the Sun. The game shows it far denser than it is." };
                s.description = "Eight planets, one of them famous. Humanity began here and mostly left. What remains lives on salvage, relief goods and memory."; s.purpose = "SALVAGE AND RELICS"; s.economy = "Cuts up old fleets for metal and boards, mines rare earths on Mars, and sells what is left of Earth. Cannot feed itself."; s.people = "Nobody has counted since the third network"; s.danger = "Patrols around Earth are strict. Scavengers work the belt, and they do not like company.";
                s.lightColor = new Color(1, 0.975f, 0.93f); s.lightIntensity = 2.7f; s.lightReferenceKm = 2200; s.traffic = T(3, 2, 3, 2);
            });

            // ======== Alpha Centauri: money and ships
            var pc = new PlanetSource { folder = "Alpha Centauri", id = "proxima", name = "Proxima", url = Archive + "Proxima%20Centauri", source = "Suarez Mascareno et al. 2025 (planet b first reported by Anglada-Escude et al. 2016)." + Velocity };
            var proxima = Sun("Alpha Centauri", "proxima", "Proxima Centauri", "M5.5 V", 2900, 0.1221, 0.141, 1.30119, 217.3934657, -62.6761821, 206, pc.url, "NASA Exoplanet Archive.", "The nearest star to the Sun, small, red and quick to flare. Its two bright companions, Alpha Centauri A and B, are the closest pair of lamps in the sky.", "Whether its orbit around the pair is exactly as computed: one turn takes about half a million years.");
            var pd = World(pc, "d", 0.02881, 0.00017, 5.12338, 0.00035, 0.26, 0.038, 0, 0.70, 88, 210, "A quarter of an Earth at least, close to the fire. Imagined as pale stone, baked and cracked.", Look("#6A4A38", "#C8A284", "#E8CDB0", "#FFB890", 0.1f, 101, 0.6f, 0.6f));
            var pb = World(pc, "b", 0.04848, 0.00029, 11.18465, 0.00053, 1.055, 0.055, 0, 1.02, 128, -35, "The first world people went to, because it was the nearest. Imagined with a frozen night side, a wide belt of twilight and grey seas in it.", Ocean(Look("#4C4038", "#9C8468", "#1C3440", "#D8A888", 0.6f, 107, 0.15f, 0.6f, 0.6f), 0.4f, 0.4f, 0.35f));
            var exchange = Port("Alpha Centauri/Proxima Exchange", "exchange", "Proxima Exchange", "TRADE STATION", 541, s =>
            {
                s.description = "The oldest port outside Sol and still the busiest. Eleven stars keep an account here."; Around(s, pb, 214, 58, 10, -74); s.environment = orbital; s.layout = "exchange"; s.kitStyle = "exchange"; s.spread = 0.05f; s.administration = "Forty-one thousand people, nine languages, one clock. The Exchange does not make anything worth mentioning. It knows who does, and who is short of it.\n\nPrices here move less than elsewhere, because the stores are large and everybody is watching. The two bright stars in the long window are Alpha Centauri A and B. No, there is no port there. Yes, people ask every day.";
                s.left = new[] { View, Desk(ServiceKind.Commodities, "Priya Vandermeer", 1, false, "Everything, at a fair price. If you want an unfair one, there are ten other stars."), View, Desk(ServiceKind.ShipBroker, "Lucien Abara", 2, false, "The yard builds them, I sell them. Walk around her once before you sign."), Machines, Desk(ServiceKind.Mercenary, "Commander Ute Salazar", 3, true, "Insurance is cheaper than bravery. I sell both."), View };
                s.right = new[] { Desk(ServiceKind.Administration, "Emeka Lindahl", 6, true, "Welcome to the middle of everything."), View, Desk(ServiceKind.Freight, "Saoirse Kimura", 5, true, "Wherever you are going, somebody has a box that should be there already."), View, Desk(ServiceKind.Engineer, "Matthias Obi", 4, false, "Full catalogue, no waiting. You pay for the no waiting."), Machines, View };
                s.market = new[] { K("food", 220, 700, 5, 7), K("electronics", 90, 300, 1.6f, 1.6f), K("machinery", 60, 200, 0.4f, 1.0f), K("pharma", 50, 170, 0.8f, 1.0f), K("metals", 160, 520, 0, 1.5f), K("energy_cells", 200, 640, 4, 7), K("relics", 20, 70, 0, 0.9f), K("cultures", 24, 90, 0, 0.7f), K("platinoids", 20, 80, 0, 0.6f), K("water", 160, 480, 6, 6) };
            });
            var keelhaven = Port("Alpha Centauri/Keelhaven Yards", "keelhaven", "Keelhaven Yards", "SHIPYARD", 547, s =>
            {
                s.description = "Four slips above Proxima d. Two of every three ships you have ever met were laid down here."; Around(s, pd, 176, -48, 8, -70); s.environment = orbital; s.layout = "yards"; s.kitStyle = "slipway"; s.shipPrices = 0.88f; s.administration = "Yard prices are yard prices: no dealer, no polish, no return. The hull on the slip is not for sale, and please do not fly between the arches. The last pilot who tried is in the visitors' book, twice.\n\nWe eat metal. If you have plate, we have money.";
                s.left = new[] { Desk(ServiceKind.ShipBroker, "Hanne Okonjo", 2, false, "Straight off the slip. Smells of paint, flies like a promise."), View, Desk(ServiceKind.Engineer, "Baptiste Moreau", 4, false, "I do not repair ships. I finish them."), Machines, View };
                s.right = new[] { View, Desk(ServiceKind.Commodities, "Ragnhild Souza", 1, false, "Metal, machinery, magnets. We sell hull plate, and scrap for whoever still melts scrap."), Machines, Desk(ServiceKind.Freight, "Tariq Bloom", 5, true, "Parts are late. Parts are always late. Be the exception."), View };
                s.market = new[] { K("shielding", 90, 260, 3.2f, 0.4f), K("nickel_iron", 60, 220, 2.4f, 0), K("metals", 260, 700, 0, 10), K("machinery", 50, 160, 0, 2.4f), K("electronics", 50, 160, 0, 2.0f), K("rare_earths", 30, 100, 0, 1.0f), K("volatiles", 40, 130, 0, 1.4f), K("food", 70, 200, 0, 3.0f), K("energy_cells", 80, 240, 2, 4.4f) };
            });
            var centauri = Data<StarSystemDefinition>("Alpha Centauri/System", s =>
            {
                s.id = "alphacen"; s.displayName = "Alpha Centauri"; s.starClass = "RED DWARF"; s.kmPerAU = 45000; s.star = proxima; s.planets = new[] { pd, pb }; s.sites = new[] { exchange, keelhaven }; s.arrivalSite = exchange; s.arrivalOffsetKm = new Vector3(20, 10, 48);
                s.farSuns = new[] { new FarSun { displayName = "Alpha Centauri A", rightAscensionDeg = 219.9204103, declinationDeg = -60.8351471, distanceLightYears = 4.344, temperatureK = 5748, absoluteMagnitude = 4.38 }, new FarSun { displayName = "Alpha Centauri B", rightAscensionDeg = 219.9304, declinationDeg = -60.8351471, distanceLightYears = 4.344, temperatureK = 5154, absoluteMagnitude = 5.71 } };
                s.description = "Three stars, one of them close enough to live by. The ports are at Proxima; the two bright ones are a fifth of a light-year away."; s.purpose = "TRADE AND SHIPYARDS"; s.economy = "Buys and sells for everybody. The yards turn metal, machinery and magnets into ships, and cannot get enough of any of them."; s.people = "About ninety thousand"; s.danger = "Well guarded. Pickpockets do better than pirates.";
                s.lightColor = new Color(1, 0.76f, 0.57f); s.lightIntensity = 2.3f; s.lightReferenceKm = 2182; s.traffic = T(6, 0, 3, 1);
            });

            // ======== Lalande 21185: ice and ore out of the dark
            var la = new PlanetSource { folder = "Lalande 21185", id = "lalande", name = "Lalande 21185", url = Archive + "GJ-411", source = "Hurt et al. 2022 (first reported by Diaz et al. 2019)." + Velocity };
            var lalande = Sun("Lalande 21185", "lalande", "Lalande 21185", "M1.5 V", 3719, 0.3899, 0.3685, 8.3044 / Ly, 165.834471, 35.972317, 100, la.url, "NASA Exoplanet Archive; distance from the Gaia DR3 parallax of 392.75 milliarcseconds.", "An old, quiet, orange-red dwarf, one of the brightest in the skies of its neighbours.", "A third planet has been suggested and not confirmed. It is not in the game.");
            var lb = World(la, "b", 0.07879, 0.00056, 12.9394, 0.0014, 2.69, 0.19, 0.063, 1.4, 118, 130, "At least two and a half Earths, and hot. Imagined under a lid of brown cloud.", Look("#5A3E2C", "#A87E58", "#C8A070", "#E0A878", 0.7f, 121, 0.1f, 0.7f));
            var lc = World(la, "c", 2.94, 0.14, 2946, 210, 13.6, 2.4, 0.132, 3.9, 210, -50, "Eight years to an orbit, at the edge of the light. Imagined as a cold, banded blue-grey.", Look("#3C5064", "#90A8B4", "#C4D0D4", "#A8C8D8", 0.65f, 127, 0, 0, 0, 0.7f), "Hurt et al. 2022 (first reported by Rosenthal et al. 2021)." + Velocity, null, null, 16);
            var tally = Port("Lalande 21185/Deep Tally", "deeptally", "Deep Tally", "ICE STATION", 557, s =>
            {
                s.description = "Tanks and drills on a dark rock, half way between two planets and a long way from both. Half of the water drunk around eleven stars was once frozen here."; InBelt(s, 3400, 20); s.environment = orbital; s.layout = "deepice"; s.kitStyle = "tally"; s.administration = "Deep Tally counts tonnes. Everything else we leave to other people.\n\nIce comes in on that side, water goes out on this one, and in between there are 160 of us with cold hands. The star gives a tenth of what Earth gets, so please close the inner door. It is not a rule. It is a request, and we remember faces.";
                s.left = new[] { Desk(ServiceKind.Commodities, "Sigrid Mbeki", 1, false, "Water by the tank, gases by the rack. Bring something that grew in soil and I will weep."), Machines, View, Desk(ServiceKind.Mining, "Otto Navarro", 4, false, "White rocks are ice. Black rocks are worth more. New people always cut the white ones."), Machines };
                s.right = new[] { View, Desk(ServiceKind.Freight, "Leila Strand", 0, true, "Heavy, cheap and a long way to go. Everybody needs it, nobody wants to carry it."), Desk(ServiceKind.Mercenary, "Gus Romero", 3, true, "Claim jumpers. Again."), Machines, View };
                s.market = new[] { K("water", 420, 1100, 24, 3), K("volatiles", 110, 320, 4.6f, 0.4f), K("ore", 200, 560, 10, 1), K("nickel_iron", 60, 200, 1.6f, 0), K("food", 60, 170, 0, 2.6f), K("energy_cells", 90, 280, 0, 4.0f), K("machinery", 30, 100, 0, 1.4f), K("pharma", 14, 50, 0, 0.5f), K("electronics", 16, 56, 0, 0.5f) };
            });
            var lal = Data<StarSystemDefinition>("Lalande 21185/System", s =>
            {
                s.id = "lalande"; s.displayName = "Lalande 21185"; s.starClass = "RED DWARF"; s.kmPerAU = 4000; s.orbitPower = 0.5; s.star = lalande; s.planets = new[] { lb, lc }; s.sites = new[] { tally }; s.arrivalSite = tally; s.arrivalOffsetKm = new Vector3(-14, 9, 40);
                s.belt = new BeltDefinition { displayName = "The Tally", orbitKm = 3400, halfWidthKm = 85, halfHeightKm = 11, seed = 2118, mixture = new BeltMixture { stony = 1, metallic = 1, carbonaceous = 3, icy = 5 }, description = "A fictional ring of ice and dark rock in the wide gap between the two known planets." };
                s.description = "A hot world, a cold giant, and a great deal of ice in between."; s.purpose = "ICE AND RAW MATERIALS"; s.economy = "Water, gases and ore by the shipload. Grows nothing, builds nothing, and is always short of power."; s.people = "A few hundred"; s.danger = "Claims are disputed, sometimes with cannons. One patrol for the whole belt.";
                s.lightColor = new Color(1, 0.86f, 0.70f); s.lightIntensity = 2.1f; s.lightReferenceKm = 3400; s.traffic = T(2, 4, 1, 2);
            });

            // ======== Gliese 887: heavy industry
            var ga = new PlanetSource { folder = "Gliese 887", id = "gj887", name = "Gliese 887", url = Archive + "GJ%20887", source = "Hartogh et al. 2026 (b and c first reported by Jeffers et al. 2020)." + Velocity };
            var g887 = Sun("Gliese 887", "gj887", "Gliese 887", "M1 V", 3688, 0.495, 0.468, 3.28679, 346.5027573, -35.8473489, 360, ga.url, "NASA Exoplanet Archive.", "A large, calm red dwarf. The foundries were built here because it does not flare often, and says so in the brochure.", "Its age is not known well.");
            var ge = World(ga, "e", 0.0417, 0.0014, 4.4249, 0.00014, 1.46, 0.19, 0, 1.12, 98, 80, "Innermost and smallest. Imagined as slag: black plains with seams that have not cooled.", Look("#262224", "#5A4A44", "#FF7030", "#FFA070", 0.12f, 131, 0.4f, 0.7f, 0, 0, 0.35f));
            var gb = World(ga, "b", 0.0683, 0.0022, 9.2619, 0.0005, 3.9, 0.5, 0.14, 1.6, 122, -95, "Heavy and hot. Imagined under yellow haze.", Look("#6A5630", "#C8AC68", "#E8D8A0", "#F0D090", 0.7f, 137, 0.1f, 0.6f));
            var gc = World(ga, "c", 0.121, 0.004, 21.784, 0.004, 6.5, 1.0, 0.17, 2.1, 146, 25, "Six and a half Earths at least. Imagined as a deep, cloudy world without a coast. Ninefold Works turns above it.", Ocean(Look("#38505A", "#7E98A0", "#1E3E4C", "#A8C8D0", 0.8f, 139, 0, 0.3f, 0.2f), 0.85f, 0.62f, 0), null, null, "Rock or deep atmosphere: nobody knows, so nobody lands. The game assumes one face always towards the star.");
            var gd = World(ga, "d", 0.212, 0.007, 50.77, 0.05, 6.1, 1.4, 0, 2.0, 142, 165, "The outermost of the four, in a kinder light. Imagined in rust and cream. Crucible Row burns above its evening side.", Look("#6E4630", "#C89A74", "#EAD6BC", "#E8B890", 0.65f, 149, 0.1f, 0.5f, 0.35f), null, null, "Rock or deep atmosphere: nobody knows, so nobody lands. The game assumes one face always towards the star.");
            var crucible = Port("Gliese 887/Crucible Row", "crucible", "Crucible Row", "ORBITAL FOUNDRY", 563, s =>
            {
                s.description = "Four furnaces that have not been cold for sixty years. Every ship brings ore, and every ship leaves with ingots."; Around(s, gd, 258, 40, 11, -76); s.environment = orbital; s.layout = "crucible"; s.kitStyle = "furnace"; s.administration = "Shift change every six hours. When the horn sounds, stand against the wall and let eleven hundred people go past you.\n\nWe smelt more metal than all the other systems together. There is no belt in this one. Every tonne of ore was carried here through folded space by somebody like you, so be kind to the scales, and they will be kind to you.";
                s.left = new[] { Machines, Desk(ServiceKind.Commodities, "Ferro Dahlgren", 4, false, "Ore. Nickel. More ore. The furnaces do not take weekends."), Machines, Desk(ServiceKind.Mining, "Amara Kowalczyk", 5, false, "No belt here, so I do not sell claims. I buy what other people's claims gave."), View };
                s.right = new[] { Desk(ServiceKind.Freight, "Stellan Achebe", 0, true, "Loads in, loads out. The board never sleeps and neither do I."), View, Desk(ServiceKind.Engineer, "Ximena Holt", 1, false, "Reactors, big engines, armour. If it is heavy, I like it."), Machines, Desk(ServiceKind.Administration, "Piet Nwosu", 6, true, "Ear protection is on the hook. The hook is for the ear protection.") };
                s.market = new[] { K("metals", 420, 1100, 20, 2), K("shielding", 60, 180, 1.4f, 0.2f), K("ore", 420, 1100, 0, 15), K("nickel_iron", 180, 520, 0, 5), K("energy_cells", 160, 480, 0, 6), K("volatiles", 80, 240, 0, 2.8f), K("water", 120, 340, 0, 4), K("food", 110, 320, 0, 5), K("machinery", 40, 130, 0, 1.2f) };
            });
            var ninefold = Port("Gliese 887/Ninefold Works", "ninefold", "Ninefold Works", "MACHINE WORKS", 569, s =>
            {
                s.description = "Six assembly halls that turn ingots into pumps, drives, looms and presses. The number in the name is a long story about a contract."; Around(s, gc, 262, -56, 10, -72); s.environment = orbital; s.layout = "works"; s.kitStyle = "assembly"; s.administration = "If a machine anywhere on the lanes has a plate with a nine on it, it was made within two hundred metres of where you are standing.\n\nWe do not use thinking machines to make machines. It costs us a fifth of our output. We regard it as cheap.";
                s.left = new[] { Desk(ServiceKind.Commodities, "Noemi Falk", 1, false, "Machinery, crated and greased. Metal in, please. Magnets in, please, please."), View, Machines, Desk(ServiceKind.Engineer, "Arvid Mensah", 4, false, "Racks, recovery gear, cutters. Built downstairs, fitted upstairs."), View };
                s.right = new[] { View, Desk(ServiceKind.Freight, "Colette Ibarra", 5, true, "Eleven systems are waiting for spare parts. Ten of them write letters."), View, Machines, Desk(ServiceKind.ShipBroker, "Isak Tembo", 2, false, "Haulers. I do not see why anybody would want another kind.") };
                s.market = new[] { K("machinery", 160, 460, 6.4f, 0.4f), K("electronics", 60, 190, 1.8f, 0.6f), K("metals", 260, 720, 0, 9), K("rare_earths", 50, 160, 0, 2.0f), K("platinoids", 24, 80, 0, 0.8f), K("energy_cells", 90, 280, 0, 3.4f), K("food", 90, 260, 0, 4), K("water", 70, 200, 0, 2.4f), K("cultures", 12, 44, 0, 0.3f) };
            });
            var sys887 = Data<StarSystemDefinition>("Gliese 887/System", s =>
            {
                s.id = "gliese887"; s.displayName = "Gliese 887"; s.starClass = "RED DWARF"; s.kmPerAU = 26000; s.star = g887; s.planets = new[] { ge, gb, gc, gd }; s.sites = new[] { crucible, ninefold }; s.arrivalSite = crucible; s.arrivalOffsetKm = new Vector3(22, 8, 52);
                s.description = "Four heavy worlds, and the furnaces that feed on everybody else's rocks."; s.purpose = "HEAVY INDUSTRY"; s.economy = "Smelts ore into metal and metal into machines. Has no belt of its own, and imports every tonne it melts."; s.people = "About sixty thousand"; s.danger = "Busy and patrolled. Hijackers wait where the loaded freighters come out.";
                s.lightColor = new Color(1, 0.83f, 0.66f); s.lightIntensity = 2.5f; s.lightReferenceKm = 5512; s.traffic = T(6, 0, 2, 2);
            });

            // ======== Gliese 1061: gardens
            var gs = new PlanetSource { folder = "Gliese 1061", id = "gj1061", name = "Gliese 1061", url = Archive + "GJ-1061", source = "Dreizler et al. 2025 (first reported by Dreizler et al. 2020)." + Velocity };
            var g1061 = Sun("Gliese 1061", "gj1061", "Gliese 1061", "M5.5 V", 2953, 0.12, 0.156, 3.67278, 54.0032486, -44.5143104, 305, gs.url, "NASA Exoplanet Archive.", "Small and red, and quiet for its kind. Its third planet stands where water could be liquid.", "How strongly it flared when it was young.");
            var sb = World(gs, "b", 0.021, 0.0006, 3.2073, 0.0002, 1.11, 0.11, 0.05, 1.03, 100, -140, "Close and scorched. Imagined with a cracked, sulphur-yellow face.", Look("#5A4A28", "#B89C58", "#F0DC98", "#F0D090", 0.15f, 151, 0.4f, 0.7f));
            var sc = World(gs, "c", 0.0342, 0.0009, 6.6821, 0.0008, 1.81, 0.13, 0.02, 1.2, 112, 60, "Nearly two Earths and too warm for comfort. Imagined under steam.", Ocean(Look("#6A5648", "#B49C88", "#5A5048", "#F0D0B8", 0.85f, 157, 0.1f, 0.4f), 0.1f, 0.75f, 0));
            var sd = World(gs, "d", 0.054, 0.002, 13.066, 0.002, 1.67, 0.17, 0.04, 1.17, 116, 190, "The one people hope for. Imagined with seas along the twilight and rain that never quite stops. The air would kill you, politely.", Ocean(Look("#33403A", "#7C7460", "#1A343C", "#C8B0A0", 0.85f, 163, 0.05f, 0.55f, 0.55f), 0.55f, 0.5f, 0.12f), null, null, "Rocky, one side always towards the star, with air and water. The first two are likely, the last two are a hope.");
            var garden = Port("Gliese 1061/Greenhouse Shore", "greenshore", "Greenhouse Shore", "RESEARCH COLONY", 577, s =>
            {
                s.description = "Glass gardens on a black beach. The seed banks of eleven systems are kept here, and most of the medicine begins here."; On(s, sd, 58, 26); s.environment = shore; s.layout = "greenhouse"; s.kitStyle = "garden"; s.administration = "The star does not move. It has been a quarter to four in the afternoon here for some billions of years, and you will find that people linger.\n\nPlease walk through the foot bath. Then through the other foot bath. What we grow has never met what you carry, and one of the two would lose.\n\nDo not take off your mask outside. The view is not worth it, although people disagree.";
                s.left = new[] { View, Desk(ServiceKind.Commodities, "Dr. Mireille Osman", 1, false, "Food, medicine, living cultures. Keep the green cases upright and talk to them a little."), View, Desk(ServiceKind.Administration, "Anselm Rautio", 6, true, "Foot bath. Both of them. Thank you."), View };
                s.right = new[] { Desk(ServiceKind.Freight, "Zofia Mendes", 0, true, "Half of this is alive. Please read the word urgent as if I had shouted it."), View, Machines, Desk(ServiceKind.Engineer, "Kofi Bergstrom", 4, false, "Pumps are my trade. Ships are only pumps with ambitions."), View };
                s.market = new[] { K("food", 260, 720, 15, 1.5f), K("cultures", 70, 200, 3.2f, 0.2f), K("pharma", 60, 180, 2.4f, 0.3f), K("water", 120, 340, 5, 2), K("machinery", 40, 130, 0, 1.6f), K("electronics", 40, 130, 0, 1.4f), K("energy_cells", 90, 260, 0.5f, 4.2f), K("volatiles", 50, 160, 0, 1.8f), K("shielding", 24, 80, 0, 0.6f) };
            });
            var sys1061 = Data<StarSystemDefinition>("Gliese 1061/System", s =>
            {
                s.id = "gliese1061"; s.displayName = "Gliese 1061"; s.starClass = "RED DWARF"; s.kmPerAU = 60000; s.star = g1061; s.planets = new[] { sb, sc, sd }; s.sites = new[] { garden }; s.arrivalSite = garden; s.arrivalOffsetKm = new Vector3(8, 72, 58);
                s.description = "Three small worlds around a red ember. On the third, people have planted gardens."; s.purpose = "BIOTECHNOLOGY"; s.economy = "Feeds its neighbours and supplies their medicine. Needs pumps, boards and power, and gases for the soil."; s.people = "About twelve thousand"; s.danger = "Quiet. The colony frowns on weapons, and so far that has been enough.";
                s.lightColor = new Color(1, 0.77f, 0.58f); s.lightIntensity = 2.4f; s.lightReferenceKm = 3240; s.traffic = T(3, 0, 1, 0);
            });

            // ======== YZ Ceti: living beside a flare star
            var yz = new PlanetSource { folder = "YZ Ceti", id = "yzceti", name = "YZ Ceti", url = Archive + "YZ+Cet", source = "Stock et al. 2020 (first reported by Astudillo-Defru et al. 2017)." + Velocity };
            var yzStar = Sun("YZ Ceti", "yzceti", "YZ Ceti", "M4.5 V", 3151, 0.142, 0.157, 3.71207, 18.1330792, -16.9962434, 440, yz.url, "NASA Exoplanet Archive.", "A flare star. Most hours it is a red lamp. Then, for some minutes, it is something else.", "Radio bursts suggest that its innermost planet disturbs its magnetic field. This is still being studied.");
            var yb = World(yz, "b", 0.01634, 0.00035, 2.02087, 0.00007, 0.70, 0.09, 0.06, 0.90, 92, 35, "Two days to a year, inside the reach of the flares. Imagined as bare iron with fires in it.", Look("#2C1E1C", "#6E4436", "#FF5418", "#FF8050", 0.15f, 167, 0.5f, 0.7f, 0, 0, 0.6f));
            var yc = World(yz, "c", 0.02156, 0.00046, 3.05989, 0.0001, 1.14, 0.11, 0, 1.04, 104, 175, "Imagined as glassy, dark and scarred.", Look("#38302E", "#8A6E5A", "#C89470", "#FFB088", 0.05f, 173, 0.85f, 0.5f));
            var yd = World(yz, "d", 0.02851, 0.00061, 4.65626, 0.00028, 1.09, 0.12, 0.07, 1.02, 102, -75, "The outermost of three, and still closer than anybody should live. Flarewall is dug into its plains.", Look("#3A3436", "#9A8470", "#B8703C", "#FFFFFF", 0, 179, 0.75f, 0.6f));
            var flarewall = Port("YZ Ceti/Flarewall", "flarewall", "Flarewall", "SHIELDED VAULT", 587, s =>
            {
                s.description = "A power station and a tile works under two metres of rock. It catches flares for a living."; On(s, yd, 52, 22); s.environment = glare; s.layout = "vault"; s.kitStyle = "vault"; s.administration = "White lamp: go about your day. Amber lamp: be indoors. Red lamp: go down one more floor and count your children.\n\nWhen the star flares, the collectors take in more in ten minutes than in the week before. We have built our whole economy on being hit in the face. The tiles we make have been tested by the only laboratory that matters. It is outside, and it is awake.";
                s.left = new[] { Machines, Desk(ServiceKind.Commodities, "Ingrid Sato", 0, false, "Cells and tiles, and both have been through worse than you have."), Machines, Desk(ServiceKind.Administration, "Warden Tobias Eze", 6, true, "What colour is the lamp? You should always know what colour the lamp is."), View };
                s.right = new[] { Desk(ServiceKind.Engineer, "Lotte Zhang", 5, false, "Shields. Armour. Hardened everything. I will not sell you a scanner without a cover."), Machines, View, Desk(ServiceKind.Freight, "Ruy Hansson", 4, true, "Departures are when the lamp says so."), Machines };
                s.market = new[] { K("energy_cells", 380, 960, 22, 2, 0.07f), K("shielding", 150, 420, 5.4f, 0.4f), K("food", 60, 180, 0, 2.6f), K("water", 70, 210, 0, 2.8f), K("metals", 80, 260, 0, 2.6f), K("rare_earths", 34, 110, 0, 1.1f), K("platinoids", 20, 66, 0, 0.6f), K("pharma", 36, 110, 0, 1.6f), K("volatiles", 30, 96, 0, 1.0f) };
            });
            var sysYz = Data<StarSystemDefinition>("YZ Ceti/System", s =>
            {
                s.id = "yzceti"; s.displayName = "YZ Ceti"; s.starClass = "FLARE STAR"; s.kmPerAU = 100000; s.star = yzStar; s.planets = new[] { yb, yc, yd }; s.sites = new[] { flarewall }; s.arrivalSite = flarewall; s.arrivalOffsetKm = new Vector3(-10, 66, 60);
                s.description = "Three small worlds in the arms of a star that loses its temper."; s.purpose = "ENERGY AND SHIELDING"; s.economy = "Charges cells from flares and bakes the tiles that survive them. Buys metal, magnets, food, and medicine against the dose."; s.people = "About three thousand, underground"; s.danger = "The star itself. Smugglers like it here, because nobody else flies on an amber lamp.";
                s.lightColor = new Color(1, 0.79f, 0.60f); s.lightIntensity = 3.0f; s.lightReferenceKm = 2851; s.traffic = T(2, 0, 1, 1);
            });

            // ======== Teegarden's Star: the end of the road
            var tg = new PlanetSource { folder = "Teegarden's Star", id = "teegarden", name = "Teegarden's Star", url = Archive + "Teegarden%20d", source = "Dreizler et al. 2024 (b and c first reported by Zechmeister et al. 2019)." + Velocity };
            var teeg = Sun("Teegarden's Star", "teegarden", "Teegarden's Star", "M7.0 V", 3034, 0.097, 0.12, 3.83078, 43.2691449, 16.8649024, 195, tg.url, "NASA Exoplanet Archive.", "So faint that nobody noticed it until 2003. It has been here for eight billion years and did not mind.", "Whether there are more planets further out.");
            var tb = World(tg, "b", 0.0259, 0.0008, 4.90634, 0.00041, 1.16, 0.12, 0.03, 1.04, 104, 100, "Gets about as much light as Earth. Imagined cloudy, with something dark under the cloud.", Ocean(Look("#3E3A34", "#8A7C68", "#28383C", "#D8B8A0", 0.75f, 181, 0.1f, 0.5f, 0.2f), 0.45f, 0.6f, 0));
            var tc = World(tg, "c", 0.0455, 0.0015, 11.416, 0.003, 1.05, 0.14, 0.04, 1.01, 100, -60, "Imagined as a cold desert with one warm spot, always in the same place.", Look("#6A4E3C", "#B08C70", "#D8C4B0", "#E0B090", 0.35f, 191, 0.4f, 0.6f, 0.7f));
            var td = World(tg, "d", 0.0791, 0.0025, 26.13, 0.03, 0.82, 0.17, 0.07, 0.95, 98, 145, "The outer one, and the cold one. Imagined white, violet and silent.", Look("#5A5462", "#B4AEB8", "#E0E4EC", "#C8B8D0", 0.3f, 193, 0.45f, 0.6f, 1));
            var rimewatch = Port("Teegarden's Star/Rimewatch", "rimewatch", "Rimewatch", "LISTENING POST", 593, s =>
            {
                s.description = "Two radio dishes, forty people and a stove. They listen to stars, and sometimes the stars are not all they hear."; On(s, td, 46, 20); s.environment = rime; s.layout = "icewatch"; s.kitStyle = "lodge"; s.administration = "You will be the first new face in eleven days. Expect to be asked for news, and expect it to be written down.\n\nWe built here because it is quiet. No lanes, no yards, no fourth network. What the dishes hear goes into the book by the door. You may read the book. Please do not read the last six pages aloud.";
                s.left = new[] { Desk(ServiceKind.Commodities, "Aino Delacroix", 1, false, "Instruments, and they are good ones. For food you can have two. Did you bring coffee?"), View, Desk(ServiceKind.Administration, "Professor Idris Holm", 6, true, "Close the door. The other door. Now, what is happening in the world?"), View };
                s.right = new[] { View, Desk(ServiceKind.Engineer, "Suki Aaltonen", 5, false, "I make receivers. I have never once made one too sensitive. People say so, but I have not."), Machines, Desk(ServiceKind.Freight, "Bruno Okeke", 4, true, "Four ships a month. You are one of them. You could be two.") };
                s.market = new[] { K("electronics", 50, 160, 1.9f, 0.2f), K("volatiles", 40, 130, 1.4f, 0.2f), K("food", 34, 110, 0, 1.6f), K("energy_cells", 60, 200, 0, 3.0f), K("machinery", 14, 50, 0, 0.6f), K("pharma", 12, 40, 0, 0.5f), K("metals", 20, 70, 0, 0.7f), K("rare_earths", 14, 50, 0, 0.5f), K("relics", 5, 20, 0, 0.12f) };
            });
            var sysTee = Data<StarSystemDefinition>("Teegarden's Star/System", s =>
            {
                s.id = "teegarden"; s.displayName = "Teegarden's Star"; s.starClass = "RED DWARF"; s.kmPerAU = 50000; s.star = teeg; s.planets = new[] { tb, tc, td }; s.sites = new[] { rimewatch }; s.arrivalSite = rimewatch; s.arrivalOffsetKm = new Vector3(-6, 64, 58);
                s.description = "The faintest star anybody lives by, and the last lamp on this side of the map."; s.purpose = "REMOTE FRONTIER"; s.economy = "Forty people who build instruments and need everything else. Small orders, high prices, long gratitude."; s.people = "Forty, and a cat"; s.danger = "Nobody comes when you call. That is what the word remote means.";
                s.lightColor = new Color(1, 0.76f, 0.58f); s.lightIntensity = 2.0f; s.lightReferenceKm = 3955; s.traffic = T(1, 0, 0, 1);
            });

            // ======== Wolf 1061: everybody digs
            var wo = new PlanetSource { folder = "Wolf 1061", id = "wolf1061", name = "Wolf 1061", url = Archive + "Wolf-1061", source = "Astudillo-Defru et al. 2017 (first reported by Wright et al. 2016)." + Velocity };
            var wolf = Sun("Wolf 1061", "wolf1061", "Wolf 1061", "M3.5", 3342, 0.294, 0.307, 4.30592, 247.5748276, -12.6676866, 140, wo.url, "NASA Exoplanet Archive.", "A steady red dwarf with a great deal of rock around it, if you believe the prospectors.", "Its age is not known.");
            var wb = World(wo, "b", 0.0375, 0.0012, 4.8869, 0.0005, 1.91, 0.26, 0.15, 1.2, 72, -20, "Close, hot and small in the sky. Imagined as cinders.", Look("#2E2624", "#74584A", "#E07038", "#FF9A70", 0.12f, 197, 0.55f, 0.7f, 0, 0, 0.25f));
            var wc = World(wo, "c", 0.089, 0.0029, 17.8719, 0.0059, 3.41, 0.43, 0.11, 1.5, 110, 150, "Three and a half Earths, in a place where water might stay. Nobody has found any. Imagined in ochre and dust.", Look("#6A4A2C", "#BC925C", "#E0C48C", "#E8C090", 0.6f, 199, 0.2f, 0.75f, 0.25f));
            var wd = World(wo, "d", 0.47, 0.015, 217.21, 0.55, 7.70, 1.12, 0.55, 2.3, 170, -110, "Far out on a long, stretched orbit. Imagined as grey ice over something much deeper. Halden Deep keeps it company.", Look("#4C545C", "#A0A8AC", "#D4DCE0", "#B0C8D8", 0.6f, 211, 0.15f, 0.3f, 0.9f), null, Unmeasured + " The orbit is strongly stretched: eccentricity about 0.55.", "Rock, ice or gas: nobody knows, so nobody lands. The game draws a circular orbit and one face always towards the star.");
            var claims = Port("Wolf 1061/Lower Claims", "lowerclaims", "Lower Claims", "MINING TOWN", 599, s =>
            {
                s.description = "Eleven companies, six drills and one rock. The law here is a book, a bell and a woman called Ottilie."; InBelt(s, 3000, 64); s.environment = orbital; s.layout = "claims"; s.kitStyle = "claims"; s.administration = "Claims are registered here, disputed here and settled here, in that order, usually within the hour.\n\nThe rocks are rich and so are some of the people. Wear your ship's key inside your shirt. If the bell rings twice, something has come loose. If it rings three times, it is somebody's birthday.";
                s.left = new[] { Desk(ServiceKind.Mining, "Ottilie Brandvold", 6, false, "Name, ship, rock. If somebody else is on your rock, come back and ring the bell."), Machines, Desk(ServiceKind.Commodities, "Rafael Nyman", 4, false, "Ore, nickel, rare earths, and platinum on a good day. We are out of food again."), View, Desk(ServiceKind.Mercenary, "Bettina Cruz", 3, true, "The pirates here have offices. I know where some of them are."), Machines };
                s.right = new[] { Desk(ServiceKind.Engineer, "Joost Amoah", 5, false, "Cutters. I have opinions about cutters. Sit down."), View, Machines, Desk(ServiceKind.Freight, "Magda Ellison", 0, true, "Ore out, bread in. If you can only do one of them, do bread."), Machines, View };
                s.market = new[] { K("ore", 420, 1100, 22, 1), K("nickel_iron", 180, 520, 8, 0), K("rare_earths", 60, 190, 2.6f, 0), K("platinoids", 30, 100, 1.2f, 0), K("food", 100, 280, 0, 5), K("energy_cells", 120, 360, 0, 5), K("machinery", 50, 160, 0, 2.6f), K("water", 90, 260, 1, 4), K("pharma", 24, 80, 0, 1.0f), K("volatiles", 34, 110, 0, 1.0f) };
            });
            var halden = Port("Wolf 1061/Halden Deep", "halden", "Halden Deep", "OUTER QUAY", 601, s =>
            {
                s.description = "A quay for the big ore carriers, so far out that the star is a coin. It crushes, weighs and forwards."; Around(s, wd, 312, 66, 16, -70); s.environment = orbital; s.layout = "coldport"; s.kitStyle = "quay"; s.administration = "The carriers do not like to come in close, so the ore comes out to them. Eight silos, one refinery, eighty-five people, and very good insulation.\n\nThe lamps in the hall are on a timer. If it goes dark, wave.";
                s.left = new[] { View, Desk(ServiceKind.Commodities, "Einar Quispe", 0, false, "Concentrate and ingots. Cells are what we burn, so cells are what we buy."), Machines, View };
                s.right = new[] { Desk(ServiceKind.Freight, "Wren Halloran", 5, true, "Bulk. Nothing on this board fits in your pocket."), Machines, Desk(ServiceKind.ShipBroker, "Cosima Adler", 2, false, "Carriers' captains retire here. They sell their first ships to pay for it."), View };
                s.market = new[] { K("metals", 160, 460, 6, 0.5f), K("rare_earths", 40, 130, 1.0f, 0), K("ore", 260, 760, 0, 8), K("energy_cells", 130, 420, 0, 6), K("food", 40, 130, 0, 1.6f), K("water", 50, 160, 1, 1.8f), K("machinery", 24, 80, 0, 1.0f), K("electronics", 14, 50, 0, 0.4f) };
            });
            var sysWolf = Data<StarSystemDefinition>("Wolf 1061/System", s =>
            {
                s.id = "wolf1061"; s.displayName = "Wolf 1061"; s.starClass = "RED DWARF"; s.kmPerAU = 14000; s.star = wolf; s.planets = new[] { wb, wc, wd }; s.sites = new[] { claims, halden }; s.arrivalSite = claims; s.arrivalOffsetKm = new Vector3(16, 9, 42);
                s.belt = new BeltDefinition { displayName = "Wolf Claims", orbitKm = 3000, halfWidthKm = 80, halfHeightKm = 12, seed = 1061, mixture = new BeltMixture { stony = 2, stonyIron = 3, metallic = 4, carbonaceous = 1 }, description = "A fictional belt between the second and the third planet, thick with metal." };
                s.description = "The richest belt anybody has found, and the people who found out."; s.purpose = "MINING AND EXPORT"; s.economy = "Ore, nickel, rare earths and platinum for the furnaces of other stars. Imports food, power and machinery, and pays in metal."; s.people = "About eight thousand, more on payday"; s.danger = "The most dangerous of the eleven. Where there is platinum, there are people who would rather not dig for it.";
                s.lightColor = new Color(1, 0.81f, 0.63f); s.lightIntensity = 2.2f; s.lightReferenceKm = 3000; s.traffic = T(3, 4, 1, 3);
            });

            // ======== Gliese 876: gas
            var gz = new PlanetSource { folder = "Gliese 876", id = "gj876", name = "Gliese 876", url = Archive + "GJ876", source = "Rivera et al. 2010. NASA Exoplanet Archive. Radial velocity; the masses are true masses, because b and c disturb each other." };
            var g876 = Sun("Gliese 876", "gj876", "Gliese 876", "M2.5 V", 3294, 0.32, 0.30, 4.67517, 343.3239737, -14.2665958, 170, gz.url, "NASA Exoplanet Archive.", "A red dwarf with two gas giants that keep time with each other: two turns of one, one turn of the other.", "Whether the giants have moons. The game shows none.");
            const string noRadius = "Radius, cloud colours and rotation have not been measured.";
            var zd = World(gz, "d", 0.02080665, 0.00000015, 1.93778, 0.00002, 6.83, 0.40, 0.207, 1.9, 62, 70, "Seven Earths on a two-day orbit. Imagined as a furnace with a crust.", Look("#2A1C1A", "#6A3C2C", "#FF5A20", "#FF8A58", 0.25f, 223, 0.3f, 0.8f, 0, 0, 0.7f));
            var zc = World(gz, "c", 0.12959, 0.000024, 30.0881, 0.0082, 226.98, 1.24, 0.25591, 11.5, 380, -100, "A gas giant of 227 Earths. Imagined in rose and cream.", Look("#8A5A50", "#E4C4AC", "#B87460", "#F0C8B0", 0.55f, 227, 0, 0, 0, 0.95f), null, noRadius, null, 11);
            var zb = World(gz, "b", 0.208317, 0.00002, 61.1166, 0.0086, 723.22, 1.43, 0.0324, 12.5, 440, 40, "Twice the mass of Jupiter and more. Imagined in green and gold storms. Cloudmill hangs its lines into the haze above it.", Look("#4E6450", "#D0C898", "#8AA47C", "#D8E0B0", 0.6f, 229, 0, 0, 0, 0.9f), null, noRadius, null, 10);
            var zeLook = Look("#40586E", "#94B0C4", "#C8D8E0", "#A8CCE8", 0.65f, 233, 0, 0, 0, 0.5f); zeLook.rings = new Vector2(1.5f, 1.95f); zeLook.tilt = 14; var zE = World(gz, "e", 0.3343, 0.0013, 124.26, 0.7, 14.6, 1.7, 0.055, 4.0, 200, -160, "The outer one, a Neptune by weight. Imagined pale blue, with a narrow ring.", zeLook, null, noRadius, "A giant without a surface to land on, judging by its mass. The orbit is drawn as a circle, and the day and the ring are invented.", 15);
            var mill = Port("Gliese 876/Cloudmill", "cloudmill", "Cloudmill", "GAS REFINERY", 607, s =>
            {
                s.description = "Six spheres and three long lines above a planet that is nothing but weather. It separates gases and does chemistry with what is left."; Around(s, zb, 640, 48, 13, -74); s.environment = orbital; s.layout = "cloudmill"; s.kitStyle = "mill"; s.administration = "Nobody lands on Gliese 876 b. There is nothing to land on. If you fall, you will fall for about nine hours, and we will be able to hear you for two of them.\n\nBarges skim the top of the haze and come back full. We split it: hydrogen here, helium there, nitrogen in the green bottles. The rest becomes medicine, plastics and an argument about pensions.";
                s.left = new[] { View, Desk(ServiceKind.Commodities, "Odalys Virtanen", 1, false, "Gases in every colour. Green bottles for gardens, orange for furnaces. Do not mix up the two."), View, Machines, Desk(ServiceKind.Engineer, "Hamish Diallo", 4, false, "Boosters and reactors. We know gas, and a drive is only gas in a hurry."), View };
                s.right = new[] { Desk(ServiceKind.Administration, "Perpetua Lindqvist", 6, true, "Hold on to the rail by the long window. People look down and forget themselves."), View, Desk(ServiceKind.Freight, "Mateus Orlov", 5, true, "Bottles out, metal in. Everything on the board is under pressure, and so am I."), View, Desk(ServiceKind.Mercenary, "Sable Whitcombe", 3, true, "They come out of the planet's shadow. I need somebody who will go in."), Machines };
                s.market = new[] { K("volatiles", 420, 1100, 21, 1), K("pharma", 50, 160, 1.8f, 0.3f), K("energy_cells", 130, 380, 4.5f, 2.5f), K("metals", 110, 340, 0, 4), K("machinery", 44, 140, 0, 2.0f), K("food", 90, 260, 0, 4), K("water", 90, 260, 0, 3.4f), K("electronics", 36, 120, 0, 1.2f), K("cultures", 20, 70, 0, 0.8f), K("platinoids", 16, 56, 0, 0.5f) };
            });
            var sys876 = Data<StarSystemDefinition>("Gliese 876/System", s =>
            {
                s.id = "gliese876"; s.displayName = "Gliese 876"; s.starClass = "RED DWARF"; s.kmPerAU = 20000; s.star = g876; s.planets = new[] { zd, zc, zb, zE }; s.sites = new[] { mill }; s.arrivalSite = mill; s.arrivalOffsetKm = new Vector3(-24, 12, 60);
                s.description = "Two gas giants in step, a furnace inside them and a cold blue one outside. The clouds are for sale."; s.purpose = "GASES AND CHEMISTRY"; s.economy = "Hydrogen, helium and nitrogen for everybody, and the chemistry that follows from them. Buys metal, machines and dinner."; s.people = "About nineteen thousand"; s.danger = "Raiders hide behind the giants. The patrol knows, and the raiders know that the patrol knows.";
                s.lightColor = new Color(1, 0.80f, 0.62f); s.lightIntensity = 2.3f; s.lightReferenceKm = 4166; s.traffic = T(4, 0, 2, 2);
            });

            return new[] { sol, centauri, lal, sys887, sys1061, sysYz, sysTee, sysWolf, sys876 };
        }

        static BodyAppearance Ocean(BodyAppearance b, float ocean, float clouds, float lights) { b.ocean = ocean; b.clouds = clouds; b.lights = lights; return b; }

        /// <summary>Texts and goods the two old systems gained when they got neighbours. Adds what is missing and changes nothing that is there.</summary>
        static void OldNeighbours(GameAssets g)
        {
            void Trade(string site, params MarketEntry[] more) { var s = g.Sites.First(x => x.id == site); foreach (var e in more) if (!s.market.Any(m => m.commodity == e.commodity)) { s.market = s.market.Append(e).ToArray(); EditorUtility.SetDirty(s); } }
            Trade("kessler7", Line(g, "machinery", 20, 70, 0, 0.8f)); Trade("anvil", Line(g, "volatiles", 40, 130, 0, 1.4f)); Trade("emberline", Line(g, "machinery", 16, 56, 0, 0.5f), Line(g, "volatiles", 30, 96, 0, 0.8f)); Trade("farlight", Line(g, "cultures", 12, 44, 0, 0.4f));
            void Say(string id, string purpose, string economy, string people, string danger) { var s = g.systems.First(x => x.id == id); if (s.purpose == purpose && s.economy == economy && s.people == people && s.danger == danger) return; s.purpose = purpose; s.economy = economy; s.people = people; s.danger = danger; EditorUtility.SetDirty(s); }
            Say("barnard", "ENERGY AND MINING", "Charges cells close to the star, mines the belt and smelts on the night line. Buys food, water, boards and spare parts.", "About two thousand", "Raiders in the belt, and a patrol that is usually late.");
            Say("gliese687", "RESEARCH AND ELECTRONICS", "Circuit boards and medicine from a station that counts its lamps. Pays well for full cells.", "Three hundred", "Dark, empty and a long way from help.");
        }

        // ---------------------------------------------------------------- shelves, wrecks and finds
        static void BuildNeighbourPlaces(GameAssets g)
        {
            void Shelf(string site, string ids) { var s = g.Sites.First(x => x.id == site); if (s.equipment.Length > 0 && !overwrite) return; s.equipment = ids.Split(' ').Select(id => Find(g, id)).ToArray(); EditorUtility.SetDirty(s); }
            Shelf("breakers", "turret_mk1 turret_r1 mining_m1 mining_m2 scanner_s1 recovery_r1 recovery_r2 engine_hd40 engine_hd90 reactor_c3 reactor_c6 rack_r6 rack_r12 armour_a1 shield_s1");
            Shelf("hellas", "mining_m1 scanner_s1 engine_hd40 engine_hd90 booster_b2 reactor_c3 rack_r6 armour_a1");
            Shelf("exchange", "turret_mk1 turret_mk2 turret_p2 scanner_s1 scanner_s2 scanner_s3 engine_hd40 engine_hd44 engine_hd90 booster_b2 booster_b4 reactor_c4 reactor_c6 rack_r12 rack_r24 shield_s1 shield_s2 armour_a1");
            Shelf("keelhaven", "turret_mk2 turret_h9 engine_hd44 engine_hd90 engine_hd96 booster_b4 booster_b6 reactor_c4 reactor_c6 reactor_c7 armour_a1 armour_a2 shield_s2 shield_m1");
            Shelf("deeptally", "mining_m1 mining_m2 mining_m3 scanner_s1 scanner_s2 recovery_r1 rack_r12 rack_r24");
            Shelf("crucible", "engine_hd90 engine_hd96 reactor_c4 reactor_c6 reactor_c7 armour_a1 armour_a2 mining_m2 rack_r24");
            Shelf("ninefold", "mining_m2 mining_m3 recovery_r1 recovery_r2 rack_r6 rack_r12 rack_r24 engine_hd44 engine_hd96 booster_b6");
            Shelf("greenshore", "scanner_s2 booster_b2 reactor_c3 reactor_c4 rack_r6 rack_r12 shield_s1");
            Shelf("flarewall", "shield_s1 shield_s2 shield_m1 armour_a1 armour_a2 reactor_c4 reactor_c7 scanner_s1");
            Shelf("rimewatch", "scanner_s1 scanner_s2 scanner_s3 reactor_c3 booster_b2 damper_e1");
            Shelf("lowerclaims", "mining_m1 mining_m2 mining_m3 turret_r1 turret_mk1 turret_h9 scanner_s2 recovery_r2 rack_r12 rack_r24 shield_s1 armour_a1 engine_hd90");
            Shelf("cloudmill", "booster_b2 booster_b4 booster_b6 reactor_c4 reactor_c6 reactor_c7 engine_hd44 engine_hd96 turret_p2 shield_s2");

            const float Large = 1.9f; StarSystemDefinition Y(string id) => g.systems.First(s => s.id == id); CelestialBodyDefinition B(string id) => g.systems.SelectMany(s => s.planets).First(p => p.id == id);
            SalvageItem Goods(string label, string id, int least, int most, float x, float y, float z, float chance = 1, float work = 1) => new SalvageItem { label = label, commodity = Ware(g, id), least = least, most = most, position = new Vector3(x, y, z) * Large, chance = chance, work = work };
            SalvageItem Gear(string label, string ids, float x, float y, float z, float chance, float work = 2.5f) => new SalvageItem { label = label, modules = ids.Split(' ').Select(id => Find(g, id)).ToArray(), position = new Vector3(x, y, z) * Large, chance = chance, work = work };
            WreckPiece W(string model, float x, float y, float z, float ex, float ey, float ez, float scale = 1) => new WreckPiece { model = "wreck_" + model, position = new Vector3(x, y, z) * Large, euler = new Vector3(ex, ey, ez), scale = scale * Large };
            SalvageSiteDefinition Site(string file, Action<SalvageSiteDefinition> fill) => Data<SalvageSiteDefinition>("Salvage/" + file, fill);
            SalvageSiteDefinition Find_(string file, Action<SalvageSiteDefinition> fill) => Data<SalvageSiteDefinition>("Discoveries/" + file, s => { s.restockHours = 0; fill(s); });

            // ---- wrecks anybody may work on
            var ark = Site("Ark Nineteen", s =>
            {
                s.id = "ark_nineteen"; s.displayName = "Ark Nineteen"; s.kind = "EVACUATION SHIP"; s.description = "One of forty that were built to empty the coast of a continent. Nineteen got as far as the belt. The boats are gone, so somebody was in time."; s.offsetKm = new Vector3(14, -4, 46); s.euler = new Vector3(12, 200, 24); s.radius = 240; s.signal = 1.6f; s.seed = 7101; s.restockHours = 90;
                s.pieces = new[] { W("hull", 0, 0, 0, 0, 0, 0, 2.3f), W("hull", 4, -3, 46, 8, 10, 25, 2.3f), W("bow", 14, -6, 88, 16, 26, 50, 2.3f), W("hull", -12, 6, -48, -10, -24, 66, 2), W("tank", 28, 10, 18, 0, 30, 10, 1.6f), W("truss", -30, -12, 30, 20, 100, 0, 1.6f), W("panel", 34, -18, -28, 40, 60, 0, 1.8f) };
                s.items = new[] { Goods("Suitcases. Nobody came back for them", "relics", 1, 3, 2, 1, 14, 1, 1.5f), Goods("Cabin panels", "metals", 3, 6, 6, -2, 44), Goods("Deck electronics, forty years old", "electronics", 2, 4, -9, 5, -42, 1, 1.4f), Goods("Emergency water", "water", 3, 6, 34, 14, 22), Gear("From the engine room", "engine_hd90 reactor_c6 engine_hd44", -4, 2, -58, 0.7f, 4), Gear("The boat deck winches", "recovery_r1 recovery_r2", 22, -10, 58, 0.6f, 3) };
            });
            var mirrors = Site("Burnt Mirrors", s =>
            {
                s.id = "burnt_mirrors"; s.displayName = "Burnt Mirrors"; s.kind = "RELAY RUINS"; s.description = "A knot of the third network, destroyed by its own maintenance crew in under four minutes. The Cordon calls it a navigation hazard."; s.body = B("mars"); s.offsetKm = new Vector3(210, 40, -160); s.radius = 160; s.signal = 8; s.seed = 7102; s.restockHours = 96;
                s.pieces = new[] { W("dish", 0, 4, 0, 60, 20, 10, 2), W("dish", -34, -8, 20, 10, 130, 40, 1.6f), W("truss", 20, -4, 14, 10, 40, 0, 1.6f), W("truss", 16, 14, -26, 70, 80, 0, 1.4f), W("panel", -16, 18, -24, 30, 10, 60, 1.8f), W("hull", 24, -20, -34, 30, 60, 12, 0.9f) };
                s.items = new[] { Goods("Cores, cut in half on purpose", "electronics", 2, 5, 4, -7, 8, 1, 1.6f), Goods("Mirror metal", "platinoids", 1, 3, -30, 2, 24, 1, 1.6f), Goods("Magnets", "rare_earths", 2, 4, 22, -10, 18), Goods("Tiles, scorched from the inside", "shielding", 2, 4, -18, 12, -18), Gear("A receiver somebody had wrapped in lead", "scanner_s3 scanner_s2", 4, 20, 6, 0.5f, 3.5f) };
            });
            var gilt = Site("The Gilded Ledger", s =>
            {
                s.id = "gilded_ledger"; s.displayName = "The Gilded Ledger"; s.kind = "BANK SHIP"; s.description = "She carried the reserves of a bank from Sol to Proxima. The bank arrived. The reserves are still a matter of debate."; s.body = B("proxima_d"); s.offsetKm = new Vector3(-240, 36, 190); s.euler = new Vector3(-10, 60, 20); s.radius = 150; s.signal = 7; s.seed = 7201; s.restockHours = 110;
                s.pieces = new[] { W("hull", 0, 0, 0, 0, 0, 0, 1.7f), W("bow", 5, 2, 34, 14, 12, 30, 1.7f), W("hull", -12, -8, -36, 24, -30, 50, 1.4f), W("panel", 22, 12, -6, 30, 60, 20, 1.5f), W("tank", -24, 10, 8, 0, 20, 30, 1.2f), W("truss", 18, -14, 24, 60, 40, 0, 1.3f) };
                s.items = new[] { Goods("One vault drawer that the others missed", "platinoids", 1, 3, 1, 0, 4, 1, 2), Goods("Gifts for the directors", "relics", 1, 2, 7, 3, 30, 0.8f, 1.6f), Goods("Office machines", "electronics", 1, 3, -8, -6, -30, 1, 1.4f), Goods("Hull plate", "metals", 2, 5, -20, 6, 12), Gear("Her guns. They were never fired", "turret_mk2 turret_p2", 12, 8, 14, 0.7f, 3) };
            });
            var tanker = Site("Slow Aurora", s =>
            {
                s.id = "slow_aurora"; s.displayName = "Slow Aurora"; s.kind = "BURST TANKER"; s.description = "An ice tanker that warmed up. The water left in every direction at once and has been snowing on the belt since."; s.offsetKm = new Vector3(-18, 6, 58); s.euler = new Vector3(20, 10, 60); s.radius = 150; s.signal = 1.4f; s.seed = 7301; s.restockHours = 60;
                s.pieces = new[] { W("tank", 0, 0, 0, 0, 0, 0, 3), W("tank", 14, -6, 30, 30, 40, 0, 2.4f), W("hull", -14, 8, -30, 20, -40, 30, 1.4f), W("truss", 20, 12, -14, 40, 60, 0, 1.6f), W("panel", -26, -12, 18, 60, 10, 20, 1.4f) };
                s.items = new[] { Goods("Ice in the lee of the wreck", "water", 5, 9, 6, -4, 14), Goods("Gas bottles from the pumps", "volatiles", 2, 5, 18, -8, 34), Goods("Pump parts", "machinery", 1, 3, -12, 6, -24, 1, 1.5f), Goods("Spare cells", "energy_cells", 1, 4, 22, 14, -10, 0.8f), Gear("The deck gear", "recovery_r1 mining_m2 rack_r12", -18, 12, -38, 0.7f, 3) };
            });
            var slag = Site("Slagfall", s =>
            {
                s.id = "slagfall"; s.displayName = "Slagfall"; s.kind = "DUMPING GROUND"; s.description = "Where the foundries throw what they do not want. Other people want it."; s.body = B("gj887_d"); s.offsetKm = new Vector3(-250, -44, 260); s.radius = 170; s.signal = 9; s.seed = 7401; s.restockHours = 48;
                s.pieces = new[] { W("tank", 0, 0, 0, 20, 0, 40, 1.8f), W("hull", 24, 8, 14, 60, 20, 10, 1.1f), W("hull", -28, -10, -12, 10, 70, 40, 1.1f), W("truss", 10, -16, -30, 30, 20, 0, 1.6f), W("truss", -14, 18, 30, 80, 60, 0, 1.6f), W("panel", 34, -8, -24, 40, 30, 10, 1.4f), W("tank", -8, -26, 22, 0, 0, 20, 1.2f) };
                s.items = new[] { Goods("Ingots with a flaw", "metals", 4, 8, 4, -2, 6), Goods("Nickel skulls from the ladles", "nickel_iron", 4, 8, -20, -8, -6), Goods("Broken presses", "machinery", 1, 3, 30, 20, 14, 1, 1.6f), Goods("Furnace tiles", "shielding", 2, 4, -10, 20, 26), Gear("Dropped by a crane, never collected", "engine_hd96 reactor_c7 armour_a2", 12, -14, -26, 0.5f, 4) };
            });
            var ninth = Site("Ninth Notice", s =>
            {
                s.id = "ninth_notice"; s.displayName = "Ninth Notice"; s.kind = "RAIDED FREIGHTER"; s.description = "Eight times her owners were warned to pay an escort. The ninth letter was returned."; s.offsetKm = new Vector3(20, 5, -54); s.euler = new Vector3(0, 80, -30); s.radius = 140; s.signal = 1.4f; s.seed = 7501; s.restockHours = 54;
                s.pieces = new[] { W("hull", 0, 0, 0, 0, 0, 0, 1.6f), W("bow", -6, 4, 32, 20, -20, 40, 1.6f), W("hull", 10, -6, -34, 14, 30, 70, 1.3f), W("tank", 22, 10, 6, 0, 30, 0, 1.2f), W("truss", -20, -12, 10, 40, 30, 0, 1.4f), W("panel", -18, 14, -20, 20, 60, 50, 1.4f) };
                s.items = new[] { Goods("Ore they did not bother with", "ore", 5, 9, 0, -1, 6), Goods("A sack marked laundry", "platinoids", 1, 2, 12, -4, -28, 0.8f, 2), Goods("Provisions", "food", 2, 5, -8, 4, 26), Goods("Drill heads", "machinery", 1, 3, 20, 8, 10, 1, 1.4f), Gear("One of the raiders' own guns", "turret_r1 turret_h9", -14, 10, -14, 0.7f, 3) };
            });
            var barge = Site("Barge Forty", s =>
            {
                s.id = "barge_forty"; s.displayName = "Barge Forty"; s.kind = "LOST SKIMMER"; s.description = "She went into the haze with a crew of three and came up again without a hull number, without paint, and eleven years later."; s.body = B("gj876_b"); s.offsetKm = new Vector3(-560, 120, 520); s.euler = new Vector3(40, 10, 10); s.radius = 140; s.signal = 14; s.seed = 7601; s.restockHours = 100;
                s.pieces = new[] { W("hull", 0, 0, 0, 0, 0, 0, 1.6f), W("tank", 16, 0, -8, 0, 20, 0, 2), W("tank", -16, 0, -8, 0, 60, 0, 2), W("bow", 0, 2, 30, 4, 10, 8, 1.6f), W("truss", 6, -16, 6, 80, 10, 0, 1.4f), W("panel", -20, 14, 20, 40, 60, 10, 1.4f) };
                s.items = new[] { Goods("Gas, still under pressure", "volatiles", 4, 8, 26, -2, -6), Goods("Bottles from the galley, polished blank", "relics", 1, 1, 1, 2, 24, 0.7f, 2), Goods("Compressor parts", "machinery", 1, 3, -26, 3, -12, 1, 1.5f), Goods("Cells", "energy_cells", 2, 4, -4, -5, 8), Gear("A drive that has flown somewhere hot", "booster_b6 engine_hd96 booster_b4", 0, 2, -22, 0.6f, 4) };
            });

            // ---- finds nobody sells a chart for
            var hauler = g.npcShips.First(s => s.id == "hauler"); var station = AssetDatabase.LoadAssetAtPath<ShipDefinition>(Root + "Data/Discoveries/Unlisted Station Hull.asset");
            WreckPiece Whole(string model) => new WreckPiece { model = model, scale = 1 }; WreckPiece Hatch(ShipDefinition d) { var m = d.mounts.First(p => p.defaultModule && p.defaultModule.role == ModuleRole.Port); return new WreckPiece { model = "war_port", position = m.position, euler = m.euler, scale = 1 }; }
            var deposit = Find_("The Deposit", s =>
            {
                s.id = "the_deposit"; s.displayName = "The Deposit"; s.kind = "HIDDEN CACHE"; s.discovery = DiscoveryKind.Cache; s.hidden = true; s.description = "Three tanks from three different ships, welded together in the dark. Inside, everything is labelled in the same patient handwriting."; s.body = B("mars"); s.offsetKm = new Vector3(-230, -50, -190); s.radius = 70; s.seed = 7112;
                s.pieces = new[] { W("tank", 0, 0, 0, 0, 0, 0, 1.2f), W("tank", 8, 3, 6, 30, 0, 0, 1), W("tank", -7, -3, 7, 0, 40, 0, 1), W("truss", 0, -9, 0, 0, 60, 0) }; s.items = new[] { Goods("A library, the paper kind", "relics", 3, 4, 2, 5, 4, 1, 1.5f), Goods("Seed, dated by hand", "cultures", 2, 3, -6, -6, 10, 1, 1.4f), Goods("Medicine for a small town", "pharma", 2, 3, 10, 0, 8), Gear("Wrapped in a flag nobody uses any more", "engine_kestrel", 0, -6, -5, 1, 4) };
            });
            var register = Find_("The Register", s =>
            {
                s.id = "the_register"; s.displayName = "The Register"; s.kind = "UNKNOWN SIGNAL"; s.discovery = DiscoveryKind.Transmission; s.leadsTo = deposit; s.description = "A hand-built transmitter on a barrack roof beam, sending a list. It runs on a school's solar panel."; s.body = B("mars"); s.offsetKm = new Vector3(150, 70, 190); s.radius = 70; s.signal = 9; s.seed = 7111;
                s.pieces = new[] { W("dish", 0, 0, 0, 25, 0, 15, 0.8f), W("truss", 2, -11, 1, 80, 20, 0, 0.8f), W("panel", -8, -8, 3, 20, 70, 10, 0.9f) }; s.items = new[] { Goods("The transmitter. Somebody soldered it on a kitchen table", "electronics", 1, 2, 4, -6, -4, 1, 1.4f), Goods("A tin box", "relics", 1, 1, -4, -12, 4, 1, 1.6f) };
                s.logTitle = "NAMES, IN ALPHABETICAL ORDER"; s.log = "\"This is the register of Hellas school, all years. If your name is on it, you were loved. If you can hear it, you got out.\n\nWe were told to hand in the books before the ships left. We handed in the covers.\n\nThe rest is where the third class went for its last excursion. Anybody who was there will remember the way. For everybody else, the numbers follow.\"\n\nThen there are numbers, and then the names. It takes nineteen minutes. The voice changes twice. The last one is a child's.";
            });
            var watch = Find_("Flare Watch Six", s =>
            {
                s.id = "flare_watch"; s.displayName = "Flare Watch Six"; s.kind = "ABANDONED OBSERVATORY"; s.discovery = DiscoveryKind.Facility; s.vessel = station; s.prize = Find(g, "recovery_lx"); s.description = "A small observatory behind YZ Ceti c, in the only shadow this system has. It warned Flarewall for thirty years. Then it warned them of something that was not a flare."; s.body = B("yzceti_c"); s.offsetKm = new Vector3(230, 40, -170); s.euler = new Vector3(0, 120, 0); s.radius = 95; s.signal = 9; s.seed = 7701;
                s.pieces = new[] { Whole("facility_hull"), Hatch(station), new WreckPiece { model = "wreck_dish", position = new Vector3(-22, 20, 18), euler = new Vector3(20, 160, 0), scale = 1.3f }, new WreckPiece { model = "wreck_panel", position = new Vector3(-24, -8, -18), euler = new Vector3(10, 30, 70), scale = 1.6f } }; s.items = new[] { Goods("Shutters from the instrument bay", "shielding", 2, 4, -10, -6, 8), Goods("Detector mirrors", "platinoids", 1, 2, -9, 5, -10, 1, 1.6f) };
                s.logTitle = "WARNING LOG, WATCH SIX"; s.log = "0412. Flare, class two. Amber lamp sent.\n\n0413. Flarewall confirms the lamp.\n\n1950. Second source, not the star. Regular. Eleven pulses, a pause, eleven pulses. Amber lamp sent to be safe.\n\n1951. Flarewall confirms the lamp.\n\n1951. Flarewall asks why we have sent it twelve times.\n\n1952. We sent it once.\n\n2300. Relieved the crew. We are leaving the lamp on amber. It seems to prefer that.";
            });
            var stove = Find_("The Second Stove", s =>
            {
                s.id = "second_stove"; s.displayName = "The Second Stove"; s.kind = "HIDDEN CACHE"; s.discovery = DiscoveryKind.Cache; s.hidden = true; s.description = "An emergency shelter that is on no list at Rimewatch. The kettle is warm, which cannot be right: the seals are nine years old and unbroken."; s.body = B("teegarden_d"); s.offsetKm = new Vector3(-180, 60, 150); s.radius = 70; s.seed = 7802;
                s.pieces = new[] { W("hull", 0, 0, 0, 0, 20, 0, 0.9f), W("panel", 12, 6, 2, 0, 30, 70), W("tank", -11, -5, -5, 0, 0, 20, 0.8f) }; s.items = new[] { Goods("Tins, stacked by colour", "food", 3, 5, 6, -4, 8), Goods("Cells, two still warm", "energy_cells", 3, 5, -7, 5, 5), Goods("Spools of recordings", "relics", 1, 2, -9, -2, -8, 1, 1.5f), Gear("A receiver, better than any the station has made", "scanner_s3", 2, 6, -6, 1, 4) };
            });
            var page = Find_("Six Pages", s =>
            {
                s.id = "six_pages"; s.displayName = "Six Pages"; s.kind = "UNKNOWN SIGNAL"; s.discovery = DiscoveryKind.Transmission; s.leadsTo = stove; s.description = "A weather buoy that belongs to Rimewatch. It was meant to report wind. For nine years it has been reading something aloud instead."; s.body = B("teegarden_d"); s.offsetKm = new Vector3(120, 90, 160); s.radius = 70; s.signal = 8; s.seed = 7801;
                s.pieces = new[] { W("dish", 0, 0, 0, 15, 40, 0, 0.8f), W("truss", 1, -10, 2, 85, 0, 0, 0.8f), W("panel", 7, -7, -4, 30, 40, 20, 0.9f) }; s.items = new[] { Goods("Weather instruments", "electronics", 1, 3, -4, -6, 4, 1, 1.4f), Goods("Its cells", "energy_cells", 1, 2, 5, -12, -3) };
                s.logTitle = "BUOY 4, INSTEAD OF WEATHER"; s.log = "\"Page one. There are forty of us, and the count at breakfast was forty-one. We counted again, and it was forty, so we wrote forty.\n\nPage two. The same.\n\nPage three. We have built a second stove, at a distance, for whoever it is. It seemed unkind not to.\n\nPage four. The wood is being used.\n\nPage five is a drawing.\n\nPage six. Whoever finds this may take the good receiver. We hear quite enough.\"\n\nThen the buoy gives the wind speed, correctly, and begins again.";
            });
            var division = Find_("The Long Division", s =>
            {
                s.id = "long_division"; s.displayName = "The Long Division"; s.kind = "SILENT SHIP"; s.discovery = DiscoveryKind.Derelict; s.vessel = hauler; s.prize = Find(g, "engine_kestrel"); s.description = "An ore carrier that never reached Halden Deep. Her hold is empty and her scales say it is full."; s.offsetKm = new Vector3(-34, 12, 92); s.euler = new Vector3(-12, 40, 16); s.radius = 95; s.signal = 2; s.seed = 7901;
                s.pieces = new[] { Whole("hauler_hull"), Hatch(hauler) }; s.items = new[] { Goods("What the crew had packed", "relics", 1, 2, -5, 3, 4, 1, 1.4f), Goods("Tools", "machinery", 1, 3, -6, -3, -4), Goods("Tinned dinners", "food", 2, 4, -2, 5, 7) };
                s.logTitle = "PURSER'S BOOK, THE LONG DIVISION"; s.log = "Loaded 36 units at Lower Claims. Weighed: 36.\n\nFirst night. Weighed 36. The hold looks half empty. It is a large hold.\n\nSecond night. Weighed 36. Olena went in with a lamp and says there is one rock left, and that it is not one of ours.\n\nThird night. The hold is empty. Weighed 36.\n\nWe have divided it every way we can. If the ore is gone, something else is being weighed. We have decided to walk to the other end of the ship and wait for the patrol there. We took the good chairs.";
            });

            void Work(string system, SalvageSiteDefinition[] wrecks, SalvageSiteDefinition[] finds, params ProspectingField[] fields) { var y = Y(system); if (y.salvage.SequenceEqual(wrecks) && y.discoveries.SequenceEqual(finds) && (y.fields.Length == fields.Length && !overwrite)) return; y.salvage = wrecks; y.discoveries = finds; y.fields = fields; EditorUtility.SetDirty(y); }
            var none = new SalvageSiteDefinition[0];
            Work("sol", new[] { ark, mirrors }, new[] { register, deposit }, Field(Y("sol"), "Ceres Roads", Along(Y("sol"), -8, 2, 38), "The old approach to the yard. Picked over, but close to a hot meal."), Field(Y("sol"), "Long Quiet", Along(Y("sol"), 16, -4, -170), "Dark rocks, rare earths, and nobody at all."));
            Work("alphacen", new[] { gilt }, none); Work("gliese887", new[] { slag }, none); Work("gliese1061", none, none); Work("gliese876", new[] { barge }, none);
            Work("lalande", new[] { tanker }, none, Field(Y("lalande"), "White Roads", Along(Y("lalande"), -5, 1, 32), "Ice as far as the lamps reach. Slow money, but certain."), Field(Y("lalande"), "Under Ledger", Along(Y("lalande"), 10, -3, -128), "Darker rocks, better cargo, and disputed since the first winter."));
            Work("yzceti", none, new[] { watch }); Work("teegarden", none, new[] { page, stove });
            Work("wolf1061", new[] { ninth }, new[] { division }, Field(Y("wolf1061"), "Ottilie's Mile", Along(Y("wolf1061"), -7, 2, 36), "Within sight of the bell. Almost safe, almost empty."), Field(Y("wolf1061"), "Platinum Row", Along(Y("wolf1061"), 12, -2, -140), "The best rocks in eleven systems. Bring a friend with guns."));
        }
    }
}
