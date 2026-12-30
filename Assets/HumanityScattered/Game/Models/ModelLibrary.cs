using System;
using System.Collections.Generic;
using HumanityScattered.Voxels;
using UnityEngine;
using UnityEngine.Rendering;

namespace HumanityScattered.Models
{
    /// <summary>
    /// Maps model ids (used by data assets) to voxel recipes, and caches the built meshes. New hardware only needs a
    /// recipe entry here plus a definition asset.
    /// </summary>
    public static class ModelLibrary
    {
        public struct Entry { public Func<VoxelRecipe> make; public float cell; public int lods; public bool ship; }

        static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>
        {
            ["wayfarer_hull"] = new Entry { make = ShipModels.Hull, cell = 0.05f, lods = 2, ship = true },
            ["drayhorse_hull"] = new Entry { make = FreighterModels.Hull, cell = 0.05f, lods = 2, ship = true },
            ["delver_hull"] = new Entry { make = MinerModels.Hull, cell = 0.05f, lods = 2, ship = true },
            ["shrike_hull"] = new Entry { make = FighterModels.Hull, cell = 0.05f, lods = 2, ship = true },
            ["hauler_hull"] = new Entry { make = VesselModels.Hauler, cell = 0.1f, lods = 3 },
            ["digger_hull"] = new Entry { make = VesselModels.Digger, cell = 0.08f, lods = 3 },
            ["patrol_hull"] = new Entry { make = VesselModels.Patrol, cell = 0.08f, lods = 3 },
            ["raider_hull"] = new Entry { make = VesselModels.Raider, cell = 0.06f, lods = 3 },
            ["brute_hull"] = new Entry { make = VesselModels.Brute, cell = 0.08f, lods = 3 },
            ["weapon_repeater"] = new Entry { make = ArmsModels.Repeater, cell = 0.02f, lods = 1 },
            ["weapon_pulse"] = new Entry { make = ArmsModels.Pulse, cell = 0.02f, lods = 1 },
            ["weapon_heavy"] = new Entry { make = ArmsModels.Heavy, cell = 0.025f, lods = 1 },
            ["shield_small"] = new Entry { make = () => ArmsModels.Shield("shield_small", Mat.HullAccent, 1), cell = 0.025f, lods = 1 },
            ["shield_small2"] = new Entry { make = () => ArmsModels.Shield("shield_small2", Mat.PaintBlue, 1.1f), cell = 0.025f, lods = 1 },
            ["shield_medium"] = new Entry { make = () => ArmsModels.Shield("shield_medium", Mat.White, 1.5f), cell = 0.025f, lods = 1 },
            ["armour_small"] = new Entry { make = () => ArmsModels.Armour("armour_small", 3), cell = 0.025f, lods = 1 },
            ["armour_medium"] = new Entry { make = () => ArmsModels.Armour("armour_medium", 5), cell = 0.025f, lods = 1 },
            ["door_leaf"] = new Entry { make = ShipModels.DoorLeaf, cell = 0.02f, lods = 1 },
            ["hatch_door"] = new Entry { make = ShipModels.HatchDoor, cell = 0.02f, lods = 1 },
            ["pilot_seat"] = new Entry { make = ShipModels.PilotSeat, cell = 0.02f, lods = 1 },
            ["turret_adapter"] = new Entry { make = HardwareModels.TurretAdapter, cell = 0.025f, lods = 1 },
            ["turret_yoke"] = new Entry { make = HardwareModels.TurretYoke, cell = 0.025f, lods = 1 },
            ["weapon_autocannon"] = new Entry { make = HardwareModels.TwinCannon, cell = 0.02f, lods = 1 },
            ["weapon_mining_beam"] = new Entry { make = HardwareModels.MiningBeam, cell = 0.02f, lods = 1 },
            ["engine_main"] = new Entry { make = () => HardwareModels.MainEngine(), cell = 0.04f, lods = 1 },
            ["engine_heavy"] = new Entry { make = () => HardwareModels.HeavyEngine(), cell = 0.04f, lods = 1 },
            ["engine_booster"] = new Entry { make = () => HardwareModels.Booster(), cell = 0.04f, lods = 1 },
            ["utility_scanner"] = new Entry { make = HardwareModels.Scanner, cell = 0.025f, lods = 1 },
            ["reactor"] = new Entry { make = HardwareModels.Reactor, cell = 0.025f, lods = 1 },
            ["weapon_longgun"] = new Entry { make = HardwareModels.LongGun, cell = 0.02f, lods = 1 },
            ["weapon_mining_m2"] = new Entry { make = () => HardwareModels.Cutter("weapon_mining_m2", 1), cell = 0.02f, lods = 1 },
            ["weapon_mining_m3"] = new Entry { make = () => HardwareModels.Cutter("weapon_mining_m3", 3), cell = 0.02f, lods = 1 },
            ["weapon_mining_px"] = new Entry { make = () => HardwareModels.Cutter("weapon_mining_px", 0), cell = 0.02f, lods = 1 },
            ["engine_sprint"] = new Entry { make = () => HardwareModels.MainEngine("engine_sprint", Mat.PaintBlue, true), cell = 0.04f, lods = 1 },
            ["engine_kestrel"] = new Entry { make = () => HardwareModels.MainEngine("engine_kestrel", Mat.White, true), cell = 0.04f, lods = 1 },
            ["engine_heavy2"] = new Entry { make = () => HardwareModels.HeavyEngine("engine_heavy2", Mat.PaintBlue), cell = 0.04f, lods = 1 },
            ["engine_booster2"] = new Entry { make = () => HardwareModels.Booster("engine_booster2", Mat.PaintBlue), cell = 0.04f, lods = 1 },
            ["utility_array"] = new Entry { make = () => HardwareModels.Array("utility_array", 3), cell = 0.025f, lods = 1 },
            ["utility_array2"] = new Entry { make = () => HardwareModels.Array("utility_array2", 5), cell = 0.025f, lods = 1 },
            ["utility_recovery"] = new Entry { make = () => HardwareModels.Recovery("utility_recovery", Mat.StationAccent), cell = 0.025f, lods = 1 },
            ["utility_recovery2"] = new Entry { make = () => HardwareModels.Recovery("utility_recovery2", Mat.PaintBlue), cell = 0.025f, lods = 1 },
            ["hold_rack"] = new Entry { make = HardwareModels.HoldRack, cell = 0.025f, lods = 1 },
            ["war_s_ram"] = new Entry { make = WarshipModels.Ram, cell = 0.25f, lods = 3 },
            ["war_s_blunt"] = new Entry { make = WarshipModels.Blunt, cell = 0.25f, lods = 3 },
            ["war_s_mid"] = new Entry { make = WarshipModels.Mid, cell = 0.25f, lods = 3 },
            ["war_s_stern"] = new Entry { make = WarshipModels.Stern, cell = 0.25f, lods = 3 },
            ["war_s_sponson"] = new Entry { make = WarshipModels.Sponson, cell = 0.25f, lods = 3 },
            ["war_s_tower"] = new Entry { make = WarshipModels.Tower, cell = 0.2f, lods = 3 },
            ["war_engine"] = new Entry { make = WarshipModels.Engine, cell = 0.1f, lods = 2 },
            ["war_vent"] = new Entry { make = WarshipModels.Vent, cell = 0.08f, lods = 2 },
            ["war_sensor"] = new Entry { make = WarshipModels.Sensor, cell = 0.08f, lods = 2 },
            ["war_shield"] = new Entry { make = WarshipModels.Shield, cell = 0.08f, lods = 2 },
            ["war_barbette"] = new Entry { make = WarshipModels.Barbette, cell = 0.08f, lods = 2 },
            ["war_house"] = new Entry { make = WarshipModels.House, cell = 0.08f, lods = 2 },
            ["weapon_battery"] = new Entry { make = WarshipModels.Battery, cell = 0.06f, lods = 2 },
            ["weapon_flak"] = new Entry { make = WarshipModels.Flak, cell = 0.025f, lods = 1 },
            ["weapon_chain"] = new Entry { make = WarshipModels.Chain, cell = 0.025f, lods = 1 },
            ["war_ruin"] = new Entry { make = WarshipModels.Ruin, cell = 0.08f, lods = 2 },
            ["nightjar_hull"] = new Entry { make = InfiltratorModels.Hull, cell = 0.05f, lods = 2, ship = true },
            ["hall_board_frigate"] = new Entry { make = () => InteriorKit.Build("frigate"), cell = 0.05f, lods = 1, ship = true },
            ["hall_board_monitor"] = new Entry { make = () => InteriorKit.Build("monitor"), cell = 0.05f, lods = 1, ship = true },
            ["hall_board_facility"] = new Entry { make = () => InteriorKit.Build("facility"), cell = 0.05f, lods = 1, ship = true },
            ["hall_board_derelict"] = new Entry { make = () => InteriorKit.Build("derelict"), cell = 0.05f, lods = 1, ship = true },
            ["war_port"] = new Entry { make = InteriorKit.Port, cell = 0.05f, lods = 2 },
            ["board_camera"] = new Entry { make = InteriorKit.Camera, cell = 0.0125f, lods = 1 },
            ["board_drone"] = new Entry { make = InteriorKit.Drone, cell = 0.0125f, lods = 1 },
            ["utility_damper"] = new Entry { make = () => InfiltratorModels.Damper("utility_damper", 0), cell = 0.025f, lods = 1 },
            ["utility_sink"] = new Entry { make = () => InfiltratorModels.Damper("utility_sink", 1), cell = 0.025f, lods = 1 },
            ["utility_shroud"] = new Entry { make = () => InfiltratorModels.Damper("utility_shroud", 2), cell = 0.025f, lods = 1 },
            ["wreck_hull"] = new Entry { make = WreckModels.Hull, cell = 0.1f, lods = 3 },
            ["wreck_bow"] = new Entry { make = WreckModels.Bow, cell = 0.1f, lods = 3 },
            ["wreck_tank"] = new Entry { make = WreckModels.Tank, cell = 0.08f, lods = 3 },
            ["wreck_truss"] = new Entry { make = WreckModels.Truss, cell = 0.08f, lods = 3 },
            ["wreck_panel"] = new Entry { make = WreckModels.Panel, cell = 0.08f, lods = 3 },
            ["facility_hull"] = new Entry { make = WreckModels.Facility, cell = 0.12f, lods = 3 },
            ["anomaly_keel"] = new Entry { make = () => HardwareModels.Anomaly("anomaly_keel", 0), cell = 0.02f, lods = 1 },
            ["anomaly_listener"] = new Entry { make = () => HardwareModels.Anomaly("anomaly_listener", 1), cell = 0.02f, lods = 1 },
            ["anomaly_lantern"] = new Entry { make = () => HardwareModels.Anomaly("anomaly_lantern", 2), cell = 0.02f, lods = 1 },
            ["wreck_dish"] = new Entry { make = WreckModels.Dish, cell = 0.08f, lods = 3 },
        };

