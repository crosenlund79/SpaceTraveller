using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Combat
{
    /// <summary>What a ship is doing right now, as far as it can be noticed from outside.</summary>
    public struct Conduct
    {
        /// <summary>Drive output 0..1, how warm the machinery is 0..1, and the state of everything that shows.</summary>
        public float throttle, heat; public bool boost, cruise, quiet, scanning, firing, lights; public float shield;
    }

    /// <summary>
    /// How visible a ship is, in five parts that add up. Every part comes from modules that are really fitted and from what
    /// they are doing; dampers take a share of the parts they are made for. Nothing gets a ship to zero.
    /// </summary>
    public struct Signature
    {
        public float engine, heat, power, sensors, equipment; public float Total => engine + heat + power + sensors + equipment;
        /// <summary>Signature at which a sensor reaches exactly as far as its data sheet says.</summary>
        public const float Nominal = 60; public const float ActiveScan = 45, GunFire = 38, CruiseGlow = 160, Lamps = 7, Floor = 1.2f; const float HeatShare = 0.16f, PowerShare = 0.075f, QuietPower = 0.3f;

        /// <summary>The cold lantern: drive output below which it works, what it leaves of a signature then, and what it makes of it under way.</summary>
        public const float LanternStill = 0.1f, LanternCold = 0.1f, LanternWarm = 1.35f;

        public static Signature Of(ShipDefinition d, IEnumerable<InstalledModule> modules, in Conduct c)
        {
            var s = default(Signature); float drives = 0, boosters = 0, heat = 0, demand = 0, other = 0, engineLeft = 1, heatLeft = 1, fieldLeft = 1;
            foreach (var m in modules)
            {
                if (m == null) continue; float sig = m.def.signature; heat += math.max(0, m.Heat); if (m.online) demand -= math.min(0, m.Power);
                if (m.def.role == ModuleRole.MainEngine) drives += sig; else if (m.def.role == ModuleRole.Booster) boosters += sig; else if (m.def.role == ModuleRole.Shield) other += sig * (0.3f + 0.7f * c.shield); else other += sig; if (m.online && m.def.role == ModuleRole.Damper) { engineLeft *= 1 - m.def.dampEngine; heatLeft *= 1 - m.def.dampHeat; fieldLeft *= 1 - m.def.dampField; }
            }
            foreach (var m in modules) if (m != null && m.online && m.def.quirk == Quirk.Lantern) { float k = !c.boost && !c.cruise && math.abs(c.throttle) < LanternStill ? LanternCold : LanternWarm; engineLeft *= k; heatLeft *= k; fieldLeft *= k; }
            float hull = d.stealth <= 0 ? 1 : d.stealth; s.engine = (drives * (0.1f + 0.9f * math.saturate(c.throttle)) + (c.boost ? boosters * 3.5f + drives : 0)) * hull * engineLeft + (c.cruise ? CruiseGlow : 0);
            s.heat = heat * HeatShare * math.saturate(c.heat) * hull * heatLeft; s.power = demand * PowerShare * (c.quiet ? QuietPower : 1) * hull * fieldLeft; s.sensors = c.scanning ? ActiveScan : 0; s.equipment = (Size(d) + other) * hull * fieldLeft + (c.firing ? GunFire : 0) + (c.lights ? Lamps : 0); if (s.Total < Floor) s.equipment += Floor - s.Total; return s;
        }
        /// <summary>What the bare metal of a hull throws back.</summary>
        public static float Size(ShipDefinition d) => 0.8f * math.pow(d.hullMass / 1000, 0.67f);
        /// <summary>How far away a ship with this signature is noticed, as a share of a sensor's rated reach. Hiding pays: half as loud is seen half as far. Being louder than usual costs less and less.</summary>
        public static float Reach(float total) { float s = math.max(0, total) / Nominal; return s < 1 ? s : math.sqrt(s); }
        /// <summary>Warm machinery cools slowly. load: what it is doing now, 0..1.</summary>
        public static float Warm(float heat, float load, float dt) => math.lerp(heat, load, 1 - math.exp(-dt / (load > heat ? 9 : 16)));
        /// <summary>What the machinery is asked for: an idling reactor is never quite cold.</summary>
        public static float Load(in Conduct c) => math.saturate((c.quiet ? 0.08f : 0.22f) + 0.55f * c.throttle + (c.boost ? 0.45f : 0) + (c.firing ? 0.25f : 0));
        public string Loudest { get { var parts = new (string n, float v)[] { ("DRIVE", engine), ("HEAT", heat), ("POWER", power), ("SCANNER", sensors), ("HULL", equipment) }; return parts.OrderByDescending(p => p.v).First().n; } }
    }

    /// <summary>One sensor and what it covers. Made from a module on a mount, never from a table of ship types.</summary>
    public struct Eye { public string mount; public Vector3 at; public Quaternion facing; public float reach, arc; public bool working; }

    /// <summary>
    /// The space a ship can watch: the sum of its sensors, minus what its own hull hides. Large ships have blind sides,
    /// small ones look ahead. All in the ship's own space, so it can be worked out without a scene.
    /// </summary>
    public static class Coverage
    {
        /// <summary>Share of the reach that is left behind a ship's own hull, and outside the sector of a sensor.</summary>
        public const float Shadow = 0.12f, OffAxis = 0.3f; /// <summary>Degrees around the way a sensor looks in which nothing of the own ship is in its way: that is what it was mounted for.</summary>
        public const float Free = 20; /// <summary>A crew that searches turns its sensors up.</summary>
        public const float Searching = 1.25f; /// <summary>Metres inside which a large ship is dazzled by the echo of its own hull.</summary>
        public const float Clutter = 250;

        public static List<Eye> Of(ShipDefinition d, List<InstalledModule> loadout, ShipSystems systems = null)
        {
            var list = new List<Eye>(); if (loadout == null) return list; for (int i = 0; i < d.mounts.Length && i < loadout.Count; i++)
            {
                var m = loadout[i]; if (m == null || m.def.role != ModuleRole.Sensor || m.def.watch <= 0) continue; var sub = systems?.Of(m); bool on = sub == null ? m.online : sub.Working; float left = sub == null ? m.condition : sub.Condition; var p = d.mounts[i];
                list.Add(new Eye { mount = p.id, at = sub?.Centre ?? p.position, facing = Quaternion.Euler(p.euler), reach = m.def.watch * (0.4f + 0.6f * left), arc = m.def.watchArc, working = on });
            }
            return list;
        }

        /// <summary>Metres at which one sensor would notice a signature in the direction of a point.</summary>
        public static float Range(ShipDefinition d, in Eye e, Vector3 at, float signature)
        {
            if (!e.working) return 0; float r = e.reach * Signature.Reach(signature), off = Vector3.Angle(e.facing * Vector3.forward, at - e.at); if (e.arc > 0 && off > e.arc) r *= OffAxis; if (off > Free && FireArc.Masked(d.collision, e.at, at)) r *= Shadow; return r;
        }
        /// <summary>How well a point is seen: above 1 it is inside the coverage, 2 means half way in.</summary>
        public static float Exposure(ShipDefinition d, List<Eye> eyes, Vector3 at, float signature, float boost = 1) { float best = 0; foreach (var e in eyes) { float far = Vector3.Distance(at, e.at); best = math.max(best, Range(d, e, at, signature) * boost / math.max(Clutter, far) * (d.Capital ? math.min(1, far / Clutter) : 1)); } return best; }
        /// <summary>Metres from the middle of the ship at which a signature would be noticed when coming from this direction.</summary>
        public static float RangeFrom(ShipDefinition d, List<Eye> eyes, Vector3 from, float signature)
        {
            Vector3 dir = from.normalized; float lo = 0, hi = 0; foreach (var e in eyes) hi = math.max(hi, e.reach * Signature.Reach(signature) + e.at.magnitude); if (hi <= 0) return 0; if (Exposure(d, eyes, dir * hi, signature) >= 1) return hi; for (int i = 48; i > 0; i--) if (Exposure(d, eyes, dir * (hi * i / 48), signature) >= 1) { lo = hi * i / 48; break; } return lo;
        }
        /// <summary>The six sides of a ship a pilot could come from.</summary>
        public static readonly (string name, Vector3 dir)[] Sides = { ("AHEAD", Vector3.forward), ("ASTERN", Vector3.back), ("PORT", Vector3.left), ("STARBOARD", Vector3.right), ("ABOVE", Vector3.up), ("BELOW", Vector3.down) };
    }

    public enum Alertness { Undetected, Suspicious, Investigating, Detected }

    /// <summary>
    /// What one crew believes about the player. Certainty grows while something shows and fades when it does not; the state
    /// follows with a little inertia, so it does not flicker at the edge.
    /// </summary>
    public sealed class Watcher
    {
        public const float Suspect = 0.25f, Search = 0.6f, Fade = 0.055f, Forget = 0.035f; /* per second, once they were sure */
        /// <summary>0..1: how sure they are.</summary>
        public float level; public Alertness state { get; private set; } public double3 lastSeen; public float exposure; public bool Sees => exposure >= 1;
        /// <summary>Seconds in the present state.</summary>
        public float since { get; private set; }

        public static float Rate(float exposure) => exposure < 1 ? 0 : math.min(0.9f, 0.05f + 0.13f * (exposure - 1));

        /// <summary>One step. Returns true when the state changed.</summary>
        public bool Tick(float seen, double3 where, float dt)
        {
            exposure = seen; since += dt; if (seen >= 1) { level = math.min(1, level + Rate(seen) * dt); if (level > Suspect * 0.5f) lastSeen = where; } else level = math.max(0, level - (state == Alertness.Detected ? Forget : Fade) * dt); return Settle();
        }
        /// <summary>Somebody opened fire, or said where to look.</summary>
        public bool Alarm(double3 where) { level = 1; lastSeen = where; return Settle(); }
        public void Reset() { level = 0; exposure = 0; Enter(Alertness.Undetected); }

        bool Settle()
        {
            var want = state; if (level >= 0.999f) want = Alertness.Detected; else if (state == Alertness.Detected) { if (level < Search) want = Alertness.Investigating; }
            else if (level >= Search) want = Alertness.Investigating; else if (state == Alertness.Investigating) { if (level < Suspect) want = Alertness.Suspicious; } else if (level >= Suspect) want = Alertness.Suspicious; else if (state == Alertness.Suspicious && level < Suspect * 0.3f) want = Alertness.Undetected;
            if (want == state) return false; Enter(want); return true;
        }
        void Enter(Alertness s) { if (state != s) since = 0; state = s; }
    }
}
