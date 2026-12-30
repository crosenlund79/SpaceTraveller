using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Models;
using UnityEditor;
using UnityEngine;

namespace HumanityScattered.EditorTools
{
    /// <summary>Weapons, defences, the fighter, and the ships of everybody else. All numbers of a fight are here.</summary>
    public static partial class ProjectSetup
    {
        static ComponentDefinition Gun(string file, string id, string name, string model, float mass, float power, float heat, float rate, float speed, float range, float damage, float shield, float hull, float energy, float spread, float calibre, string sound, Color color, string text, params Vector3[] muzzles)
            => Data<ComponentDefinition>("Hardware/" + file, c => { c.id = id; c.displayName = name; c.slot = "weapon"; c.model = model; c.description = text; c.mass = mass; c.power = power; c.heat = heat; c.weapon = WeaponKind.Projectile; c.muzzles = muzzles; c.shotsPerSecond = rate; c.projectileSpeed = speed; c.range = range; c.damage = damage; c.shieldFactor = shield; c.hullFactor = hull; c.energy = energy; c.spread = spread; c.calibre = calibre; c.sound = sound; c.tracer = color; });

        /// <summary>What the guns that already existed do to a ship. Set every time, so older data gets it too.</summary>
        static void Arm(ComponentDefinition c, float damage, float shield, float hull, float energy, float spread, float calibre) { if (c.damage > 0 && !overwrite) return; c.damage = damage; c.shieldFactor = shield; c.hullFactor = hull; c.energy = energy; c.spread = spread; c.calibre = calibre; EditorUtility.SetDirty(c); }

        static void BuildArms(GameAssets g)
        {
            Arm(g.components.First(c => c.id == "autocannon_twin"), 6, 0.8f, 1.1f, 0.35f, 0.14f, 1); Arm(g.components.First(c => c.id == "autocannon_long"), 14, 0.8f, 1.2f, 0.9f, 0.08f, 1.3f);
            var repeater = Gun("Weapon Repeater", "repeater", "20 mm repeater", "weapon_repeater", 120, -6, 10, 5.5f, 850, 1500, 4, 0.85f, 1, 0.2f, 0.4f, 0.7f, "turret.cannon", new Color(1, 0.45f, 0.25f), "One worn barrel and a drum of whatever fits.", new Vector3(0, 0.02f, 1.12f));
            var pulse = Gun("Weapon Pulse", "pulse_lance", "Pulse lance", "weapon_pulse", 260, -30, 26, 4, 2400, 2100, 11, 1.7f, 0.55f, 5.5f, 0.05f, 1.1f, "turret.pulse", new Color(0.4f, 1, 0.8f), "Bolts of plasma, almost as fast as the eye. Strips a shield, tickles a hull.", new Vector3(0, 0.02f, 1.55f));
            var heavy = Gun("Weapon Heavy Cannon", "cannon_heavy", "90 mm cannon", "weapon_heavy", 900, -28, 44, 1.1f, 760, 2700, 64, 0.65f, 1.3f, 7, 0.10f, 2.6f, "turret.heavy", new Color(1, 0.7f, 0.3f), "One shell a second, slow enough to watch. Lead well.", new Vector3(0, 0.03f, 2.25f));
            ModuleDefinition Shield(string file, string id, string name, MountSize size, string model, float mass, float power, EquipmentTier tier, int price, float capacity, float regen, float delay, string text) => Module(file, id, name, MountType.Defensive, size, ModuleRole.Shield, model, mass, power, 6, 4, tier, price, text, m => { m.shield = capacity; m.shieldRegen = regen; m.shieldDelay = delay; });
            ModuleDefinition Armour(string file, string id, string name, MountSize size, string model, float mass, EquipmentTier tier, int price, float points, string text) => Module(file, id, name, MountType.Defensive, size, ModuleRole.Armour, model, mass, 0, 0, 0, tier, price, text, m => m.armour = points);
            var list = new[]
            {
                Turret("Turret R1", "turret_r1", "R1 repeater", MountSize.Small, EquipmentTier.Standard, 420, 240, repeater, "The gun of people who cannot afford a gun. Light, thirsty for nothing, and not very straight."),
                Turret("Turret P2", "turret_p2", "P2 pulse lance", MountSize.Small, EquipmentTier.Enhanced, 5400, 320, pulse, "Takes a shield apart in seconds and drains the capacitor just as fast. Pair it with something that hurts."),
                Turret("Turret H9", "turret_h9", "H9 heavy cannon", MountSize.Medium, EquipmentTier.Advanced, 12800, 900, heavy, "Ninety millimetres on a turret that turns no faster than it has to. For opponents who fly straight."),
                Shield("Shield S1", "shield_s1", "S1 shield", MountSize.Small, "shield_small", 260, -8, EquipmentTier.Standard, 900, 120, 12, 5, "Keeps dust off, and the first few rounds. Every port sells it."),
                Shield("Shield S2", "shield_s2", "S2 shield", MountSize.Small, "shield_small2", 340, -18, EquipmentTier.Enhanced, 5200, 220, 24, 4.2f, "Warden pattern. Nearly twice the charge, and back up sooner."),
                Shield("Shield M1", "shield_m1", "M1 bulwark", MountSize.Medium, "shield_medium", 980, -34, EquipmentTier.Advanced, 13200, 420, 32, 5.5f, "A shield for ships that expect to be hit. Slow to wake, hard to break."),
                Armour("Armour A1", "armour_a1", "A1 plating", MountSize.Small, "armour_small", 1100, EquipmentTier.Standard, 1700, 180, "Ceramic over steel, bolted where it helps most. Needs no power and never wakes up late."),
                Armour("Armour A2", "armour_a2", "A2 citadel plating", MountSize.Medium, "armour_medium", 2900, EquipmentTier.Enhanced, 6400, 460, "Three tonnes of good reasons not to worry. Your engines will notice.")
            };
            g.modules = g.modules.Concat(list).ToArray(); g.components = g.components.Concat(new[] { repeater, pulse, heavy }).ToArray();
        }

