using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Space
{
    /// <summary>
    /// The player's side of stealth: how much the ship shows at the moment, and what every hostile crew nearby makes of it.
    /// The rules are in <see cref="Signature"/>, <see cref="Coverage"/> and <see cref="Watcher"/>; this applies them to the world.
    /// </summary>
    public sealed class Hiding
    {
        /// <summary>Metres inside which hostile crews are asked at all, and the signature below which raiders do not see prey.</summary>
        public const double Around = 14000; public const float Prey = 28;
        readonly Game g; float firedUntil, eyesNext; public Signature now { get; private set; } public float heat = 0.25f;
        public Hiding(Game game) { g = game; }

        /// <summary>The crew that is closest to finding the player, or null.</summary>
        public Vessel Closest { get; private set; } public Alertness State => Closest?.watch.state ?? Alertness.Undetected; public float Level => Closest?.watch.level ?? 0;
        public bool Quiet => g.ship.quiet; /// <summary>True when nothing about the ship would draw a raider from far away.</summary>
        public bool Unremarkable => now.Total < Prey; public void Fired() => firedUntil = Time.time + 2.5f;

        public Conduct Conduct()
        {
            var s = g.ship; bool still = g.boarding != null && g.boarding.Attached; return new Conduct { throttle = still || s.controlsLocked ? 0 : s.cruise == CruiseState.Active ? 1 : Mathf.Abs(s.throttle), heat = heat, boost = s.boosting, cruise = s.cruise != CruiseState.Off, quiet = s.quiet, scanning = g.tools.Emitting, firing = Time.time < firedUntil || g.tools.BeamOn, lights = g.shipFx.headlights && !still, shield = g.fighter.Body.ShieldShare };
        }

        public void NewSystem() { Closest = null; eyesNext = 0; }

        public void Tick(float dt)
        {
            if (dt <= 0 || g.ship.hardware == null) return; var c = Conduct(); heat = Signature.Warm(heat, Signature.Load(c), dt); c.heat = heat; now = Signature.Of(g.ship.def, g.ship.hardware.mounts.Select(m => m.module), c); Closest = null; if (!g.fighter.Reachable) return;
            bool fresh = Time.time >= eyesNext; if (fresh) eyesNext = Time.time + 0.5f; double3 me = g.ship.WorldPosition; float top = -1; foreach (var v in g.traffic.all)
            {
                if (!Watches(v)) { if (v.foe == g.fighter && v.phase == Phase.Hunting) { if (v.watch.Tick(0, me, dt)) Changed(v); } else if (v.watch.level > 0) v.watch.Reset(); continue; } /* nobody sees anything at cruise speed, but they do not forget at once either */ double d = math.distance(v.position, me); if (d > Around) { v.watch.Tick(0, me, dt); continue; } if (fresh || v.eyes == null) v.eyes = Coverage.Of(v.def, v.loadout, v.systems);
                float seen = g.boarding.On(v) ? 0 : Coverage.Exposure(v.def, v.eyes, Local(v), now.Total, v.watch.state >= Alertness.Investigating ? Coverage.Searching : 1); if (v.watch.Tick(seen, me, dt)) Changed(v); Follow(v); if (v.watch.level > top && (v.watch.level > 0 || d < 9000)) { top = v.watch.level; Closest = v; }
            }
        }

        public bool Watches(Vessel v) => v.Alive && !v.derelict && !v.Inside && v.cruise < 3000 && g.StanceOf(v) == Stance.Hostile;
        /// <summary>Where the player is, in the space of the other ship.</summary>
        public Vector3 Local(Vessel v) => Quaternion.Inverse(v.heading) * (Vector3)(float3)(g.ship.WorldPosition - v.position);
        /// <summary>Metres at which this crew would notice the ship as it is now, coming from where it is now.</summary>
        public float NoticedAt(Vessel v) => v.eyes == null ? 0 : Coverage.RangeFrom(v.def, v.eyes, Local(v), now.Total);

        /// <summary>A crew has made up its mind. The player hears about it, because the companion listens to their radio.</summary>
        void Changed(Vessel v)
        {
            string who = v.name.ToUpperInvariant(); bool engaged = v.foe == g.fighter; switch (v.watch.state)
            {
                case Alertness.Suspicious: if (!engaged && v.watch.Sees) { g.audioDirector.Play("ui.move", 0.8f, 0.7f); g.Companion("stealth_suspicious", $"{who} HAS NOTICED SOMETHING. SHOW LESS", 4); } break;
                case Alertness.Investigating: if (engaged) break; if (v.watch.Sees) { g.audioDirector.Play("warn.caution", 0.7f); g.Companion("stealth_searching", $"{who} IS LOOKING FOR US", 5, 1); } break;
                case Alertness.Detected: if (!engaged) { g.audioDirector.Play("warn.caution"); g.Companion("stealth_detected", $"{who} HAS FOUND US", 5, 1); } g.traffic.Found(v); break;
                case Alertness.Undetected: v.face = null; if (v.beat == null && v.contract != null) v.goal = v.post; g.Companion("stealth_clear", $"{who} HAS GIVEN UP", 4); break;
            }
        }

        /// <summary>Crews that search go and look, or turn their ship towards what they heard.</summary>
        void Follow(Vessel v)
        {
            if (v.foe != null || g.boarding.On(v)) return; if (v.watch.state < Alertness.Investigating) { if (v.watch.state == Alertness.Undetected) v.face = null; return; }
            if (v.def.Capital) v.face = ((Vector3)(float3)(v.watch.lastSeen - v.position)).normalized; else if (v.phase == Phase.Holding || v.phase == Phase.Lurking) v.goal = v.watch.lastSeen;
        }
    }
}
