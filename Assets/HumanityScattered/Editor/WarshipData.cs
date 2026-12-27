using System.Linq;
using HumanityScattered.Data;
using UnityEditor;
using UnityEngine;

namespace HumanityScattered.EditorTools
{
    /// <summary>
    /// Large warships. Two hulls put together from the same sections, three configurations of hardware. Positions are in the
    /// ship's own space: y up, z forward, mounts look up unless turned by their euler angles.
    /// </summary>
    public static partial class ProjectSetup
    {
        static MountPoint On(MountPoint m, float x = 0, float y = 0, float z = 0, float arc = 0, float scale = 0) { m.euler = new Vector3(x, y, z); m.arc = arc; m.scale = scale; return m; }
        static PropPlacement Section(string id, float x, float y, float z, float yaw = 0) => new PropPlacement { modelId = "war_s_" + id, position = new Vector3(x, y, z), yaw = yaw, scale = 1 };

        /// <summary>A turret for large ships. Medium ones use the small ships' adapter and yoke, so they fit those ships as well.</summary>
        static ModuleDefinition WarTurret(string file, string id, string name, MountSize size, EquipmentTier tier, int price, float mass, float power, float structure, float yaw, float pitch, ComponentDefinition gun, string text) => Module(file, id, name, MountType.Weapon, size, ModuleRole.Turret, "turret_adapter", mass, power, 6, 4, tier, price, text, m =>
        {
            bool large = size == MountSize.Large; m.structure = structure; m.forSale = false; m.parts = new[] { new ModulePart { id = "adapter", model = large ? "war_barbette" : "turret_adapter" }, new ModulePart { id = "yoke", parent = "adapter", model = large ? "war_house" : "turret_yoke", position = new Vector3(0, large ? 0.7f : 0.15f, 0), joint = JointKind.Yaw, minAngle = -180, maxAngle = 180, speed = yaw }, new ModulePart { id = "weapon", parent = "yoke", position = new Vector3(0, large ? 1.15f : 0.42f, large ? 0.8f : 0), joint = JointKind.Pitch, minAngle = -6, maxAngle = 80, speed = pitch, slot = "weapon" } }; m.defaultComponents = new[] { gun };
        });

