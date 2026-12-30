using System.Linq;
using HumanityScattered.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HumanityScattered.EditorTools
{
    /// <summary>
    /// First-time content of the data assets. Existing assets are only filled when created, so edits made in the Inspector
    /// survive; "Rebuild data from code" overwrites them.
    /// </summary>
    public static partial class ProjectSetup
    {
        static bool overwrite;
        [MenuItem("Humanity Scattered/Rebuild data from code")] public static void Rebuild() { overwrite = true; try { Run(); } finally { overwrite = false; } }

        static T Data<T>(string rel, System.Action<T> fill) where T : ScriptableObject
        {
            string path = Root + "Data/" + rel + ".asset"; bool isNew = !AssetDatabase.LoadAssetAtPath<T>(path); var a = LoadOrCreate<T>(path); if (isNew || overwrite) { fill(a); EditorUtility.SetDirty(a); } return a;
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static void BuildData(GameAssets g)
        {
            // ---------------------------------------------------------------- hardware
            var cannon = Data<ComponentDefinition>("Hardware/Weapon Autocannon", c => { c.id = "autocannon_twin"; c.displayName = "Twin autocannon"; c.slot = "weapon"; c.model = "weapon_autocannon"; c.description = "Two 30 mm barrels firing in turn."; c.mass = 210; c.power = -12; c.heat = 18; c.weapon = WeaponKind.Projectile; c.muzzles = new[] { new Vector3(0.13f, 0.02f, 1.38f), new Vector3(-0.13f, 0.02f, 1.38f) }; c.shotsPerSecond = 9; c.projectileSpeed = 900; c.range = 2400; c.tracer = new Color(1, 0.6f, 0.2f); c.mining = 10; c.efficiency = 0; });
            var beam = Data<ComponentDefinition>("Hardware/Weapon Mining Beam", c => { c.id = "mining_beam"; c.displayName = "Mining beam"; c.slot = "weapon"; c.model = "weapon_mining_beam"; c.description = "Industrial cutter. Short reach, constant contact."; c.mining = 8; c.efficiency = 0.8f; c.mass = 260; c.power = -38; c.heat = 40; c.weapon = WeaponKind.Beam; c.muzzles = new[] { new Vector3(0, 0.02f, 1.2f) }; c.range = 650; c.tracer = new Color(1, 0.5f, 0.15f); });
            var turret = Data<ModuleDefinition>("Hardware/Turret Mk1", m =>
            {
                m.id = "turret_mk1"; m.displayName = "Mk 1 turret"; m.type = MountType.Weapon; m.size = MountSize.Small; m.role = ModuleRole.Turret; m.description = "Adapter ring, rotating yoke and twin autocannons. Good for clearing small rocks out of the way."; m.price = 800; m.mass = 380; m.power = -6; m.heat = 3; m.signature = 2;
                m.parts = new[] { new ModulePart { id = "adapter", model = "turret_adapter" }, new ModulePart { id = "yoke", parent = "adapter", model = "turret_yoke", position = new Vector3(0, 0.15f, 0), joint = JointKind.Yaw, minAngle = -180, maxAngle = 180, speed = 150 }, new ModulePart { id = "weapon", parent = "yoke", position = new Vector3(0, 0.42f, 0), joint = JointKind.Pitch, minAngle = -7, maxAngle = 78, speed = 110, slot = "weapon" } }; m.defaultComponents = new[] { cannon };
            });
            ModuleDefinition Simple(string file, string id, string name, MountType type, MountSize size, ModuleRole role, string model, float mass, float power, float heat, float sig, float thrust, int price, string text) => Data<ModuleDefinition>("Hardware/" + file, m => { m.price = price; m.id = id; m.displayName = name; m.type = type; m.size = size; m.role = role; m.mass = mass; m.power = power; m.heat = heat; m.signature = sig; m.thrust = thrust; m.description = text; m.parts = new[] { new ModulePart { id = "body", model = model } }; m.defaultComponents = new ComponentDefinition[0]; });
            var engine = Simple("Main Engine", "engine_hd40", "HD-40 main engine", MountType.MainEngine, MountSize.Medium, ModuleRole.MainEngine, "engine_main", 3200, -40, 60, 14, 1, 5200, "Conventional fusion torch. Also drives in-system cruise.");
            var booster = Simple("Booster", "booster_b2", "B2 booster", MountType.Booster, MountSize.Small, ModuleRole.Booster, "engine_booster", 900, -10, 25, 8, 0, 1100, "Short, violent bursts of thrust.");
            var reactor = Simple("Reactor", "reactor_c3", "C3 reactor", MountType.InteriorReactor, MountSize.Medium, ModuleRole.Reactor, "reactor", 1700, 120, 20, 5, 0, 4200, "Compact fusion plant in the engineering bay.");
            var scanner = Simple("Scanner", "scanner_s1", "S1 scanner dish", MountType.Utility, MountSize.Small, ModuleRole.Scanner, "utility_scanner", 120, -4, 1, 1, 0, 600, "Short-range survey dish. Tells you what a rock is made of, if you are patient."); if (scanner.scanRange <= 0) { scanner.scanRange = 1400; scanner.scanSeconds = 3; scanner.signalKm = 25; scanner.seams = 1; EditorUtility.SetDirty(scanner); }
            var heavy = Simple("Heavy Engine", "engine_hd90", "HD-90 heavy engine", MountType.MainEngine, MountSize.Large, ModuleRole.MainEngine, "engine_heavy", 6400, -70, 110, 24, 0.5f, 9500, "Freight torch. Fitted in pairs: plenty of push, no hurry.");
            var reactorL = Simple("Heavy Reactor", "reactor_c6", "C6 reactor", MountType.InteriorReactor, MountSize.Large, ModuleRole.Reactor, "reactor", 3400, 260, 38, 9, 0, 9000, "Freight-rated fusion plant. Two C3 cores in one jacket.");
            g.modules = new[] { turret, engine, heavy, booster, reactor, reactorL, scanner }; g.components = new[] { cannon, beam }; BuildEquipment(g, beam); BuildArms(g); BuildStealthGear(g); BuildAnomalies(g);

            // ---------------------------------------------------------------- starter ship
            var tuning = Data<FlightTuning>("Ships/Wayfarer Flight", t => t.values = FlightValues.Default);
            g.starterShip = Data<ShipDefinition>("Ships/Wayfarer", s =>
            {
                s.id = "wayfarer"; s.displayName = "Wayfarer"; s.registry = "BN-1187"; s.description = "One seat, one bunk, a small hold. Quick, forgiving and paid for."; s.cargoCapacity = 16; s.purpose = "Starter ship"; s.hullClass = HullClass.Starter; s.hullModel = "wayfarer_hull"; s.hullMass = 24500; s.flight = tuning; s.landedHeight = 1.44f;
                MountPoint M(string id, string name, MountType t, MountSize size, Vector3 p, ModuleDefinition d, bool mirror = false) => new MountPoint { id = id, displayName = name, type = t, size = size, position = p, defaultModule = d, mirrored = mirror };
                s.mounts = new[] { M("dorsal", "Dorsal weapon", MountType.Weapon, MountSize.Small, new Vector3(0, 2.8f, 1.6f), turret), M("engine", "Engine bay", MountType.MainEngine, MountSize.Medium, new Vector3(0, 0.75f, -6.7f), engine), M("booster_s", "Booster stbd", MountType.Booster, MountSize.Small, new Vector3(3.45f, 0.6f, -4.3f), booster), M("booster_p", "Booster port", MountType.Booster, MountSize.Small, new Vector3(-3.45f, 0.6f, -4.3f), booster, true), M("utility", "Utility", MountType.Utility, MountSize.Small, new Vector3(0, 2.75f, -3.2f), scanner), M("reactor", "Reactor bay", MountType.InteriorReactor, MountSize.Medium, new Vector3(0.95f, 0.12f, -5.45f), reactor), Mount("utility_2", "Utility fore", MountType.Utility, MountSize.Small, new Vector3(0, 2.75f, -2.1f), null), Mount("hold", "Hold ceiling", MountType.InteriorCargo, MountSize.Medium, new Vector3(0, 2.06f, -2.2f), null) };
                Bounds B(float x, float y, float z, float w, float h, float d) => new Bounds(new Vector3(x, y, z), new Vector3(w, h, d));
                s.collision = new[] { B(0, 0.75f, -1.5f, 4, 3.5f, 11), B(0, 0.1f, 6.1f, 2.7f, 1.7f, 4.4f), B(0, 0.85f, -2.6f, 6, 2.7f, 5.6f), B(0, 0.6f, -4.1f, 9.3f, 1.2f, 3.8f), B(0, -1.2f, -0.4f, 3.4f, 0.5f, 8.4f), B(0, 3.2f, 1.6f, 1.2f, 1, 2.6f), B(0, 2.9f, -5.7f, 4.4f, 1.4f, 1.4f) };
                s.seatPosition = new Vector3(0, 0, 4.95f); s.pilotEye = new Vector3(0, 1.24f, 5.08f); s.standUpPosition = new Vector3(0, 0, 4.2f); s.wakePosition = new Vector3(0.25f, 0, 1.9f); s.wakeYaw = -4; s.hatchPosition = new Vector3(-1.98f, 0, 0.55f); s.lightSwitch = new Vector3(1.35f, 0.75f, 2.5f); s.bunk = new Vector3(1.35f, 0.6f, 1.5f); s.cockpitZone = new Vector2(3.8f, 8); s.cabinZone = new Vector2(-0.2f, 3.6f); s.cargoZone = new Vector2(-4, -0.4f); s.reactorZone = new Vector2(-7, -4.2f); s.chaseDistance = 25; s.markings = "wayfarer";
                JetPoint J(float x, float y, float z, float dx, float dy, float dz) => new JetPoint { position = new Vector3(x, y, z), direction = new Vector3(dx, dy, dz) };
                s.jets = new[] { J(1.95f, 1.75f, 4.35f, 1, 0, 0), J(1.67f, 2.06f, 4.35f, 0, 1, 0), J(1.52f, -0.55f, 6.9f, 1, 0, 0), J(1.25f, -0.88f, 6.9f, 0, -1, 0), J(1.67f, 1.75f, 4.72f, 0, 0, 1), J(2.48f, 1.65f, -5.05f, 1, 0, 0), J(2.2f, 1.97f, -5.05f, 0, 1, 0), J(1.6f, -1.0f, -4.9f, 0, -1, 0), J(1.25f, -0.55f, 7.28f, 0, 0, 1) };
                s.engineLight = new Vector3(0, 0.75f, -9.6f); s.muzzleLight = new Vector3(0, 3.6f, 3.4f); s.headLight = new Vector3(0, -0.2f, 8.5f);
                s.lamps = Lamps(new Vector3(-2.12f, 3.45f, -5.98f), new Vector3(-0.45f, 3.62f, 0.05f), new Vector3(0, -1.15f, 0.7f), new Vector3(0.72f, -0.27f, 8.36f));
                s.doors = new[] { new DoorPlacement { z = 3.7f, displayName = "Cockpit" }, new DoorPlacement { z = -0.3f, displayName = "Hold" }, new DoorPlacement { z = -4.1f, displayName = "Engineering" } };
                PropPlacement P(string id, float x, float y, float z, float yaw = 0) => new PropPlacement { modelId = "prop_" + id, position = new Vector3(x, y, z), yaw = yaw, scale = 1 };
                s.props = new[] { P("mug", 0.95f, 0.74f, 0.35f, 40), P("plant", -1.38f, 0.92f, 2.76f), P("books", 1.68f, 1.5f, 1.75f, -90), P("photo", 1.68f, 1.5f, 2.6f, -90), P("boots", -0.98f, 0, 1.45f, 80), P("jacket", -0.95f, 1.05f, -0.185f), P("duffel", 1.35f, 0, -0.75f, 14), P("toolbox", -0.35f, 0, -5.8f, 12), P("extinguisher", -0.82f, 0.02f, 3.5f, 180), P("wrench", -1.49f, 1.2f, -4.38f, 90), P("hammer", -1.49f, 1.2f, -4.29f, 90), P("bobble", -0.44f, 0.87f, 6.5f, 0) };
            });
            var freight = Data<FlightTuning>("Ships/Drayhorse Flight", t => { var v = FlightValues.Default; v.maxSpeed = 105; v.boostSpeed = 215; v.reverseSpeed = 26; v.strafeSpeed = 20; v.acceleration = 17; v.boostAcceleration = 40; v.braking = 26; v.strafeAcceleration = 13; v.driftCompensation = 16; v.responsiveness = 1.5f; v.pitchRate = 30; v.yawRate = 25; v.rollRate = 48; v.angularAcceleration = 70; v.angularResponse = 2.6f; v.turnAtFullSpeed = 0.62f; v.boostSeconds = 6; v.boostRecharge = 12; v.cruiseSpeed = 34000; v.cruiseSpool = 4.5f; v.referenceMass = 80000; t.values = v; });
            var drayhorse = Data<ShipDefinition>("Ships/Drayhorse", s =>
            {
                s.id = "drayhorse"; s.displayName = "Drayhorse"; s.registry = "BN-4402"; s.hullClass = HullClass.Freighter; s.hullModel = "drayhorse_hull"; s.hullMass = 58000; s.flight = freight; s.landedHeight = 1.44f; s.cargoCapacity = 64; s.price = 38000; s.purpose = "Light freighter"; s.markings = "drayhorse";
                s.description = "Light freighter. Four times the hold, twin engines, two bunks. Turns like a warehouse, and earns like one.";
                MountPoint M(string id, string name, MountType t, MountSize size, Vector3 p, ModuleDefinition d, bool mirror = false) => new MountPoint { id = id, displayName = name, type = t, size = size, position = p, defaultModule = d, mirrored = mirror };
                s.mounts = new[] { M("dorsal", "Dorsal weapon", MountType.Weapon, MountSize.Medium, new Vector3(0, 3.0f, 4.0f), turret), M("engine_s", "Engine stbd", MountType.MainEngine, MountSize.Large, new Vector3(1.25f, 0.9f, -10.5f), heavy), M("engine_p", "Engine port", MountType.MainEngine, MountSize.Large, new Vector3(-1.25f, 0.9f, -10.5f), heavy), M("booster_s", "Booster stbd", MountType.Booster, MountSize.Small, new Vector3(3.6f, 1.9f, -8.8f), booster), M("booster_p", "Booster port", MountType.Booster, MountSize.Small, new Vector3(-3.6f, 1.9f, -8.8f), booster, true), M("utility", "Utility", MountType.Utility, MountSize.Small, new Vector3(0, 3.3f, -1.0f), scanner), M("reactor", "Reactor bay", MountType.InteriorReactor, MountSize.Large, new Vector3(1.2f, 0.12f, -8.5f), reactorL), Mount("utility_2", "Utility aft", MountType.Utility, MountSize.Small, new Vector3(0, 3.3f, -2.6f), null), Mount("hold", "Hold ceiling", MountType.InteriorCargo, MountSize.Large, new Vector3(0, 2.44f, -2.3f), null) };
                Bounds B(float x, float y, float z, float w, float h, float d) => new Bounds(new Vector3(x, y, z), new Vector3(w, h, d));
                s.collision = new[] { B(0, 0.95f, 8.0f, 4.7f, 3.8f, 5.0f), B(0, 0.9f, 4.0f, 4.4f, 3.6f, 3.6f), B(0, 1.0f, -4.2f, 5.9f, 4.2f, 13), B(0, 0.7f, -2.6f, 9.2f, 3.1f, 9.4f), B(0, -1.2f, 0.8f, 3.6f, 0.5f, 13), B(0, 1.9f, -8.6f, 9.0f, 1.3f, 3.4f), B(0, 3.6f, -9.4f, 5, 1.6f, 1.8f), B(0, 3.6f, 4.0f, 1.4f, 1.2f, 2.8f) };
                const float c = 3.0f; s.dashOffset = new Vector3(0, 0, c); s.seatPosition = new Vector3(0, 0, 4.95f + c); s.pilotEye = new Vector3(0, 1.36f, 5.08f + c); s.standUpPosition = new Vector3(0, 0, 4.2f + c); s.wakePosition = new Vector3(-0.1f, 0, 4.9f); s.wakeYaw = 0; s.hatchPosition = new Vector3(-2.18f, 0, 4.4f); s.lightSwitch = new Vector3(1.0f, 1.0f, 5.2f); s.bunk = new Vector3(1.3f, 0.7f, 5.3f);
                s.cockpitZone = new Vector2(6.9f, 11); s.cabinZone = new Vector2(2.8f, 6.5f); s.cargoZone = new Vector2(-6.8f, 2.5f); s.reactorZone = new Vector2(-10, -7.1f); s.chaseDistance = 34;
                s.doors = new[] { new DoorPlacement { z = 6.65f, displayName = "Cab" }, new DoorPlacement { z = 2.65f, displayName = "Hold" }, new DoorPlacement { z = -6.95f, displayName = "Engineering" } };
                PropPlacement P(string id, float x, float y, float z, float yaw = 0) => new PropPlacement { modelId = "prop_" + id, position = new Vector3(x, y, z), yaw = yaw, scale = 1 };
                s.props = new[] { P("mug", -1.3f, 0.95f, 6.1f, 70), P("books", 1.68f, 1.42f, 4.32f, -90), P("extinguisher", -0.85f, 0.02f, 3.9f, 90), P("boots", 0.72f, 0, 5.9f, -80), P("toolbox", -0.75f, 0, -9.0f, 90), P("jacket", -1.5f, 1.05f, 2.86f), P("bobble", 0.44f, 0.87f, 6.5f + c, 0), P("duffel", 1.4f, 0.55f, 3.4f, 90) };
                var slots = new System.Collections.Generic.List<Vector3>(); for (int y = 0; y < 2; y++) for (int z = 0; z < 8; z++) foreach (int x in new[] { -1, 1 }) slots.Add(new Vector3(1.88f * x, 0.03f + y * 0.86f, -5.75f + z * 1.1f)); s.cargoSlots = slots.ToArray();
                JetPoint J(float x, float y, float z, float dx, float dy, float dz) => new JetPoint { position = new Vector3(x, y, z), direction = new Vector3(dx, dy, dz) };
                s.jets = new[] { J(2.72f, 2.25f, 6.2f, 1, 0, 0), J(2.4f, 2.62f, 6.2f, 0, 1, 0), J(2.12f, -0.75f, 9.4f, 1, 0, 0), J(1.8f, -1.12f, 9.4f, 0, -1, 0), J(2.4f, 2.25f, 6.63f, 0, 0, 1), J(3.07f, 2.1f, -7.9f, 1, 0, 0), J(2.75f, 2.47f, -7.9f, 0, 1, 0), J(2.6f, -1.02f, -7.9f, 0, -1, 0), J(1.8f, -0.75f, 9.83f, 0, 0, 1) };
                s.engineLight = new Vector3(0, 0.9f, -13.2f); s.muzzleLight = new Vector3(0, 3.9f, 5.8f); s.headLight = new Vector3(0, -0.2f, 10.8f);
                s.lamps = Lamps(new Vector3(-2.3f, 4.35f, -9.6f), new Vector3(-0.5f, 4.55f, 0.8f), new Vector3(0, -1.2f, 2.4f), new Vector3(1.45f, -0.25f, 10.62f));
            });
            g.ships = new[] { g.starterShip, drayhorse, BuildDelver(g), BuildShrike(g), BuildNightjar(g) }; var small = Find(g, "shield_s1");
            Defend(g.starterShip, 420, Mount("shield", "Defence", MountType.Defensive, MountSize.Small, new Vector3(0, 2.76f, -1.2f), small)); Defend(drayhorse, 820, Mount("shield", "Defence fore", MountType.Defensive, MountSize.Medium, new Vector3(0, 3.3f, 0.6f), small), Mount("shield_2", "Defence aft", MountType.Defensive, MountSize.Medium, new Vector3(0, 3.3f, -4.4f), null)); Defend(g.ships[2], 560, Mount("shield", "Defence", MountType.Defensive, MountSize.Medium, new Vector3(0, 2.92f, 1.2f), small));
            BuildVessels(g); BuildWarships(g); BuildWorldData(g); BuildWorkplaces(g); BuildConflict(g); BuildInfiltration(g); BuildDiscoveries(g); BuildNeighbourPlaces(g);
        }

        /// <summary>The usual set: red port light (its green twin is mirrored), strobe, belly beacon and a pair of headlights.</summary>
        static LampPoint[] Lamps(Vector3 port, Vector3 strobe, Vector3 belly, Vector3 head) => new[]
        {
            new LampPoint { position = port, color = new Color(1, 0.10f, 0.05f), size = 0.55f }, new LampPoint { position = new Vector3(-port.x, port.y, port.z), color = new Color(0.05f, 1, 0.35f), size = 0.55f },
            new LampPoint { position = strobe, color = new Color(1, 0.95f, 0.9f), size = 1.8f, pattern = 1 }, new LampPoint { position = belly, color = new Color(1, 0.3f, 0.08f), size = 1.4f, pattern = 2 },
            new LampPoint { position = head, color = new Color(1, 0.93f, 0.8f), size = 0.8f, pattern = 3 }, new LampPoint { position = new Vector3(-head.x, head.y, head.z), color = new Color(1, 0.93f, 0.8f), size = 0.8f, pattern = 3 }
        };

        // ------------------------------------------------------------------ rendering, scene and player settings
        static void BuildPipelines(GameAssets g)
        {
            string rendererPath = Root + "Data/Rendering/HS Renderer.asset"; System.IO.Directory.CreateDirectory(Root + "Data/Rendering"); if (!AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererPath)) AssetDatabase.CopyAsset("Assets/Settings/URP-Performant-Renderer.asset", rendererPath);
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererPath); var ro = new SerializedObject(renderer); Set(ro, "m_RenderingMode", 0); Set(ro, "m_DepthPrimingMode", 0); ro.ApplyModifiedPropertiesWithoutUndo();
            g.pipelines = new[] { "Low", "Medium", "High" }.Select((n, i) =>
            {
                string path = Root + "Data/Rendering/HS " + n + ".asset"; if (!AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path)) AssetDatabase.CopyAsset("Assets/Settings/URP-HighFidelity.asset", path); var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path); var o = new SerializedObject(a); var list = o.FindProperty("m_RendererDataList"); list.arraySize = 1; list.GetArrayElementAtIndex(0).objectReferenceValue = renderer; Set(o, "m_DefaultRendererIndex", 0);
                Set(o, "m_RequireDepthTexture", 0); Set(o, "m_RequireOpaqueTexture", 0); Set(o, "m_SupportsHDR", 1); Set(o, "m_MSAA", i == 0 ? 1 : i == 1 ? 2 : 4); Set(o, "m_MainLightRenderingMode", 1); Set(o, "m_MainLightShadowsSupported", 1); Set(o, "m_MainLightShadowmapResolution", i == 2 ? 4096 : 2048); Set(o, "m_AdditionalLightsRenderingMode", 1); Set(o, "m_AdditionalLightsPerObjectLimit", 4); Set(o, "m_AdditionalLightShadowsSupported", 0); Set(o, "m_ShadowCascadeCount", i == 0 ? 2 : i == 1 ? 3 : 4); Set(o, "m_SoftShadowsSupported", 1); Set(o, "m_UseSRPBatcher", 1); Set(o, "m_SupportsDynamicBatching", 0); Set(o, "m_ShadowDistance", i == 2 ? 260f : 130f); Set(o, "m_Cascade2Split", 0.15f); var c3 = o.FindProperty("m_Cascade3Split"); if (c3 != null) c3.vector2Value = new Vector2(0.09f, 0.32f); var c4 = o.FindProperty("m_Cascade4Split"); if (c4 != null) c4.vector3Value = new Vector3(0.045f, 0.14f, 0.40f);
                o.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); return a;
            }).ToArray();
            GraphicsSettings.defaultRenderPipeline = g.pipelines[2];
            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var levels = qs.FindProperty("m_QualitySettings"); for (int i = 0; i < levels.arraySize; i++) levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue = g.pipelines[Mathf.Min(i, 2)]; qs.ApplyModifiedPropertiesWithoutUndo();
            // Instanced materials are created at run time, so their shader variants must not be stripped.
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); Set(gs, "m_InstancingStripping", 2); gs.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(SerializedObject o, string p, object v)
        {
            var q = o.FindProperty(p); if (q == null) { Debug.LogWarning("[HS] setting not found: " + p); return; } if (q.propertyType == SerializedPropertyType.Boolean) q.boolValue = System.Convert.ToInt32(v) != 0; else if (q.propertyType == SerializedPropertyType.Float) q.floatValue = System.Convert.ToSingle(v); else q.intValue = System.Convert.ToInt32(v);
        }

        static void BuildScene(GameAssets g)
        {
            const string path = Root + "Scenes/Main.unity"; if (!System.IO.File.Exists(path))
            {
                var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; new GameObject("Game").AddComponent<Game>().assets = g; EditorSceneManager.SaveScene(s, path);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        }

        static void PlayerDefaults()
        {
            PlayerSettings.productName = "Humanity Scattered"; PlayerSettings.companyName = "FrogBox Games"; PlayerSettings.bundleVersion = "0.9.0"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.resizableWindow = true; PlayerSettings.enableFrameTimingStats = true; PlayerSettings.runInBackground = true;
            // Unity 6 would start with Direct3D 12, which measured up to 27% slower here than 11 in light scenes. See docs/UNITY_6_MIGRATION.md.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        }
    }
}
