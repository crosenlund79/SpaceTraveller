using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Models;
using UnityEditor;
using UnityEngine;

namespace HumanityScattered.EditorTools
{
    /// <summary>The infiltrator, equipment that hides a ship, the sensors of everybody else, and the boarding ports of large ships.</summary>
    public static partial class ProjectSetup
    {
        static ModuleDefinition Damper(string file, string id, string name, string model, float mass, float power, EquipmentTier tier, int price, float engine, float heat, float field, string text) => Module(file, id, name, MountType.Utility, MountSize.Small, ModuleRole.Damper, model, mass, power, 0, 0, tier, price, text, m => { m.dampEngine = engine; m.dampHeat = heat; m.dampField = field; });

        /// <summary>Has to run before the ships, because the infiltrator is delivered with some of it.</summary>
        static void BuildStealthGear(GameAssets g)
        {
            g.modules = g.modules.Concat(new[]
            {
                Damper("Damper E1", "damper_e1", "E1 engine baffles", "utility_damper", 420, -3, EquipmentTier.Standard, 2400, 0.35f, 0, 0, "Breaks up the exhaust before anybody can measure it. Cheap, heavy, and no help at all when the engine is cold."),
                Damper("Damper E2", "damper_e2", "E2 exhaust mixer", "utility_damper", 560, -8, EquipmentTier.Enhanced, 7200, 0.55f, 0.1f, 0, "Folds cold gas into the plume. More than half of a drive's signature stays at home."),
                Damper("Damper H1", "damper_h1", "H1 heat sink", "utility_sink", 900, -2, EquipmentTier.Enhanced, 5600, 0, 0.6f, 0, "Nearly a tonne of ceramic that swallows heat instead of radiating it."),
                Damper("Damper S1", "damper_s1", "S1 emission shroud", "utility_shroud", 280, -22, EquipmentTier.Advanced, 11800, 0, 0.1f, 0.5f, "Cancels stray fields and radar echoes. Asks a lot of a small reactor."),
                Damper("Damper Null", "damper_px", "Null-field shroud", "utility_shroud", 240, -26, EquipmentTier.Prototype, 24000, 0.25f, 0.3f, 0.65f, "Hums a note that is not quite there. Nobody admits to having ordered it."),
                Damper("Damper Vesper", "damper_lx", "Vesper lining", "utility_sink", 160, -4, EquipmentTier.Legacy, 21000, 0.3f, 0.55f, 0.35f, "A blanket of woven metal from before the lanes. It drinks heat and light alike, and it cannot be repaired, only patched."),
                Module("Shield Lattice", "shield_px", "Lattice shield", MountType.Defensive, MountSize.Small, ModuleRole.Shield, "shield_small2", 300, -20, 5, 2, EquipmentTier.Prototype, 23000, "The strength of a bulwark in a small housing, and almost silent. Stolen at least twice.", m => { m.shield = 340; m.shieldRegen = 34; m.shieldDelay = 3.4f; }),
                Module("Reactor Ember", "reactor_lx", "Ember core", MountType.InteriorReactor, MountSize.Medium, ModuleRole.Reactor, "reactor", 1500, 215, 12, 3, EquipmentTier.Legacy, 26000, "Runs cooler than anything built since. The writing on it is in a language of Sol."),
                Module("Watch Sensor", "sensor_n", "Search sensor", MountType.Utility, MountSize.Small, ModuleRole.Sensor, "utility_scanner", 90, -3, 1, 1, EquipmentTier.Standard, 0, "Looks where the ship looks, and a little to the sides.", m => { m.forSale = false; m.watch = 4600; m.watchArc = 70; m.parts = new ModulePart[0]; }),
                Module("Boarding Port", "port_w", "Boarding port", MountType.Docking, MountSize.Large, ModuleRole.Port, "war_port", 4000, 0, 0, 0, EquipmentTier.Standard, 0, "A collar with a door in it. Every large ship has one, because crews have to change somewhere.", m => m.forSale = false)
            }).ToArray();
        }