        static readonly Dictionary<string, VoxelModel> Built = new Dictionary<string, VoxelModel>();
        static readonly Dictionary<float, Material> Lit = new Dictionary<float, Material>();
        static Material glass;
        static GameAssets assets;

        public static IEnumerable<string> Ids => Entries.Keys;
        public static bool Has(string id) => Entries.ContainsKey(id) || id.StartsWith("prop_") || id.StartsWith("npc_") || id.StartsWith("cargo_");
        public static void Register(string id, Entry e) => Entries[id] = e;

        public static Entry Get(string id)
        {
            if (id.StartsWith("prop_")) return new Entry { make = () => ShipModels.Prop(id.Substring(5)), cell = 0.0125f, lods = 1 };
            if (id.StartsWith("npc_")) return new Entry { make = () => PeopleModels.Make(id), cell = PeopleModels.Cell, lods = 1 };
            if (id.StartsWith("cargo_")) return new Entry { make = () => CargoModels.Make(id), cell = 0.025f, lods = 1 };
            if (!Entries.TryGetValue(id, out var e)) throw new ArgumentException("Unknown voxel model '" + id + "'");
            return e;
        }

        public static void Init(GameAssets a)
        {
            assets = a; Built.Clear(); Lit.Clear(); glass = null;
            VoxelPalette.Upload();
            Shader.SetGlobalTexture("_HsDetail", a.detail);
            Shader.SetGlobalTexture("_HsDetailN", a.detailNormal);
        }

