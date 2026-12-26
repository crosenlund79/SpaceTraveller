using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Models;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HumanityScattered.Space
{
    /// <summary>
    /// The people and the hardware of a large ship while it can be seen: one gunner per turret, hit boxes for every system,
    /// and what damage looks like. What the systems can still do is decided in <see cref="ShipSystems"/>.
    /// </summary>
    public sealed class WarshipCrew
    {
        sealed class Post { public Gunner gunner; public TurretController gun; }
        readonly NpcShip ship; readonly Vessel v; readonly Game g; readonly List<Post> posts = new List<Post>(); readonly List<Collider> boxes = new List<Collider>(); readonly HashSet<HullSystem> ruined = new HashSet<HullSystem>(); readonly Dictionary<string, int> turn = new Dictionary<string, int>(); readonly Dictionary<string, float> turnAt = new Dictionary<string, float>(); readonly List<(IFighter, Vector3)> foes = new List<(IFighter, Vector3)>(); float look; int smoker; readonly HumanityScattered.Audio.AudioDirector.Loop drive;
        public IEnumerable<Gunner> Gunners => posts.Select(p => p.gunner);

        public WarshipCrew(NpcShip s, Game game)
        {
            ship = s; v = s.v; g = game; var sys = v.systems; foreach (var sub in sys.all)
            {
                var m = s.hardware.Mount(sub.mount.id); sub.live = m.module; sys.Write(sub); Box(m, sub); if (sub.kind == SystemKind.Turret && sub.Weapon && sub.Weapon.damage > 0) posts.Add(new Post { gunner = new Gunner(sub, v.seed + (uint)posts.Count * 977), gun = new TurretController(m.module) }); if (!sub.Working) Ruin(sub, false);
            }
            drive = g.audioDirector.AddLoop("ship.drayhorse.thrust" /* a freighter, an octave lower */, s.transform, new Vector3(0, 0, v.def.collision[0].min.z)); drive.rise = 0.6f; drive.fall = 0.4f;
        }

        /// <summary>A box around what is visible of a module, so that a round knows it has hit exactly this.</summary>
        void Box(HardwareMount m, HullSystem sub)
        {
            var rs = m.transform.GetComponentsInChildren<MeshFilter>(); if (rs.Length == 0) return; var b = new Bounds(); bool any = false; foreach (var f in rs) { var mb = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { Vector3 c = m.transform.InverseTransformPoint(f.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))); if (!any) { b = new Bounds(c, Vector3.zero); any = true; } else b.Encapsulate(c); } }
            // Long barrels would make a box as wide as they are long once the turret turns: keep it to the housing.
            if (sub.kind == SystemKind.Turret) { float r = Mathf.Min(b.extents.x * 1.2f, 3); b = new Bounds(new Vector3(0, b.max.y * 0.5f, 0), new Vector3(r * 2, b.max.y, r * 2)); } b.Expand(0.5f / sub.Scale); var o = new GameObject("Hit " + sub.mount.id) { layer = HitBoxes.VesselLayer }; o.transform.SetParent(m.transform, false); var box = o.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size; boxes.Add(box); HitBoxes.Add(box, v, sub.live);
        }

        // ------------------------------------------------------------------ guns
        public void Tick(float dt)
        {
            var sys = v.systems; look -= dt; if (look <= 0)
            {
                look = 0.25f; foes.Clear(); void See(IFighter f) { if (f != null && f.Alive && math.distance(f.At, v.position) < 5000) foes.Add((f, default)); } if (v.phase == Phase.Fighting || v.phase == Phase.Fleeing || v.UnderAttack) { if (v.side == Side.Pirate && g.fighter.Reachable || v.foe == g.fighter) See(g.fighter); foreach (var o in g.traffic.near) if (o != v && Sides.Enemies(v.side, o.side)) See(o); }
            }
            for (int i = 0; i < foes.Count; i++) foes[i] = (foes[i].Item1, ship.transform.InverseTransformPoint(WorldSpace.ToLocal(foes[i].Item1.At)));
            float skill = v.skill; foreach (var p in posts)
            {
                var s = p.gunner.sub; if (!s.Working) continue; var w = s.Weapon; float slow = sys.Tracking * (0.4f + 0.6f * s.Condition); p.gunner.Wander(skill, sys.Error, dt); if (v.holdFire) p.gunner.target = null; else p.gunner.Pick(v.def, foes, v.foe, sys.Reach, dt); var foe = p.gunner.target;
                if (foe == null) { p.gun.Aim(p.gun.module.root.transform.TransformPoint(new Vector3(0, 1, 200)), dt * slow * 0.5f); p.gun.TryFire(false, dt, out _, out _); continue; }
                Vector3 from = p.gun.Barrel.position, at = WorldSpace.ToLocal(foe.At), aim = (Vector3)Lead.Point(from, ship.state.velocity, at, foe.Speed, w.projectileSpeed) + (Vector3)p.gunner.error * Vector3.Distance(at, from); p.gun.Aim(aim, dt * slow);
                Vector3 local = ship.transform.InverseTransformPoint(aim); bool laid = Vector3.Angle(p.gun.Barrel.forward, aim - from) < (w.burst > 0 ? 4 : 1.6f) && FireArc.Bears(v.def, s, local); bool ready = p.gunner.Ready(dt, !w.chain || MyTurn(p, w)); if (!p.gun.TryFire(laid && ready && v.body.energy >= w.energy, dt, out var muzzle, out var dir)) continue;
                v.body.Spend(w.energy); p.gunner.Fired(); if (w.chain) { turn[w.id] = Next(p, w); turnAt[w.id] = Time.time; } g.fx.Fire(v, w, muzzle, dir, ship.state.velocity); g.audioDirector.combat.Fired(w, muzzle, false);
            }
        }

        /// <summary>Guns that fire in turn: the word is passed on after each shot, and past anybody who cannot fire.</summary>
        bool MyTurn(Post p, ComponentDefinition w) { if (!turn.TryGetValue(w.id, out int i)) turn[w.id] = i = posts.IndexOf(p); if (!turnAt.TryGetValue(w.id, out float at)) turnAt[w.id] = at = Time.time; float since = Time.time - at, beat = Beat(w); if (since < beat) return false; if (since > beat + 0.7f) { turn[w.id] = i = Next(posts[i % posts.Count], w); turnAt[w.id] = Time.time - beat; } return posts[i] == p; }
        float Beat(ComponentDefinition w) => 1 / w.shotsPerSecond / Mathf.Max(1, posts.Count(p => p.gunner.sub.Weapon == w && p.gunner.sub.Working)); int Next(Post p, ComponentDefinition w) { int i = posts.IndexOf(p); for (int k = 1; k <= posts.Count; k++) { int n = (i + k) % posts.Count; if (posts[n].gunner.sub.Weapon == w && posts[n].gunner.sub.Working) return n; } return i; }

        // ------------------------------------------------------------------ damage that can be seen
        public Vector3 At(HullSystem s) => ship.transform.TransformPoint(s.Centre);
        /// <summary>A system has failed: it blows, its machinery is replaced by a stump, and it burns from then on.</summary>
        public void Ruin(HullSystem s, bool now)
        {
            if (!ruined.Add(s)) return; var m = ship.hardware.Mount(s.mount.id); foreach (var r in m.transform.GetComponentsInChildren<Renderer>()) r.enabled = false; foreach (var l in m.transform.GetComponentsInChildren<LODGroup>()) l.enabled = false; if (s.kind != SystemKind.Engine) { var ruin = ModelLibrary.Spawn("war_ruin", m.transform, null, false); ruin.transform.localScale = Vector3.one * (s.mount.size == MountSize.Large ? 1.3f : 0.55f); } else { var ruin = ModelLibrary.Spawn("war_ruin", m.transform, null, false); ruin.transform.localEulerAngles = new Vector3(-90, 0, 0); ruin.transform.localScale = Vector3.one * 1.4f; }
            if (!now) return; g.fx.Explosion(At(s), ship.state.velocity, s.mount.size == MountSize.Large ? 7 : 4.5f); g.audioDirector.combat.SystemLost(s, At(s));
        }

        public void Look(float dt)
        {
            if (dt <= 0) return; drive.Set(v.systems.Thrust * (0.55f + 0.45f * Mathf.Clamp01(ship.Throttle)), 0.45f + 0.1f * v.systems.Power); var all = v.systems.all; if (all.Count == 0) return; float far = Vector3.Distance(ship.transform.position, g.rig.transform.position); if (far > 5000) return; float share = far > 2000 ? 0.35f : 1; // a few puffs per frame at most, going round
            for (int n = 0; n < 2; n++)
            {
                var s = all[smoker++ % all.Count]; if (s.Condition > 0.55f) continue; Vector3 p = At(s), up = ship.transform.rotation * Quaternion.Euler(s.mount.euler) * (s.kind == SystemKind.Engine ? Vector3.back : Vector3.up); float rate = (s.Working ? (0.55f - s.Condition) * 14 : 12) * share * dt * all.Count / 2; if (Random.value < rate) g.fx.Smoke(p, (Vector3)ship.state.velocity + up * (s.kind == SystemKind.Vent ? 26 : 9), s.Working ? 2.2f : 4); if (Random.value < rate * 0.16f) g.fx.Sparks(p, (Vector3)ship.state.velocity + up * 6, 0.9f); if (!s.Working && s.kind == SystemKind.Vent && Random.value < rate) g.fx.Vapour(p, (Vector3)ship.state.velocity + up * 40, 1.6f, 2);
            }
        }
        public void Dispose() { if (g.audioDirector) g.audioDirector.Remove(drive); foreach (var b in boxes) HitBoxes.Remove(b); foreach (var s in v.systems.all) s.live = null; }
    }
}