        // ------------------------------------------------------------------ the infiltrator
        static ShipDefinition BuildNightjar(GameAssets g)
        {
            var flight = Flight("Nightjar Flight", 150, 300, 46, 88, 80, 37, 3.8f, 72, 62, 130, 340, 8.4f, 4, 9, 25000, 34000);
            return Data<ShipDefinition>("Ships/Nightjar", s =>
            {
                s.id = "nightjar"; s.displayName = "Nightjar"; s.registry = "BN-0000"; s.hullClass = HullClass.Infiltrator; s.hullModel = "nightjar_hull"; s.hullMass = 14500; s.flight = flight; s.landedHeight = 1.44f; s.cargoCapacity = 10; s.price = 72000; s.hullPoints = 460; s.markings = "nightjar"; s.purpose = "Infiltrator"; s.chaseDistance = 24; s.stealth = 0.45f;
                s.description = "Flat plates, sunken engines, and a boarding collar no honest ship needs. Stops on a coin. In a fair fight, leave.";
                var engine = Find(g, "engine_hd40"); var booster = Find(g, "booster_b2"); const float x = InfiltratorModels.GunX;
                s.mounts = new[] { Mount("gun_s", "Gun stbd", MountType.Weapon, MountSize.Small, new Vector3(x, 1.57f, -1.3f), Find(g, "turret_mk1")), Mount("gun_p", "Gun port", MountType.Weapon, MountSize.Small, new Vector3(-x, 1.57f, -1.3f), null), Mount("engine_s", "Engine stbd", MountType.MainEngine, MountSize.Medium, new Vector3(1.05f, 0.75f, -3.2f), engine), Mount("engine_p", "Engine port", MountType.MainEngine, MountSize.Medium, new Vector3(-1.05f, 0.75f, -3.2f), engine), Mount("booster_s", "Booster stbd", MountType.Booster, MountSize.Small, new Vector3(2.85f, 0.1f, -3.0f), booster), Mount("booster_p", "Booster port", MountType.Booster, MountSize.Small, new Vector3(-2.85f, 0.1f, -3.0f), booster, true),
                    Mount("shield", "Defence", MountType.Defensive, MountSize.Small, new Vector3(0, 2.62f, 0.6f), Find(g, "shield_s1")), Mount("utility", "Utility fore", MountType.Utility, MountSize.Small, new Vector3(0, 2.62f, 2.5f), Find(g, "scanner_s1")), Mount("utility_2", "Utility mid", MountType.Utility, MountSize.Small, new Vector3(0, 2.62f, 1.6f), Find(g, "damper_e1")), Mount("utility_3", "Utility aft", MountType.Utility, MountSize.Small, new Vector3(0, 2.62f, -0.9f), null), Mount("reactor", "Reactor bay", MountType.InteriorReactor, MountSize.Medium, new Vector3(0.85f, 0.12f, -1.35f), Find(g, "reactor_c4")) };
                s.collision = new[] { Box(0, 0.8f, 0.4f, 5.3f, 3.5f, 7.4f), Box(0, 0.4f, 5.7f, 3.8f, 2.4f, 3.4f), Box(0, -0.2f, 8.6f, 2.2f, 1.0f, 2.6f), Box(0, 0.75f, -4.8f, 5.0f, 2.6f, 3.4f), Box(0, 0.2f, -3.0f, 10.4f, 0.9f, 3.2f), Box(0, -1.2f, 0.7f, 3.0f, 0.5f, 5.6f), Box(0, 2.4f, -5.0f, 4.6f, 1.6f, 1.8f) };
                s.seatPosition = new Vector3(0, 0, 4.95f); s.pilotEye = new Vector3(0, 1.24f, 5.08f); s.standUpPosition = new Vector3(0, 0, 4.2f); s.wakePosition = new Vector3(-0.1f, 0, 2.6f); s.wakeYaw = 0; s.hatchPosition = new Vector3(-2.58f, 0, InfiltratorModels.HatchZ); s.lightSwitch = new Vector3(1.4f, 1.0f, 3.52f); s.bunk = new Vector3(1.25f, 0.6f, 2.5f);
                s.cockpitZone = new Vector2(3.8f, 8); s.cabinZone = new Vector2(0.4f, 3.6f); s.cargoZone = new Vector2(0.4f, 0.4f); s.reactorZone = new Vector2(-2.4f, 0.2f); s.doors = new[] { new DoorPlacement { z = 3.7f, displayName = "Cockpit" }, new DoorPlacement { z = 0.3f, displayName = "Engineering" } };
                PropPlacement P(string id, float px, float y, float z, float yaw = 0) => new PropPlacement { modelId = "prop_" + id, position = new Vector3(px, y, z), yaw = yaw, scale = 1 };
                s.props = new[] { P("mug", -1.35f, 0.9f, 3.25f, 60), P("extinguisher", -0.85f, 0.02f, 0.62f, 90), P("toolbox", -0.5f, 0, -1.9f, 90) };
                s.jets = new[] { Jet(2.08f, 1.75f, 4.35f, 1, 0, 0), Jet(1.8f, 2.06f, 4.35f, 0, 1, 0), Jet(1.67f, -0.45f, 6.9f, 1, 0, 0), Jet(1.4f, -0.78f, 6.9f, 0, -1, 0), Jet(1.8f, 1.75f, 4.72f, 0, 0, 1), Jet(2.68f, 1.55f, -2.6f, 1, 0, 0), Jet(2.4f, 1.87f, -2.6f, 0, 1, 0), Jet(1.6f, -0.9f, -2.4f, 0, -1, 0), Jet(1.4f, -0.45f, 7.28f, 0, 0, 1) };
                s.engineLight = new Vector3(0, 0.75f, -7.0f); s.muzzleLight = new Vector3(0, 1.9f, 1.2f); s.headLight = new Vector3(0, -0.35f, 8.8f); s.lamps = Lamps(new Vector3(-5.1f, 0.0f, -3.6f), new Vector3(-2.1f, 3.05f, -5.4f), new Vector3(0, -1.1f, 1.2f), new Vector3(0.85f, -0.36f, 8.5f));
            });
        }

