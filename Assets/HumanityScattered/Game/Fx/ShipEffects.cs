using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using UnityEngine;
using UnityEngine.Rendering;

namespace HumanityScattered.Fx
{
    /// <summary>Engine plumes, manoeuvring jets, running lights and hull markings of one ship.</summary>
    public sealed class ShipEffects : MonoBehaviour
    {
        sealed class Plume { public Transform t; public Material m; public Vector2 size; public bool booster; public float level; public Transform glow; public Material glowMat; }
        struct Jet { public Vector3 pos, dir; public Transform t; public Material m; public float level; }
        sealed class LampFx { public Transform t; public Material m; public Color color; public float size; public System.Func<float, float> blink; }

        PlayerShip ship; GameAssets assets; Mesh plumeMesh, quad; readonly List<Plume> plumes = new List<Plume>(); Jet[] jets; readonly List<LampFx> lamps = new List<LampFx>();
        Light engineLight, muzzle; public Light head, headFill; public bool headlights = true, clamped; float flash;

        public void Init(PlayerShip s, GameAssets a)
        {
            ship = s; assets = a; plumeMesh = CrossMesh(); quad = SolarSystemView.QuadMesh();
            ship.hardware.Changed += Rebuild; Rebuild();
            var j = new List<Jet>();
            foreach (var p in s.def.jets) foreach (int m in new[] { 1, -1 }) j.Add(MakeJet(new Vector3(p.position.x * m, p.position.y, p.position.z), new Vector3(p.direction.x * m, p.direction.y, p.direction.z)));
            jets = j.ToArray();
            engineLight = MakeLight("Engine light", s.def.engineLight, new Color(0.45f, 0.72f, 1), 12, LightType.Point); muzzle = MakeLight("Muzzle light", s.def.muzzleLight, new Color(1, 0.75f, 0.4f), 14, LightType.Point);
            head = MakeLight("Headlight", s.def.headLight, new Color(1, 0.95f, 0.86f), 420, LightType.Spot); head.spotAngle = 46; head.innerSpotAngle = 16;
            foreach (var l in s.def.lamps) Lamp("Lamp", l.position, l.color, l.size, l.pattern switch { 1 => t => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Repeat(t, 1.6f) * 9), 2), 2 => t => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Repeat(t + 0.8f, 1.6f) * 6), 2), 3 => t => headlights && !clamped ? 0.8f : 0, _ => (System.Func<float, float>)(t => 1) });
        }

        Light MakeLight(string n, Vector3 p, Color c, float range, LightType type) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.localPosition = p; l.type = type; l.color = c; l.range = range; l.intensity = 0; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; return l; }
        void Lamp(string n, Vector3 p, Color c, float size, System.Func<float, float> blink) { var (t, m) = Quad(n, transform, c); t.localPosition = p; lamps.Add(new LampFx { t = t, m = m, color = c, size = size, blink = blink }); }

        (Transform, Material) Quad(string n, Transform parent, Color c)
        {
            var m = new Material(assets.fx); m.SetTexture("_Tex", assets.glow); m.SetColor("_Color", c); return (Render(n, parent, quad, m), m);
        }

        public static Transform Render(string n, Transform parent, Mesh mesh, Material m)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return go.transform;
        }

        Jet MakeJet(Vector3 p, Vector3 d)
        {
            var m = new Material(assets.fx); m.SetFloat("_Mode", 1); m.SetColor("_Color", new Color(0.75f, 0.85f, 1, 0.5f)); var t = Render("Jet", transform, plumeMesh, m); t.localPosition = p; t.localRotation = Quaternion.LookRotation(-d, Mathf.Abs(d.y) > 0.5f ? Vector3.forward : Vector3.up); t.gameObject.SetActive(false); return new Jet { pos = p, dir = d, t = t, m = m };
        }

        void Rebuild()
        {
            foreach (var p in plumes) { if (p.t) Destroy(p.t.gameObject); if (p.glow) Destroy(p.glow.gameObject); }
            plumes.Clear();
            foreach (var mount in ship.hardware.mounts)
            {
                if (mount.module == null) continue; bool booster = mount.module.def.role == ModuleRole.Booster; if (!booster && mount.module.def.role != ModuleRole.MainEngine) continue;
                var m = new Material(assets.fx); m.SetFloat("_Mode", 1); m.SetColor("_Color", booster ? new Color(1.7f, 2.6f, 5f, 1) : new Color(1.3f, 2.3f, 4.6f, 1));
                Vector3 at = ship.transform.InverseTransformPoint(mount.transform.TransformPoint(booster ? new Vector3(0.62f, 0, -1.5f) : new Vector3(0, 0, mount.module.def.size == MountSize.Large ? -1.75f : -1.05f)));
                var t = Render("Plume", transform, plumeMesh, m); t.localPosition = at; var (g, gm) = Quad("Plume glow", transform, new Color(0.5f, 0.75f, 1)); g.localPosition = at + Vector3.back * 0.6f;
                plumes.Add(new Plume { t = t, m = m, booster = booster, size = booster ? new Vector2(0.85f, 0.85f) : mount.module.def.size == MountSize.Large ? new Vector2(1.9f, 1.9f) : new Vector2(1.7f, 1.35f), glow = g, glowMat = gm });
            }
        }

        /// <summary>Unit exhaust: opening at the origin, one metre along -Z, three crossed sheets.</summary>
        static Mesh CrossMesh()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); var c = new List<Color>();
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 4; Vector3 s = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f; int b = v.Count;
                v.Add(-s); v.Add(s); v.Add(s * 1.25f + Vector3.back); v.Add(-s * 1.25f + Vector3.back); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1)); for (int k = 0; k < 4; k++) c.Add(Color.white); tr.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var m = new Mesh { name = "Plume" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(tr, 0); return m;
        }

        public void MuzzleFlash(float s) => flash = s;

        public void Tick(Camera cam, float dt)
        {
            bool cruise = ship.cruise == CruiseState.Active; float thr = ship.controlsLocked ? (ship.Speed > 1 ? 0.15f : 0.03f) : Mathf.Max(0.05f, Mathf.Clamp01(ship.throttle)); if (cruise) thr = 1.3f; if (ship.cruise == CruiseState.Spooling) thr = 0.6f + 0.6f * ship.cruiseTimer / ship.tuning.cruiseSpool;
            float total = 0;
            foreach (var p in plumes)
            {
                float want = p.booster ? (ship.boosting ? 1.5f : cruise ? 1.2f : thr * 0.35f) : ship.boosting ? 1.3f : thr; p.level = Mathf.Lerp(p.level, want, 1 - Mathf.Exp(-7 * dt)); total += p.level;
                p.t.localScale = new Vector3(p.size.x * (0.8f + 0.25f * p.level), p.size.y * (0.8f + 0.25f * p.level), 1.2f + p.level * (p.booster ? 6.5f : 5.5f)); p.m.SetFloat("_Power", 0.25f + p.level * 0.8f);
                Face(p.glow, cam); p.glow.localScale = Vector3.one * (p.booster ? 2.6f : 4.2f) * (0.5f + 0.7f * p.level); p.glowMat.SetColor("_Color", new Color(0.45f, 0.72f, 1, 0.10f + 0.34f * Mathf.Min(p.level, 1.4f)));
            }
            engineLight.intensity = total * 1.6f;
            // Each jet fires when its push helps the commanded translation or rotation.
            Vector3 lin = new Vector3(ship.input.strafeX, ship.input.strafeY, ship.input.brake ? -1 : 0), rotc = new Vector3(ship.input.pitch, ship.input.yaw, -ship.input.roll); Vector3 dw = rotc - (Vector3)ship.state.angularVelocity * 0.8f; if (ship.controlsLocked) { lin = transform.InverseTransformDirection(ship.acceleration) * 0.2f; dw = Vector3.zero; }
            for (int i = 0; i < jets.Length; i++)
            {
                ref var j = ref jets[i]; Vector3 force = -j.dir; float w = Mathf.Max(0, Vector3.Dot(force, lin)) + Mathf.Max(0, Vector3.Dot(Vector3.Cross(j.pos, force), dw) * 0.22f - 0.12f); w = cruise ? 0 : Mathf.Clamp01(w); j.level = Mathf.Lerp(j.level, w, 1 - Mathf.Exp(-20 * dt)); bool on = j.level > 0.04f; if (j.t.gameObject.activeSelf != on) j.t.gameObject.SetActive(on); if (!on) continue;
                j.t.localScale = new Vector3(0.22f, 0.22f, 0.4f + 1.6f * j.level * (0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 30, i))); j.m.SetFloat("_Power", j.level * 0.8f);
            }
            foreach (var l in lamps) { float b = l.blink(Time.time); Face(l.t, cam); l.t.localScale = Vector3.one * l.size * (0.35f + 0.65f * b); var c = l.color * 1.6f; c.a = b * 0.8f; l.m.SetColor("_Color", c); }
            flash = Mathf.MoveTowards(flash, 0, dt * 14); muzzle.intensity = flash * 7; head.intensity = Mathf.MoveTowards(head.intensity, headlights && !clamped ? 2600 : 0, dt * 4000); // off on the pad: the wall is a metre away
            head.enabled = head.intensity > 0; muzzle.enabled = flash > 0; engineLight.enabled = total > 0.05f;
        }

        public static void Face(Transform t, Camera cam) => t.rotation = cam.transform.rotation;
    }

    /// <summary>Weapons fire, impacts, station beacons, dust streaks and docking markers.</summary>
    public sealed class WorldEffects : MonoBehaviour
    {
        struct Shot { public Vector3 pos, vel; public float life, chip; }
        /// <summary>One continuous beam: the ray, its burning end and the light it throws.</summary>
        sealed class BeamView { public Transform ray, glow; public Material mat, glowMat; public Light light; public float tick; public bool used; }
        public struct BeamHit { public bool any, rock; public Vector3 point, normal; public float distance; /* index in the asteroid field, or -1 */ public int index; }
        struct Chip { public Vector3 pos, vel; public float age, size; public Quaternion turn; }
        readonly List<Shot> shots = new List<Shot>(256); public int LiveShots => shots.Count; public int Impacts { get; private set; } public event System.Action<Vector3, float> Hit;
        GameAssets assets; Material tracer, dustMat, holo, holoFar; Mesh tracerMesh, dustMesh, frameMesh; ParticleSystem sparks, dust, vapourPs; Transform dustT; readonly List<BeamView> beams = new List<BeamView>(); readonly List<Chip> chips = new List<Chip>(); readonly List<(Transform t, Material m, int index)> beacons = new List<(Transform, Material, int)>(); readonly List<Transform> frames = new List<Transform>();
        AsteroidField field; Vector3 dustOffset, dustVel; Unity.Mathematics.double3 dustLast; bool dustReady; public int FlyingChips => chips.Count;

        /// <summary>Beacons and targets of a newly built system. Shots and dust of the old one are gone.</summary>
        public void SetWorld(SystemWorld w)
        {
            field = w.field; shots.Clear(); chips.Clear(); foreach (var (t, m, _) in beacons) { if (t) Destroy(t.gameObject); Destroy(m); } beacons.Clear(); foreach (var ps in new[] { sparks, dust, vapourPs }) ps.Clear();
            foreach (var st in w.stations) for (int i = 0; i < st.beacons.Count; i++) { var m = new Material(assets.fx); m.SetTexture("_Tex", assets.glow); beacons.Add((ShipEffects.Render("Beacon glow", st.beacons[i], SolarSystemView.QuadMesh(), m), m, i)); }
        }

        /// <summary>The floating origin was carried along by this much: dust must not notice.</summary>
        public void Carried(Unity.Mathematics.double3 metres, bool restart = false) { dustLast += metres; if (restart) dustReady = false; }

        public void Init(GameAssets a)
        {
            assets = a;
            tracerMesh = new Mesh { vertices = new[] { new Vector3(-.5f, 0, 0), new Vector3(.5f, 0, 0), new Vector3(.5f, 0, 1), new Vector3(-.5f, 0, 1), new Vector3(0, -.5f, 0), new Vector3(0, .5f, 0), new Vector3(0, .5f, 1), new Vector3(0, -.5f, 1) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, colors = White(8), triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 }, bounds = new Bounds(new Vector3(0, 0, .5f), Vector3.one) };
            tracer = new Material(a.fx) { enableInstancing = true }; tracer.SetFloat("_Mode", 2); tracer.SetColor("_Color", new Color(4.5f, 2.2f, 0.7f, 1));
            sparks = Particles("Sparks", a.glow, false); dust = Particles("Rock dust", a.puff, true); vapourPs = Particles("Vapour", a.puff, true);
            dustMat = new Material(a.fx); dustMat.SetFloat("_Mode", 4); dustMat.SetColor("_Color", new Color(0.75f, 0.68f, 0.62f, 0.30f)); dustMesh = DustMesh(1100); dustT = ShipEffects.Render("Speed dust", transform, dustMesh, dustMat);
            frameMesh = FrameMesh();
            for (int i = 0; i < 7; i++) { var m = new Material(a.fx); m.SetFloat("_Mode", 3); m.SetColor("_Color", new Color(0.35f, 0.95f, 0.85f, 0.5f)); var t = ShipEffects.Render("Approach marker", transform, frameMesh, m); t.gameObject.SetActive(false); frames.Add(t); }
        }

        static Color[] White(int n) { var c = new Color[n]; for (int i = 0; i < n; i++) c[i] = Color.white; return c; }

        static Mesh DustMesh(int n)
        {
            var r = new System.Random(5); var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var t = new int[n * 6];
            for (int i = 0; i < n; i++) { var p = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()); for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; uv[i * 4 + k] = new Vector2(k == 1 || k == 2 ? 1 : 0, k >= 2 ? 1 : 0); } int b = i * 4, q = i * 6; t[q] = b; t[q + 1] = b + 1; t[q + 2] = b + 2; t[q + 3] = b; t[q + 4] = b + 2; t[q + 5] = b + 3; }
            return new Mesh { vertices = v, uv = uv, colors = White(n * 4), triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f) };
        }

        /// <summary>Square bracket frame, 1 m half size, for the approach corridor.</summary>
        static Mesh FrameMesh()
        {
            var v = new List<Vector3>(); var tr = new List<int>();
            void Q(float x0, float y0, float x1, float y1) { int b = v.Count; v.Add(new Vector3(x0, y0)); v.Add(new Vector3(x1, y0)); v.Add(new Vector3(x1, y1)); v.Add(new Vector3(x0, y1)); tr.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
            const float w = 0.022f, l = 0.34f;
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { Q(sx, sy - w, sx - sx * l, sy + w); Q(sx - w, sy, sx + w, sy - sy * l); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(tr, 0); m.SetColors(White(v.Count)); m.SetUVs(0, new Vector2[v.Count]); m.RecalculateBounds(); return m;
        }

        ParticleSystem Particles(string n, Texture2D tex, bool soft)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(); var main = ps.main; main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 600; main.startSpeed = 0;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false; var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(soft ? Color.white : new Color(1, 0.35f, 0.1f), 1) }, new[] { new GradientAlphaKey(soft ? 0.0f : 1, 0), new GradientAlphaKey(soft ? 0.55f : 1, 0.08f), new GradientAlphaKey(0, 1) }); col.color = g;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, soft ? AnimationCurve.EaseInOut(0, 0.35f, 1, 1.6f) : AnimationCurve.Linear(0, 1, 1, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>(); var m = new Material(assets.fx); m.SetTexture("_Tex", tex); if (soft) m.SetFloat("_Dst", 10); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; if (!soft) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.5f; }
            return ps;
        }

        public void ImpactAt(Vector3 p, Vector3 n, float size, bool rock)
        {
            Impacts++; Hit?.Invoke(p, size); var e = new ParticleSystem.EmitParams();
            for (int i = 0; i < 16; i++) { e.position = p; e.velocity = (n + Random.insideUnitSphere * 0.9f) * Random.Range(8, 38) * size; e.startLifetime = Random.Range(0.25f, 0.8f); e.startSize = Random.Range(0.10f, 0.32f) * size; e.startColor = new Color(1, Random.Range(0.55f, 0.85f), 0.35f, 1); sparks.Emit(e, 1); }
            if (rock) for (int i = 0; i < 9; i++) { e.position = p + Random.insideUnitSphere * size; e.velocity = (n * 0.8f + Random.insideUnitSphere) * Random.Range(1.5f, 9) * size; e.startLifetime = Random.Range(1.2f, 3.4f); e.startSize = Random.Range(1.4f, 4.6f) * size; float g = Random.Range(0.10f, 0.22f); e.startColor = new Color(g * 1.15f, g, g * 0.86f, 0.6f); e.rotation = Random.Range(0, 360); dust.Emit(e, 1); }
        }

        public void Vapour(Vector3 p, Vector3 v, float size, int n) { var e = new ParticleSystem.EmitParams(); for (int i = 0; i < n; i++) { e.position = p + Random.insideUnitSphere * 0.3f; e.velocity = v * Random.Range(0.4f, 1.2f) + Random.insideUnitSphere * 1.2f; e.startLifetime = Random.Range(0.8f, 2.2f); e.startSize = size * Random.Range(0.6f, 1.5f); e.startColor = new Color(0.42f, 0.45f, 0.5f, 0.28f); e.rotation = Random.Range(0, 360); vapourPs.Emit(e, 1); } }

        /// <summary>Fires a round. <paramref name="chip"/>: units it breaks out of a rock, lost to space.</summary>
        public void Fire(Vector3 from, Vector3 vel, float range, float chip = 0) { if (shots.Count < 200) shots.Add(new Shot { pos = from, vel = vel, life = range / vel.magnitude, chip = chip }); }

        /// <summary>What a ray meets first: exact against everything near the ship, by approximate spheres for far rocks.</summary>
        public BeamHit Trace(Vector3 p, Vector3 d, float len)
        {
            var r = new BeamHit { index = -1, distance = len }; if (Physics.Raycast(p, d, out var h, len, 1)) { r.any = true; r.distance = h.distance; r.point = h.point; r.normal = h.normal; r.index = field.RockOf(h.collider); r.rock = r.index >= 0 || h.collider.name == "st_anchor_rock"; return r; }
            var f = field.Raycast(p, d, len); if (f.any) { r.any = r.rock = true; r.distance = f.distance; r.point = f.point; r.normal = f.normal; r.index = f.index; } return r;
        }

        readonly Matrix4x4[] tracerM = new Matrix4x4[200];
        public void Tick(Camera cam, float dt, Vector3 shipVelocity, bool cruise, bool frozen)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i]; float len = s.vel.magnitude * dt; if (len <= 0) break;
                var t = Trace(s.pos, s.vel.normalized, len); if (t.any) { ImpactAt(t.point, t.normal, t.rock ? 1.1f : 0.7f, t.rock); if (t.index >= 0 && s.chip > 0) field.Cut(t.index, s.chip); shots.RemoveAt(i); continue; }
                s.pos += s.vel * dt; s.life -= dt; if (s.life <= 0) shots.RemoveAt(i); else shots[i] = s;
            }
            int c = 0; foreach (var s in shots) { float d = Vector3.Distance(s.pos, cam.transform.position); tracerM[c++] = Matrix4x4.TRS(s.pos, Quaternion.LookRotation(s.vel), new Vector3(0.09f + d * 0.0011f, 0.09f + d * 0.0011f, 11)); }
            if (c > 0) Graphics.RenderMeshInstanced(new RenderParams(tracer) { worldBounds = new Bounds(cam.transform.position, Vector3.one * 8000) }, tracerMesh, 0, tracerM, c);

            TickChips(cam, dt);
            // Dust is anchored to the universe: the wrapped box moves by however far the camera really travelled.
            var camWorld = WorldSpace.ToWorld(cam.transform.position); if (!dustReady) { dustReady = true; dustLast = camWorld; }
            var travelled = Vector3.ClampMagnitude((Vector3)(Unity.Mathematics.float3)(camWorld - dustLast), cruise ? 900 * dt : 400); dustLast = camWorld;
            dustVel = cruise ? Vector3.ClampMagnitude(shipVelocity, 900) : shipVelocity; dustOffset -= travelled; for (int k = 0; k < 3; k++) dustOffset[k] = Mathf.Repeat(dustOffset[k], 160);
            Shader.SetGlobalVector("_HsDustOffset", dustOffset); Vector3 streak = dustVel * (cruise ? 0.055f : 0.016f); Shader.SetGlobalVector("_HsDustStreak", streak.sqrMagnitude < 1e-4f ? new Vector3(0, 0.001f, 0) : streak);
            dustMat.SetColor("_Color", cruise ? new Color(0.75f, 0.85f, 1.25f, 1.3f) : new Color(0.75f, 0.68f, 0.62f, Mathf.Clamp(0.18f + shipVelocity.magnitude * 0.0012f, 0.18f, 0.6f))); dustT.position = cam.transform.position;
            // The first two beacons of every settlement mark the pad and are green.
            foreach (var (t, m, i) in beacons) { if (!t || !t.gameObject.activeInHierarchy) continue; bool pad = i < 2; float b = pad ? 0.7f : Mathf.Pow(Mathf.Clamp01(1 - Mathf.Repeat(Time.time + i * 0.7f, 2.4f) * (i == 2 ? 1.8f : 2.5f)), 2); ShipEffects.Face(t, cam); float d = Vector3.Distance(t.position, cam.transform.position); t.localScale = Vector3.one * (1.1f + d * 0.007f) * (0.4f + 0.6f * b); var col = pad ? new Color(0.2f, 1.4f, 0.7f) : new Color(2.4f, 0.32f, 0.12f); col.a = b * 0.8f; m.SetColor("_Color", col); }
        }

        /// <summary>The marked corridor towards a station's hold point, or nothing.</summary>
        public void ShowApproach(Station st)
        {
            for (int i = 0; i < frames.Count; i++)
            {
                var t = frames[i]; bool on = st; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) continue;
                Vector3 hold = st.assembly.hold, outward = new Vector3(0, 0.12f, 1).normalized; float flow = Mathf.Repeat(Time.time * 0.35f, 1); float k = i == 0 ? 0 : (i - flow) * 52;
                t.SetPositionAndRotation(st.Point(hold + outward * k), st.transform.rotation * Quaternion.LookRotation(outward)); t.localScale = Vector3.one * (i == 0 ? 11 : 13 + k * 0.03f); var m = t.GetComponent<MeshRenderer>().sharedMaterial; float a = i == 0 ? 0.9f : 0.55f * Mathf.Clamp01(1.2f - (i - flow) / 6.5f) * Mathf.Clamp01((i - flow) * 1.2f); m.SetColor("_Color", i == 0 ? new Color(1.4f, 0.85f, 0.3f, a) : new Color(0.3f, 0.9f, 0.85f, a));
            }
        }

        // ------------------------------------------------------------------ beams
        BeamView View(int slot)
        {
            while (beams.Count <= slot)
            {
                var v = new BeamView { mat = new Material(assets.fx), glowMat = new Material(assets.fx) }; v.mat.SetFloat("_Mode", 2); v.ray = ShipEffects.Render("Beam", transform, tracerMesh, v.mat); v.glowMat.SetTexture("_Tex", assets.glow); v.glow = ShipEffects.Render("Beam glow", transform, SolarSystemView.QuadMesh(), v.glowMat);
                v.light = new GameObject("Beam light").AddComponent<Light>(); v.light.transform.SetParent(transform, false); v.light.type = LightType.Point; v.light.shadows = LightShadows.None; v.ray.gameObject.SetActive(false); v.glow.gameObject.SetActive(false); v.light.enabled = false; beams.Add(v);
            }
            return beams[slot];
        }

        void Show(BeamView v, Vector3 from, Vector3 to, Vector3 off, bool hit, Color c, float width, Camera cam)
        {
            v.used = true; float len = Vector3.Distance(from, to); if (len < 0.05f) return; v.ray.gameObject.SetActive(true); float w = width * (0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 40, width * 9)) + len * 0.0009f; v.ray.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); v.ray.localScale = new Vector3(w, w, len); v.mat.SetColor("_Color", new Color(c.r * 5, c.g * 5, c.b * 5, 1));
            v.glow.gameObject.SetActive(hit); v.light.enabled = hit; if (!hit) return; float flicker = 0.85f + 0.3f * Mathf.PerlinNoise(0, Time.time * 30); v.glow.position = to + off * 0.2f; ShipEffects.Face(v.glow, cam); v.glow.localScale = Vector3.one * (2.2f + len * 0.012f) * flicker * (width / 0.24f); v.glowMat.SetColor("_Color", new Color(c.r * 3, c.g * 3, c.b * 3, 0.9f)); v.light.transform.position = to + off * 3.5f; v.light.color = c; v.light.range = 55; v.light.intensity = 42 * flicker * (width / 0.24f);
        }

        /// <summary>A cutting beam, for this frame. Returns what it touches.</summary>
        public BeamHit Beam(int slot, Vector3 from, Vector3 dir, float range, Color colour, float width, Camera cam, float dt)
        {
            var v = View(slot); var h = Trace(from, dir, range); Show(v, from, h.any ? h.point : from + dir * range, h.normal, h.any, colour, width, cam);
            if (h.any) { v.tick -= dt; if (v.tick <= 0) { v.tick = 0.09f; ImpactAt(h.point, h.normal, h.rock ? 0.55f : 0.35f, h.rock); } } return h;
        }
        /// <summary>A beam between two points, for this frame.</summary>
        public void Tether(int slot, Vector3 from, Vector3 to, Color colour, float width, Camera cam) => Show(View(slot), from, to, Vector3.zero, true, colour, width, cam);
        /// <summary>Call once a frame after all beams: those not used go dark.</summary>
        public void EndBeams() { foreach (var v in beams) { if (!v.used) { v.ray.gameObject.SetActive(false); v.glow.gameObject.SetActive(false); v.light.enabled = false; } v.used = false; } }

        // ------------------------------------------------------------------ cut material on its way to the ship
        /// <summary>Where loose material flies to: the ship's collector.</summary>
        public Vector3 collector; readonly Matrix4x4[] chipM = new Matrix4x4[96];
        public void Chips(Vector3 p, Vector3 n, int count, float size) { for (int i = 0; i < count && chips.Count < chipM.Length; i++) chips.Add(new Chip { pos = p + Random.insideUnitSphere * 0.6f, vel = (n + Random.insideUnitSphere * 0.8f) * Random.Range(9, 26), size = size * Random.Range(0.5f, 1.3f), turn = Random.rotation }); }
        void TickChips(Camera cam, float dt)
        {
            int n = 0; for (int i = chips.Count - 1; i >= 0; i--)
            {
                var c = chips[i]; c.age += dt; Vector3 to = collector - c.pos; float d = to.magnitude; if (d < 3 || c.age > 9) { chips.RemoveAt(i); continue; } float pull = Mathf.SmoothStep(0, 1, (c.age - 0.35f) / 0.9f); c.vel = Vector3.Lerp(c.vel, to / d * Mathf.Max(60, d * 1.3f), 1 - Mathf.Exp(-4 * pull * dt)); c.pos += c.vel * dt; chips[i] = c;
                chipM[n++] = Matrix4x4.TRS(c.pos, c.turn * Quaternion.Euler(c.age * 130, c.age * 90, 0), Vector3.one * c.size * Mathf.Clamp01(d / 50) /* never a boulder in front of the glass */);
            }
            if (n > 0) field.DrawChips(chipM, n, cam);
        }

        public void OnShift(Vector3 d)
        {
            for (int i = 0; i < shots.Count; i++) { var s = shots[i]; s.pos += d; shots[i] = s; } for (int i = 0; i < chips.Count; i++) { var c = chips[i]; c.pos += d; chips[i] = c; }
            foreach (var ps in new[] { sparks, dust, vapourPs }) { int n = ps.particleCount; if (n == 0) continue; var a = new ParticleSystem.Particle[n]; ps.GetParticles(a); for (int i = 0; i < n; i++) a[i].position += d; ps.SetParticles(a, n); }
        }
    }

    /// <summary>Hull and station markings: quads that sample a shared atlas of stencils.</summary>
    public static class Decals
    {
        static readonly Dictionary<string, Rect> Atlas = new Dictionary<string, Rect> // pixels, y down
        {
            ["wayfarer"] = new Rect(0, 0, 952, 192), ["reg"] = new Rect(0, 192, 500, 128), ["contractor"] = new Rect(512, 192, 512, 64), ["regno"] = new Rect(512, 256, 512, 64), ["hatch"] = new Rect(0, 320, 420, 64), ["nostep"] = new Rect(512, 320, 230, 64),
            ["hot"] = new Rect(0, 384, 512, 64), ["fuel"] = new Rect(512, 384, 430, 64), ["arrow"] = new Rect(0, 448, 256, 128), ["warn"] = new Rect(300, 448, 170, 134), ["target"] = new Rect(576, 448, 140, 136), ["chevrons"] = new Rect(768, 448, 256, 136),
            ["kessler"] = new Rect(0, 576, 1024, 192), ["authority"] = new Rect(0, 768, 512, 64), ["pad"] = new Rect(512, 768, 280, 64), ["ore"] = new Rect(512, 832, 512, 96), ["sector"] = new Rect(512, 928, 512, 96)
        };

        public static void Add(Transform parent, Material mat, string id, Vector3 pos, Vector3 normal, Vector3 up, float height, Color color)
        {
            var r = Atlas[id]; float w = height * r.width / r.height; Vector3 right = Vector3.Cross(normal, up).normalized; up = Vector3.Cross(right, normal).normalized; Vector3 x = right * w / 2, y = up * height / 2; // right as read from outside
            float u0 = r.xMin / 1024, u1 = r.xMax / 1024, v0 = 1 - r.yMax / 1024, v1 = 1 - r.yMin / 1024;
            var m = new Mesh { vertices = new[] { -x - y, x - y, x + y, -x + y }, normals = new[] { normal, normal, normal, normal }, uv = new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) }, colors = new[] { color, color, color, color }, triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 } }; m.RecalculateBounds();
            ShipEffects.Render("Marking " + id, parent, m, mat).localPosition = pos;
        }

        public static void ForShip(PlayerShip owner, Material m)
        {
            var ship = owner.transform; if (owner.def.markings == "delver") { Delver(owner, m); return; } if (owner.def.markings != "wayfarer") { Drayhorse(owner, m); return; }
            Color ink = new Color(0.05f, 0.055f, 0.06f, 0.9f), pale = new Color(0.62f, 0.60f, 0.55f, 0.85f);
            foreach (int s in new[] { 1, -1 })
            {
                Vector3 n = Vector3.right * s; float x = 2.012f * s, X = 3.012f * s;
                Add(ship, m, "wayfarer", new Vector3(x, 1.22f, 2.4f), n, Vector3.up, 0.34f, ink); Add(ship, m, "contractor", new Vector3(x, 0.42f, 2.4f), n, Vector3.up, 0.11f, ink); Add(ship, m, "reg", new Vector3(X, 1.42f, -3.0f), n, Vector3.up, 0.27f, pale); Add(ship, m, "regno", new Vector3(X, 0.55f, -0.95f), n, Vector3.up, 0.10f, ink);
                Add(ship, m, "warn", new Vector3(X, 0.72f, -2.4f), n, Vector3.up, 0.22f, ink); Add(ship, m, "fuel", new Vector3(X, 0.05f, -1.0f), n, Vector3.up, 0.09f, ink); Add(ship, m, "target", new Vector3(x, 0.0f, 1.85f), n, Vector3.up, 0.18f, ink); Add(ship, m, "arrow", new Vector3(X, 0.15f, -3.8f), n, Vector3.up, 0.16f, ink);
            }
            Add(ship, m, "hatch", new Vector3(-2.012f, 1.72f, 1.62f), Vector3.left, Vector3.up, 0.09f, ink); Add(ship, m, "nostep", new Vector3(0.85f, 2.56f, -0.9f), Vector3.up, Vector3.forward, 0.09f, pale); Add(ship, m, "nostep", new Vector3(-0.85f, 2.56f, 0.4f), Vector3.up, Vector3.forward, 0.09f, pale);
        }

        /// <summary>The freighter shares the stencil sheet; its own name is written with the interface font.</summary>
        static void Drayhorse(PlayerShip s, Material m)
        {
            Color ink = new Color(0.05f, 0.055f, 0.06f, 0.9f); var ship = s.transform;
            foreach (int k in new[] { 1, -1 })
            {
                Vector3 n = Vector3.right * k; float X = 3.012f * k; Name(ship, s.def.displayName.ToUpperInvariant(), new Vector3(X, 1.55f, -2.0f), n, 0.62f, ink); Name(ship, s.def.registry, new Vector3(X, 0.95f, -2.0f), n, 0.26f, ink);
                Add(ship, m, "warn", new Vector3(X, 0.55f, 1.2f), n, Vector3.up, 0.24f, ink); Add(ship, m, "arrow", new Vector3(X, 0.45f, -5.6f), n, Vector3.up, 0.18f, ink); Add(ship, m, "fuel", new Vector3(X, 0.10f, -4.2f), n, Vector3.up, 0.10f, ink);
            }
            Vector3 h = s.def.hatchPosition; Add(ship, m, "hatch", new Vector3(h.x - 0.04f, 2.02f, h.z), Vector3.left, Vector3.up, 0.09f, ink);
        }

        /// <summary>The mining ship has little free plating: name and number under the cab windows, warnings on the pods.</summary>
        static void Delver(PlayerShip s, Material m)
        {
            Color ink = new Color(0.05f, 0.055f, 0.06f, 0.9f); var ship = s.transform;
            foreach (int k in new[] { 1, -1 }) { Vector3 n = Vector3.right * k; float X = 2.365f * k; Name(ship, s.def.displayName.ToUpperInvariant(), new Vector3(X, 0.72f, 6.95f), n, 0.36f, ink); Name(ship, s.def.registry, new Vector3(X, 0.38f, 6.95f), n, 0.17f, ink); Add(ship, m, "warn", new Vector3(3.55f * k, 1.17f, 6.1f), Vector3.up, Vector3.forward, 0.24f, ink); }
            Vector3 h = s.def.hatchPosition; Add(ship, m, "hatch", new Vector3(h.x - 0.04f, 2.02f, h.z), Vector3.left, Vector3.up, 0.09f, ink);
        }

        /// <summary>Painted words on a surface. Normal: the way the text faces.</summary>
        public static void Name(Transform parent, string text, Vector3 pos, Vector3 normal, float height, Color c)
        {
            var w = UI.Ui.World("Painted " + text, parent, pos, Quaternion.LookRotation(-normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.back : Vector3.up), new Vector2(height * 12, height * 1.5f), 90 / height); UI.Ui.Fill(UI.Ui.Label(w.transform, text, 100, c, TextAnchor.MiddleCenter, UI.Ui.Face.Bold));
        }

        public static void ForStation(Station s, Material m)
        {
            var st = s.transform; Color ink = new Color(0.05f, 0.055f, 0.06f, 0.92f), white = new Color(0.68f, 0.66f, 0.6f, 0.9f); Vector3 pad = Models.StationModels.PadCenter;
            if (s.site.layout == "kessler") { Add(st, m, "kessler", pad + new Vector3(0, 6.25f, -11.58f), Vector3.forward, Vector3.up, 1.25f, ink); Add(st, m, "sector", pad + new Vector3(-7.4f, 4.2f, -11.58f), Vector3.forward, Vector3.up, 0.4f, ink); }
            else Name(st, s.site.shortName, pad + new Vector3(0, 6.25f, -11.58f), Vector3.forward, 1.25f, ink);
            Add(st, m, "authority", pad + new Vector3(-7.4f, 2.6f, -11.58f), Vector3.forward, Vector3.up, 0.5f, ink); Add(st, m, "pad", pad + new Vector3(0, 0.02f, 9.4f), Vector3.up, Vector3.back, 1.8f, white); Add(st, m, "pad", pad + new Vector3(7.2f, 3.2f, -11.58f), Vector3.forward, Vector3.up, 1.3f, ink);
            Add(st, m, "chevrons", pad + new Vector3(0, 0.02f, -6.5f), Vector3.up, Vector3.right, 2.0f, white);
        }
    }
}
