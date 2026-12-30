using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Fx;
using HumanityScattered.Models;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace HumanityScattered.Space
{
    /// <summary>
    /// Everything a planet adds to a surface settlement: ground, sky, haze, daylight, weather and smoke. All of it follows
    /// from the environment profile, the star's true direction and the camera's height, so inside, outside and on approach
    /// show the same place at the same time.
    /// </summary>
    public sealed class SurfaceView : MonoBehaviour
    {
        struct Smoke { public Vector3 at; public float height, from, to, speed; public Color color; public Transform[] quads; public Material[] mats; }

        public EnvironmentProfile profile { get; private set; } public SurfacePatch patch { get; private set; } public float SunUp { get; private set; } public float Daylight { get; private set; } = 1; public float Height { get; private set; }
        /// <summary>False when the camera is so far away that ground, sky and weather are switched off.</summary>
        public bool Near => gameObject.activeSelf;
        Station station; SolarSystemView view; GameAssets assets; Transform dome; ParticleSystem air; Material airMat; readonly List<Smoke> smoke = new List<Smoke>(); float emit;

        public void Init(Station s, SolarSystemView v, GameAssets a)
        {
            station = s; view = v; assets = a; patch = new GameObject("Ground").AddComponent<SurfacePatch>(); patch.transform.SetParent(transform, false);
            dome = ShipEffects.Render("Sky", transform, SolarSystemView.SphereMesh(20), new Material(a.skyDome)); dome.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f); Apply(s.site.environment);
        }

        public void Apply(EnvironmentProfile e)
        {
            profile = e; patch.Build(e, station.site, assets); foreach (var s in smoke) foreach (var q in s.quads) Destroy(q.gameObject); smoke.Clear(); if (air) Destroy(air.gameObject);
            if (e.terrain.volcanoes) foreach (var c in SurfaceShape.Cones) Add(patch.shape.Point(c.xy, c.z), 2600, c.w * 0.30f, c.w * 1.5f, 0.011f, new Color(0.20f, 0.12f, 0.09f, 0.55f), 11);
            if (station.site.layout == "anvil") for (int i = 0; i < 3; i++) Add(new Vector3(-34, StationModels.GroundY + 20, 30 - i * 28), 75, 9, 34, 0.09f, new Color(0.42f, 0.36f, 0.33f, 0.24f), 6);
            if (station.site.layout == "icewatch") Add(new Vector3(-24, StationModels.GroundY + 16, 30), 60, 4, 24, 0.08f, new Color(0.62f, 0.66f, 0.72f, 0.20f), 6); // the only warm thing for a long way
            if (e.weather != WeatherKind.None) Weather();
        }

        void Add(Vector3 at, float height, float from, float to, float speed, Color c, int n)
        {
            var s = new Smoke { at = at, height = height, from = from, to = to, speed = speed, color = c, quads = new Transform[n], mats = new Material[n] };
            for (int i = 0; i < n; i++) { var m = new Material(assets.fx); m.SetTexture("_Tex", assets.puff); m.SetFloat("_Dst", 10); m.renderQueue = 2960; s.mats[i] = m; s.quads[i] = ShipEffects.Render("Smoke", transform, SolarSystemView.QuadMesh(), m); }
            smoke.Add(s);
        }

        // ---- weather: a cloud of particles that lives around the camera ----
        void Weather()
        {
            var go = new GameObject("Weather"); go.transform.SetParent(transform, false); air = go.AddComponent<ParticleSystem>(); air.Stop(); var main = air.main; main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 700; main.startSpeed = 0; var em = air.emission; em.enabled = false; var sh = air.shape; sh.enabled = false;
            var col = air.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) }); col.color = g;
            bool glow = profile.weather == WeatherKind.Embers; var noiseM = air.noise; noiseM.enabled = profile.weather != WeatherKind.Rain; noiseM.strength = 1.1f; noiseM.frequency = 0.25f; noiseM.quality = ParticleSystemNoiseQuality.Low;
            airMat = new Material(assets.fx); airMat.SetTexture("_Tex", glow || profile.weather != WeatherKind.Dust ? assets.glow : assets.puff); if (!glow) airMat.SetFloat("_Dst", 10); var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = airMat; r.shadowCastingMode = ShadowCastingMode.Off; if (profile.weather == WeatherKind.Rain) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1; }
        }

        readonly ParticleSystem.Particle[] grains = new ParticleSystem.Particle[700];
        void TickWeather(Vector3 cam, PlayerShip ship, float dt)
        {
            if (!air) return; float strength = Mathf.Clamp01(1 - Height / 900) * profile.weatherAmount; Vector3 up = station.Up, wind = station.transform.forward * -3.2f + station.transform.right * -1.4f; var k = profile.weather; var e = new ParticleSystem.EmitParams(); float light = 0.10f + 0.9f * Daylight;
            float rate = strength * (k == WeatherKind.Embers ? 70 : k == WeatherKind.Snow ? 130 : k == WeatherKind.Rain ? 260 : 14); emit = Mathf.Min(emit + rate * dt, 40);
            while (emit > 1)
            {
                emit--; Vector3 at = cam + UnityEngine.Random.insideUnitSphere * (k == WeatherKind.Dust ? 60 : 26); e.position = at; e.startLifetime = k == WeatherKind.Rain ? 0.9f : UnityEngine.Random.Range(3f, 6.5f);
                switch (k)
                {
                    case WeatherKind.Embers: e.velocity = wind * 0.8f + up * UnityEngine.Random.Range(0.2f, 1.8f); e.startSize = UnityEngine.Random.Range(0.025f, 0.075f); e.startColor = new Color(1, UnityEngine.Random.Range(0.28f, 0.5f), 0.08f, 0.9f); break;
                    case WeatherKind.Snow: e.velocity = wind * 1.3f - up * UnityEngine.Random.Range(0.7f, 1.6f); e.startSize = UnityEngine.Random.Range(0.03f, 0.08f); e.startColor = new Color(0.62f * light, 0.68f * light, 0.74f * light, 0.75f); break;
                    case WeatherKind.Rain: e.velocity = wind * 0.5f - up * 13; e.startSize = 0.018f; e.startColor = new Color(0.5f * light, 0.55f * light, 0.6f * light, 0.35f); break;
                    default: e.velocity = wind * 2.2f; e.startSize = UnityEngine.Random.Range(6f, 16f); e.startColor = new Color(0.30f * light, 0.25f * light, 0.2f * light, 0.10f); break;
                }
                air.Emit(e, 1);
            }
            // Nothing blows through walls.
            int n = air.GetParticles(grains); if (n == 0) return; bool any = false; var hull = ship.hull.bounds; hull.Expand(0.4f); var hall = station.hall; var room = new Bounds(new Vector3(0, 2, hall.Length * 0.5f), new Vector3(12, 7, hall.Length + 2)); var toShip = ship.transform.worldToLocalMatrix; var toHall = hall.transform.worldToLocalMatrix; bool tunnel = station.gangwayExtend > 0.2f;
            for (int i = 0; i < n; i++) { Vector3 p = grains[i].position, h = toHall.MultiplyPoint3x4(p); if (hull.Contains(toShip.MultiplyPoint3x4(p)) || room.Contains(h) || tunnel && Mathf.Abs(h.x) < 1 && h.y > -0.4f && h.y < 2.5f && h.z > -7 && h.z < 1) { grains[i].remainingLifetime = -1; any = true; } }
            if (any) air.SetParticles(grains, n);
        }

        /// <summary>Runs before the celestial view, which picks up the light this sets.</summary>
        public void Tick(Camera cam, PlayerShip ship, float dt)
        {
            Vector3 c = cam.transform.position, up = station.Up; float distance = Vector3.Distance(c, station.transform.position); bool on = station.gameObject.activeSelf && distance < 46000; if (gameObject.activeSelf != on) gameObject.SetActive(on);
            if (!on) { Clear(view); return; }
            transform.SetPositionAndRotation(station.transform.position, station.transform.rotation); Height = Mathf.Max(0, patch.shape.Clearance(station.transform.InverseTransformPoint(c)));
            double3 centre = -station.position; Vector3 sun = (Vector3)(float3)math.normalize(centre); SunUp = Vector3.Dot(sun, up); Daylight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.16f, 0.20f, SunUp));
            var s = profile.sky; float thin = Mathf.Exp(-Height / 7500) * Mathf.Clamp01((44000 - distance) / 12000), density = s.density * thin;
            Shader.SetGlobalVector("_HsSkyUp", new Vector4(up.x, up.y, up.z, density * Mathf.Lerp(0.22f, 1, Daylight))); Color h = s.horizon.linear, z = s.zenith.linear, w = s.sunset.linear; Shader.SetGlobalVector("_HsSkyHorizon", new Vector4(h.r, h.g, h.b, Mathf.Lerp(0.012f, 1, Daylight))); Shader.SetGlobalVector("_HsSkyZenith", new Vector4(z.r, z.g, z.b, s.haze / 1000 * thin)); Shader.SetGlobalVector("_HsSkySunset", w); Shader.SetGlobalVector("_HsStarDir", sun);
            // Long way through the air: the star turns red and weak. In vacuum it stays as it is until it is gone.
            view.groundBody = station.site.body; view.nearGround = Mathf.Max(24000, distance + 9000); view.shellFade = 1 - thin; view.starFade = Mathf.Clamp01(1 - 1.7f * density * Daylight);
            float path = Mathf.Clamp01(density * Mathf.Exp(-Mathf.Max(SunUp, 0) * 4.5f) * 1.3f); Color red = s.sunset / Mathf.Max(0.01f, s.sunset.maxColorComponent); view.sunFilter = Color.Lerp(Color.white, red * 0.62f, path); view.airLight = (h * 0.6f + z * 0.4f) * density * Daylight * 0.55f;
            patch.material.SetVector("_P", new Vector4(profile.terrain.lava, profile.terrain.frost, profile.terrain.smoothness, Mathf.Clamp01((42000 - distance) / 9000))); dome.gameObject.SetActive(density > 0.002f);
            float day = 0.10f + 0.9f * Daylight;
            foreach (var q in smoke) for (int i = 0; i < q.quads.Length; i++) { float t = Mathf.Repeat(Time.time * q.speed + i / (float)q.quads.Length, 1); var tr = q.quads[i]; tr.localPosition = q.at + new Vector3(-0.35f * t * t, t, -0.75f * t * t) * q.height; ShipEffects.Face(tr, cam); tr.localScale = Vector3.one * Mathf.Lerp(q.from, q.to, Mathf.Sqrt(t)); var col = q.color * day; col.a = q.color.a * Mathf.Clamp01(t * 6) * (1 - t) * thin; q.mats[i].SetColor("_Color", col); }
            TickWeather(c, ship, dt);
        }

        /// <summary>No air: the state everywhere away from a surface.</summary>
        public static void Clear(SolarSystemView v) { v.sunFilter = Color.white; v.airLight = Color.black; v.nearGround = 0; v.shellFade = 1; v.starFade = 1; Shader.SetGlobalVector("_HsSkyUp", new Vector4(0, 1, 0, 0)); Shader.SetGlobalVector("_HsSkyZenith", Vector4.zero); }
        public void OnShift() { if (air) air.Clear(); }
    }
}