        /// <summary>A place for a shield on the ships that had none. Older saves get the standard one fitted.</summary>
        static void Defend(ShipDefinition s, float hull, params MountPoint[] more) { foreach (var m in more) if (s.FindMount(m.id) < 0) s.mounts = s.mounts.Concat(new[] { m }).ToArray(); s.hullPoints = hull; EditorUtility.SetDirty(s); }

        static FlightTuning Flight(string file, float max, float boost, float accel, float boostAccel, float brake, float strafe, float respond, float pitch, float yaw, float roll, float angular, float angularResponse, float seconds, float recharge, float mass, float cruise = 40000) => Data<FlightTuning>("Ships/" + file, t => { var v = FlightValues.Default; v.maxSpeed = max; v.boostSpeed = boost; v.acceleration = accel; v.boostAcceleration = boostAccel; v.braking = brake; v.strafeAcceleration = strafe; v.strafeSpeed = strafe * 1.1f; v.driftCompensation = strafe * 1.3f; v.responsiveness = respond; v.pitchRate = pitch; v.yawRate = yaw; v.rollRate = roll; v.angularAcceleration = angular; v.angularResponse = angularResponse; v.boostSeconds = seconds; v.boostRecharge = recharge; v.referenceMass = mass; v.cruiseSpeed = cruise; t.values = v; });

        static JetPoint Jet(float x, float y, float z, float dx, float dy, float dz) => new JetPoint { position = new Vector3(x, y, z), direction = new Vector3(dx, dy, dz) };
        static Bounds Box(float x, float y, float z, float w, float h, float d) => new Bounds(new Vector3(x, y, z), new Vector3(w, h, d));

