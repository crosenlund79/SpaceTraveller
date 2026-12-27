using System.Collections.Generic;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Fx;
using HumanityScattered.Models;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HumanityScattered.Space
{
    /// <summary>
    /// A vessel close enough to see: hull, hardware on its mounts, engine flames, flight model, pilot and guns. Built from the
    /// same definitions as the player's ship, only without rooms.
    /// </summary>
    public sealed class NpcShip : MonoBehaviour
    {
        public Vessel v; public ShipHardware hardware; public readonly List<TurretController> turrets = new List<TurretController>(); public Pilot pilot; public FlightState state; public FlightPerformance performance; /* large ships only */ public WarshipCrew crew; public bool boosting { get; private set; }
        Game g; readonly List<BoxCollider> boxes = new List<BoxCollider>(); HullCollision solid; readonly List<(Transform t, Material m, float size, HullSystem of)> plumes = new List<(Transform, Material, float, HullSystem)>(); Material hullMaterial, glowMat; Transform glow; float throttle, charge = 1, avoidNext, glowLevel; Vector3 avoid; int beamRock = -1; double3 rockAt; float rockTime; ulong rockId; readonly List<(Transform t, Material m)> lamps = new List<(Transform, Material)>();
        static Mesh plume; FlightValues Values => v.def.flight.values; public Vector3 Velocity => state.velocity; public float Throttle => throttle;

        public void Build(Vessel vessel, Game game)
        {
            v = vessel; g = game; var a = g.assets; bool big = v.def.Capital; foreach (var q in v.def.sections) { int n = ModelLibrary.Get(q.modelId).lods; for (int l = 0; l < n; l++) ModelLibrary.Require(q.modelId, l); var o = ModelLibrary.Spawn(q.modelId, transform); o.transform.localPosition = q.position; o.transform.localEulerAngles = new Vector3(0, q.yaw, 0); o.transform.localScale = Vector3.one * (q.scale <= 0 ? 1 : q.scale); } if (!big) Hull(); hardware = new ShipHardware(v.def, transform, (model, parent, interior) => interior ? new GameObject(model) : ModelLibrary.Spawn(model, parent, null, false)); if (big) foreach (var m in hardware.mounts) if (m.point.scale > 0) m.transform.localScale *= m.point.scale; if (!big) foreach (var m in hardware.mounts) if (m.module?.def.role == ModuleRole.Turret) turrets.Add(new TurretController(m.module)); performance = hardware.Performance(v.def, Values);
            var r = gameObject.AddComponent<Rigidbody>(); r.isKinematic = true; r.useGravity = false; var shell = new GameObject("Collision") { layer = big ? 0 : HitBoxes.VesselLayer /* a large ship is as solid as a station */ }; shell.transform.SetParent(transform, false); foreach (var b in v.def.collision) { var c = shell.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size; boxes.Add(c); HitBoxes.Add(c, v); } solid = new HullCollision(transform, boxes);
            if (!plume) plume = ShipEffects.CrossMesh(); foreach (var m in hardware.mounts) if (m.module?.def.role == ModuleRole.MainEngine) { var mat = new Material(a.fx); mat.SetFloat("_Mode", 1); mat.SetColor("_Color", v.side == Side.Pirate ? new Color(4.4f, 2.0f, 0.9f) : v.side == Side.Law ? new Color(1.6f, 2.8f, 5f) : new Color(1.6f, 2.9f, 3.9f)); float size = big ? 3.4f : m.module.def.size switch { MountSize.Large => 2.1f, MountSize.Medium => 1.5f, _ => 0.95f }; var t = ShipEffects.Render("Plume", transform, plume, mat); t.localPosition = transform.InverseTransformPoint(m.transform.TransformPoint(new Vector3(0, 0, -size * 0.8f))); plumes.Add((t, mat, size, v.systems?.all.Find(q => q.mount.id == m.point.id))); }
            glowMat = new Material(a.fx); glowMat.SetTexture("_Tex", a.glow); glow = ShipEffects.Render("Engine glow", transform, SolarSystemView.QuadMesh(), glowMat); foreach (var p in plumes) glow.localPosition += p.t.localPosition / plumes.Count;
            foreach (var l in v.def.lamps) { var m = new Material(a.fx); m.SetTexture("_Tex", a.glow); var c = l.color * 1.5f; c.a = 0.7f; m.SetColor("_Color", c); var t = ShipEffects.Render("Lamp", transform, SolarSystemView.QuadMesh(), m); t.localPosition = l.position; t.localScale = Vector3.one * l.size; lamps.Add((t, m)); }
            pilot = new Pilot(v.seed) { skill = v.skill, nerve = v.prize || v.side == Side.Law ? 0 : v.side == Side.Pirate ? 0.28f : 0, heavy = v.def.flight.values.pitchRate < 40, capital = big }; if (big) { pilot.nerve = 0; crew = new WarshipCrew(this, g); } float reach = 0; if (big) foreach (var q in v.systems.all) if (q.Weapon) reach = Mathf.Max(reach, q.Weapon.range * 0.8f); foreach (var t in turrets) if (t.Weapon) reach = Mathf.Max(reach, t.Weapon.range); if (reach > 0) pilot.range = reach * 0.75f; pilot.closest = 90 + v.Radius * 3;
            transform.SetPositionAndRotation(WorldSpace.ToLocal(v.position), v.heading); state.rotation = v.heading; state.velocity = v.velocity; Physics.SyncTransforms();
        }

        void Hull()
        {
            var hull = ModelLibrary.Require(v.def.hullModel); hullMaterial = new Material(ModelLibrary.LitMaterial(hull.cell)) { name = v.name }; var body = new GameObject("Hull"); body.transform.SetParent(transform, false); int lods = ModelLibrary.Get(v.def.hullModel).lods; var groups = new List<Renderer>[lods];
            for (int l = 0; l < lods; l++) { ModelLibrary.Require(v.def.hullModel, l); groups[l] = ModelLibrary.AddRenderers(body.transform, ModelLibrary.Model(v.def.hullModel, l), hullMaterial, l < 2); } if (lods > 1) ModelLibrary.SetLods(body, groups, hull.cell, hull.bounds, 0.0015f);
        }

        public void OnShift(Vector3 d) { transform.position += d; solid.OnShift(d); }

        /// <summary>Flies the plan of the traffic: to the goal, at the opponent, or at a rock.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0) return; if (v.boarded || v.derelict) { Drift(); return; } v.body.Tick(dt); charge = Mathf.Clamp01(charge + (boosting ? -dt / Values.boostSeconds : dt / Values.boostRecharge));
            if (v.cruise > 0) { transform.SetPositionAndRotation(WorldSpace.ToLocal(v.position), v.heading); state.rotation = v.heading; state.velocity = v.velocity; state.angularVelocity = 0; throttle = 1.3f; solid.Forget(); AimIdle(dt); crew?.Tick(dt); return; }
            var me = new Contact { position = transform.position, velocity = state.velocity, radius = v.Radius }; FlightInput i; bool fight = (v.phase == Phase.Fighting || v.phase == Phase.Fleeing) && v.foe != null && v.foe.Alive;
            if (fight)
            {
                var foe = new Contact { position = WorldSpace.ToLocal(v.foe.At), velocity = v.foe.Speed, radius = v.foe.Radius }; float speed = 900; foreach (var t in turrets) if (t.Weapon && t.Weapon.projectileSpeed > 0) { speed = t.Weapon.projectileSpeed; break; }
                if (v.phase == Phase.Fleeing && pilot.doing != Manoeuvre.Retreat) pilot.Do(Manoeuvre.Retreat, 90); if (v.side == Side.Civil && turrets.Count == 0 && pilot.doing != Manoeuvre.Retreat && pilot.doing != Manoeuvre.Evade) pilot.Do(Manoeuvre.Evade, 6); i = pilot.Fight(state, me, foe, v.body.HullShare, charge, speed, dt); if (pilot.doing == Manoeuvre.Retreat && v.phase == Phase.Fighting) v.phase = Phase.Fleeing;
            }
            else if (v.face.HasValue && v.phase == Phase.Holding) { pilot.Forget(); i = Pilot.Steer(state, v.face.Value, 0, dt); }
            else { pilot.Forget(); i = pilot.GoTo(state, me, WorldSpace.ToLocal(Rock(dt, out bool atRock) ? rockAt : v.goal), v.phase == Phase.Mining ? 25 : v.phase == Phase.Docked ? 4 : v.phase == Phase.Arriving ? 20 /* mooring needs 30 */ : 60, v.phase == Phase.Mining || v.phase == Phase.Docked ? 45 : v.phase == Phase.Arriving ? 90 : Values.maxSpeed * 0.8f, Values.maxSpeed, dt, Values.braking); if (atRock) Cut(ref i, dt); else if (v.phase == Phase.Docked && pilot.doing == Manoeuvre.Idle) { var level = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, v.to ? v.to.Up : Vector3.up), v.to ? v.to.Up : Vector3.up); i = Pilot.Steer(state, level * Vector3.forward, 0, dt); } }
            var fit = performance; if (crew != null) { var y = v.systems; fit.manoeuvre *= y.Turn; fit.thrust *= math.max(0.02f, y.Thrust); i.throttle *= y.Thrust; i.boost = false; } Avoid(ref i); i.boost &= charge > 0.05f && performance.boost > 0; boosting = i.boost; throttle = Mathf.Lerp(throttle, i.boost ? 1.4f : Mathf.Max(0.04f, i.throttle), 1 - Mathf.Exp(-5 * dt)); int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.03f), 1, 3); float h = dt / steps;
            for (int s = 0; s < steps; s++) { FlightModel.Step(ref state, i, Values, fit, h); transform.SetPositionAndRotation(transform.position + (Vector3)state.velocity * h, state.rotation); if (crew == null) solid.Touch(ref state, 1, out _); }
            v.position = WorldSpace.ToWorld(transform.position); v.heading = transform.rotation; v.velocity = state.velocity; if (crew != null) crew.Tick(dt); else if (fight && !v.holdFire) Shoot(dt); else AimIdle(dt);
        }

        /// <summary>Nobody steers: the ship stays exactly where it is, so that somebody can hang on to it.</summary>
        void Drift() { state.velocity = 0; state.angularVelocity = 0; v.velocity = 0; throttle = 0; boosting = false; transform.SetPositionAndRotation(WorldSpace.ToLocal(v.position), v.heading); state.rotation = v.heading; }

        void AimIdle(float dt) { foreach (var t in turrets) t.Aim(transform.TransformPoint(new Vector3(0, 2, 400)), dt); }

        void Shoot(float dt)
        {
            Vector3 at = WorldSpace.ToLocal(v.foe.At); foreach (var t in turrets)
            {
                var w = t.Weapon; if (!w || w.damage <= 0) { t.Aim(at, dt); continue; } Vector3 from = t.Barrel.position; Vector3 lead = w.weapon == WeaponKind.Beam ? at : (Vector3)Lead.Point(from, state.velocity, at, v.foe.Speed, w.projectileSpeed); lead += (Vector3)(pilot.Aim - Lead.Point(transform.position, state.velocity, at, v.foe.Speed, Mathf.Max(300, w.projectileSpeed))); t.Aim(lead, dt);
                bool near = Vector3.Distance(from, at) < w.range, on = Vector3.Angle(t.Barrel.forward, lead - from) < 2.5f; if (!pilot.Firing || !near || !on || v.body.energy < w.energy) { t.TryFire(false, dt, out _, out _); continue; }
                if (!t.TryFire(true, dt, out var p, out var dir) || !v.body.Spend(w.energy)) continue; g.fx.Fire(v, w, p, dir, state.velocity); g.audioDirector.combat.Fired(w, p, false);
            }
        }

        // ------------------------------------------------------------------ mining
        bool Rock(float dt, out bool there)
        {
            there = false; if (v.phase != Phase.Mining) { rockId = 0; return false; } int i = rockId != 0 ? g.field.Find(rockId) : -1; if (i < 0 || rockTime <= 0)
            {
                float best = 2600; int pick = -1; for (int k = 0; k < g.field.Count; k++) { var q = g.field[k]; if (q.radius < 9 || q.radius > 90 || q.id == rockId) continue; float d = (float)math.distance(q.position, v.position) - q.radius; if (d < best) { best = d; pick = k; } } if (pick < 0) return false; i = pick; rockId = g.field[pick].id; rockTime = 26 + (v.seed + rockId) % 17;
            }
            beamRock = i; var r = g.field[i]; double3 off = v.position - r.position; double far = math.length(off); rockAt = r.position + off / math.max(1, far) * (r.radius + 70 + v.Radius); there = far < r.radius + 130 + v.Radius; return true;
        }

        void Cut(ref FlightInput i, float dt)
        {
            var r = g.field[beamRock]; Vector3 centre = WorldSpace.ToLocal(r.position), to = (centre - transform.position).normalized; var turn = Pilot.Steer(state, to, 0, dt); i.pitch = turn.pitch; i.yaw = turn.yaw; i.throttle = 0; if (Pilot.Angle(state, to) > 12 || math.length(state.velocity) > 12) return; rockTime -= dt; int slot = 0;
            foreach (var t in turrets) { t.Aim(centre + Vector3.Cross(to, Vector3.up) * r.radius * 0.25f, dt); if (!t.Weapon || t.Weapon.weapon != WeaponKind.Beam) continue; Vector3 from = t.Barrel.TransformPoint(t.Weapon.muzzles[0]), d = t.Barrel.forward; if (Vector3.Angle(d, centre - from) > 20) continue; g.fx.Beam(8 + v.id % 6 * 2 + slot++, from, d, 400, t.Weapon.tracer, 0.2f, g.rig.cam, dt); }
        }

        /// <summary>Looks ahead a few times a second and bends the course around rocks, stations and other ships.</summary>
        void Avoid(ref FlightInput i)
        {
            if (crew != null) return; float speed = math.length(state.velocity); if (Time.time >= avoidNext)
            {
                avoidNext = Time.time + 0.18f + v.id % 5 * 0.02f; avoid = Vector3.zero; if (speed > 8) { Vector3 d = (Vector3)state.velocity / speed, p = transform.position; float look = Mathf.Clamp(speed * 3, 120, 700); bool any = Physics.SphereCast(p + d * v.Radius, Mathf.Min(8, v.Radius), d, out var h, look, 1); Vector3 c = h.point, n = h.normal; if (!any) { var f = g.field.Raycast(p, d, look); any = f.any; c = f.point; n = f.normal; } if (any && (v.phase != Phase.Mining || Vector3.Distance(c, p) < 60)) { avoid = Vector3.ProjectOnPlane(n, d); if (avoid.sqrMagnitude < 0.02f) avoid = transform.up; avoid = avoid.normalized * Mathf.Clamp01(1.3f - Vector3.Distance(c, p) / look); } }
            }
            if (avoid == Vector3.zero) return; var turn = Pilot.Steer(state, (transform.forward + avoid * 2).normalized, 0, 0.02f); i.yaw = turn.yaw; i.pitch = turn.pitch; Vector3 l = transform.InverseTransformDirection(avoid); i.strafeX = l.x; i.strafeY = l.y; i.boost = false;
        }

        // ------------------------------------------------------------------ what can be seen
        public void Show(HitResult r, Vector3 point, Vector3 normal, in Blow b, float share) { pilot.Struck(share * 4); g.fx.Struck(r, point, normal, Mathf.Clamp(b.damage / 12, 0.5f, 2.5f), transform, v.Radius); g.audioDirector.combat.Struck(r, point, false); }

        public void Look(Camera cam, float dt)
        {
            bool cruising = v.cruise > 0; float hurt = v.body.HullShare; if (v.derelict) { foreach (var p in plumes) p.t.localScale = Vector3.zero; glow.localScale = Vector3.zero; for (int k = 0; k < lamps.Count; k++) { ShipEffects.Face(lamps[k].t, cam); lamps[k].t.localScale = k == 1 && Mathf.Repeat(Time.time, 2.6f) < 0.12f ? Vector3.one * 1.6f : Vector3.zero; } return; } foreach (var p in plumes) { float l = p.of != null && !p.of.Working ? 0 : (cruising ? 1.6f : throttle) * (p.of?.Condition ?? 1) * (0.94f + 0.12f * Mathf.PerlinNoise(Time.time * 18, v.id)); p.t.localScale = l <= 0 ? Vector3.zero : new Vector3(p.size, p.size, p.size * (0.6f + l * 3.4f)); p.m.SetFloat("_Power", 0.2f + l * 0.8f); } ShipEffects.Face(glow, cam); float far = Vector3.Distance(transform.position, cam.transform.position); glow.localScale = Vector3.one * (plumes.Count > 0 ? plumes[0].size : 1) * (2.2f + throttle * 1.6f + far * 0.006f); glowMat.SetColor("_Color", v.side == Side.Pirate ? new Color(1.6f, 0.7f, 0.3f, 0.35f) : new Color(0.5f, 0.85f, 1.1f, 0.35f));
            foreach (var l in lamps) ShipEffects.Face(l.t, cam); if (crew != null) { glow.localScale *= v.systems.Thrust; crew.Look(dt); } if (hurt < 0.5f && Random.value < dt * (0.55f - hurt) * 40) g.fx.Smoke(transform.position + transform.rotation * Vector3.Scale(Random.insideUnitSphere, v.def.collision[0].extents), state.velocity, v.Radius * 0.16f); if (hurt < 0.3f && Random.value < dt * 3) g.fx.Sparks(transform.position + transform.rotation * Vector3.Scale(Random.onUnitSphere, v.def.collision[0].extents), state.velocity, 0.6f);
        }

        void OnDestroy() { crew?.Dispose(); foreach (var b in boxes) HitBoxes.Remove(b); foreach (var p in plumes) Destroy(p.m); foreach (var l in lamps) Destroy(l.m); Destroy(glowMat); if (hullMaterial) Destroy(hullMaterial); }
    }
}
