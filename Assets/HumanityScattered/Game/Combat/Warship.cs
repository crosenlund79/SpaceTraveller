using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Combat
{
    public enum SystemKind { Turret, Engine, Vent, Sensor, Shield }
    public enum Objective { Destroy, Propulsion, Weapons, Sensors }

    /// <summary>One piece of hardware on a large ship that can be found, aimed at and knocked out by itself.</summary>
    public sealed class HullSystem
    {
        public MountPoint mount; public InstalledModule module; /* the one in the scene, while there is one */ public InstalledModule live; public SystemKind kind; public float hp, hpMax;
        /// <summary>What the player's scanner knows: 0 nothing, 1 what kind of thing it is, 2 everything.</summary>
        public int detail;
        public bool Working => hp > 0; public float Condition => math.saturate(hp / hpMax); public ComponentDefinition Weapon => module.Slot("weapon")?.component;
        /// <summary>Where to aim, on the ship: a little off the mount, in the middle of what sticks out.</summary>
        public Vector3 Centre => mount.position + Quaternion.Euler(mount.euler) * new Vector3(0, kind == SystemKind.Engine ? 0 : 0.9f * Scale, kind == SystemKind.Engine ? -2 * Scale : 0); public float Scale => mount.scale <= 0 ? 1 : mount.scale;
    }

    /// <summary>
    /// All working parts of a large ship, and what is left of its abilities. Made from the modules that are really fitted, so
    /// another configuration is another opponent. Knows nothing of scenes; it stays with the vessel, near or far.
    /// </summary>
    public sealed class ShipSystems
    {
        public readonly List<HullSystem> all = new List<HullSystem>(); readonly ShipDefinition def; readonly List<InstalledModule> loadout;
        public ShipSystems(ShipDefinition d, List<InstalledModule> modules)
        {
            def = d; loadout = modules; for (int i = 0; i < d.mounts.Length && i < modules.Count; i++) { var m = modules[i]; if (m == null || !Kind(m.def.role, out var k)) continue; float hp = Structure(m.def); all.Add(new HullSystem { mount = d.mounts[i], module = m, kind = k, hp = hp, hpMax = hp }); }
        }
        static bool Kind(ModuleRole r, out SystemKind k) { k = r switch { ModuleRole.Turret => SystemKind.Turret, ModuleRole.MainEngine => SystemKind.Engine, ModuleRole.Vent => SystemKind.Vent, ModuleRole.Sensor => SystemKind.Sensor, _ => SystemKind.Shield }; return r == ModuleRole.Turret || r == ModuleRole.MainEngine || r == ModuleRole.Vent || r == ModuleRole.Sensor || r == ModuleRole.Shield; }
        /// <summary>How much a module takes before it fails.</summary>
        public static float Structure(ModuleDefinition m) => m.structure > 0 ? m.structure : m.size switch { MountSize.Small => 90, MountSize.Medium => 160, _ => 320 };

        public HullSystem Of(InstalledModule m) => m == null ? null : all.Find(s => s.live == m || s.module == m);
        public int Count(SystemKind k) => all.Count(s => s.kind == k && s.Working); public int Fitted(SystemKind k) => all.Count(s => s.kind == k);
        float Share(SystemKind k, float none) { float sum = 0; int n = 0; foreach (var s in all) if (s.kind == k) { n++; if (s.Working) sum += 0.35f + 0.65f * s.Condition; } return n == 0 ? none : sum / n; }

        // ---- what is left ----
        /// <summary>Open vents carry the reactor's heat away. Without them everything runs at reduced power.</summary>
        public float Power => 0.5f + 0.5f * Share(SystemKind.Vent, 1); public float Thrust => Share(SystemKind.Engine, 1) * Power;
        /// <summary>Turning: mostly the engines, a rest from the manoeuvring jets.</summary>
        public float Turn => 0.08f + 0.92f * Thrust; public float Sensors => Share(SystemKind.Sensor, 0.5f);
        /// <summary>How fast and how well the guns are laid, how far they can see.</summary>
        public float Tracking => 0.4f + 0.6f * Sensors; public float Reach => 0.45f + 0.55f * Sensors; public float Error => math.lerp(5, 1, Sensors);
        /// <summary>No guns and no drive: the crew gives up.</summary>
        public bool Crippled => Count(SystemKind.Turret) == 0 && Count(SystemKind.Engine) == 0;

        public bool Reached(Objective o) => o == Objective.Propulsion ? Fitted(SystemKind.Engine) > 0 && Count(SystemKind.Engine) == 0 : o == Objective.Weapons ? Fitted(SystemKind.Turret) > 0 && Count(SystemKind.Turret) == 0 : o == Objective.Sensors && Fitted(SystemKind.Sensor) > 0 && Count(SystemKind.Sensor) == 0;
        public (int done, int of) Progress(Objective o) { var k = o == Objective.Propulsion ? SystemKind.Engine : o == Objective.Weapons ? SystemKind.Turret : SystemKind.Sensor; int of = Fitted(k); return (of - Count(k), of); }

        /// <summary>Damages one system. True when this was the hit that finished it.</summary>
        public bool Damage(HullSystem s, float amount) { if (s == null || !s.Working || !(amount > 0)) return false; s.hp = math.max(0, s.hp - amount); Write(s); return !s.Working; }
        /// <summary>The modules carry the damage, so everything that already reads modules notices it.</summary>
        public void Write(HullSystem s) { foreach (var m in new[] { s.module, s.live }) if (m != null) { m.condition = s.Condition; m.online = s.Working; } }
        public void Repair() { foreach (var s in all) { s.hp = s.hpMax; Write(s); } }
        public void Fit(Combatant body, bool fresh = false) => body.Fit(def, loadout, Loadout.PowerShare(loadout) * Power, fresh);
    }

    /// <summary>Where a gun can point. All in the ship's own space, so the blind spots of a ship can be worked out without a scene.</summary>
    public static class FireArc
    {
        /// <summary>Is the direction within the joints of the turret and the sector its mount allows?</summary>
        public static bool Inside(in MountPoint m, ModuleDefinition d, Vector3 at)
        {
            Vector3 l = Quaternion.Inverse(Quaternion.Euler(m.euler)) * (at - m.position); float yaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, pitch = Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg; if (m.arc > 0 && Mathf.Abs(yaw) > m.arc) return false;
            foreach (var p in d.parts) if (p.joint == JointKind.Pitch && (pitch < p.minAngle - 1.5f || pitch > p.maxAngle + 1.5f)) return false; else if (p.joint == JointKind.Yaw && p.maxAngle - p.minAngle < 360 && (yaw < p.minAngle || yaw > p.maxAngle)) return false; return true;
        }
        /// <summary>Does the ship itself stand between two points? Boxes that one of the points lies in do not count.</summary>
        public static bool Masked(Bounds[] hull, Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; foreach (var b in hull) { var skin = b; skin.Expand(0.4f); if (skin.Contains(from) || skin.Contains(to)) continue; if (Cuts(b, from, d)) return true; } return false;
        }
        static bool Cuts(in Bounds b, Vector3 p, Vector3 d)
        {
            float t0 = 0, t1 = 1; Vector3 lo = b.min, hi = b.max; for (int i = 0; i < 3; i++) { if (Mathf.Abs(d[i]) < 1e-6f) { if (p[i] < lo[i] || p[i] > hi[i]) return false; continue; } float a = (lo[i] - p[i]) / d[i], c = (hi[i] - p[i]) / d[i]; if (a > c) { var x = a; a = c; c = x; } t0 = Mathf.Max(t0, a); t1 = Mathf.Min(t1, c); if (t0 > t1) return false; } return true;
        }
        public static bool Bears(ShipDefinition ship, HullSystem s, Vector3 at) => Inside(s.mount, s.module.def, at) && !Masked(ship.collision, s.Centre, at);
        /// <summary>How many working guns could fire at a point.</summary>
        public static int Guns(ShipDefinition ship, ShipSystems sys, Vector3 at) => sys.all.Count(s => s.kind == SystemKind.Turret && s.Working && s.Weapon && at.magnitude < s.Weapon.range * sys.Reach && Bears(ship, s, at));
    }

    /// <summary>
    /// The person behind one turret: picks its own target, lays the gun with an error of its own, and fires in the pattern of
    /// the weapon: steadily, in bursts, or in turn with the other guns of its kind.
    /// </summary>
    public sealed class Gunner
    {
        public readonly HullSystem sub; public IFighter target; public float3 error; public int Shots { get; private set; } float3 errorWant; float errorNext, pickNext, pause; int left; Unity.Mathematics.Random random;
        public Gunner(HullSystem s, uint seed) { sub = s; random = new Unity.Mathematics.Random(seed | 1); pickNext = random.NextFloat(0.5f); }

        /// <summary>Chooses among what it can really hit: the nearest, a little loyal to the last one and to what the captain points at.</summary>
        public void Pick(ShipDefinition ship, IEnumerable<(IFighter who, Vector3 at)> foes, IFighter captain, float reach, float dt)
        {
            pickNext -= dt; if (pickNext > 0 && target != null && target.Alive) return; pickNext = 0.4f + random.NextFloat(0.3f); IFighter best = null; float least = float.MaxValue; foreach (var (who, at) in foes) { if (who == null || !who.Alive || at.magnitude > sub.Weapon.range * reach || !FireArc.Bears(ship, sub, at)) continue; float score = at.magnitude * (who == target ? 0.75f : 1) * (who == captain ? 0.8f : 1); if (score < least) { least = score; best = who; } } target = best;
        }
        /// <summary>Aim that wanders, more so for tired crews and blind ships. In shares of the distance.</summary>
        public void Wander(float skill, float worse, float dt) { errorNext -= dt; if (errorNext <= 0) { errorNext = random.NextFloat(0.6f, 1.6f); errorWant = random.NextFloat3Direction() * random.NextFloat(0.2f, 1) * math.lerp(0.030f, 0.009f, skill) * worse; } error = math.lerp(error, errorWant, 1 - math.exp(-2.2f * dt)); }
        /// <summary>May the gun fire now? turn: it is this gun's turn in a chain.</summary>
        public bool Ready(float dt, bool turn) { var w = sub.Weapon; pause = math.max(0, pause - dt); if (w.chain) return turn; if (w.burst <= 0) return true; if (left <= 0 && pause <= 0) left = w.burst; return left > 0; }
        public void Fired() { Shots++; var w = sub.Weapon; if (w.burst > 0 && --left <= 0) pause = w.burstPause * random.NextFloat(0.85f, 1.2f); }
    }

    /// <summary>What the companion says about a ship: put together from the hardware the scanner has found, nothing else.</summary>
    public static class Tactical
    {
        static readonly string[] Numbers = { "No", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten" }; static string Number(int n) => n < Numbers.Length ? Numbers[n] : n.ToString();

        public static string Place(ShipDefinition d, in MountPoint m)
        {
            var b = d.collision[0]; foreach (var c in d.collision) b.Encapsulate(c); float z = (m.position.z - b.center.z) / b.extents.z, x = m.position.x / b.extents.x; Vector3 up = Quaternion.Euler(m.euler) * Vector3.up; if (up.y < -0.7f && math.abs(z) < 0.45f) return "ventral"; if (z > 0.3f) return up.y < -0.7f ? "forward ventral" : "forward"; if (z < -0.3f) return up.y < -0.7f ? "rear ventral" : "rear"; if (math.abs(up.x) > 0.7f || math.abs(x) > 0.55f) return m.position.x > 0 ? "starboard" : "port"; return "dorsal";
        }
        public static string Pattern(ComponentDefinition w) => !w ? "" : w.damage >= 30 ? "heavy" : w.chain ? "alternating" : w.shieldFactor > 1.3f ? "pulse" : w.burst > 0 || w.shotsPerSecond >= 5 ? "rapid-fire" : "light";
        static string Noun(HullSystem s) => s.kind switch { SystemKind.Turret => s.detail >= 2 ? Pattern(s.Weapon) + " turret" : "unidentified turret", SystemKind.Engine => "main engine", SystemKind.Vent => "drive vent", SystemKind.Sensor => "sensor array", _ => "shield generator" };
        /// <summary>One system by itself, for the picked target and the list.</summary>
        public static string Name(ShipDefinition d, HullSystem s) => Place(d, s.mount) + " " + Noun(s);

        /// <summary>"Three forward rapid-fire turrets. One rear heavy turret. ..." Only what has been found; what is out of action is said too.</summary>
        public static List<string> Readout(ShipDefinition d, ShipSystems sys)
        {
            var list = new List<string>(); foreach (var g in sys.all.Where(s => s.detail > 0).GroupBy(s => (s.kind, text: Name(d, s))).OrderBy(g => g.Key.kind)) { int n = g.Count(), dead = g.Count(s => !s.Working); list.Add($"{Number(n)} {g.Key.text}{(n > 1 ? "s" : "")}{(dead == 0 ? "" : dead == n ? ", disabled" : $", {Number(dead).ToLowerInvariant()} disabled")}."); } return list;
        }

        /// <summary>
        /// The next thing a scanner can find, or null. Level 1 needs to see it and only learns what it is; level 2 needs to see it
        /// and learns everything; level 3 looks straight through the hull. from: the scanner, in the space of the ship.
        /// </summary>
        public static HullSystem Next(ShipDefinition d, ShipSystems sys, Vector3 from, int level) => sys.all.Where(s => s.detail < Depth(level, s, from) && (level >= 3 || Visible(d, s, from))).OrderBy(s => s.detail).ThenBy(s => (s.Centre - from).sqrMagnitude).FirstOrDefault();
        /// <summary>A simple scanner identifies a gun only from close by.</summary>
        public const float Close = 700; public static int Depth(int level, HullSystem s, Vector3 from) => level >= 2 || s.kind != SystemKind.Turret || (s.Centre - from).magnitude < Close ? 2 : 1;
        public static bool Visible(ShipDefinition d, HullSystem s, Vector3 from) => !FireArc.Masked(d.collision, from, s.Centre);
        public static int Hidden(ShipSystems sys) => sys.all.Count(s => s.detail == 0);
    }
}