        // ------------------------------------------------------------------ the fighter
        static ShipDefinition BuildShrike(GameAssets g)
        {
            var flight = Flight("Shrike Flight", 175, 400, 58, 135, 85, 36, 3.1f, 84, 66, 160, 380, 7.2f, 5, 7, 27000, 36000);
            return Data<ShipDefinition>("Ships/Shrike", s =>
            {
                s.id = "shrike"; s.displayName = "Shrike"; s.registry = "BN-0913"; s.hullClass = HullClass.Fighter; s.hullModel = "shrike_hull"; s.hullMass = 15500; s.flight = flight; s.landedHeight = 1.44f; s.cargoCapacity = 8; s.price = 58000; s.hullPoints = 620; s.markings = "shrike"; s.purpose = "Fighter"; s.chaseDistance = 24;
                s.description = "Two engines, two heavy gun mounts, two for defence, and a bunk as an afterthought. Goes where it looks. Carries almost nothing.";
                var engine = Find(g, "engine_hd40"); var booster = Find(g, "booster_b2"); const float x = FighterModels.WingX;
                s.mounts = new[] { Mount("wing_s", "Wing gun stbd", MountType.Weapon, MountSize.Medium, new Vector3(x, 1.26f, -0.9f), Find(g, "turret_mk1")), Mount("wing_p", "Wing gun port", MountType.Weapon, MountSize.Medium, new Vector3(-x, 1.26f, -0.9f), Find(g, "turret_mk1")), Mount("engine_s", "Engine stbd", MountType.MainEngine, MountSize.Medium, new Vector3(1.05f, 0.75f, -3.1f), engine), Mount("engine_p", "Engine port", MountType.MainEngine, MountSize.Medium, new Vector3(-1.05f, 0.75f, -3.1f), engine), Mount("booster_s", "Booster stbd", MountType.Booster, MountSize.Small, new Vector3(3.1f, -0.1f, -2.6f), booster), Mount("booster_p", "Booster port", MountType.Booster, MountSize.Small, new Vector3(-3.1f, -0.1f, -2.6f), booster, true),
                    Mount("shield", "Defence fore", MountType.Defensive, MountSize.Medium, new Vector3(0, 2.62f, 0.6f), Find(g, "shield_s1")), Mount("shield_2", "Defence aft", MountType.Defensive, MountSize.Medium, new Vector3(0, 2.62f, -0.9f), null), Mount("utility", "Utility fore", MountType.Utility, MountSize.Small, new Vector3(0, 2.62f, 2.5f), Find(g, "scanner_s1")), Mount("utility_2", "Utility aft", MountType.Utility, MountSize.Small, new Vector3(0, 2.62f, 1.6f), null), Mount("reactor", "Reactor bay", MountType.InteriorReactor, MountSize.Medium, new Vector3(0.85f, 0.12f, -1.35f), Find(g, "reactor_c4")) };
                s.collision = new[] { Box(0, 0.75f, 0.6f, 4.1f, 3.4f, 7.4f), Box(0, 0.4f, 6.0f, 3.2f, 2.3f, 3.8f), Box(0, -0.1f, 9.3f, 1.6f, 1.1f, 3.0f), Box(0, 0.75f, -4.4f, 4.1f, 2.1f, 3.2f), Box(0, 0.6f, -1.4f, 7.6f, 1.4f, 3.2f), Box(0, 0.2f, -3.6f, 13.4f, 0.9f, 2.6f), Box(0, -1.2f, 0.7f, 3.0f, 0.5f, 6.4f), Box(0, 2.9f, -2.9f, 4.6f, 1.9f, 1.8f) };
                s.seatPosition = new Vector3(0, 0, 4.95f); s.pilotEye = new Vector3(0, 1.24f, 5.08f); s.standUpPosition = new Vector3(0, 0, 4.2f); s.wakePosition = new Vector3(-0.1f, 0, 2.6f); s.wakeYaw = 0; s.hatchPosition = new Vector3(-1.98f, 0, FighterModels.HatchZ); s.lightSwitch = new Vector3(1.4f, 1.0f, 3.52f); s.bunk = new Vector3(1.25f, 0.6f, 2.5f);
                s.cockpitZone = new Vector2(3.8f, 8); s.cabinZone = new Vector2(0.4f, 3.6f); s.cargoZone = new Vector2(0.4f, 0.4f); s.reactorZone = new Vector2(-2.4f, 0.2f); s.doors = new[] { new DoorPlacement { z = 3.7f, displayName = "Cockpit" }, new DoorPlacement { z = 0.3f, displayName = "Engineering" } };
                PropPlacement P(string id, float px, float y, float z, float yaw = 0) => new PropPlacement { modelId = "prop_" + id, position = new Vector3(px, y, z), yaw = yaw, scale = 1 };
                s.props = new[] { P("mug", -1.35f, 0.9f, 3.2f, 60), P("photo", -1.5f, 1.14f, 3.5f, 90), P("extinguisher", -0.85f, 0.02f, 0.62f, 90), P("toolbox", -0.55f, 0, -1.9f, 90), P("bobble", 0.44f, 0.87f, 6.5f) };
                s.jets = new[] { Jet(1.95f, 1.75f, 4.35f, 1, 0, 0), Jet(1.67f, 2.06f, 4.35f, 0, 1, 0), Jet(1.52f, -0.45f, 6.9f, 1, 0, 0), Jet(1.25f, -0.78f, 6.9f, 0, -1, 0), Jet(1.67f, 1.75f, 4.72f, 0, 0, 1), Jet(2.28f, 1.6f, -2.6f, 1, 0, 0), Jet(2.0f, 1.92f, -2.6f, 0, 1, 0), Jet(1.6f, -0.9f, -2.4f, 0, -1, 0), Jet(1.25f, -0.45f, 7.28f, 0, 0, 1) };
                s.engineLight = new Vector3(0, 0.75f, -6.2f); s.muzzleLight = new Vector3(0, 1.8f, 1.6f); s.headLight = new Vector3(0, -0.35f, 8.8f); s.lamps = Lamps(new Vector3(-6.85f, 0.55f, -4.4f), new Vector3(-1.9f, 3.65f, -3.3f), new Vector3(0, -1.0f, 1.2f), new Vector3(0.72f, -0.35f, 8.5f));
            });
        }

