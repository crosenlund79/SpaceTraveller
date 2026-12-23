using System.Collections.Generic;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using UnityEngine;

namespace HumanityScattered.Audio
{
    /// <summary>
    /// All sound. Loops are layered and driven by ship state; interior ambience blends by position on board. Volumes go
    /// through three gains (master, music, effects) that the settings screen changes.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public float effects = 1, music = 0.7f;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>(); readonly Dictionary<string, float> target = new Dictionary<string, float>();
        readonly List<AudioSource> shots = new List<AudioSource>(); int next; AudioLowPassFilter low; int lastStep; float beam;
        public int Playing { get; private set; } public bool Has(string n) => clips.ContainsKey(n); public int Missing { get; private set; }

        public void Init(GameAssets a, GameObject listener)
        {
            foreach (var c in a.clips) if (c) clips[c.name] = c;
            foreach (var n in new[] { "amb_cabin", "amb_cockpit", "amb_cargo", "amb_reactor", "amb_station", "amb_hall", "amb_hot", "amb_wind", "fold_loop", "eng_low", "eng_high", "boost_loop", "rcs_loop", "cruise_loop", "servo_loop", "beam_loop", "music_drift" })
            {
                if (!clips.TryGetValue(n, out var c)) { Missing++; continue; }
                var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; s.playOnAwake = false; s.spatialBlend = 0; s.time = Random.value * c.length * 0.9f; if (n == "music_drift") s.time = 0; s.Play(); loops[n] = s; target[n] = 0;
            }
            for (int i = 0; i < 14; i++) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; shots.Add(s); }
            if (!listener.GetComponent<AudioListener>()) listener.AddComponent<AudioListener>(); low = listener.AddComponent<AudioLowPassFilter>(); low.cutoffFrequency = 22000;
        }

        public void Play(string name, float volume = 1, float pitch = 1, float pan = 0, float jitter = 0.04f)
        {
            if (!clips.TryGetValue(name, out var c)) { Missing++; return; }
            var s = shots[next++ % shots.Count]; s.Stop(); s.clip = c; s.volume = volume * effects; s.pitch = pitch * (1 + Random.Range(-jitter, jitter)); s.panStereo = pan; s.Play();
        }

        public void Step() { int i; do i = Random.Range(1, 5); while (i == lastStep); lastStep = i; Play("step_" + i, 0.34f, 1, 0, 0.08f); }
        public void Beam(bool on) => beam = on ? 1 : 0;

        static float Near(float z, float a, float b, float soft) => Mathf.Clamp01(1 - Mathf.Max(a - z, z - b, 0) / soft);

        static float Near(float z, Vector2 zone, float soft) => Near(z, zone.x, zone.y, soft);

        public void Tick(Game g, float dt)
        {
            var ship = g.ship; var rig = g.rig; var walker = g.walker; bool paused = g.Paused; var d = ship.def; var st = g.station; float stationDistance = st ? Vector3.Distance(rig.transform.position, st.transform.position) : 1e6f;
            bool inside = rig.mode == ViewMode.Walking || rig.mode == ViewMode.Cockpit; float z = rig.mode == ViewMode.Walking ? walker.position.z : d.seatPosition.z;
            // Ashore the ship falls silent behind the hatch and the hall takes over.
            float hall = g.Ashore ? Mathf.Clamp01(walker.InHall.z / 5) : 0, aboard = inside ? g.Ashore ? 0.25f * (1 - hall) : walker.OutsideShip && rig.mode == ViewMode.Walking ? 0.5f : 1 : 0;
            bool cruise = ship.cruise == CruiseState.Active; float speed = Mathf.Clamp01(ship.Speed / ship.tuning.maxSpeed), thr = ship.controlsLocked ? 0.12f : Mathf.Clamp01(Mathf.Abs(ship.throttle) * 0.8f + speed * 0.2f);
            float eng = ship.performance.mainEngine ? 1 : 0, close = (inside ? Mathf.Lerp(0.55f, 1.0f, Mathf.InverseLerp(4, -6, z)) : 0.9f) * (1 - 0.85f * hall); if (g.Docked) eng *= 0.4f;
            target["amb_cabin"] = aboard * 0.34f * Near(z, d.cabinZone, 2.0f); target["amb_cockpit"] = aboard * 0.26f * Near(z, d.cockpitZone, 1.6f); target["amb_cargo"] = aboard * 0.36f * Near(z, d.cargoZone, 1.6f); target["amb_reactor"] = aboard * 0.36f * Near(z, d.reactorZone, 2.4f);
            target["amb_hall"] = 0.42f * hall; float air = g.world.surface ? Mathf.Clamp01(1 - g.world.surface.Height / 1500) : 0; string outside = air > 0 ? g.world.surface.profile.ambience : ""; float through = inside ? g.Ashore ? 0.10f + 0.10f * hall : 0.13f : 0.45f;
            foreach (var n in new[] { "amb_hot", "amb_wind" }) target[n] = outside == n ? air * through : 0; target["fold_loop"] = g.fold.Closed * 0.5f;
            target["amb_station"] = Mathf.Clamp01(1 - stationDistance / 450) * (inside ? 0.12f : 0.30f) * (1 - 0.6f * hall);
            target["eng_low"] = eng * (0.10f + 0.42f * thr) * close; target["eng_high"] = eng * 0.16f * thr * thr * close; target["boost_loop"] = ship.boosting ? 0.50f * close : 0;
            float rcs = Mathf.Clamp01(Mathf.Abs(ship.input.strafeX) + Mathf.Abs(ship.input.strafeY) + Mathf.Abs(ship.input.roll) * 0.6f + (new Vector2(ship.input.pitch, ship.input.yaw).magnitude - 0.25f) * 0.7f); if (ship.controlsLocked) rcs = ship.Speed > 0.4f ? 0.35f : 0;
            target["rcs_loop"] = cruise ? 0 : rcs * 0.10f * (inside ? 1 : 1.5f); target["cruise_loop"] = cruise ? 0.46f : 0; target["servo_loop"] = ship.turret != null ? ship.turret.Motion * 0.11f : 0; target["beam_loop"] = beam * 0.34f; target["music_drift"] = 0.42f;
            if (loops.TryGetValue("eng_low", out var el)) el.pitch = Mathf.Lerp(el.pitch, 0.78f + 0.42f * thr + (ship.boosting ? 0.18f : 0), 1 - Mathf.Exp(-3 * dt));
            if (loops.TryGetValue("eng_high", out var eh)) eh.pitch = Mathf.Lerp(eh.pitch, 0.7f + 0.65f * thr + (ship.boosting ? 0.2f : 0), 1 - Mathf.Exp(-3 * dt));
            if (loops.TryGetValue("cruise_loop", out var cl)) cl.pitch = 0.85f + 0.5f * Mathf.Clamp01(Mathf.Log10(Mathf.Max(ship.cruiseSpeed, 1)) / 4.7f);
            Playing = 0;
            foreach (var kv in loops)
            {
                float v = target[kv.Key] * (kv.Key == "music_drift" ? music : effects) * (paused && kv.Key != "music_drift" ? 0.25f : 1);
                kv.Value.volume = Mathf.MoveTowards(kv.Value.volume, v, dt * (kv.Key == "beam_loop" || kv.Key == "rcs_loop" || kv.Key == "servo_loop" || kv.Key == "fold_loop" ? 3.5f : 0.6f)); if (kv.Value.volume > 0.001f) Playing++;
            }
            low.cutoffFrequency = Mathf.Lerp(low.cutoffFrequency, inside ? 13000 : 4200, 1 - Mathf.Exp(-5 * dt)); // exterior sound is stylised: heard through the hull
        }
    }
}