        static void BuildWarships(GameAssets g)
        {
            var flak = Gun("Weapon Flak", "flak_quad", "Quad 25 mm flak", "weapon_flak", 420, -10, 18, 7, 950, 1700, 5, 0.9f, 1, 0.3f, 0.55f, 0.9f, "turret.cannon", new Color(1, 0.55f, 0.2f), "Four barrels, ten rounds at a time. It does not aim so much as fill the air.", new Vector3(-0.26f, 0.12f, 1.55f), new Vector3(0.26f, -0.12f, 1.55f), new Vector3(-0.26f, -0.12f, 1.55f), new Vector3(0.26f, 0.12f, 1.55f)); Pattern(flak, 10, 1.7f, false);
            var chain = Gun("Weapon Chain", "chain_twin", "Twin 50 mm chain cannon", "weapon_chain", 640, -14, 24, 1.7f, 1150, 2300, 13, 0.85f, 1.15f, 0.9f, 0.14f, 1.5f, "turret.cannon", new Color(1, 0.85f, 0.45f), "Made to fire in turns with its neighbours, so that somebody is always shooting.", new Vector3(-0.18f, 0, 1.95f), new Vector3(0.18f, 0, 1.95f)); Pattern(chain, 0, 0, true);
            var battery = Gun("Weapon Battery", "battery_120", "Twin 120 mm battery", "weapon_battery", 5200, -60, 90, 0.5f, 820, 3400, 44, 0.7f, 1.4f, 6, 0.12f, 4.2f, "turret.battery", new Color(1, 0.5f, 0.25f), "Built for shooting at ships that cannot dodge. You can.", new Vector3(-0.62f, 0, 7.1f), new Vector3(0.62f, 0, 7.1f)); Pattern(battery, 0, 0, false);
            var flakT = WarTurret("Turret W Flak", "turret_wf", "WF quad flak", MountSize.Medium, EquipmentTier.Enhanced, 9800, 700, -8, 150, 95, 80, flak, "Taken off a warship. Ten rounds, a pause, ten rounds. Unpleasant from in front.");
            var chainT = WarTurret("Turret W Chain", "turret_wc", "WC chain cannon", MountSize.Medium, EquipmentTier.Advanced, 14500, 940, -10, 180, 58, 50, chain, "One of a set that fired in turn. Alone it keeps a slower time, but every round counts.");
            var pulse = g.components.First(c => c.id == "pulse_lance"); var pulseT = WarTurret("Turret W Pulse", "turret_wp", "WP pulse battery", MountSize.Medium, EquipmentTier.Advanced, 15800, 820, -10, 150, 75, 60, pulse, "The pulse lance on a warship's traverse. Comes from yards that do not advertise.");
            var batteryT = WarTurret("Turret W Battery", "turret_wb", "WB heavy battery", MountSize.Large, EquipmentTier.Advanced, 26000, 14000, -40, 380, 22, 16, battery, "Fourteen tonnes. No small ship can carry it, but plenty of people will pay for it.");
            ModuleDefinition Part(string file, string id, string name, MountType type, ModuleRole role, string model, float mass, float power, int price, float structure, string text, System.Action<ModuleDefinition> more = null) => Module(file, id, name, type, MountSize.Large, role, model, mass, power, 20, 10, EquipmentTier.Enhanced, price, text, m => { m.structure = structure; m.forSale = false; more?.Invoke(m); });
            var engine = Part("War Engine", "engine_w", "W-300 drive", MountType.MainEngine, ModuleRole.MainEngine, "war_engine", 30000, -60, 0, 420, "Pushes a thousand tonnes, eventually.", m => m.thrust = 0.5f); var third = Part("War Engine T", "engine_w3", "W-300T drive", MountType.MainEngine, ModuleRole.MainEngine, "war_engine", 30000, -60, 0, 420, "Fitted in threes.", m => m.thrust = 0.334f);
            var vent = Part("War Vent", "vent_w", "Drive vent", MountType.Drive, ModuleRole.Vent, "war_vent", 2600, 0, 0, 170, "Lets the heat of the reactor out. Without it the reactor has to be throttled."); var sensor = Part("War Sensor", "sensor_w", "Fire control array", MountType.Utility, ModuleRole.Sensor, "war_sensor", 1800, -20, 11500, 140, "Eyes of a warship. Navigators pay well for one that still works.");
            var shield = Part("War Shield", "shield_w", "W1 shield generator", MountType.Defensive, ModuleRole.Shield, "war_shield", 6200, -60, 17500, 240, "Covers a hundred metres of hull, as long as nobody shoots at it.", m => { m.shield = 520; m.shieldRegen = 16; m.shieldDelay = 9; }); var reactor = Part("War Reactor", "reactor_w", "Fusion core", MountType.InteriorReactor, ModuleRole.Reactor, "reactor", 60000, 900, 0, 0, "Somewhere in the middle, behind everything.");
            var parts = new[] { flakT, chainT, pulseT, batteryT, engine, third, vent, sensor, shield, reactor }; g.modules = g.modules.Concat(parts).ToArray(); g.components = g.components.Concat(new[] { flak, chain, battery }).ToArray();

            const MountType G = MountType.Weapon; const MountSize M = MountSize.Medium, L = MountSize.Large; const float big = 2.1f; MountPoint Gm(string id, string n, float x, float y, float z, ModuleDefinition d) => On(Mount(id, n, G, d.size, new Vector3(x, y, z), d), 0, 0, 0, 0, d.size == L ? 1 : big); MountPoint Eng(int i, float x, float z, ModuleDefinition d) => Mount("engine_" + i, "Drive " + i, MountType.MainEngine, L, new Vector3(x, 0, z), d);
            ShipDefinition War(string file, string id, string name, HullClass c, float mass, float hull, FlightTuning flight, string text, PropPlacement[] sections, Bounds[] boxes, MountPoint[] mounts, LampPoint[] lamps) => Data<ShipDefinition>("Ships/Warships/" + file, s => { s.id = id; s.displayName = name; s.hullClass = c; s.hullModel = ""; s.hullMass = mass; s.hullPoints = hull; s.flight = flight; s.description = text; s.sections = sections; s.collision = boxes; s.mounts = mounts; s.lamps = lamps; s.cargoCapacity = 0; s.price = 0; s.jets = new JetPoint[0]; });
            LampPoint[] Lights(float w, float bow, float stern, float top) => new[] { new LampPoint { position = new Vector3(-w, 0, 0), color = new Color(1, 0.1f, 0.05f), size = 2.4f }, new LampPoint { position = new Vector3(w, 0, 0), color = new Color(0.05f, 1, 0.35f), size = 2.4f }, new LampPoint { position = new Vector3(0, top, stern), color = new Color(1, 0.35f, 0.1f), size = 4, pattern = 1 }, new LampPoint { position = new Vector3(0, 0, bow), color = new Color(1, 0.2f, 0.1f), size = 3 } };

            // ---- the Harrow: ram bow, one middle section. Its guns look forward and up; its belly holds the sensors.
            var harrowSections = new[] { Section("stern", 0, 0, -18), Section("mid", 0, 0, 0), Section("ram", 0, 0, 18), Section("tower", 0, 6, -12) }; var harrowBoxes = new[] { Box(0, 0, -15, 20, 12, 66), Box(0, -0.1f, 25, 18.4f, 11.2f, 14), Box(0, -0.7f, 41, 11.5f, 7.6f, 18), Box(0, -2, 55.5f, 4, 3.2f, 11), Box(0, 9, -12, 7.2f, 6.4f, 10) }; var harrowFlight = Flight("Warships/Harrow Flight", 52, 53, 5, 6, 7, 4, 0.8f, 5, 6.5f, 6, 5, 1.1f, 4, 20, 900000, 18000);
            MountPoint[] Harrow(ModuleDefinition a, ModuleDefinition b, ModuleDefinition rear, bool twin, bool belly) => new[]
            {
                Gm("gun_1", "Bow gun port", -4.2f, 5.7f, 27, a), Gm("gun_2", "Bow gun stbd", 4.2f, 5.7f, 27, a), Gm("gun_3", "Bow gun centre", 0, 4.6f, 35, b), rear.size == L ? Gm("gun_4", "Stern battery", 0, 5.8f, -27, rear) : Gm("gun_4", "Stern gun", 0, 5.8f, -27, rear), On(Mount("gun_5", "Belly gun", G, M, new Vector3(0, -6, 22), belly ? a : null), 0, 0, 180, 0, big), On(Mount("gun_6", "Stern gun 2", G, M, new Vector3(0, 5.8f, -36), twin ? rear : null), 0, 0, 0, 0, big),
                Eng(1, 5.6f, -48, engine), Eng(2, -5.6f, -48, engine), On(Mount("vent_s", "Vent stbd", MountType.Drive, L, new Vector3(9.4f, 0, -30), vent), 0, 0, -90), On(Mount("vent_p", "Vent port", MountType.Drive, L, new Vector3(-9.4f, 0, -30), vent), 0, 0, 90), On(Mount("sensor", "Sensor array", MountType.Utility, L, new Vector3(0, -6.1f, 0), sensor), 0, 0, 180), On(Mount("sensor_2", "Mast sensor", MountType.Utility, L, new Vector3(0, 12, -13), belly ? sensor : null), 0, 180, 0) /* looks astern */, Mount("shield", "Shield generator", MountType.Defensive, L, new Vector3(0, 6, 4), shield), Mount("reactor", "Reactor", MountType.InteriorReactor, L, Vector3.zero, reactor)
            };
            // ---- the Palisade: blunt bow, two middle sections, bastions at the sides. Slower, tougher, guns to all sides but few straight down.
            var palFlight = Flight("Warships/Palisade Flight", 34, 35, 3, 4, 5, 2.5f, 0.6f, 3, 3.8f, 4, 3, 0.9f, 4, 20, 1700000, 15000);
            var palisade = War("Palisade", "palisade", "Siege monitor", HullClass.Cruiser, 1500000, 6200, palFlight, "Two heavy batteries in front and a bastion on each side. It was built to stop in front of a port and stay there.", new[] { Section("stern", 0, 0, -36), Section("mid", 0, 0, -18), Section("mid", 0, 0, 18), Section("blunt", 0, 0, 36), Section("sponson", 10, 0, 14), Section("sponson", -10, 0, 14, 180), Section("tower", 0, 6, -20) },
                new[] { Box(0, 0, -15, 20, 12, 102), Box(0, 0, 45, 19, 11.4f, 18), Box(0, -0.6f, 57.5f, 14.5f, 8, 8), Box(12.4f, 0, 14, 5, 6, 26), Box(-12.4f, 0, 14, 5, 6, 26), Box(0, 9, -20, 7.2f, 6.4f, 10) },
                new[]
                {
                    Gm("battery_1", "Fore battery", 0, 5.7f, 46, batteryT), Gm("battery_2", "Second battery", 0, 6, 30, batteryT), On(Mount("side_1", "Stbd upper gun", G, M, new Vector3(12.6f, 3, 14), chainT), 0, 90, 0, 105, big), On(Mount("side_2", "Stbd lower gun", G, M, new Vector3(12.6f, -3, 14), chainT), 0, 90, 180, 105, big), On(Mount("side_3", "Port upper gun", G, M, new Vector3(-12.6f, 3, 14), chainT), 0, -90, 0, 105, big), On(Mount("side_4", "Port lower gun", G, M, new Vector3(-12.6f, -3, 14), chainT), 0, -90, 180, 105, big), Gm("rear_1", "Rear gun", 0, 5.8f, -50, flakT),
                    Eng(1, 5.6f, -66, third), Eng(2, 0, -66, third), Eng(3, -5.6f, -66, third), Mount("vent_1", "Upper vent", MountType.Drive, L, new Vector3(0, 5.6f, -42), vent), On(Mount("vent_2", "Lower vent", MountType.Drive, L, new Vector3(0, -5.6f, -46), vent), 0, 0, 180), Mount("sensor", "Mast sensor", MountType.Utility, L, new Vector3(0, 12, -21), sensor), Mount("shield", "Shield generator fore", MountType.Defensive, L, new Vector3(0, 6, 8), shield), On(Mount("shield_2", "Shield generator belly", MountType.Defensive, L, new Vector3(0, -6, -10), shield), 0, 0, 180), Mount("reactor", "Reactor", MountType.InteriorReactor, L, Vector3.zero, reactor)
                }, Lights(16, 62, -60, 9));
            g.npcShips = g.npcShips.Where(s => s && !s.Capital).Concat(new[]
            {
                War("Harrow", "harrow", "Raider frigate", HullClass.Frigate, 750000, 3600, harrowFlight, "Three quick guns on the bow and one very large one behind the tower. It goes at things head first.", harrowSections, harrowBoxes, Harrow(flakT, flakT, batteryT, false, false), Lights(10.4f, 60, -44, 8)),
                War("Harrow Refit", "harrow_refit", "Refitted frigate", HullClass.Frigate, 760000, 3600, harrowFlight, "The same hull after somebody had money. Pulse guns in front, a pair that fires in turns behind, and a gun under the chin.", harrowSections, harrowBoxes, Harrow(pulseT, flakT, chainT, true, true), Lights(10.4f, 60, -44, 8)), palisade
            }).ToArray();
        }
        static void Pattern(ComponentDefinition c, int burst, float pause, bool chain) { if (c.burst == burst && c.chain == chain) return; c.burst = burst; c.burstPause = pause; c.chain = chain; EditorUtility.SetDirty(c); }
    }
}
