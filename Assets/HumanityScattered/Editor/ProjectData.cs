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
            // ---------------------------------------------------------------- Barnard's Star
            const string src = "Basant et al. 2025; NASA Exoplanet Archive. Minimum masses from radial velocity.";
            var star = Data<CelestialBodyDefinition>("Barnard/Star", b => { b.id = "barnard"; b.displayName = "Barnard's Star"; b.kind = BodyKind.Star; b.astronomy = new AstronomicalData { massSun = 0.16, radiusSun = 0.187, temperatureK = 3195, distanceLightYears = 5.96, source = "Second-nearest star system to the Sun." }; b.radiusKm = 325; b.description = "A dim, old red dwarf. Everything in this system lives by its amber light."; });
            CelestialBodyDefinition Planet(string letter, double au, double days, double mass, double radius, double km, float phase, string text, BodyAppearance look) => Data<CelestialBodyDefinition>("Barnard/Planet " + letter, b => { b.id = "barnard_" + letter; b.displayName = "Barnard " + letter; b.kind = BodyKind.Planet; b.astronomy = new AstronomicalData { semiMajorAxisAU = au, periodDays = days, minMassEarth = mass, radiusEarthEstimate = radius, source = src }; b.radiusKm = km; b.phaseDeg = phase; b.description = text; b.look = look; });
            var planets = new[]
            {
                Planet("d", 0.0188, 2.34, 0.26, 0.70, 99, 140, "Closest to the star. Imagined as a scorched ball of dark iron and slag, its dayside split by glowing fractures.", new BodyAppearance { lowland = Hex("#2A2220"), highland = Hex("#5E4C42"), accent = Hex("#FF5A1E"), atmosphere = Hex("#FF8A50"), craters = 0.55f, ridges = 0.8f, lava = 0.75f, seed = 11 }),
                Planet("b", 0.0229, 3.15, 0.30, 0.76, 108, -110, "Imagined as basalt plains dusted with sulphur, ochre and bone white from orbit.", new BodyAppearance { lowland = Hex("#4A3A28"), highland = Hex("#C9A565"), accent = Hex("#EFE2B4"), atmosphere = Hex("#E8C88A"), craters = 0.35f, ridges = 0.55f, atmosphereStrength = 0.12f, seed = 23 }),
                Planet("c", 0.0274, 4.12, 0.34, 0.78, 110, 75, "The heaviest of the four. Imagined with rust-red highlands under a thin haze of dust.", new BodyAppearance { lowland = Hex("#4B1F15"), highland = Hex("#B4593A"), accent = Hex("#E0A070"), atmosphere = Hex("#FF9A62"), craters = 0.25f, ridges = 0.9f, atmosphereStrength = 0.6f, seed = 37 }),
                Planet("e", 0.0381, 6.74, 0.19, 0.64, 90, -40, "Outermost and lightest. Imagined as a pale, battered world with frost in the craters of its night side.", new BodyAppearance { lowland = Hex("#56565A"), highland = Hex("#A8A59E"), accent = Hex("#D9E4EA"), atmosphere = Hex("#BFD8E8"), craters = 0.95f, ridges = 0.35f, frost = 0.55f, seed = 53 }),
            };
            g.system = Data<StarSystemDefinition>("Barnard/System", s =>
            {
                s.displayName = "Barnard's Star"; s.kmPerAU = 60000; s.star = star; s.planets = planets; s.belt = new BeltDefinition { displayName = "Barnard Belt", orbitKm = 3120, halfWidthKm = 60, halfHeightKm = 9, seed = 4711, description = "A fictional ring of rock, dirty ice and metal-rich fragments outside the known planets." };
                s.outpost = new SiteDefinition { id = "kessler7", displayName = "Kessler 7", orbitKm = 3120, phaseDeg = 0, heightKm = 0.4, description = "Independent mining outpost anchored to a captured asteroid. It cracks ore, sells reaction mass and rents out one landing pad." };
            });

            // ---------------------------------------------------------------- hardware
            var cannon = Data<ComponentDefinition>("Hardware/Weapon Autocannon", c => { c.id = "autocannon_twin"; c.displayName = "Twin autocannon"; c.slot = "weapon"; c.model = "weapon_autocannon"; c.description = "Two 30 mm barrels firing in turn."; c.mass = 210; c.power = -12; c.heat = 18; c.weapon = WeaponKind.Projectile; c.muzzles = new[] { new Vector3(0.13f, 0.02f, 1.38f), new Vector3(-0.13f, 0.02f, 1.38f) }; c.shotsPerSecond = 9; c.projectileSpeed = 900; c.range = 2400; c.tracer = new Color(1, 0.6f, 0.2f); });
            var beam = Data<ComponentDefinition>("Hardware/Weapon Mining Beam", c => { c.id = "mining_beam"; c.displayName = "Mining beam"; c.slot = "weapon"; c.model = "weapon_mining_beam"; c.description = "Industrial cutter. Short reach, constant contact."; c.mass = 260; c.power = -38; c.heat = 40; c.weapon = WeaponKind.Beam; c.muzzles = new[] { new Vector3(0, 0.02f, 1.2f) }; c.range = 650; c.tracer = new Color(1, 0.5f, 0.15f); });
            var turret = Data<ModuleDefinition>("Hardware/Turret Mk1", m =>
            {
                m.id = "turret_mk1"; m.displayName = "Mk 1 turret"; m.type = MountType.Weapon; m.size = MountSize.Small; m.role = ModuleRole.Turret; m.description = "Adapter ring, rotating yoke and an interchangeable weapon."; m.mass = 380; m.power = -6; m.heat = 3; m.signature = 2;
                m.parts = new[] { new ModulePart { id = "adapter", model = "turret_adapter" }, new ModulePart { id = "yoke", parent = "adapter", model = "turret_yoke", position = new Vector3(0, 0.15f, 0), joint = JointKind.Yaw, minAngle = -180, maxAngle = 180, speed = 150 }, new ModulePart { id = "weapon", parent = "yoke", position = new Vector3(0, 0.42f, 0), joint = JointKind.Pitch, minAngle = -7, maxAngle = 78, speed = 110, slot = "weapon" } }; m.defaultComponents = new[] { cannon };
            });
            ModuleDefinition Simple(string file, string id, string name, MountType type, MountSize size, ModuleRole role, string model, float mass, float power, float heat, float sig, float thrust, string text) => Data<ModuleDefinition>("Hardware/" + file, m => { m.id = id; m.displayName = name; m.type = type; m.size = size; m.role = role; m.mass = mass; m.power = power; m.heat = heat; m.signature = sig; m.thrust = thrust; m.description = text; m.parts = new[] { new ModulePart { id = "body", model = model } }; m.defaultComponents = new ComponentDefinition[0]; });
            var engine = Simple("Main Engine", "engine_hd40", "HD-40 main engine", MountType.MainEngine, MountSize.Medium, ModuleRole.MainEngine, "engine_main", 3200, -40, 60, 14, 1, "Conventional fusion torch. Also drives in-system cruise.");
            var booster = Simple("Booster", "booster_b2", "B2 booster", MountType.Booster, MountSize.Small, ModuleRole.Booster, "engine_booster", 900, -10, 25, 8, 0, "Short, violent bursts of thrust.");
            var reactor = Simple("Reactor", "reactor_c3", "C3 reactor", MountType.InteriorReactor, MountSize.Medium, ModuleRole.Reactor, "reactor", 1700, 120, 20, 5, 0, "Compact fusion plant in the engineering bay.");
            var scanner = Simple("Scanner", "scanner_s1", "S1 scanner dish", MountType.Utility, MountSize.Small, ModuleRole.Scanner, "utility_scanner", 120, -4, 1, 1, 0, "Short-range survey dish. Passive in this prototype.");
            g.modules = new[] { turret, engine, booster, reactor, scanner }; g.components = new[] { cannon, beam };

            // ---------------------------------------------------------------- starter ship
            var tuning = Data<FlightTuning>("Ships/Wayfarer Flight", t => t.values = FlightValues.Default);
            g.starterShip = Data<ShipDefinition>("Ships/Wayfarer", s =>
            {
                s.id = "wayfarer"; s.displayName = "Wayfarer"; s.registry = "BN-1187"; s.hullClass = HullClass.Starter; s.hullModel = "wayfarer_hull"; s.hullMass = 24500; s.flight = tuning; s.landedHeight = 1.44f;
                MountPoint M(string id, string name, MountType t, MountSize size, Vector3 p, ModuleDefinition d, bool mirror = false) => new MountPoint { id = id, displayName = name, type = t, size = size, position = p, defaultModule = d, mirrored = mirror };
                s.mounts = new[] { M("dorsal", "Dorsal weapon", MountType.Weapon, MountSize.Small, new Vector3(0, 2.8f, 1.6f), turret), M("engine", "Engine bay", MountType.MainEngine, MountSize.Medium, new Vector3(0, 0.75f, -6.7f), engine), M("booster_s", "Booster stbd", MountType.Booster, MountSize.Small, new Vector3(3.45f, 0.6f, -4.3f), booster), M("booster_p", "Booster port", MountType.Booster, MountSize.Small, new Vector3(-3.45f, 0.6f, -4.3f), booster, true), M("utility", "Utility", MountType.Utility, MountSize.Small, new Vector3(0, 2.75f, -3.2f), scanner), M("reactor", "Reactor bay", MountType.InteriorReactor, MountSize.Medium, new Vector3(0.95f, 0.12f, -5.45f), reactor) };
                Bounds B(float x, float y, float z, float w, float h, float d) => new Bounds(new Vector3(x, y, z), new Vector3(w, h, d));
                s.collision = new[] { B(0, 0.75f, -1.5f, 4, 3.5f, 11), B(0, 0.1f, 6.1f, 2.7f, 1.7f, 4.4f), B(0, 0.85f, -2.6f, 6, 2.7f, 5.6f), B(0, 0.6f, -4.1f, 9.3f, 1.2f, 3.8f), B(0, -1.2f, -0.4f, 3.4f, 0.5f, 8.4f), B(0, 3.2f, 1.6f, 1.2f, 1, 2.6f), B(0, 2.9f, -5.7f, 4.4f, 1.4f, 1.4f) };
                s.seatPosition = new Vector3(0, 0, 4.95f); s.pilotEye = new Vector3(0, 1.24f, 5.08f); s.standUpPosition = new Vector3(0, 0, 4.2f); s.wakePosition = new Vector3(0.25f, 0, 1.9f); s.wakeYaw = -4; s.hatchPosition = new Vector3(-1.98f, 0, 0.55f);
                s.doors = new[] { new DoorPlacement { z = 3.7f, displayName = "Cockpit" }, new DoorPlacement { z = -0.3f, displayName = "Hold" }, new DoorPlacement { z = -4.1f, displayName = "Engineering" } };
                PropPlacement P(string id, float x, float y, float z, float yaw = 0) => new PropPlacement { modelId = "prop_" + id, position = new Vector3(x, y, z), yaw = yaw, scale = 1 };
                s.props = new[] { P("mug", 0.95f, 0.74f, 0.35f, 40), P("plant", -1.38f, 0.92f, 2.76f), P("books", 1.68f, 1.5f, 1.75f, -90), P("photo", 1.68f, 1.5f, 2.6f, -90), P("boots", -0.98f, 0, 1.45f, 80), P("jacket", -0.95f, 1.05f, -0.185f), P("duffel", 1.35f, 0, -0.75f, 14), P("toolbox", -0.35f, 0, -5.8f, 12), P("extinguisher", -0.82f, 0.02f, 3.5f, 180), P("wrench", -1.49f, 1.2f, -4.38f, 90), P("hammer", -1.49f, 1.2f, -4.29f, 90), P("bobble", -0.44f, 0.87f, 6.5f, 0) };
            });
        }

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
            PlayerSettings.productName = "Humanity Scattered"; PlayerSettings.companyName = "FrogBox Games"; PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.resizableWindow = true; PlayerSettings.enableFrameTimingStats = true; PlayerSettings.runInBackground = true;
        }

        static void AudioImport()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio" })) { var path = AssetDatabase.GUIDToAssetPath(guid); var ai = (AudioImporter)AssetImporter.GetAtPath(path); string n = System.IO.Path.GetFileNameWithoutExtension(path); bool loop = n.StartsWith("amb_") || n.EndsWith("_loop") || n.StartsWith("eng_") || n.StartsWith("music"); var want = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; var d = ai.defaultSampleSettings; if (d.loadType == want) continue; d.loadType = want; d.compressionFormat = AudioCompressionFormat.Vorbis; d.quality = 0.75f; ai.defaultSampleSettings = d; ai.SaveAndReimport(); }
        }
    }
}