        // ------------------------------------------------------------------ everybody else
        static void BuildVessels(GameAssets g)
        {
            ShipDefinition Npc(string file, string id, string name, HullClass c, float mass, float hull, FlightTuning flight, string text, MountPoint[] mounts, LampPoint[] lamps, params Bounds[] boxes) => Data<ShipDefinition>("Ships/Traffic/" + file, s => { s.id = id; s.displayName = name; s.hullClass = c; s.hullModel = id + "_hull"; s.hullMass = mass; s.hullPoints = hull; s.flight = flight; s.description = text; s.mounts = mounts; s.lamps = lamps; s.collision = boxes; s.props = new PropPlacement[0]; s.doors = new DoorPlacement[0]; s.cargoCapacity = id == "hauler" ? 60 : id == "digger" ? 24 : 6; s.registry = ""; s.markings = ""; });
            var heavy = Find(g, "engine_hd90"); var engine = Find(g, "engine_hd40"); var c3 = Find(g, "reactor_c3"); var c6 = Find(g, "reactor_c6"); var s1 = Find(g, "shield_s1"); var s2 = Find(g, "shield_s2"); var mk1 = Find(g, "turret_mk1"); var r1 = Find(g, "turret_r1");
            MountPoint Reactor(ModuleDefinition m) => Mount("reactor", "Reactor", MountType.InteriorReactor, m.size, Vector3.zero, m);
            g.npcShips = new[]
            {
                Npc("Hauler", "hauler", "Lane freighter", HullClass.Freighter, 150000, 900, Flight("Traffic/Hauler Flight", 90, 130, 9, 14, 14, 7, 1.1f, 11, 9, 16, 22, 1.8f, 6, 14, 165000), "Six containers on a spine. Goes from port to port and hopes for the best.", new[] { Mount("engine_s", "Engine stbd", MountType.MainEngine, MountSize.Large, new Vector3(1.7f, 0, -16.6f), heavy), Mount("engine_p", "Engine port", MountType.MainEngine, MountSize.Large, new Vector3(-1.7f, 0, -16.6f), heavy), Mount("shield", "Shield", MountType.Defensive, MountSize.Medium, new Vector3(0, 2.7f, -12), s1), Reactor(c6) }, Lamps(new Vector3(-4.95f, 2.5f, 11), new Vector3(0, 5.75f, 13), new Vector3(0, -2.5f, -9), new Vector3(1.55f, -0.2f, 17.9f)), Box(0, 0.8f, 14.7f, 6, 5.4f, 6.6f), Box(0, 0, 0.5f, 10, 4.6f, 21.4f), Box(0, 0, -13.6f, 9.6f, 5.4f, 6.4f)),
                Npc("Digger", "digger", "Belt digger", HullClass.Miner, 38000, 480, Flight("Traffic/Digger Flight", 80, 120, 12, 20, 34, 20, 1.8f, 26, 24, 40, 80, 3, 4, 12, 45000), "Drum, jaw and two arms. Never far from a rock.", new[] { Mount("engine", "Engine", MountType.MainEngine, MountSize.Medium, new Vector3(0, 0.3f, -6.6f), engine), Mount("laser", "Laser", MountType.Weapon, MountSize.Small, new Vector3(0, 2.6f, 3.0f), Find(g, "mining_m1")), Mount("shield", "Shield", MountType.Defensive, MountSize.Small, new Vector3(0, 3.35f, -1.3f), s1), Reactor(c3) }, Lamps(new Vector3(-2.95f, 0.6f, 0), new Vector3(0, 3.6f, -3), new Vector3(0, -2.9f, -1), new Vector3(1.5f, 2.35f, 5.2f)), Box(0, 0.3f, 0.1f, 6.2f, 6.0f, 13), Box(0, -1.5f, 5, 6.4f, 1.6f, 6)),
                Npc("Patrol", "patrol", "Warden cutter", HullClass.Corvette, 30000, 480, Flight("Traffic/Patrol Flight", 165, 340, 46, 95, 65, 32, 2.6f, 62, 50, 110, 240, 5.5f, 5, 9, 38000), "White, quick and always a little late.", new[] { Mount("engine_s", "Engine stbd", MountType.MainEngine, MountSize.Medium, new Vector3(4.2f, 0.3f, -4.7f), engine), Mount("engine_p", "Engine port", MountType.MainEngine, MountSize.Medium, new Vector3(-4.2f, 0.3f, -4.7f), engine), Mount("gun_1", "Gun fore", MountType.Weapon, MountSize.Small, new Vector3(0, 1.85f, -1.2f), mk1), Mount("gun_2", "Gun aft", MountType.Weapon, MountSize.Small, new Vector3(0, 1.8f, -3.4f), mk1), Mount("shield", "Shield", MountType.Defensive, MountSize.Small, new Vector3(0, 1.65f, 0.8f), s2), Reactor(c6) }, Lamps(new Vector3(-5.2f, 0.4f, 0), new Vector3(0, 1.8f, 1.5f), new Vector3(0, -1.2f, 0), new Vector3(0.45f, -0.45f, 8.8f)), Box(0, 0.2f, 1.2f, 3.6f, 3, 14), Box(0, 0.3f, -0.6f, 10.6f, 2.2f, 9.2f)),
                Npc("Raider", "raider", "Raider", HullClass.Fighter, 15000, 200, Flight("Traffic/Raider Flight", 155, 330, 44, 100, 55, 30, 2.4f, 58, 46, 120, 230, 5, 4, 9, 19500), "Three wrecks, one engine, two guns.", new[] { Mount("engine", "Engine", MountType.MainEngine, MountSize.Medium, new Vector3(0, 0.2f, -4.7f), engine), Mount("gun_1", "Gun port", MountType.Weapon, MountSize.Small, new Vector3(-2.6f, 0.6f, 0.2f), r1), Mount("gun_2", "Gun stbd", MountType.Weapon, MountSize.Small, new Vector3(2.7f, 0.6f, 0.2f), r1), Mount("shield", "Shield", MountType.Defensive, MountSize.Small, new Vector3(0.1f, 1.3f, -1.2f), s1), Reactor(c3) }, new[] { new LampPoint { position = new Vector3(0.6f, -0.3f, 5.6f), color = new Color(1, 0.15f, 0.08f), size = 0.9f } }, Box(0.3f, 0.2f, 0.3f, 3.2f, 2.6f, 10.4f), Box(0, 0.1f, 0.8f, 6.2f, 0.9f, 7)),
                Npc("Brute", "brute", "Gunboat", HullClass.Corvette, 62000, 560, Flight("Traffic/Brute Flight", 125, 240, 26, 50, 36, 18, 1.8f, 34, 28, 60, 110, 3.2f, 4, 12, 74000), "A tug with plates welded on and a cannon where the winch was.", new[] { Mount("engine_s", "Engine stbd", MountType.MainEngine, MountSize.Medium, new Vector3(1.45f, 0.3f, -8.2f), engine), Mount("engine_p", "Engine port", MountType.MainEngine, MountSize.Medium, new Vector3(-1.45f, 0.3f, -8.2f), engine), Mount("cannon", "Cannon", MountType.Weapon, MountSize.Medium, new Vector3(0, 2.75f, -5.0f), Find(g, "turret_h9")), Mount("gun_1", "Gun stbd", MountType.Weapon, MountSize.Small, new Vector3(3.0f, 1.75f, -1.0f), r1), Mount("gun_2", "Gun port", MountType.Weapon, MountSize.Small, new Vector3(-3.0f, 1.75f, -1.0f), r1), Mount("shield", "Shield", MountType.Defensive, MountSize.Medium, new Vector3(0, 3.2f, -2.0f), s2), Reactor(c6) }, new[] { new LampPoint { position = new Vector3(1.6f, 0.4f, 8.2f), color = new Color(1, 0.15f, 0.08f), size = 1.1f }, new LampPoint { position = new Vector3(-1.6f, 0.4f, 8.2f), color = new Color(1, 0.15f, 0.08f), size = 1.1f } }, Box(0, 0.3f, -3.4f, 7.4f, 4.4f, 9.6f), Box(0, 0.1f, 5.6f, 6.4f, 3.4f, 9.6f), Box(0, 2.8f, -2, 2.8f, 1.2f, 6))
            };
        }

        /// <summary>Who lives where, and what the offices and yards of M005 sell.</summary>
        static void BuildConflict(GameAssets g)
        {
            foreach (var y in g.systems.Where(y => y.id == "barnard" || y.id == "gliese687")) { var t = y.traffic; if (overwrite || t.haulers + t.miners + t.patrols + t.raiders == 0) { y.traffic = y.id == "barnard" ? new TrafficPlan { haulers = 4, miners = 3, patrols = 2, raiders = 2 } : new TrafficPlan { haulers = 1, miners = 0, patrols = 1, raiders = 1 }; EditorUtility.SetDirty(y); } }
            void More(string site, string ids) { var s = g.systems.SelectMany(y => y.sites).First(x => x.id == site); foreach (var id in ids.Split(' ')) { var m = Find(g, id); if (!s.equipment.Contains(m)) { s.equipment = s.equipment.Concat(new[] { m }).ToArray(); EditorUtility.SetDirty(s); } } }
            More("kessler7", "turret_r1 turret_p2 shield_s1 armour_a1"); More("anvil", "turret_h9 shield_s1 shield_s2 shield_m1 armour_a1 armour_a2"); More("farlight", "shield_s2 shield_m1");
        }
    }
}