        public static string Key(string id, int lod) => lod == 0 ? id : id + "#" + lod;
        public static VoxelModel Model(string id, int lod = 0) => Built.TryGetValue(Key(id, lod), out var m) ? m : null;
        public static void Store(string id, int lod, VoxelModel m) => Built[Key(id, lod)] = m;

        /// <summary>Frees every built model that is not to be kept. Nothing on screen may still use the others.</summary>
        public static int Evict(Func<string, bool> keep) { var gone = new List<string>(); foreach (var k in Built.Keys) { int at = k.IndexOf('#'); if (!keep(at < 0 ? k : k.Substring(0, at))) gone.Add(k); } foreach (var k in gone) { Built[k].Dispose(); Built.Remove(k); } return gone.Count; }

        /// <summary>Starts building one level of detail. Each level doubles the voxel size.</summary>
        public static VoxelBuild Begin(string id, int lod = 0)
        {
            var e = Get(id);
            var s = BuildSettings.Default(e.cell * (1 << lod));
            if (!e.ship) s.chunk = 1024; // one mesh per part keeps draw calls low
            s.keepReadable = lod == CollisionLod(id);
            if (e.ship) { s.keepGrid = lod == 0; s.lightVolume = true; s.aoRadius = 0.7f; } // ships and concourses: people walk inside
            if (id.StartsWith("hall_")) s.keepReadable = lod == 2;
            return new VoxelBuild(e.make(), s);
        }