        // ------------------------------------------------------------------ everybody else
        static MountPoint Eye(GameAssets g, float y, float z) => Mount("sensor", "Search sensor", MountType.Utility, MountSize.Small, new Vector3(0, y, z), Find(g, "sensor_n"));
        /// <summary>A port on the side of a hull. x: where the plating is; the deck behind it lies 1.2 m below the middle.</summary>
        static MountPoint Gate(GameAssets g, string id, string name, float x, float y, float z) => On(Mount(id, name, MountType.Docking, MountSize.Large, new Vector3(x, y, z), Find(g, "port_w")), -90, x > 0 ? -90 : 90, 0);
        static void Extend(ShipDefinition s, string interior, params MountPoint[] more) { bool any = false; foreach (var m in more) if (s.FindMount(m.id) < 0) { s.mounts = s.mounts.Concat(new[] { m }).ToArray(); any = true; } if (s.interior != interior) { s.interior = interior; any = true; } if (any) EditorUtility.SetDirty(s); }

        static void BuildInfiltration(GameAssets g)
        {
            var eye = Find(g, "sensor_w"); if (eye.watch != 5200 || eye.watchArc != 75) { eye.watch = 5200; eye.watchArc = 75; EditorUtility.SetDirty(eye); } // ahead of its mount; the beam, where the ports are, is watched badly
            ShipDefinition N(string id) => g.npcShips.First(s => s.id == id); Extend(N("raider"), "", Eye(g, 0.2f, 5.0f)); Extend(N("brute"), "", Eye(g, 0.4f, 9.0f)); Extend(N("patrol"), "", Eye(g, 0.2f, 8.0f));
            Extend(N("harrow"), "frigate", Gate(g, "port", "Boarding port stbd", 10, 0, 14)); Extend(N("harrow_refit"), "frigate", Gate(g, "port", "Boarding port stbd", 10, 0, 14), Gate(g, "port_2", "Boarding port", -10, 0, 14)); Extend(N("palisade"), "monitor", Gate(g, "port", "Boarding port", -10, 0, -11)); Extend(N("hauler"), "derelict", Gate(g, "port", "Boarding port stbd", 4.8f, 0, 0.4f));
            void More(string site, string ids) { var s = g.systems.SelectMany(y => y.sites).First(x => x.id == site); foreach (var id in ids.Split(' ')) { var m = Find(g, id); if (!s.equipment.Contains(m)) { s.equipment = s.equipment.Concat(new[] { m }).ToArray(); EditorUtility.SetDirty(s); } } }
            More("kessler7", "damper_e1"); More("anvil", "damper_e1 damper_h1"); More("farlight", "damper_e2 damper_h1 damper_s1");
        }
    }
}
