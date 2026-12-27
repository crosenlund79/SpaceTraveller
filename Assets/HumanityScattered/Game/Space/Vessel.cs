using System.Collections.Generic;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Space
{
    public enum Job { Haul, Mine, Patrol, Raid, /* moved by a contract */ Scripted }
    public enum Phase { Docked, Leaving, Cruise, Arriving, Mining, Watching, Lurking, Hunting, Fighting, Fleeing, Holding }

    /// <summary>
    /// One ship of the traffic. This is all there is while it is far away: a position, a plan and what it can take. Near the
    /// player it also has a <see cref="NpcShip"/>, which flies it for real; the plan stays the same.
    /// </summary>
    public sealed class Vessel : IFighter
    {
        public int id; public string name = "", captain = ""; public ShipDefinition def; public Side side; public Job job; public Phase phase; public uint seed;
        public double3 position; public Quaternion heading = Quaternion.identity; public float3 velocity; public float cruise; /* m/s while the cruise drive runs, 0: off */ public Combatant body = new Combatant(); /* large ships only: every part by itself */ public ShipSystems systems; /* given up by its crew, not blown up */ public bool stranded; public List<InstalledModule> loadout; public float dps;
        // plan
        public Station from, to; public int berth; public double3 goal; public float wait; public string cargo; public int units, trips;
        public IFighter foe; public float grudge; /* seconds until it looks for another opponent */ public Vessel leader; /* wingmen follow */
        // contracts
        public string contract; public bool prize; /* the one a bounty is for */ public bool holdFire;
        /* stealth and boarding: what this crew knows of the player, with what it looks, where it belongs, where it goes round, and where it turns */ public readonly Watcher watch = new Watcher(); public List<Eye> eyes; public double3 post; public double3[] beat; public int beatAt; public Vector3? face; /* nobody aboard, reactor cold */ public bool derelict; /* the player hangs on her: she stays where she is */ public bool boarded; public bool portSeen, eyesKnown;
        public NpcShip ship; public float next, skill = 0.45f; public bool gone; public float attackedAt = -999; public IFighter lastHitBy; public bool playerHelped, reported;

        public string Name => name; public Side Side => side; public Combatant Body => body; public bool Alive => !gone && !body.Dead; public double3 At => position; public float3 Speed => velocity; public float Radius => def.collision.Length > 0 ? def.collision[0].extents.magnitude : 8;
        public bool Inside => phase == Phase.Docked && to && to.OnSurface; /// <summary>True while it is being shot at, or has been a moment ago.</summary>
        public bool UnderAttack => Time.time - attackedAt < 12;
        public System.Action<Vessel, IFighter> Hurt; public System.Action<Vessel, IFighter> Lost;

        public void Equip() { loadout = Loadout.Of(def); body.Fit(def, loadout, Loadout.PowerShare(loadout), true); dps = Loadout.Dps(loadout); systems = def.Capital ? new ShipSystems(def, loadout) : null; }

        public void Struck(in Blow b, Vector3 point, Vector3 normal, IFighter by, InstalledModule part)
        {
            if (!Alive) return; attackedAt = Time.time; if (by != null) lastHitBy = by; float before = body.Strength; var sub = systems?.Of(part); if (sub != null && !sub.Working) sub = null; bool shielded = body.shield > 0; var blow = b; if (sub != null) blow.hullFactor *= PartShare; var r = body.Take(blow);
            // Behind the shield, what hits a system wears down that system; only a part of it reaches the hull.
            if (sub != null && !shielded && systems.Damage(sub, b.damage * b.hullFactor)) { systems.Fit(body); if (ship) ship.crew?.Ruin(sub, true); SystemLost?.Invoke(this, sub, by ?? lastHitBy); } else if (sub != null && !shielded && sub.kind == SystemKind.Shield) systems.Fit(body);
            if (ship) ship.Show(r, point, normal, b, before - body.Strength); Hurt?.Invoke(this, by); if (r == HitResult.Destroyed) { gone = true; Lost?.Invoke(this, by ?? lastHitBy); }
        }
        /// <summary>Share of a hit on a system that the hull behind it takes too.</summary>
        public const float PartShare = 0.25f; public System.Action<Vessel, HullSystem, IFighter> SystemLost;
        public string Doing => phase switch { Phase.Docked => "moored", Phase.Leaving => "leaving port", Phase.Cruise => "under way", Phase.Arriving => "on approach", Phase.Mining => "mining", Phase.Watching => "on patrol", Phase.Lurking => "drifting", Phase.Hunting => "closing in", Phase.Fighting => "fighting", Phase.Fleeing => "running", _ => "holding position" };
    }
}
