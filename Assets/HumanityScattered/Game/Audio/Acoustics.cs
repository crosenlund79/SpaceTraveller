using System.Collections.Generic;
using UnityEngine;

namespace HumanityScattered.Audio
{
    /// <summary>Where the listener or a sound is. Everything is one chain: ship rooms, hatch, tunnel, door, hall.</summary>
    public enum Place { Ship, Tunnel, Hall, Outside }

    /// <summary>The rules of hearing: distance, closed doors, engine state. Pure functions, so tests can check them.</summary>
    public static class Acoustics
    {
        public const float Open = 22000;

        /// <summary>Loudness over distance: full up to near, then the natural 1/d, brought smoothly to exactly zero at far.</summary>
        public static float Falloff(float d, float near, float far)
        {
            if (d <= near) return 1; if (d >= far) return 0; float k = (d - near) / (far - near); return near / d * (1 - k * k) * (1 - k * k);
        }

        public static AnimationCurve FalloffCurve(float near, float far)
        {
            var c = new AnimationCurve(); const int n = 24; for (int i = 0; i <= n; i++) { float x = Mathf.Pow(i / (float)n, 2); c.AddKey(new Keyframe(x, Falloff(x * far, near, far))); }
            for (int i = 0; i <= n; i++) c.SmoothTangents(i, 0); return c;
        }

        /// <summary>How many closed doors lie between two points of the ship. A half open door counts half.</summary>
        public static float Doors(float from, float to, IReadOnlyList<(float z, float open)> doors)
        {
            float lo = Mathf.Min(from, to), hi = Mathf.Max(from, to), n = 0; for (int i = 0; i < doors.Count; i++) if (doors[i].z > lo && doors[i].z < hi) n += 1 - Mathf.Clamp01(doors[i].open); return n;
        }

        /// <summary>Closed doors on the way between two places. The positions count only aboard the ship.</summary>
        public static float Closed(Place a, float az, Place b, float bz, IReadOnlyList<(float z, float open)> doors, float hatchZ, float hatchOpen, float hallDoorOpen)
        {
            if (a > b) { (a, b) = (b, a); (az, bz) = (bz, az); } if (b == Place.Outside) return a == Place.Outside ? 0 : 4; if (a == b) return a == Place.Ship ? Doors(az, bz, doors) : 0;
            float n = 0; if (a == Place.Ship) n += Doors(az, hatchZ, doors) + 1 - Mathf.Clamp01(hatchOpen); if (b == Place.Hall) n += 1 - Mathf.Clamp01(hallDoorOpen); return n;
        }

        /// <summary>A closed door costs loudness and, above all, treble.</summary>
        public static float Through(float closed) => Mathf.Pow(0.4f, Mathf.Max(0, closed));
        public static float Cutoff(float closed) => closed <= 0.01f ? Open : Mathf.Max(260, Open * Mathf.Pow(0.055f, Mathf.Min(closed, 1)) * Mathf.Pow(0.5f, Mathf.Max(0, closed - 1)));

        /// <summary>A volume slider in decibels. The curve makes the middle of the slider sound like half.</summary>
        public static float Decibels(float slider) => slider <= 0.001f ? -80 : Mathf.Max(-80, 20 * Mathf.Log10(slider) * 1.6f);
    }

    /// <summary>
    /// The engine as an ear follows it. Demand comes from throttle and real acceleration; the machine needs time to follow,
    /// and how much time is most of the difference between a small and a heavy ship.
    /// </summary>
    public struct EngineTone
    {
        public float power, burn;

        /// <summary>0..1. Holding speed takes about half of it, pushing the ship faster the rest.</summary>
        public static float Demand(float throttle, float push) => Mathf.Clamp01(0.55f * Mathf.Abs(throttle) + 0.45f * Mathf.Clamp01(push) * Mathf.Clamp01(Mathf.Abs(throttle) * 4));

        public void Tick(float demand, bool boosting, float up, float down, float dt)
        {
            if (boosting) demand = 1; power = Mathf.MoveTowards(power, demand, (demand > power ? up : down) * dt); burn = Mathf.MoveTowards(burn, boosting ? 1 : 0, (boosting ? 5 : 2.2f) * dt);
        }

        // Layers cross-fade at equal power, so the sum has no hole and no bump.
        public float Idle => Mathf.Cos(Mathf.Clamp01(power * 1.25f) * Mathf.PI / 2) * 0.85f + 0.15f;
        public float Thrust => Mathf.Sin(Mathf.Clamp01(power * 1.25f) * Mathf.PI / 2);
        public float Strain { get { float k = Mathf.InverseLerp(0.5f, 1, power); return k * k; } }
        public float Pitch(Vector2 range) => Mathf.Lerp(range.x, range.y, power) + 0.06f * burn;
    }
}
