using System.Collections.Generic;
using HumanityScattered.Data;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Space
{
    /// <summary>Renders the star, planets, belt and background, and drives the light they give.</summary>
    public sealed class SolarSystemView : MonoBehaviour
    {
        public sealed class Body
        {
            public CelestialBodyDefinition def; public double3 position; public double radius;
            public Transform surface, shell, rings; public Material mat, shellMat, ringMat; public RenderTexture albedo, normal; public int size;
        }

        public readonly List<Body> bodies = new List<Body>();
        public Body Star => bodies[0];
        public Light Sun { get; private set; }
        /// <summary>Share of the star's disc that is not hidden by a planet, as seen from the camera. 0: night or eclipse.</summary>
        public float StarVisible { get; private set; } = 1;
        /// <summary>Set while the camera is inside an atmosphere: dims and reddens the star, and replaces the ambient light.</summary>
        public Color sunFilter = Color.white, airLight = Color.black;
        /// <summary>Body whose surface patch is shown, and how far it has turned (environment lab).</summary>
        public float nearGround, shellFade = 1, starFade = 1; // set by SurfaceView: depth of the globe behind its terrain, its atmosphere seen from outside, stars in a bright sky
        public CelestialBodyDefinition turnedBody, groundBody; public float turnedBy; public double clock;
        Color SunColor => system.lightColor;

        StarSystemDefinition system; GameAssets assets; Mesh sphere;
        Material bake, sky, starPoints, beltPoints; RenderTexture skyCube; Transform stars, belt;
        int resolution = 1024;

        public void Build(StarSystemDefinition sys, GameAssets a, int cubeResolution)
        {
            system = sys; assets = a; resolution = cubeResolution;
            sphere = SphereMesh(72);
            bake = new Material(a.spaceBake);
            AddBody(sys.star);
            foreach (var p in sys.planets) AddBody(p);

            Sun = new GameObject("Starlight").AddComponent<Light>();
            Sun.transform.SetParent(transform, false);
            Sun.type = LightType.Directional; Sun.color = SunColor; Sun.intensity = sys.lightIntensity; Sun.shadows = LightShadows.Soft;
            Sun.shadowBias = 0.6f; Sun.shadowNormalBias = 0.5f; Sun.shadowNearPlane = 0.1f;
            RenderSettings.sun = Sun;

            skyCube = Cube(1024, RenderTextureFormat.DefaultHDR);
            Enqueue(skyCube, null, 2);
            sky = new Material(a.spaceSky); sky.SetTexture("_Sky", skyCube);
            RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            starPoints = new Material(a.farPoints); starPoints.SetFloat("_Mode", 0); starPoints.SetFloat("_MinPixels", 1.05f); starPoints.SetFloat("_Bright", 1);
            stars = Points("Starfield", StarMesh(9000, Neighbours(sys, a.catalogue)), starPoints);
            if (!sys.HasBelt) return;
            beltPoints = new Material(a.farPoints); beltPoints.SetFloat("_Mode", 1); beltPoints.SetFloat("_MinPixels", 0.95f); beltPoints.SetFloat("_Bright", 1);
            beltPoints.SetFloat("_NearFade", 9); beltPoints.SetColor("_SunColor", SunColor);
            belt = Points("Distant belt", BeltMesh(sys.belt, 26000, 900), beltPoints);
        }

        void AddBody(CelestialBodyDefinition d)
        {
            var b = new Body { def = d, position = system.PositionOf(d), radius = d.radiusKm * 1000 };
            bool star = d.kind == BodyKind.Star;
            b.mat = new Material(star ? assets.redDwarf : assets.planet);
            b.surface = Renderer(d.displayName, sphere, b.mat);
            // +Z faces the star. Close-in planets are assumed to be tidally locked and stay that way; others turn in Tick.
            if (star)
            {
                // Hotter stars are a little less red. The shaders are drawn for a 3200 K dwarf.
                float warm = Mathf.Clamp01((float)(d.astronomy.temperatureK - 3195) / 600), hot = Mathf.Clamp01((float)(d.astronomy.temperatureK - 3800) / 1700); var tint = Color.Lerp(new Color(1, 1 + warm * 0.75f, 1 + warm * 1.7f), Color.white, hot); b.mat.SetColor("_Tint", tint); b.mat.SetFloat("_Hot", hot);
                b.shellMat = new Material(assets.corona); b.shellMat.SetColor("_Tint", tint); b.shellMat.SetFloat("_Hot", hot);
                b.shell = Renderer("Corona", QuadMesh(), b.shellMat);
            }
            else
            {
                // In a crowded system the worlds nobody can come close to get the smaller textures.
                b.size = system.planets.Length <= 4 || System.Array.Exists(system.sites, s => s.body == d) ? resolution : resolution / 2;
                b.albedo = Cube(b.size, RenderTextureFormat.ARGB32); b.normal = Cube(b.size, RenderTextureFormat.ARGB32);
                Bake(b);
                b.mat.SetTexture("_Albedo", b.albedo); b.mat.SetTexture("_Normal", b.normal);
                var atm = d.look.atmosphere; atm.a = d.look.atmosphereStrength;
                b.mat.SetColor("_AtmoColor", atm); b.mat.SetFloat("_Ocean", d.look.ocean); b.mat.SetFloat("_Lights", d.look.lights > 0 ? 1 : 0); if (d.look.lights > 0) b.mat.SetColor("_LavaColor", new Color(1, 0.62f, 0.26f) * 0.45f);
                if (d.look.rings.y > 1)
                {
                    b.ringMat = new Material(assets.rings); b.ringMat.SetVector("_Edges", new Vector4(d.look.rings.x, d.look.rings.y, d.look.seed, 0)); b.ringMat.SetColor("_Color", d.look.highland); b.rings = Renderer(d.displayName + " rings", RingMesh(d.look.rings.x, d.look.rings.y, 160), b.ringMat);
                }
                if (d.look.atmosphereStrength > 0.01f)
                {
                    b.shellMat = new Material(assets.atmosphere); b.shellMat.SetColor("_AtmoColor", atm); b.shellMat.SetFloat("_Shell", 1.05f);
                    b.shell = Renderer(d.displayName + " atmosphere", sphere, b.shellMat);
                }
            }
            bodies.Add(b);
        }

        // ---- texture baking: small tiles over many frames. One big bake can exceed the driver's time limit and reset the GPU. ----
        const int Tile = 128;
        struct BakeStep { public RenderTexture target; public Body body; public int pass, face, x, y; public bool mips; }
        readonly Queue<BakeStep> steps = new Queue<BakeStep>(); int totalSteps; readonly Dictionary<int, RenderTexture> heights = new Dictionary<int, RenderTexture>();
        public float BakeProgress => totalSteps == 0 ? 1 : 1 - steps.Count / (float)totalSteps;
        public int BakeStepsLeft => steps.Count;

        void Bake(Body b) { if (!heights.TryGetValue(b.size, out var h)) heights[b.size] = h = Cube(b.size, RenderTextureFormat.ARGBHalf, false); Enqueue(h, b, 3); Enqueue(b.albedo, b, 0); Enqueue(b.normal, b, 1); }

        void Enqueue(RenderTexture rt, Body b, int pass)
        {
            for (int f = 0; f < 6; f++) for (int y = 0; y < rt.width; y += Tile) for (int x = 0; x < rt.width; x += Tile) steps.Enqueue(new BakeStep { target = rt, body = b, pass = pass, face = f, x = x, y = y });
            if (rt.useMipMap) steps.Enqueue(new BakeStep { target = rt, mips = true }); totalSteps = steps.Count;
        }

        /// <summary>Runs a few bake steps. Returns true when everything is finished.</summary>
        public bool BakeSome(int count)
        {
            if (steps.Count == 0) return true;
            var cmd = new CommandBuffer { name = "Space bake" };
            for (int i = 0; i < count && steps.Count > 0; i++)
            {
                var s = steps.Dequeue(); if (s.mips) { cmd.GenerateMips(s.target); continue; }
                var block = new MaterialPropertyBlock(); block.SetInt("_Face", s.face); block.SetFloat("_Size", s.target.width);
                if (s.body != null)
                {
                    var l = s.body.def.look; block.SetColor("_Low", l.lowland); block.SetColor("_High", l.highland); block.SetColor("_Accent", l.accent); block.SetVector("_P0", new Vector4(l.craters, l.ridges, l.lava, l.frost)); block.SetVector("_P1", new Vector4(l.ocean, l.clouds, l.lights, s.body.def.synchronous ? 0 : 1)); block.SetFloat("_Seed", l.seed); block.SetFloat("_Bands", l.bands);
                    if (s.pass != 3) block.SetTexture("_Height", heights[s.body.size]);
                }
                cmd.SetRenderTarget(s.target, 0, (CubemapFace)s.face); float w = s.target.width; block.SetVector("_Rect", new Vector4(s.x / w, s.y / w, (s.x + Tile) / w, (s.y + Tile) / w)); cmd.DrawProcedural(Matrix4x4.identity, bake, s.pass, MeshTopology.Triangles, 6, 1, block);
            }
            Graphics.ExecuteCommandBuffer(cmd); cmd.Release(); GL.Flush();
            if (steps.Count == 0) { FreeHeights(); totalSteps = 0; return true; }
            return false;
        }

        void FreeHeights() { foreach (var h in heights.Values) h.Release(); heights.Clear(); }

        static RenderTexture Cube(int size, RenderTextureFormat f, bool mips = true)
        {
            var rt = new RenderTexture(size, size, 0, f, RenderTextureReadWrite.Linear) { dimension = TextureDimension.Cube, useMipMap = mips, autoGenerateMips = false, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, anisoLevel = mips ? 4 : 0 };
            rt.Create();
            return rt;
        }

        Transform Renderer(string n, Mesh m, Material mat)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        Transform Points(string n, Mesh m, Material mat) { m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e7f); return Renderer(n, m, mat); }

        /// <summary>Call after the camera has its final position for the frame.</summary>
        public void Tick(Camera cam)
        {
            BakeSome(12); // only has work after the GPU lost its textures
            Vector3 c = cam.transform.position; double3 world = WorldSpace.ToWorld(c);
            Vector3 toSun = (Vector3)(float3)math.normalize(Star.position - world);
            Sun.transform.rotation = Quaternion.LookRotation(-toSun);
            // Nearer the star it gets brighter, softened so exposure stays playable.
            double starM = math.length(Star.position - world); float gain = Mathf.Clamp(Mathf.Pow((float)(system.lightReferenceKm * 1000 / starM), 0.55f), 0.8f, 1.9f);
            // Planets in front of the star: sunset, night and eclipse are all this one test.
            StarVisible = 1; double starAngle = math.asin(math.min(0.999, Star.radius / starM));
            for (int i = 1; i < bodies.Count; i++)
            {
                double3 rel = bodies[i].position - world; double d = math.length(rel); if (d > starM) continue; double a = math.asin(math.min(0.99999, bodies[i].radius / d)), sep = math.acos(math.clamp(math.dot(rel / d, (Star.position - world) / starM), -1, 1));
                if (a >= starAngle) StarVisible = Mathf.Min(StarVisible, Mathf.SmoothStep(0, 1, (float)((sep - a + starAngle) / (2 * starAngle))));
            }
            Sun.color = SunColor * sunFilter; Sun.intensity = system.lightIntensity * gain * StarVisible; Sun.enabled = StarVisible > 0.002f && sunFilter.maxColorComponent > 0.002f;

            float bestLight = 0; Vector3 fillDir = Vector3.up; Color fill = Color.black;
            for (int i = 0; i < bodies.Count; i++)
            {
                var b = bodies[i]; double3 rel = b.position - world; double d = math.length(rel);
                FarScale.Place(b.surface, rel, b.radius, c);
                if (b.shell) { b.shell.position = b.surface.position; b.shell.localScale = b.surface.localScale * (i == 0 ? 1 : 1.05f); b.shell.rotation = b.surface.rotation; }
                if (i == 0) continue;
                b.surface.rotation = Quaternion.AngleAxis(StarSystemDefinition.BodyTurn(b.def, clock) + (b.def == turnedBody ? turnedBy : 0), Vector3.up) * Quaternion.LookRotation((Vector3)(float3)math.normalize(-b.position), Vector3.up); if (b.def.look.tilt != 0) b.surface.rotation = Quaternion.AngleAxis(b.def.look.tilt, Vector3.forward) * b.surface.rotation; if (b.shell) b.shell.rotation = b.surface.rotation;
                if (b.rings) { b.rings.position = b.surface.position; b.rings.localScale = b.surface.localScale; b.rings.rotation = Quaternion.AngleAxis(b.def.look.tilt, Vector3.forward); b.ringMat.SetVector("_SunDir", (Vector3)(float3)math.normalize(-b.position)); b.ringMat.SetColor("_SunColor", SunColor * 2.2f); }
                if (!b.albedo.IsCreated() || !b.normal.IsCreated()) { b.albedo.Create(); b.normal.Create(); Bake(b); }
                Vector3 sunAtBody = (Vector3)(float3)math.normalize(-b.position);
                bool ground = nearGround > 0 && b.def == groundBody; b.mat.SetFloat("_FlatDepth", ground ? nearGround : 0); if (b.shell) { var atm = b.def.look.atmosphere; atm.a = b.def.look.atmosphereStrength * (ground ? shellFade : 1); b.shellMat.SetColor("_AtmoColor", atm); }
                b.mat.SetVector("_SunDir", sunAtBody); b.mat.SetColor("_SunColor", SunColor * 2.2f);
                b.mat.SetFloat("_Close", b.def.look.bands > 0.5f ? 0 : Mathf.Clamp01((float)(b.radius / d) * 3f - 0.5f));
                if (b.shell) { b.shellMat.SetVector("_SunDir", sunAtBody); b.shellMat.SetColor("_SunColor", SunColor * 2.2f); }
                float phase = 0.5f + 0.5f * Vector3.Dot(sunAtBody, -((Vector3)(float3)(rel / d)));
                float solid = (float)(b.radius * b.radius / (d * d)) * phase;
                if (solid > bestLight) { bestLight = solid; fillDir = (Vector3)(float3)(rel / d); fill = b.def.look.highland; }
            }
            if (!skyCube.IsCreated()) { skyCube.Create(); Enqueue(skyCube, null, 2); }
            Shader.SetGlobalVector("_HsAmbient", new Vector4(0.068f + airLight.r, 0.080f + airLight.g, 0.106f + airLight.b, 1)); Shader.SetGlobalVector("_HsStarDir", toSun);
            Shader.SetGlobalVector("_HsFillDir", fillDir);
            Shader.SetGlobalVector("_HsFillColor", (Vector4)(fill.linear * Mathf.Min(0.02f + bestLight * 1.1f, 0.35f)));
            stars.position = c; starPoints.SetFloat("_Bright", starFade); if (!belt) return; belt.position = c;
            beltPoints.SetVector("_CamKm", (Vector4)(new float4((float3)(world / 1000), 0)));
        }

        public Body Find(CelestialBodyDefinition d) => bodies.Find(b => b.def == d);

        void OnDestroy()
        {
            foreach (var b in bodies) { if (b.albedo) b.albedo.Release(); if (b.normal) b.normal.Release(); }
            if (skyCube) skyCube.Release(); FreeHeights();
        }

        // ---- meshes ----
        public static Mesh SphereMesh(int n)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int f = 0; f < 6; f++)
            {
                int s = v.Count;
                for (int y = 0; y <= n; y++) for (int x = 0; x <= n; x++)
                {
                    float a = math.tan((x / (float)n * 2 - 1) * math.PI / 4), b = math.tan((y / (float)n * 2 - 1) * math.PI / 4);
                    Vector3 p = f == 0 ? new Vector3(1, b, -a) : f == 1 ? new Vector3(-1, b, a) : f == 2 ? new Vector3(a, 1, -b) : f == 3 ? new Vector3(a, -1, b) : f == 4 ? new Vector3(a, b, 1) : new Vector3(-a, b, -1);
                    v.Add(p.normalized);
                }
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int i = s + y * (n + 1) + x; t.Add(i); t.Add(i + 1); t.Add(i + n + 1); t.Add(i + 1); t.Add(i + n + 2); t.Add(i + n + 1); }
            }
            var m = new Mesh { name = "Sphere", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 2); return m;
        }

        public static Mesh QuadMesh()
        {
            var m = new Mesh { name = "Quad" };
            m.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 12); return m;
        }

        static Mesh RingMesh(float inner, float outer, int n)
        {
            var v = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(d * inner); v.Add(d * (outer / Mathf.Cos(Mathf.PI / n))); if (i < n) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 }); } }
            var m = new Mesh { name = "Rings" }; m.SetVertices(v); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * outer * 2.2f); return m;
        }

        /// <summary>The Sun and the other stars of the map where they really stand in this sky, and members of this system that are too far away to reach. Most red dwarfs are too faint for the eye; those stay away.</summary>
        static IEnumerable<(float3 dir, double magnitude, double kelvin)> Neighbours(StarSystemDefinition sys, StarCatalogue map)
        {
            double3 here = StarSystemDefinition.Galactic(sys.star.astronomy);
            if (map) foreach (var e in map.entries) { if (e.system == sys) continue; double3 d = StarSystemDefinition.Galactic(e.astronomy) - here; double ly = math.length(d); if (ly < 0.5) continue; double m = AstronomicalData.Apparent(AstronomicalData.AbsoluteMagnitude(e.astronomy.radiusSun, e.astronomy.temperatureK), ly); if (m < 6.5) yield return ((float3)(d / ly), m, e.astronomy.temperatureK); }
            foreach (var f in sys.farSuns) { double3 d = StarSystemDefinition.Galactic(new AstronomicalData { rightAscensionDeg = f.rightAscensionDeg, declinationDeg = f.declinationDeg, distanceLightYears = f.distanceLightYears }) - here; double ly = math.length(d); yield return ((float3)(d / ly), AstronomicalData.Apparent(f.absoluteMagnitude, ly), f.temperatureK); }
        }

        static Mesh PointMesh(List<Vector3> pos, List<Color> col, List<Vector2> size)
        {
            int n = pos.Count; var v = new Vector3[n * 4]; var c = new Color[n * 4]; var uv = new Vector2[n * 4]; var s = new Vector2[n * 4]; var t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = pos[i]; c[i * 4 + k] = col[i]; s[i * 4 + k] = size[i]; uv[i * 4 + k] = new Vector2(k == 1 || k == 2 ? 1 : 0, k >= 2 ? 1 : 0); }
                int b = i * 4, q = i * 6; t[q] = b; t[q + 1] = b + 1; t[q + 2] = b + 2; t[q + 3] = b; t[q + 4] = b + 2; t[q + 5] = b + 3;
            }
            var m = new Mesh { indexFormat = IndexFormat.UInt32, vertices = v, uv = uv, uv2 = s, triangles = t }; m.SetColors(c); m.UploadMeshData(true); return m;
        }

        static Mesh StarMesh(int n, IEnumerable<(float3 dir, double magnitude, double kelvin)> known)
        {
            var r = new Random(77123); var p = new List<Vector3>(); var c = new List<Color>(); var s = new List<Vector2>();
            float3 pole = math.normalize(new float3(0.35f, 0.55f, 0.76f));
            for (int i = 0; i < n; i++)
            {
                float3 d = r.NextFloat3Direction();
                if (i % 5 < 2) d = math.normalize(d - pole * math.dot(d, pole) * r.NextFloat(0.75f, 0.98f)); // crowd the galactic plane
                float m = math.pow(r.NextFloat(), 12), b = 0.045f + 0.30f * math.pow(r.NextFloat(), 3) + m * 6f;
                float k = r.NextFloat(); Color tint = k < 0.25f ? new Color(0.62f, 0.75f, 1) : k < 0.6f ? new Color(0.95f, 0.96f, 1) : k < 0.85f ? new Color(1, 0.88f, 0.68f) : new Color(1, 0.66f, 0.42f);
                p.Add(d); c.Add(tint * b); s.Add(new Vector2(0.9f + 1.5f * math.sqrt(m), 0));
            }
            foreach (var (dir, magnitude, kelvin) in known) { p.Add(dir); c.Add(AstronomicalData.StarTint(kelvin) * (float)math.clamp(0.9 * math.pow(10, -0.4 * (magnitude - 2)), 0.05, 26)); s.Add(new Vector2((float)math.clamp(2.2 - magnitude * 0.55, 1, 6), 0)); }
            return PointMesh(p, c, s);
        }

        static Mesh BeltMesh(BeltDefinition b, int rocks, int clouds)
        {
            var r = new Random((uint)b.seed + 5); var p = new List<Vector3>(); var c = new List<Color>(); var s = new List<Vector2>();
            for (int i = 0; i < rocks + clouds; i++)
            {
                bool cloud = i >= rocks;
                double a = r.NextDouble(0, math.PI * 2), rad = b.orbitKm + b.halfWidthKm * (r.NextDouble(-1, 1) + r.NextDouble(-1, 1)) * 0.6, h = b.halfHeightKm * (r.NextDouble(-1, 1) + r.NextDouble(-1, 1)) * 0.7;
                p.Add(new Vector3((float)(math.cos(a) * rad), (float)h, (float)(math.sin(a) * rad)));
                float t = r.NextFloat();
                Color col = Color.Lerp(new Color(0.34f, 0.29f, 0.25f), new Color(0.46f, 0.45f, 0.45f), t);
                if (cloud) { c.Add(col * 0.012f); s.Add(new Vector2(r.NextFloat(12, 34), 1)); }
                else { c.Add(col * r.NextFloat(0.35f, 1.5f)); s.Add(new Vector2(r.NextFloat(0.15f, 0.6f), 9)); }
            }
            return PointMesh(p, c, s);
        }
    }
}
