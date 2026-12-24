using System;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace HumanityScattered.EditorTools
{
    /// <summary>What an independent contractor works with: equipment for sale, the mining ship, prospecting fields and wrecks.</summary>
    public static partial class ProjectSetup
    {
        static ModuleDefinition Module(string file, string id, string name, MountType type, MountSize size, ModuleRole role, string model, float mass, float power, float heat, float sig, EquipmentTier tier, int price, string text, Action<ModuleDefinition> more = null)
            => Data<ModuleDefinition>("Hardware/" + file, m => { m.id = id; m.displayName = name; m.type = type; m.size = size; m.role = role; m.mass = mass; m.power = power; m.heat = heat; m.signature = sig; m.tier = tier; m.price = price; m.forSale = tier < EquipmentTier.Prototype; m.description = text; m.thrust = 0; m.performance = 1; m.efficiency = 1; m.parts = new[] { new ModulePart { id = "body", model = model } }; m.defaultComponents = new ComponentDefinition[0]; more?.Invoke(m); });

        /// <summary>Adapter ring and yoke with a fixed kind of head: every weapon and cutter shares this mechanism.</summary>
        static ModuleDefinition Turret(string file, string id, string name, MountSize size, EquipmentTier tier, int price, float mass, ComponentDefinition head, string text) => Module(file, id, name, MountType.Weapon, size, ModuleRole.Turret, "turret_adapter", mass, -6, 3, 2, tier, price, text, m =>
        {
            m.parts = new[] { new ModulePart { id = "adapter", model = "turret_adapter" }, new ModulePart { id = "yoke", parent = "adapter", model = "turret_yoke", position = new Vector3(0, 0.15f, 0), joint = JointKind.Yaw, minAngle = -180, maxAngle = 180, speed = size == MountSize.Small ? 150 : 110 }, new ModulePart { id = "weapon", parent = "yoke", position = new Vector3(0, 0.42f, 0), joint = JointKind.Pitch, minAngle = -7, maxAngle = 78, speed = size == MountSize.Small ? 110 : 85, slot = "weapon" } }; m.defaultComponents = new[] { head };
        });

        static ComponentDefinition Cutter(string file, string id, string name, string model, float mass, float power, float heat, float rate, float efficiency, float range, Color color, string text, float muzzle = 1.5f)
            => Data<ComponentDefinition>("Hardware/" + file, c => { c.id = id; c.displayName = name; c.slot = "weapon"; c.model = model; c.description = text; c.mass = mass; c.power = power; c.heat = heat; c.weapon = WeaponKind.Beam; c.muzzles = new[] { new Vector3(0, 0.02f, muzzle) }; c.range = range; c.tracer = color; c.mining = rate; c.efficiency = efficiency; });

        static void BuildEquipment(GameAssets g, ComponentDefinition beam)
        {
            var longGun = Data<ComponentDefinition>("Hardware/Weapon Long Gun", c => { c.id = "autocannon_long"; c.displayName = "40 mm long gun"; c.slot = "weapon"; c.model = "weapon_longgun"; c.description = "One long barrel. Slower, flatter, further."; c.mass = 420; c.power = -20; c.heat = 26; c.weapon = WeaponKind.Projectile; c.muzzles = new[] { new Vector3(0, 0.03f, 2.1f) }; c.shotsPerSecond = 5; c.projectileSpeed = 1200; c.range = 3400; c.tracer = new Color(1, 0.75f, 0.35f); c.mining = 12; });
            var m2 = Cutter("Weapon Deep Cutter", "mining_deep", "Deep cutter", "weapon_mining_m2", 420, -54, 58, 13, 0.88f, 800, new Color(1, 0.55f, 0.12f), "One heavy lens. Bites deeper and wastes less.");
            var m3 = Cutter("Weapon Twin Cutter", "mining_triple", "Three-lens cutter", "weapon_mining_m3", 560, -78, 74, 18, 0.94f, 900, new Color(1, 0.68f, 0.2f), "Three lenses take turns, so the cut never cools.");
            var px = Cutter("Weapon Lumen", "mining_lumen", "Lumen head", "weapon_mining_px", 240, -44, 30, 16, 0.97f, 750, new Color(0.45f, 0.85f, 1), "A ring of six cold lenses. The maker's plate has been filed off.");
            var list = new List<ModuleDefinition>
            {
                Turret("Turret Mk2", "turret_mk2", "Mk 2 long gun", MountSize.Medium, EquipmentTier.Enhanced, 3200, 460, longGun, "Reach and flat fire for ships with a medium mount. Chips rock, but the chips are lost."),
                Turret("Mining Laser M1", "mining_m1", "M1 mining laser", MountSize.Small, EquipmentTier.Standard, 1500, 380, beam, "The usual first tool of the belt. Fits every ship and cuts eight units a minute."),
                Turret("Mining Laser M2", "mining_m2", "M2 deep cutter", MountSize.Medium, EquipmentTier.Enhanced, 5800, 460, m2, "For ships with a medium mount. Half as fast again as the M1, and less is lost as dust."),
                Turret("Mining Laser M3", "mining_m3", "M3 twin-feed cutter", MountSize.Medium, EquipmentTier.Advanced, 13500, 520, m3, "The best cutter that money buys. Two of them ask more of a reactor than most ships have."),
                Turret("Mining Laser Lumen", "mining_px", "Lumen prototype cutter", MountSize.Small, EquipmentTier.Prototype, 16000, 340, px, "Small as an M1, close to an M3. It was never sold."),
                Module("Scanner S2", "scanner_s2", "S2 survey array", MountType.Utility, MountSize.Small, ModuleRole.Scanner, "utility_array", 190, -8, 2, 1, EquipmentTier.Enhanced, 2900, "Three flat panels. Reads a rock in under two seconds and hears wreckage from much further away.", m => { m.scanRange = 2600; m.scanSeconds = 1.8f; m.signalKm = 60; m.seams = 2; }),
                Module("Scanner S3", "scanner_s3", "S3 deep array", MountType.Utility, MountSize.Small, ModuleRole.Scanner, "utility_array2", 260, -14, 3, 2, EquipmentTier.Advanced, 8400, "Built at Farlight for people who look at quiet things. Shows every seam of a rock.", m => { m.scanRange = 4500; m.scanSeconds = 1.0f; m.signalKm = 140; m.seams = 3; }),
                Module("Recovery R1", "recovery_r1", "R1 recovery beam", MountType.Utility, MountSize.Small, ModuleRole.Salvage, "utility_recovery", 240, -10, 5, 2, EquipmentTier.Standard, 1300, "Cuts loose what a wreck still holds and draws it in. Rough on fragile goods.", m => { m.salvageRange = 90; m.salvageRate = 1; m.efficiency = 0.8f; }),
                Module("Recovery R2", "recovery_r2", "R2 recovery beam", MountType.Utility, MountSize.Small, ModuleRole.Salvage, "utility_recovery2", 300, -16, 7, 2, EquipmentTier.Enhanced, 4600, "Longer reach, a gentler grip and nearly twice the pull.", m => { m.salvageRange = 160; m.salvageRate = 1.8f; m.efficiency = 0.92f; }),
                Module("Recovery Halden", "recovery_lx", "Halden grapple", MountType.Utility, MountSize.Small, ModuleRole.Salvage, "utility_recovery", 210, -12, 4, 1, EquipmentTier.Legacy, 14000, "Older than the lanes. Takes things out of a wreck without a scratch, and nobody builds them any more.", m => { m.salvageRange = 260; m.salvageRate = 3; m.efficiency = 1; }),
                Module("Sprint Engine", "engine_hd44", "HD-44 sprint engine", MountType.MainEngine, MountSize.Medium, ModuleRole.MainEngine, "engine_sprint", 3000, -52, 72, 18, EquipmentTier.Enhanced, 11500, "An HD-40 with a new throat. More push, more speed, and a hungrier injector.", m => { m.thrust = 1.2f; m.performance = 1.15f; }),
                Module("Kestrel Engine", "engine_kestrel", "Kestrel test engine", MountType.MainEngine, MountSize.Medium, ModuleRole.MainEngine, "engine_kestrel", 2700, -75, 95, 26, EquipmentTier.Prototype, 27000, "Six were built and five are accounted for. Needs a strong reactor to show what it can do.", m => { m.thrust = 1.4f; m.performance = 1.35f; }),
                Module("Heavy Engine HD96", "engine_hd96", "HD-96 heavy engine", MountType.MainEngine, MountSize.Large, ModuleRole.MainEngine, "engine_heavy2", 6100, -85, 125, 28, EquipmentTier.Enhanced, 19000, "Freight torch with a better nozzle. Exchange both engines, or fly in circles.", m => { m.thrust = 0.6f; m.performance = 1.15f; }),
                Module("Booster B4", "booster_b4", "B4 booster", MountType.Booster, MountSize.Small, ModuleRole.Booster, "engine_booster2", 880, -16, 34, 10, EquipmentTier.Enhanced, 3600, "A third more push for as long as the bottle lasts.", m => m.performance = 1.3f),
                Module("Booster B6", "booster_b6", "B6 booster", MountType.Booster, MountSize.Small, ModuleRole.Booster, "engine_booster2", 860, -24, 46, 13, EquipmentTier.Advanced, 8800, "For people who are late.", m => m.performance = 1.6f),
                Module("Reactor C4", "reactor_c4", "C4 reactor", MountType.InteriorReactor, MountSize.Medium, ModuleRole.Reactor, "reactor", 1800, 165, 26, 6, EquipmentTier.Enhanced, 9800, "The C3 with a denser core. Room for a sprint engine and a working laser at the same time."),
                Module("Reactor C7", "reactor_c7", "C7 reactor", MountType.InteriorReactor, MountSize.Large, ModuleRole.Reactor, "reactor", 3600, 360, 50, 11, EquipmentTier.Advanced, 21000, "Foundry plant, cut down to fit a ship. Feeds two heavy cutters without a flicker."),
                Module("Cargo Rack R6", "rack_r6", "R6 overhead rack", MountType.InteriorCargo, MountSize.Small, ModuleRole.Cargo, "hold_rack", 260, 0, 0, 0, EquipmentTier.Standard, 1800, "Shelves and nets under the ceiling of the hold. Six more units.", m => m.cargoUnits = 6),
                Module("Cargo Rack R12", "rack_r12", "R12 lashing system", MountType.InteriorCargo, MountSize.Medium, ModuleRole.Cargo, "hold_rack", 520, 0, 0, 0, EquipmentTier.Enhanced, 4800, "Moving racks that use the space people walk in. Twelve more units.", m => m.cargoUnits = 12),
                Module("Cargo Rack R24", "rack_r24", "R24 freight grid", MountType.InteriorCargo, MountSize.Large, ModuleRole.Cargo, "hold_rack", 1300, 0, 0, 0, EquipmentTier.Enhanced, 9600, "A full freight grid. Only a large hold takes it. Twenty-four more units.", m => m.cargoUnits = 24),
            };
            g.modules = g.modules.Concat(list).ToArray(); g.components = g.components.Concat(new[] { longGun, m2, m3, px }).ToArray();
        }

        static ModuleDefinition Find(GameAssets g, string id) => g.modules.First(m => m.id == id);
        static MountPoint Mount(string id, string name, MountType t, MountSize size, Vector3 p, ModuleDefinition d, bool mirror = false) => new MountPoint { id = id, displayName = name, type = t, size = size, position = p, defaultModule = d, mirrored = mirror };

        // ------------------------------------------------------------------ the mining vessel
        static ShipDefinition BuildDelver(GameAssets g)
        {
            var flight = Data<FlightTuning>("Ships/Delver Flight", t => { var v = FlightValues.Default; v.maxSpeed = 88; v.boostSpeed = 170; v.reverseSpeed = 48; v.strafeSpeed = 42; v.acceleration = 14; v.boostAcceleration = 52; v.braking = 62; v.strafeAcceleration = 34; v.driftCompensation = 44; v.responsiveness = 2.8f; v.pitchRate = 44; v.yawRate = 40; v.rollRate = 62; v.angularAcceleration = 150; v.angularResponse = 4.6f; v.turnAtFullSpeed = 0.7f; v.boostSeconds = 4.5f; v.boostRecharge = 9; v.cruiseSpeed = 30000; v.cruiseSpool = 4; v.referenceMass = 48500; t.values = v; });
            return Data<ShipDefinition>("Ships/Delver", s =>
            {
                s.id = "delver"; s.displayName = "Delver"; s.registry = "BN-7730"; s.hullClass = HullClass.Miner; s.hullModel = "delver_hull"; s.hullMass = 34000; s.flight = flight; s.landedHeight = 1.44f; s.cargoCapacity = 36; s.price = 46000; s.miningBonus = 1.35f; s.markings = "delver"; s.purpose = "Mining vessel"; s.chaseDistance = 28;
                s.description = "Two laser pods, an ore crusher and drums along the stern. Holds still like nothing else, and takes all day to get anywhere.";
                var laser = Find(g, "mining_m1"); var engine = Find(g, "engine_hd40"); var booster = Find(g, "booster_b2"); const float pod = MinerModels.PodX;
                s.mounts = new[] { Mount("pod_s", "Laser pod stbd", MountType.Weapon, MountSize.Medium, new Vector3(pod, 1.28f, 5.3f), laser), Mount("pod_p", "Laser pod port", MountType.Weapon, MountSize.Medium, new Vector3(-pod, 1.28f, 5.3f), laser), Mount("engine_s", "Engine stbd", MountType.MainEngine, MountSize.Medium, new Vector3(1.15f, 0.8f, -7.3f), engine), Mount("engine_p", "Engine port", MountType.MainEngine, MountSize.Medium, new Vector3(-1.15f, 0.8f, -7.3f), engine), Mount("booster_s", "Booster stbd", MountType.Booster, MountSize.Small, new Vector3(2.6f, 2.55f, -5.5f), booster), Mount("booster_p", "Booster port", MountType.Booster, MountSize.Small, new Vector3(-2.6f, 2.55f, -5.5f), booster, true), Mount("utility", "Utility fore", MountType.Utility, MountSize.Small, new Vector3(0, 2.98f, 2.9f), Find(g, "scanner_s1")), Mount("utility_2", "Utility aft", MountType.Utility, MountSize.Small, new Vector3(0, 2.98f, -0.6f), null), Mount("reactor", "Reactor bay", MountType.InteriorReactor, MountSize.Large, new Vector3(1.1f, 0.12f, -5.55f), Find(g, "reactor_c6")), Mount("hold", "Hold ceiling", MountType.InteriorCargo, MountSize.Large, new Vector3(0, 2.36f, -1.4f), null) };
                Bounds B(float x, float y, float z, float w, float h, float d) => new Bounds(new Vector3(x, y, z), new Vector3(w, h, d));
                s.collision = new[] { B(0, 0.95f, 6.2f, 4.7f, 3.9f, 4.8f), B(0, 0.9f, 2.6f, 4.3f, 3.6f, 3.0f), B(0, 0.95f, -1.5f, 5.5f, 3.9f, 6), B(0, 0.9f, -5.9f, 5.0f, 3.6f, 3.2f), B(0, 0.45f, -2.9f, 9.1f, 2.4f, 6.3f), B(0, 0.75f, 5.5f, 8.4f, 1.5f, 3.4f), B(0, -0.85f, 7.3f, 4.0f, 0.9f, 3.8f), B(0, -1.2f, 0.5f, 4.2f, 0.5f, 9.2f), B(0, 3.0f, -5.4f, 7.6f, 2.0f, 3.8f) };
                const float c = MinerModels.CabShift; s.dashOffset = new Vector3(0, 0, c); s.seatPosition = new Vector3(0, 0, 4.95f + c); s.pilotEye = new Vector3(0, 1.27f, 5.08f + c); s.standUpPosition = new Vector3(0, 0, 4.2f + c); s.wakePosition = new Vector3(-0.1f, 0, 3.0f); s.wakeYaw = 0; s.hatchPosition = new Vector3(-2.18f, 0, MinerModels.HatchZ); s.lightSwitch = new Vector3(1.55f, 1.1f, 2.1f); s.bunk = new Vector3(1.3f, 0.6f, 3.6f);
                s.cockpitZone = new Vector2(5.1f, 9.2f); s.cabinZone = new Vector2(1.7f, 4.7f); s.cargoZone = new Vector2(-4, 1.4f); s.reactorZone = new Vector2(-7, -4.3f); s.doors = new[] { new DoorPlacement { z = 4.85f, displayName = "Cab" }, new DoorPlacement { z = 1.55f, displayName = "Hold" }, new DoorPlacement { z = -4.15f, displayName = "Engineering" } };
                PropPlacement P(string id, float x, float y, float z, float yaw = 0) => new PropPlacement { modelId = "prop_" + id, position = new Vector3(x, y, z), yaw = yaw, scale = 1 };
                s.props = new[] { P("mug", -1.3f, 0.95f, 4.3f, 70), P("plant", -1.55f, 0.94f, 3.62f), P("extinguisher", -0.85f, 0.02f, 3.2f, 90), P("boots", 0.72f, 0, 4.1f, -80), P("toolbox", -0.75f, 0, -5.9f, 90), P("bobble", 0.44f, 0.87f, 6.5f + c), P("duffel", 1.4f, 0, 2.05f, 14) };
                var slots = new List<Vector3>(); for (int y = 0; y < 2; y++) for (int z = 0; z < 4; z++) foreach (int x in new[] { -1, 1 }) slots.Add(new Vector3(1.68f * x, 0.03f + y * 0.86f, -3.4f + z * 1.08f)); s.cargoSlots = slots.ToArray();
                JetPoint J(float x, float y, float z, float dx, float dy, float dz) => new JetPoint { position = new Vector3(x, y, z), direction = new Vector3(dx, dy, dz) };
                s.jets = new[] { J(2.72f, 2.2f, 4.35f, 1, 0, 0), J(2.4f, 2.57f, 4.35f, 0, 1, 0), J(2.42f, -0.45f, 7.6f, 1, 0, 0), J(2.1f, -0.82f, 7.6f, 0, -1, 0), J(2.4f, 2.2f, 4.78f, 0, 0, 1), J(2.67f, 1.7f, -6.95f, 1, 0, 0), J(2.35f, 2.07f, -6.95f, 0, 1, 0), J(2.35f, -0.97f, -6.9f, 0, -1, 0), J(2.1f, -0.45f, 8.03f, 0, 0, 1) };
                s.engineLight = new Vector3(0, 0.8f, -9.9f); s.muzzleLight = new Vector3(0, 1.9f, 7.6f); s.headLight = new Vector3(0, 0.4f, 9.3f); s.lamps = Lamps(new Vector3(-1.6f, 4.12f, -4.9f), new Vector3(-0.7f, 4.65f, -2.8f), new Vector3(0, -1.08f, 1.0f), new Vector3(1.45f, 0.28f, 8.74f));
            });
        }

        // ------------------------------------------------------------------ places to work
        static void BuildWorkplaces(GameAssets g)
        {
            ModuleDefinition[] Shelf(string ids) => ids.Split(' ').Select(id => Find(g, id)).ToArray();
            void Stock(string site, string ids) { var s = g.systems.SelectMany(y => y.sites).First(x => x.id == site); if (s.equipment.Length > 0 && !overwrite) return; s.equipment = Shelf(ids); EditorUtility.SetDirty(s); }
            Stock("kessler7", "turret_mk1 mining_m1 mining_m2 scanner_s1 scanner_s2 recovery_r1 engine_hd40 engine_hd90 booster_b2 reactor_c3 reactor_c6 rack_r6 rack_r12");
            Stock("anvil", "turret_mk1 turret_mk2 mining_m1 mining_m2 mining_m3 scanner_s2 recovery_r1 recovery_r2 engine_hd40 engine_hd44 engine_hd90 engine_hd96 booster_b4 booster_b6 reactor_c4 reactor_c6 reactor_c7 rack_r12 rack_r24");
            Stock("farlight", "turret_mk2 mining_m1 scanner_s1 scanner_s2 scanner_s3 recovery_r1 recovery_r2 engine_hd44 booster_b2 booster_b4 reactor_c3 reactor_c4 rack_r6 rack_r12 rack_r24");

            const float Large = 1.9f; /* wrecks were real ships: much larger than the one that comes to search them */ CommodityDefinition Good(string id) => g.commodities.First(c => c.id == id);
            SalvageItem Goods(string label, string id, int least, int most, float x, float y, float z, float chance = 1, float work = 1) => new SalvageItem { label = label, commodity = Good(id), least = least, most = most, position = new Vector3(x, y, z) * Large, chance = chance, work = work };
            SalvageItem Gear(string label, string ids, float x, float y, float z, float chance, float work = 2.5f) => new SalvageItem { label = label, modules = Shelf(ids), position = new Vector3(x, y, z) * Large, chance = chance, work = work };
            WreckPiece W(string model, float x, float y, float z, float ex, float ey, float ez, float scale = 1) => new WreckPiece { model = "wreck_" + model, position = new Vector3(x, y, z) * Large, euler = new Vector3(ex, ey, ez), scale = scale * Large };
            SalvageSiteDefinition Site(string file, Action<SalvageSiteDefinition> fill) => Data<SalvageSiteDefinition>("Salvage/" + file, fill);

            var barnard = g.systems.First(s => s.id == "barnard"); var gliese = g.systems.First(s => s.id == "gliese687");
            var marigold = Site("The Marigold", s =>
            {
                s.id = "marigold"; s.displayName = "The Marigold"; s.kind = "ORE CARRIER"; s.description = "She missed her approach to Kessler 7 nineteen years ago. The crew was picked up the same day. The cargo was not."; s.offsetKm = new Vector3(3, 1.4f, 21); s.euler = new Vector3(8, 40, -17); s.radius = 105; s.signal = 1.2f; s.seed = 5101; s.restockHours = 60;
                s.pieces = new[] { W("hull", 0, 0, 0, 0, 0, 0, 1.5f), W("bow", 6, -3, 30, 18, 24, 40, 1.5f), W("hull", -14, 5, -34, 25, -38, 70, 1.2f), W("tank", 20, 7, -8, 30, 10, 0, 1.1f), W("truss", -18, -8, 12, 12, 70, 20, 1.3f), W("panel", 14, -12, 14, 60, 20, 10, 1.2f), W("truss", 8, 13, -26, 70, 10, 0) };
                s.items = new[] { Goods("Ore bins, still strapped down", "ore", 4, 7, 0, -0.6f, 4), Goods("Ingots from the ballast rack", "metals", 2, 4, -4, 0.5f, -19, 1, 1.3f), Goods("A floating coolant tank", "water", 2, 4, 25, 12, -4), Goods("Bridge electronics", "electronics", 1, 3, 9, 4, 27, 0.8f, 1.5f), Goods("Spare cells", "energy_cells", 1, 4, -21, -5, 17, 0.7f), Gear("A crate with something heavy in it", "mining_m1 turret_mk2 rack_r6", -13, 11, -27, 1), Gear("Her survey array, almost whole", "scanner_s2 booster_b4", 12, 6, 37, 0.35f, 3) };
            });
            var cinder = Site("Cinder Drift", s =>
            {
                s.id = "cinder"; s.displayName = "Cinder Drift"; s.kind = "DEBRIS FIELD"; s.description = "What is left of a survey platform above Barnard e. Somebody was testing engines here, and somebody else stopped paying for it."; s.body = barnard.planets.First(p => p.id == "barnard_e"); s.offsetKm = new Vector3(170, 26, 180); s.radius = 170; s.signal = 8; s.seed = 5202; s.restockHours = 72;
                s.pieces = new[] { W("dish", 0, 0, 0, 40, 10, 25, 1.4f), W("truss", 26, 4, 10, 10, 30, 0, 1.4f), W("truss", -24, -9, 20, 60, 110, 0, 1.4f), W("panel", 16, 18, -20, 24, 60, 40, 1.4f), W("panel", -30, 12, -16, 70, 0, 15, 1.4f), W("tank", 40, -14, -22, 0, 40, 20), W("hull", -12, -20, -42, 12, 80, 30, 0.9f), W("truss", 6, 26, 34, 85, 20, 10) };
                s.items = new[] { Goods("Instrument racks", "electronics", 2, 4, 4, -7, 6, 1, 1.5f), Goods("Tile stock", "shielding", 2, 5, -28, -3, 26), Goods("Loose ingots", "metals", 3, 5, 30, 9, 4), Goods("Buffer cells", "energy_cells", 3, 6, 20, 24, -14), Goods("Platinum contacts", "platinoids", 1, 2, -34, 17, -8, 0.7f, 2), Gear("A test article, still in its cradle", "engine_kestrel engine_hd44", -8, -12, -46, 1, 4), Gear("Attitude boosters", "booster_b4 booster_b6", 44, -8, -14, 0.5f, 3) };
            });
            var halcyon = Site("Longliner Halcyon", s =>
            {
                s.id = "halcyon"; s.displayName = "Longliner Halcyon"; s.kind = "PASSENGER LINER"; s.description = "She came from Sol with eleven hundred people, and they walked off her at Kessler in one night. Her name is in a good many families."; s.body = barnard.planets.First(p => p.id == "barnard_c"); s.offsetKm = new Vector3(-190, -30, 210); s.euler = new Vector3(-14, 120, 32); s.radius = 240; s.signal = 7; s.seed = 5303; s.restockHours = 96;
                s.pieces = new[] { W("hull", 0, 0, 0, 0, 0, 0, 2.2f), W("hull", 3, 2, 44, 6, 8, 20, 2.2f), W("bow", 10, 0, 86, 10, 20, 44, 2.2f), W("hull", -10, -6, -46, -14, -20, 60, 2), W("tank", 26, 12, 20, 0, 30, 10, 1.6f), W("tank", -28, 8, -16, 20, 0, 40, 1.6f), W("panel", 32, -16, -30, 40, 60, 0, 1.6f), W("truss", -30, -14, 34, 20, 100, 0, 1.6f) };
                s.items = new[] { Goods("The ship's pharmacy", "pharma", 2, 4, 2, 1, 12, 1, 1.5f), Goods("Sealed stores", "food", 3, 7, 4, 3, 38), Goods("Cabin systems", "electronics", 2, 4, -8, -4, -38, 1, 1.5f), Goods("Radiation tiles", "shielding", 3, 6, 34, 18, 28), Goods("Emergency cells", "energy_cells", 3, 6, -34, 3, -8), Gear("The purser's strongroom", "recovery_lx mining_px", 0, -2, -14, 1, 5), Gear("Shuttle bay spares", "scanner_s2 booster_b4 rack_r12", 20, -10, 60, 0.6f, 3) };
            });
            var lantern = Site("Old Lantern", s =>
            {
                s.id = "lantern"; s.displayName = "Old Lantern"; s.kind = "DEAD RELAY"; s.description = "The relay that brought the first lane to Gliese 687. Farlight took its place, and nobody came back to switch it off."; s.body = gliese.planets.First(p => p.id == "gj687_c"); s.offsetKm = new Vector3(-420, 60, 640); s.radius = 130; s.signal = 9; s.seed = 5404; s.restockHours = 96;
                s.pieces = new[] { W("dish", 0, 6, 0, 20, 0, 10, 2), W("truss", 0, -20, 4, 90, 0, 0, 1.6f), W("panel", 20, -12, 0, 0, 10, 24, 1.8f), W("panel", -22, -14, 2, 0, 170, -30, 1.8f), W("tank", 8, -34, 10, 0, 0, 30), W("hull", -18, -36, -16, 40, 30, 0, 0.8f) };
                s.items = new[] { Goods("Relay cores", "electronics", 3, 5, 0, -13, 5, 1, 2), Goods("Contacts and mirrors", "platinoids", 1, 3, 4, 17, 2, 0.9f, 2), Goods("Magnet stock", "rare_earths", 2, 4, 12, -29, 14), Goods("Drained cells", "energy_cells", 1, 3, -22, -30, -10), Gear("Its receiver, dark but whole", "scanner_s3", 3, 24, 6, 0.6f, 4), Gear("A service drone's tools", "recovery_r2 mining_px", 24, -8, 6, 0.5f, 3) };
            });
            if (barnard.fields.Length == 0 || overwrite)
            {
                barnard.fields = new[] { Field(barnard, "Tally Field", new Vector3(-6, 1, 34), "The nearest dense part of the belt. Every miner on Kessler 7 started here."), Field(barnard, "Coldwater Reach", new Vector3(12, -2, -132), "Two hours of old claims, then rocks that nobody has marked. Rich, and far from help.") };
                barnard.salvage = new[] { marigold, cinder, halcyon }; gliese.salvage = new[] { lantern }; gliese.fields = new ProspectingField[0]; EditorUtility.SetDirty(barnard); EditorUtility.SetDirty(gliese);
            }
        }

        /// <summary>A prospecting field at the densest place of the belt near a wanted one, measured with the rule that makes the rocks.</summary>
        static ProspectingField Field(StarSystemDefinition s, string name, Vector3 near, string text)
        {
            double3 home = s.OutpostPosition; float best = -1; Vector3 at = near; for (int x = -10; x <= 10; x += 2) for (int y = -2; y <= 2; y++) for (int z = -10; z <= 10; z += 2)
            {
                var o = near + new Vector3(x, y, z); double3 w = home + (double3)(float3)o * 1000; double r = math.abs(math.length(w.xz) / 1000 - s.belt.orbitKm) / s.belt.halfWidthKm, v = math.abs(w.y) / 1000 / s.belt.halfHeightKm; float sum = 0;
                for (int i = -2; i <= 2; i++) for (int j = -1; j <= 1; j++) for (int k = -2; k <= 2; k++) { float n = noise.snoise((float3)((int3)math.floor(w / Space.AsteroidField.CellSize) + new int3(i, j, k)) * 0.23f) * 0.5f + 0.5f; sum += n * n; } sum *= (float)(math.saturate(1.25 - r) * math.saturate(1.25 - v)); if (sum > best) { best = sum; at = o; }
            }
            return new ProspectingField { displayName = name, offsetKm = at, description = text };
        }
    }
}
