using System.Linq;
using HumanityScattered.Data;
using UnityEngine;

namespace HumanityScattered.EditorTools
{
    /// <summary>Commodities, environments, star systems, settlements and the star catalogue. Sources: docs/ASTRONOMY.md.</summary>
    public static partial class ProjectSetup
    {
        const string Archive = "https://exoplanetarchive.ipac.caltech.edu/overview/"; const double Ly = 3.26156;

        static void BuildWorldData(GameAssets g)
        {
            // ---------------------------------------------------------------- commodities
            CommodityDefinition C(string id, string name, string unit, float price, float mass, string model, string color, string text) => Data<CommodityDefinition>("Trade/" + name, c => { c.id = id; c.displayName = name; c.unit = unit; c.basePrice = price; c.mass = mass; c.model = model; c.color = Hex(color); c.description = text; });
            var cells = C("energy_cells", "Energy cells", "rack", 120, 210, "cargo_cells", "#58FFC4", "Charged storage cells. Cargo, not ship's fuel: stations far from a star live on them.");
            var ore = C("ore", "Ore", "bin", 40, 420, "cargo_ore", "#B98A5A", "Nickel-iron and sulphides, crushed but not smelted.");
            var metals = C("metals", "Refined metals", "stack", 110, 460, "cargo_metal", "#C9CED2", "Ingots. Everything is built from them.");
            var water = C("water", "Water and ice", "tank", 30, 300, "cargo_ice", "#8FC7E8", "Drinking water, coolant and reaction mass.");
            var food = C("food", "Food", "case", 60, 180, "cargo_food", "#8DBF74", "Vat greens, flour and tinned comfort.");
            var electronics = C("electronics", "Electronics", "case", 240, 120, "cargo_electronics", "#86B7E0", "Boards, sensors and certified AI hosts.");
            var pharma = C("pharma", "Pharmaceuticals", "case", 320, 60, "cargo_pharma", "#E08A86", "Radiation prophylactics and antibiotics.");
            var shielding = C("shielding", "Shielding materials", "pack", 180, 380, "cargo_shielding", "#D9C7A0", "Ceramic tiles, foil quilt and hot-side seals.");
            var nickel = C("nickel_iron", "Nickel-iron", "billet", 70, 480, "cargo_nickel", "#A8A39B", "Native metal, cut from metallic rocks. Goes into the furnace as it is.");
            var rare = C("rare_earths", "Rare earths", "drum", 210, 240, "cargo_rare", "#B7C46A", "Concentrate for magnets, lamps and sensors. Dark rocks have the most.");
            var platinum = C("platinoids", "Platinum metals", "case", 480, 160, "cargo_platinum", "#DDE6EE", "Platinum, iridium and their cousins, from metallic rocks. A little is a lot.");
            g.commodities = new[] { cells, ore, nickel, metals, water, food, electronics, pharma, shielding, rare, platinum };

            // ---------------------------------------------------------------- environments
            EnvironmentProfile E(string id, System.Action<EnvironmentProfile> f) => Data<EnvironmentProfile>("Environments/" + char.ToUpperInvariant(id[0]) + id.Substring(1), e => { e.id = id; f(e); });
            var orbital = E("orbital", e => { e.displayName = "Orbital"; e.kind = EnvironmentKind.Orbital; e.kitStyle = "industrial"; e.ambience = "amb_hall"; e.hazards = "Vacuum, radiation, flares."; e.shielding = "Pressure shell, water-filled sleeping quarters."; e.known = "Orbits, distances and starlight follow the catalogue."; e.assumed = "Where people settled, and that rotation or thrust gives them weight."; e.styled = "Compressed distances: planets and the star look larger than they would."; });
            var hot = E("hot", e =>
            {
                e.displayName = "Hot, volcanic"; e.kind = EnvironmentKind.Hot; e.kitStyle = "thermal"; e.weather = WeatherKind.Embers; e.weatherAmount = 0.7f; e.ambience = "amb_hot";
                e.terrain = new TerrainLook { low = Hex("#1D1716"), high = Hex("#5A463B"), accent = Hex("#8A4B22"), rockTint = Hex("#7A6256"), lava = 1, relief = 1, craters = 0.25f, smoothness = 0.3f, seed = 11, volcanoes = true };
                e.sky = new SkyLook { density = 0.34f, horizon = Hex("#A5542A"), zenith = Hex("#2A1512"), sunset = Hex("#FF7A30"), haze = 0.075f };
                e.hazards = "Ground at 200 degrees and more, lava, sulphur vapour, flares."; e.shielding = "0.6 m of ceramic and foil outside the pressure shell, coolant loops, narrow double viewports.";
                e.known = "Orbit and minimum mass of Barnard d; about 480 K if dark and without air."; e.assumed = "A rocky surface, active volcanoes, a thin vapour that carries dust, one face always towards the star."; e.styled = "Colours, lava, embers and the size of the star in the sky.";
            });
            var frozen = E("frozen", e => { e.displayName = "Frozen"; e.kind = EnvironmentKind.Frozen; e.kitStyle = "frozen"; e.weather = WeatherKind.Snow; e.weatherAmount = 0.7f; e.ambience = "amb_wind"; e.terrain = new TerrainLook { low = Hex("#3E4C57"), high = Hex("#66757F"), accent = Hex("#7197A8"), rockTint = Hex("#A8B8C2"), frost = 1, relief = 0.8f, craters = 0.15f, smoothness = 0.55f, seed = 27 }; e.sky = new SkyLook { density = 0.6f, horizon = Hex("#9FB6C6"), zenith = Hex("#26415C"), sunset = Hex("#E8A088"), haze = 0.10f }; e.hazards = "Cold, whiteout, brittle metal."; e.shielding = "Quilted insulation, heated seals, few and small windows."; e.known = "Nothing: this is a style, not a place."; e.assumed = "Volatile ices at the surface and enough air to carry snow."; e.styled = "Everything."; });
            var barren = E("barren", e => { e.displayName = "Barren"; e.kind = EnvironmentKind.Barren; e.kitStyle = "barren"; e.ambience = "amb_hall"; e.terrain = new TerrainLook { low = Hex("#4A4540"), high = Hex("#8E867B"), accent = Hex("#6B5D4C"), rockTint = Hex("#9A9084"), relief = 0.7f, craters = 1, smoothness = 0.15f, seed = 39 }; e.sky = new SkyLook { density = 0, horizon = Color.black, zenith = Color.black, sunset = Hex("#FFC890"), haze = 0 }; e.hazards = "Vacuum, dust, radiation."; e.shielding = "Concrete made from local ground."; e.known = "Nothing: this is a style, not a place."; e.assumed = "No atmosphere, so stars are visible by day and night falls at once."; e.styled = "Everything."; });
            var temperate = E("temperate", e => { e.displayName = "Temperate"; e.kind = EnvironmentKind.Temperate; e.kitStyle = "temperate"; e.weather = WeatherKind.Rain; e.weatherAmount = 0.35f; e.ambience = "amb_wind"; e.terrain = new TerrainLook { low = Hex("#4C4A34"), high = Hex("#8A8468"), accent = Hex("#5C6E48"), rockTint = Hex("#8C8674"), relief = 0.6f, smoothness = 0.35f, seed = 51 }; e.sky = new SkyLook { density = 1, horizon = Hex("#A9BDC8"), zenith = Hex("#38658F"), sunset = Hex("#FF9A5C"), haze = 0.05f }; e.hazards = "Weather."; e.shielding = "Ordinary walls and large windows."; e.known = "Nothing. No confirmed world is known to look like this."; e.assumed = "A dense atmosphere with water clouds."; e.styled = "Everything."; });
            g.environments = new[] { orbital, hot, frozen, barren, temperate };

            // ---------------------------------------------------------------- shared bay furniture
            BayDefinition Counter(ServiceKind s, string clerk, int look, bool seated, string hello) => new BayDefinition { kind = BayKind.Counter, service = s, clerk = clerk, look = look, seated = seated, greeting = hello };
            var window = new BayDefinition { kind = BayKind.Window }; var utility = new BayDefinition { kind = BayKind.Utility }; var door = new BayDefinition { kind = BayKind.Door };
            MarketEntry K(CommodityDefinition c, float target, float capacity, float make, float use, float traffic = 0.06f) => new MarketEntry { commodity = c, target = target, capacity = capacity, production = make, consumption = use, traffic = traffic };

            // ---------------------------------------------------------------- Barnard's Star
            const string src = "Basant et al. 2025, NASA Exoplanet Archive. Radial velocity: minimum mass only, no transit, no measured radius.";
            const string dark = "Radius, density, surface, atmosphere and rotation have not been measured.";
            const string locked = "Rocky, and turned so that one side always faces the star. Expected so close in, but not observed.";
            var star = Data<CelestialBodyDefinition>("Barnard/Star", b => { b.id = "barnard"; b.displayName = "Barnard's Star"; b.kind = BodyKind.Star; b.astronomy = new AstronomicalData { massSun = 0.162, radiusSun = 0.185, temperatureK = 3195, distanceLightYears = 1.82655 * Ly, spectralType = "M3.5-4 V", rightAscensionDeg = 269.4486144, declinationDeg = 4.7379808, source = "Gonzalez Hernandez et al. 2024, NASA Exoplanet Archive.", url = Archive + "Barnards%20star" }; b.radiusKm = 325; b.description = "A dim, old red dwarf. Everything in this system lives by its amber light."; b.unknown = "Its age is not listed in the archive."; });
            CelestialBodyDefinition Planet(string letter, double au, double eau, double days, double edays, double mass, double emass, double radius, double km, float phase, string text, BodyAppearance look) => Data<CelestialBodyDefinition>("Barnard/Planet " + letter, b => { b.id = "barnard_" + letter; b.displayName = "Barnard " + letter; b.kind = BodyKind.Planet; b.astronomy = new AstronomicalData { semiMajorAxisAU = au, axisError = eau, periodDays = days, periodError = edays, minMassEarth = mass, massError = emass, radiusEarthEstimate = radius, source = src, url = Archive + "Barnards%20star" }; b.radiusKm = km; b.phaseDeg = phase; b.description = text; b.look = look; b.unknown = dark; b.assumption = locked; });
            var planets = new[]
            {
                Planet("d", 0.0188, 0.0003, 2.3402, 0.0003, 0.263, 0.024, 0.70, 99, 140, "Closest to the star. Imagined as a scorched ball of dark iron and slag, its dayside split by glowing fractures. Anvil Landing smelts here, on the edge of the long evening.", new BodyAppearance { lowland = Hex("#2A2220"), highland = Hex("#5E4C42"), accent = Hex("#FF5A1E"), atmosphere = Hex("#FF8A50"), craters = 0.55f, ridges = 0.8f, lava = 0.75f, atmosphereStrength = 0.22f, seed = 11 }),
                Planet("b", 0.0229, 0.0003, 3.1542, 0.0004, 0.299, 0.026, 0.76, 108, -110, "Imagined as basalt plains dusted with sulphur, ochre and bone white from orbit.", new BodyAppearance { lowland = Hex("#4A3A28"), highland = Hex("#C9A565"), accent = Hex("#EFE2B4"), atmosphere = Hex("#E8C88A"), craters = 0.35f, ridges = 0.55f, atmosphereStrength = 0.12f, seed = 23 }),
                Planet("c", 0.0274, 0.0004, 4.1244, 0.0006, 0.335, 0.030, 0.78, 110, 75, "The heaviest of the four. Imagined with rust-red highlands under a thin haze of dust.", new BodyAppearance { lowland = Hex("#4B1F15"), highland = Hex("#B4593A"), accent = Hex("#E0A070"), atmosphere = Hex("#FF9A62"), craters = 0.25f, ridges = 0.9f, atmosphereStrength = 0.6f, seed = 37 }),
                Planet("e", 0.0381, 0.0005, 6.7392, 0.0030, 0.193, 0.033, 0.64, 90, -40, "Outermost and lightest. Imagined as a pale, battered world with frost in the craters of its night side.", new BodyAppearance { lowland = Hex("#56565A"), highland = Hex("#A8A59E"), accent = Hex("#D9E4EA"), atmosphere = Hex("#BFD8E8"), craters = 0.95f, ridges = 0.35f, frost = 0.55f, seed = 53 }),
            };
            var kessler = Data<SettlementDefinition>("Barnard/Kessler 7", s =>
            {
                s.id = "kessler7"; s.displayName = "Kessler 7"; s.shortName = "KESSLER 7"; s.kind = "MINING OUTPOST"; s.description = "Independent mining outpost anchored to a captured asteroid. It cracks ore, grows a little food and buys everything else."; s.placement = SitePlacement.StarOrbit; s.orbitKm = 3120; s.heightKm = 0.4; s.forward = new Vector3(-0.5f, 0, 0.866f);
                s.environment = orbital; s.layout = "kessler"; s.marketSeed = 101; s.administration = "Kessler 7 is held by the miners who work it: 212 people, one landing pad, no company flag. Weight comes from the ring; the concourse is spun up with it.\n\nThe rock below is nickel-iron with a vein of ice. We sell ore and buy power, because Barnard's Star is too dim out here to run a crusher.";
                s.left = new[] { Counter(ServiceKind.Commodities, "Ines Okafor", 1, false, "Ore is cheap here, and we are always short of cells and decent coffee."), Counter(ServiceKind.Mining, "Bram Holt", 4, false, "Claims office. The belt is open to anyone with a cutter. I buy what you bring, and I can sell you the cutter."), window, utility, Counter(ServiceKind.Freight, "Sanna Reyes", 0, true, "Freight desk. Sealed goods, fixed pay. You bring the hold, I bring the paperwork.") };
                s.right = new[] { window, Counter(ServiceKind.ShipBroker, "Teodor Vance", 2, false, "Looking to move up? A hauler, a digger, or something with teeth, depending on how you like to spend your days."), Counter(ServiceKind.Engineer, "Mika Sorensen", 5, false, "If it bolts to a hull, I can fit it. If it does not, I can say so politely."), Counter(ServiceKind.Mercenary, "Captain Aldous Rhee", 3, true, "Security contracts. Bring them back alive, or do not come back. The easy ones are for new faces."), window };
                s.market = new[] { K(ore, 260, 560, 14, 2), K(food, 60, 160, 1, 2.8f), K(water, 90, 240, 6, 4), K(cells, 70, 200, 0, 2.1f), K(electronics, 24, 70, 0, 0.7f), K(metals, 50, 160, 0.5f, 2), K(nickel, 60, 220, 0, 1), K(rare, 16, 60, 0, 0.3f), K(platinum, 8, 36, 0, 0.1f) };
            });
            var anvil = Data<SettlementDefinition>("Barnard/Anvil Landing", s =>
            {
                s.id = "anvil"; s.displayName = "Anvil Landing"; s.shortName = "ANVIL LANDING"; s.kind = "SURFACE FOUNDRY"; s.description = "Foundry on the evening side of Barnard d, where the star never sets and never climbs. Behind 0.6 m of ceramic it smelts belt ore with heat that costs nothing."; s.placement = SitePlacement.Surface; s.body = planets[0]; s.heightKm = 0.6; s.fromSubstellarDeg = 71; s.heading = 28;
                s.environment = hot; s.layout = "anvil"; s.marketSeed = 211; s.administration = "Outside: 210 degrees at the pad, more by the lake. The star stands fourteen degrees above the horizon and stays there: this side of Barnard d has no morning and no night.\n\nThe outer shell runs at 160 degrees, the coolant at 40, and in here it is 26 on a good shift. If the lights turn red, stay away from the windows.";
                s.left = new[] { utility, Counter(ServiceKind.Commodities, "Rosa Ibarra", 1, false, "Metals and hot-side tiles, straight off the line. We pay well for ore, water and anything cold."), window, Counter(ServiceKind.Engineer, "Osei Lindqvist", 4, false, "I keep this place from melting. A ship is easy after that. Big engines, big reactors, no small talk."), utility };
                s.right = new[] { Counter(ServiceKind.Administration, "Halima Brandt", 6, true, "Welcome to Anvil. Do not lean on the outer wall."), window, Counter(ServiceKind.Mining, "Pavel Duarte", 3, false, "The furnaces eat faster than the belt boats can feed them. Bring ore, bring nickel, bring more."), window, Counter(ServiceKind.Freight, "June Castellan", 5, true, "The board is open. Read the deadline before you sign, not after.") };
                s.market = new[] { K(metals, 170, 420, 6.5f, 0.5f), K(shielding, 80, 220, 3.5f, 0), K(ore, 160, 420, 0, 5), K(water, 80, 220, 0, 2.6f), K(food, 50, 150, 0, 1.6f), K(electronics, 20, 60, 0, 0.6f), K(cells, 60, 180, 1, 2.5f), K(nickel, 110, 340, 0, 3), K(rare, 20, 70, 0, 0.3f), K(platinum, 12, 44, 0, 0.25f) };
            });
            var depot = Data<SettlementDefinition>("Barnard/Emberline Depot", s =>
            {
                s.id = "emberline"; s.displayName = "Emberline Depot"; s.shortName = "EMBERLINE DEPOT"; s.kind = "ENERGY DEPOT"; s.description = "Solar and thermal plant in orbit around Barnard d, close enough to the star to charge cells by the thousand. The cheapest energy within thirteen light-years."; s.placement = SitePlacement.PlanetOrbit; s.body = planets[0]; s.orbitKm = 168; s.phaseDeg = 62; s.orbitHours = 9; s.heading = -78;
                s.environment = orbital; s.layout = "depot"; s.kitStyle = "depot"; s.marketSeed = 307; s.administration = "Emberline turns around Barnard d once every nine hours. For about a third of that the planet hides the star, and we run on the bank: forty thousand cells in the hull around you.\n\nWe charge, we sell, we charge again. Bulk buyers should ask what they are paying out at Gliese 687.";
                s.left = new[] { utility, Counter(ServiceKind.Commodities, "Lin Haverford", 0, false, "Fresh cells, full charge. Nobody sells them cheaper. Take them somewhere dark."), utility, Counter(ServiceKind.Freight, "Yusuf Amari", 5, true, "Cells to carry, and people waiting for them in the dark. Pick a line on the board."), window };
                s.right = new[] { window, Counter(ServiceKind.ShipBroker, "Greta Osei", 2, false, "If you mean to haul cells, haul a lot of them. I can help with that."), utility, Counter(ServiceKind.Administration, "Tomas Eklund", 6, true, "Power station, not a hotel. But the view is free."), window };
                s.market = new[] { K(cells, 420, 900, 34, 2, 0.08f), K(water, 60, 180, 0, 2), K(food, 50, 150, 0, 1.6f), K(electronics, 40, 130, 0, 1.3f), K(shielding, 40, 120, 0, 1.2f), K(pharma, 12, 40, 0, 0.4f), K(platinum, 10, 40, 0, 0.2f) };
            });
            g.system = Data<StarSystemDefinition>("Barnard/System", s =>
            {
                s.id = "barnard"; s.displayName = "Barnard's Star"; s.starClass = "RED DWARF"; s.description = "Four small worlds packed close to an old red dwarf, and a belt full of metal. Home."; s.kmPerAU = 60000; s.star = star; s.planets = planets; s.belt = new BeltDefinition { displayName = "Barnard Belt", orbitKm = 3120, halfWidthKm = 60, halfHeightKm = 9, seed = 4711, description = "A fictional ring of rock, dirty ice and metal-rich fragments outside the known planets." };
                s.sites = new[] { kessler, anvil, depot }; s.arrivalSite = depot; s.arrivalOffsetKm = new Vector3(18, 10, 44);
            });

            // ---------------------------------------------------------------- Gliese 687
            const string feng = "Feng et al. 2020 (planet b first reported by Burt et al. 2014), NASA Exoplanet Archive. Radial velocity: minimum mass only.";
            var gj = Data<CelestialBodyDefinition>("Gliese 687/Star", b => { b.id = "gj687"; b.displayName = "Gliese 687"; b.kind = BodyKind.Star; b.astronomy = new AstronomicalData { massSun = 0.413, radiusSun = 0.4183, temperatureK = 3413, distanceLightYears = 4.54939 * Ly, spectralType = "M3.0 V", rightAscensionDeg = 264.1041731, declinationDeg = 68.3336741, source = "Burt et al. 2014, type from Turnbull 2015, NASA Exoplanet Archive.", url = Archive + "GJ-687" }; b.radiusKm = 110; b.description = "A red dwarf twice the size of Barnard's Star. From Farlight it is only the brightest lamp in the sky."; b.unknown = "Rotation period and age are not listed in the archive."; });
            CelestialBodyDefinition Giant(string letter, double au, double eau, double days, double edays, double mass, double emass, double ecc, double km, float phase, float day, string text, string unknown, BodyAppearance look) => Data<CelestialBodyDefinition>("Gliese 687/Planet " + letter, b => { b.id = "gj687_" + letter; b.displayName = "Gliese 687 " + letter; b.kind = BodyKind.Planet; b.surface = SurfaceClass.Giant; b.synchronous = false; b.dayHours = day; b.astronomy = new AstronomicalData { semiMajorAxisAU = au, axisError = eau, periodDays = days, periodError = edays, minMassEarth = mass, massError = emass, eccentricity = ecc, radiusEarthEstimate = 4.2, source = feng, url = Archive + "GJ-687" }; b.radiusKm = km; b.phaseDeg = phase; b.description = text; b.unknown = unknown; b.assumption = "A Neptune-like giant without a surface to land on, judging by its mass. The game draws a circular orbit and an invented day."; b.look = look; });
            var gb = Giant("b", 0.163, 0.003, 38.142, 0.007, 17.2, 1.0, 0.17, 360, 205, 14, "The inner giant. Imagined with warm, streaked clouds.", dark, new BodyAppearance { lowland = Hex("#5E4636"), highland = Hex("#C9A583"), accent = Hex("#8F6A52"), atmosphere = Hex("#E8B890"), atmosphereStrength = 0.55f, bands = 0.9f, seed = 71 });
            var gc = Giant("c", 1.165, 0.023, 727.562, 12.198, 16.0, 4.1, 0.40, 420, 38, 17, "The outer giant, two years to an orbit and nearly dark. Imagined as deep teal cloud under a pale haze. Farlight hangs above it.", dark + " The orbit is uncertain: eccentricity 0.40 plus or minus 0.22.", new BodyAppearance { lowland = Hex("#1E4252"), highland = Hex("#7FB2BC"), accent = Hex("#C8DCDC"), atmosphere = Hex("#8FD0E0"), atmosphereStrength = 0.75f, bands = 0.65f, seed = 89 });
            var farlight = Data<SettlementDefinition>("Gliese 687/Farlight", s =>
            {
                s.id = "farlight"; s.displayName = "Farlight"; s.shortName = "FARLIGHT"; s.kind = "REMOTE STATION"; s.description = "Research and electronics station above Gliese 687 c, far outside the warmth of its star. It cannot charge its own cells, and pays well for full ones."; s.placement = SitePlacement.PlanetOrbit; s.body = gc; s.orbitKm = 660; s.phaseDeg = -64; s.orbitHours = 14; s.heading = -72;
                s.environment = orbital; s.layout = "farlight"; s.kitStyle = "remote"; s.marketSeed = 409; s.administration = "Out here the star gives us a few watts per square metre. Every lamp you see burns a cell that somebody carried thirteen light-years, so we count them.\n\nWe make circuit boards and medicine, because cold is free. We buy energy, metal and food. If the hall is dark when you leave, that is why.";
                s.left = new[] { window, Counter(ServiceKind.Commodities, "Vera Lindholm", 6, false, "Cells? Real, charged cells? Sit down. No, stand up. Name a price."), utility, Counter(ServiceKind.Mercenary, "Dace Morrow", 3, true, "Quiet out here. I pay people to keep it that way."), window };
                s.right = new[] { Counter(ServiceKind.Freight, "Piotr Sandoval", 5, true, "Contracts are filed on paper, to save power. They pay in the usual way."), window, Counter(ServiceKind.ShipBroker, "Anneke Dell", 2, false, "I handle papers for ships that dock here. Yours, for instance."), Counter(ServiceKind.Engineer, "Ruben Achterberg", 4, false, "We build the good scanners here. Fitting one takes an hour and most of my heating."), window };
                s.market = new[] { K(cells, 170, 700, 0, 9, 0.08f), K(electronics, 130, 320, 5.5f, 0.5f), K(pharma, 60, 160, 2.2f, 0.2f), K(water, 120, 300, 5, 2), K(food, 50, 150, 0.5f, 2), K(metals, 60, 200, 0, 2), K(ore, 30, 90, 0, 0.8f), K(rare, 34, 110, 0, 1.1f), K(platinum, 16, 56, 0, 0.45f) };
            });
            var gliese = Data<StarSystemDefinition>("Gliese 687/System", s =>
            {
                s.id = "gliese687"; s.displayName = "Gliese 687"; s.starClass = "RED DWARF"; s.description = "Two giants and a great deal of dark. The only port is Farlight, above the outer giant."; s.kmPerAU = 6000; s.star = gj; s.planets = new[] { gb, gc }; s.sites = new[] { farlight };
                s.lightColor = new Color(1f, 0.86f, 0.72f); s.lightIntensity = 1.75f; s.lightReferenceKm = 6990; s.arrivalSite = farlight; s.arrivalOffsetKm = new Vector3(-22, 9, 58);
            });
            g.systems = new[] { g.system, gliese };

            // ---------------------------------------------------------------- the canonical map
            StarCatalogue.Entry S(string name, double pc, string type, double teff, double mass, double radius, double ra, double dec, string page, string text, StarSystemDefinition system = null) => new StarCatalogue.Entry { displayName = name, planets = text, system = system, astronomy = new AstronomicalData { distanceLightYears = pc * Ly, spectralType = type, temperatureK = teff, massSun = mass, radiusSun = radius, rightAscensionDeg = ra, declinationDeg = dec, url = page == null ? "" : Archive + page, source = page == null ? "" : "NASA Exoplanet Archive." } };
            g.catalogue = Data<StarCatalogue>("Star Catalogue", c => c.entries = new[]
            {
                S("Sol", 0, "G2 V", 5772, 1, 1, 0, 0, null, "Earth and seven other planets. Quarantined: no lane is open."),
                S("Alpha Centauri", 1.347491, "G2 V + K1 V + M5.5 V", 5801, 1.06, 1.25, 219.9204103, -60.8351471, "alpha%20centauri", "Proxima b: 11.19 days, at least 1.06 Earths. Proxima d: 5.12 days, at least 0.26 Earths."),
                S("Barnard's Star", 1.82655, "M3.5-4 V", 3195, 0.162, 0.185, 269.4486144, 4.7379808, "Barnards%20star", "Four small planets in orbits of 2.3 to 6.7 days.", g.system),
                S("Lalande 21185", 8.31 / Ly, "M1.5 V", 3601, 0.39, 0.392, 165.834471, 35.972317, "GJ-411", "b: 12.94 days, at least 2.69 Earths. HD 95735 c: about 2946 days, at least 13.6 Earths."),
                S("Gliese 887", 3.28679, "M1 V", 3688, 0.495, 0.468, 346.5027573, -35.8473489, "GJ%20887", "Four planets, 4.4 to 50.8 days, at least 1.5 to 6.5 Earths."),
                S("Gliese 1061", 3.67278, "M5.5 V", 2953, 0.12, 0.156, 54.0032486, -44.5143104, "GJ-1061", "Three planets, 3.2 to 13.1 days, about 1.1 to 1.8 Earths."),
                S("YZ Ceti", 3.71207, "M4.5 V", 3151, 0.142, 0.157, 18.1330792, -16.9962434, "YZ+Cet", "Three planets in orbits under five days, at least 0.7 to 1.1 Earths."),
                S("Teegarden's Star", 3.83078, "M7.0 V", 3034, 0.097, 0.12, 43.2691449, 16.8649024, "Teegarden%20d", "Three planets, 4.9 to 26.1 days, at least 0.8 to 1.2 Earths."),
                S("Wolf 1061", 4.30592, "M3.5", 3342, 0.294, 0.307, 247.5748276, -12.6676866, "Wolf-1061", "Three planets, 4.9 to 217 days, at least 1.9 to 7.7 Earths."),
                S("Gliese 687", 4.54939, "M3.0 V", 3413, 0.413, 0.4183, 264.1041731, 68.3336741, "GJ-687", "Two giants: b, 38 days; c, 728 days. At least 17 and 16 Earths.", gliese),
                S("Gliese 876", 4.67517, "M2.5 V", 3294, 0.32, 0.3, 343.3239737, -14.2665958, "GJ876", "Four planets; b and c are gas giants of 723 and 227 Earths."),
            });
        }
    }
}