        /// <summary>Level of detail that doubles as the collision mesh, or -1 for parts that never collide.</summary>
        public static int CollisionLod(string id)
            => id.StartsWith("rock_") ? 1 : id == "st_anchor_rock" ? 1 : id.StartsWith("hall_") ? 2 : id.StartsWith("wreck_") || id.StartsWith("war_s_") ? 2 : id.StartsWith("st_") ? Math.Min(Get(id).lods, 2) - 1 : -1;

        /// <summary>Blocking build, for tools and tests.</summary>
        public static VoxelModel Require(string id, int lod = 0)
        {
            var m = Model(id, lod);
            if (m == null) { m = Begin(id, lod).Complete(); Store(id, lod, m); }
            return m;
        }

        public static Material LitMaterial(float voxelSize)
        {
            if (Lit.TryGetValue(voxelSize, out var m) && m) return m;
            m = new Material(assets.voxelLit) { name = "VoxelLit " + voxelSize };
            m.SetFloat("_VoxelSize", voxelSize);
            m.SetFloat("_PatternScale", voxelSize >= 0.15f ? 4f : 1f);
            Lit[voxelSize] = m;
            return m;
        }

        public static Material GlassMaterial => glass ? glass : glass = new Material(assets.voxelGlass) { name = "VoxelGlass" };

        /// <summary>Creates a GameObject showing a built model, with an LODGroup when several levels exist.</summary>
        public static GameObject Spawn(string id, Transform parent, Material material = null, bool shadows = true)
        {
            var go = new GameObject(id);
            go.transform.SetParent(parent, false);
            int lods = Get(id).lods;
            var groups = new List<Renderer>[lods];
            for (int l = 0; l < lods; l++) groups[l] = AddRenderers(go.transform, Require(id, l), material ? material : LitMaterial(Get(id).cell), shadows);
            if (lods > 1)
            {
                SetLods(go, groups, Get(id).cell, Model(id).bounds, 0.004f);
            }
            return go;
        }

        /// <summary>
        /// Switches detail where a voxel shrinks to about two pixels: 300 cell widths away at LOD bias 1. LODGroup wants
        /// that as a fraction of screen height, which depends on the object's size.
        /// </summary>
        public static void SetLods(GameObject go, List<Renderer>[] groups, float cell, Bounds b, float cull)
        {
            var lg = go.AddComponent<LODGroup>(); float size = Mathf.Max(b.size.x, b.size.y, b.size.z); var arr = new LOD[groups.Length]; float last = 1;
            for (int l = 0; l < groups.Length; l++) { float h = l == groups.Length - 1 ? cull : size / (2 * Mathf.Tan(30 * Mathf.Deg2Rad) * 300 * cell * (1 << l)); h = Mathf.Clamp(h, 0.001f, last * 0.9f); last = h; arr[l] = new LOD(h, groups[l].ToArray()); }
            lg.SetLODs(arr); lg.localReferencePoint = b.center; lg.size = size;
        }

        public static List<Renderer> AddRenderers(Transform parent, VoxelModel model, Material mat, bool shadows)
        {
            var list = new List<Renderer>();
            foreach (var mesh in model.chunks)
            {
                var c = new GameObject(mesh.name);
                c.transform.SetParent(parent, false);
                c.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = c.AddComponent<MeshRenderer>();
                r.sharedMaterials = mesh.subMeshCount > 1 ? new[] { mat, GlassMaterial } : new[] { mat };
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                list.Add(r);
            }
            return list;
        }
    }
}
