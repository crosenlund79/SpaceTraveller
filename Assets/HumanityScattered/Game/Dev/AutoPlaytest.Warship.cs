using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Dev
{
    /// <summary>
    /// Guns for hire, played through the same input as a person's: scans large ships, reads what the companion says, looks for
    /// the side with the fewest guns, shoots single systems, finishes contracts and salvages what was spared.
    /// </summary>
    public sealed partial class AutoPlaytest
    {
        // ---- flying against something large ----
        readonly Dictionary<HullSystem, Vector3> spots = new Dictionary<HullSystem, Vector3>();
        /// <summary>A place, in the space of the ship, from which a system can be seen and the fewest guns bear.</summary>
        Vector3 Spot(Vessel v, HullSystem s, float distance)
        {
            if (s != null && spots.TryGetValue(s, out var old) && Tactical.Visible(v.def, s, old) && Time.frameCount % 240 != 0) return old; var r = new Unity.Mathematics.Random(77); Vector3 me = g.FromHere(v), best = me; float least = float.MaxValue; Vector3 centre = s != null ? s.Centre : Vector3.zero;
            for (int i = 0; i < 260; i++) { Vector3 p = centre + (Vector3)r.NextFloat3Direction() * distance; if (s != null && !Tactical.Visible(v.def, s, p) || p.magnitude < 130) continue; float cost = FireArc.Guns(v.def, v.systems, p) * 400 + Vector3.Distance(p, me) * 0.35f; if (cost < least) { least = cost; best = p; } } if (s != null) spots[s] = best; return best;
        }

        // She turns with whoever circles her. Without an effect for a while a pilot goes closer, where the way round is shorter, and picks something else.
        HullSystem worked; float workedLeft, workedSince; int stalls; readonly Dictionary<HullSystem, float> pause = new Dictionary<HullSystem, float>();
        bool Paused(HullSystem s) => pause.TryGetValue(s, out var t) && Time.time < t;
        void Progress(HullSystem s)
        {
            if (s != worked || s.Condition < workedLeft - 0.02f) { if (s != worked) stalls = 0; worked = s; workedLeft = s.Condition; workedSince = Time.time; return; }
            if (Time.time - workedSince < 25) return; stalls++; workedSince = Time.time; pause[s] = Time.time + 40; spots.Remove(s); Debug.Log($"[HS]   no effect on the {s.mount.id} for 25 s: closer, or something else first");
        }

        /// <summary>One frame against a large ship: go to the spot, around the hull if need be, keep the nose on the picked system, fire.</summary>
        void AssaultTick(Vessel v, HullSystem s, bool fire = true, float distance = 420)
        {
            if (s != null) { Progress(s); if (stalls % 2 == 1) distance = 220; } var me = g.ship; if (g.Locked != v) g.Lock(v); if (s != null && g.Picked != s && s.detail > 0) g.Pick(s); if (g.tools.tool != Tool.Guns) next.tool = 1; Vector3 local = g.FromHere(v), spot = Spot(v, s, distance), goal = spot; if (FireArc.Masked(v.def.collision, local, spot)) { goal = local + spot; if (goal.magnitude < 60) goal = Vector3.Cross(local, Vector3.forward); goal = goal.normalized * Mathf.Max(420, distance); }
            Vector3 to = v.ship.transform.TransformPoint(goal) - me.transform.position; float far = to.magnitude; Vector3 aim = s != null && g.LeadValid ? g.LeadPoint : g.AimAt(v); bool sees = s == null || Tactical.Visible(v.def, s, local); if (far > 650 || !sees) { float a = Aim(to), want = a > 60 ? 0.3f : 1; next.throttle = Mathf.Abs(me.throttle - want) < 0.03f ? 0 : Mathf.Sign(want - me.throttle); next.boost = a < 15 && far > 900 && me.boostCharge > 0.25f; next.fire = false; next.move = Vector2.zero; next.vertical = 0; return; }
            float off = Aim(aim - me.transform.position); Vector3 drift = me.transform.InverseTransformDirection(to + (Vector3)v.velocity * 1.2f); float push = Mathf.Clamp(drift.z / 240, -0.6f, 0.8f); next.boost = false; next.throttle = Mathf.Abs(me.throttle - push) < 0.03f ? 0 : Mathf.Sign(push - me.throttle); next.move = new Vector2(Mathf.Clamp(drift.x / 60, -1, 1), 0); next.vertical = Mathf.Clamp(drift.y / 60, -1, 1); next.fire = fire && sees && off < 5 && Vector3.Distance(aim, me.transform.position) < 1500;
        }

        IEnumerator Shoot(Vessel v, HullSystem s, float timeout) { float end = Time.time + timeout; while (Time.time < end && v.Alive && s.Working && !g.Down) { var pest = Threat(1500); if (pest != null && pest.systems == null) FightTick(pest); else AssaultTick(v, s); yield return null; } Rest(); }
        IEnumerator ScanShip(Vessel v, float timeout = 60) { g.Lock(v); yield return null; float end = Time.time + timeout; next.scan = true; yield return null; yield return null; while (Time.time < end && g.tools.scanning == ScanKind.Ship && v.Alive) { Aim(WorldSpace.ToLocal(v.position) - g.ship.transform.position); yield return null; } }
        static string Sum(ShipSystems y) => $"guns {y.Count(SystemKind.Turret)}/{y.Fitted(SystemKind.Turret)}, engines {y.Count(SystemKind.Engine)}/{y.Fitted(SystemKind.Engine)}, vents {y.Count(SystemKind.Vent)}/{y.Fitted(SystemKind.Vent)}, sensors {y.Count(SystemKind.Sensor)}/{y.Fitted(SystemKind.Sensor)}, shields {y.Count(SystemKind.Shield)}/{y.Fitted(SystemKind.Shield)}";
        /// <summary>Puts one large ship ahead, alone. calm: it does not care.</summary>
        Vessel Bring(string id, bool calm) { var v = g.DevSpawn(id, Side.Pirate, 1, !calm); if (calm) { v.job = Job.Scripted; v.phase = Phase.Holding; v.holdFire = true; } return v; }
        IEnumerator Away() { Rest(); foreach (var v in g.traffic.all.Where(v => v.def.Capital).ToArray()) g.traffic.Remove(v); spots.Clear(); yield return Calm(); g.ship.state.velocity = 0; }

        IEnumerator Warships()
        {
            if (stage == 1) { yield return AfterWar(); yield break; }
            next.any = true; yield return Wait(1.5f); g.save.lastDock = "kessler7"; g.traffic.Raids = false; g.ReturnToDock(); yield return Wait(1.5f); g.DevCredits(200000); g.DevShip("shrike"); g.SwitchShip("shrike"); yield return Wait(2); foreach (var (m, id) in new[] { ("wing_p", "turret_p2"), ("wing_s", "turret_mk2"), ("shield", "shield_m1"), ("shield_2", "armour_a2"), ("utility_2", "recovery_r1") }) { g.DevModule(g.assets.Module(id)); var r = g.InstallModule(m, g.assets.Module(id)); if (r != FitResult.Ok) Check("Fits " + id, false, r.ToString()); }
            Check("Ready with equipment any port sells", g.ship.def.id == "shrike" && g.fighter.Body.shieldMax > 300, Shape); if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } yield return Depart(); yield return ClearOf(1500); var from = g.ship.WorldPosition; g.ship.Teleport(from + new double3(0, 26000, 52000), Quaternion.identity); yield return Wait(2);
            if (Part("scan")) yield return Reading(); if (Part("blind")) yield return BlindSides(); if (Part("parts")) yield return Parts();
            foreach (var goal in new[] { Objective.Propulsion, Objective.Sensors, Objective.Weapons, Objective.Destroy }) if (Part(goal.ToString().ToLowerInvariant())) yield return Hired(goal);
            g.Save(); conflict = JsonUtility.ToJson(g.save); stage = 1; reloading = true; Application.logMessageReceived -= OnLog; g.Reload();
        }

        /// <summary>The readout is made from what is fitted, and a better scanner sees more from the same place.</summary>
        IEnumerator Reading()
        {
            yield return Away(); var v = Bring("palisade", true); yield return WaitFor(() => v.ship, 5); yield return Wait(1); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(0.5f); yield return Shot("war-01-palisade"); g.rig.mode = ViewMode.Cockpit; float end = Time.time + 60; while (Time.time < end && Vector3.Distance(v.ship.transform.position, g.ship.transform.position) > 1700) { AssaultTick(v, null, false, 1500); yield return null; } Rest(); next.brake = true; yield return Wait(2); next.brake = false;
            float t0 = Time.time; yield return ScanShip(v); int one = v.systems.all.Count(s => s.detail > 0), named = v.systems.all.Count(s => s.detail > 1); float slow = Time.time - t0; Debug.Log("[HS] S1: " + g.hud.LastMessage); yield return Shot("war-02-scan-s1"); foreach (var s in v.systems.all) s.detail = 0; g.DevModule(g.assets.Module("scanner_s3")); FitAway("utility", "scanner_s3"); t0 = Time.time; yield return ScanShip(v); float quick = Time.time - t0; int three = v.systems.all.Count(s => s.detail > 1); var lines = Tactical.Readout(v.def, v.systems); Debug.Log("[HS] S3: " + string.Join(" ", lines)); yield return Wait(0.5f); yield return Shot("war-03-scan-s3");
            Check("A simple scanner finds part of the hardware", one > 2 && one < v.systems.all.Count && named < three, $"{one} of {v.systems.all.Count} found, {named} identified, {slow:0.0} s"); Check("A deep scanner reads the whole ship, faster per system", three == v.systems.all.Count && quick / three < slow / one, $"{three} identified in {quick:0.0} s"); Check("The companion lists what is really fitted", lines.Any(l => l.Contains("heavy")) && g.hud.PartsText.Split('\n').Length >= three, string.Join(" ", lines)); next.system = true; yield return null; yield return null; Check("One key picks a system", g.Picked != null && g.hud.LockText != "", g.Picked == null ? "none" : Tactical.Name(v.def, g.Picked));
        }
        /// <summary>The playtest changes scanners in space, which only a port allows a player.</summary>
        void FitAway(string mount, string id) { var hw = g.ship.hardware; hw.Remove(hw.Mount(mount)); hw.Install(hw.Mount(mount), g.assets.Module(id)); }

        /// <summary>Counts what hits the ship in front of the guns and under the belly, same ship, same distance, same time.</summary>
        IEnumerator BlindSides()
        {
            yield return Away(); var v = Bring("harrow", false); yield return WaitFor(() => v.ship, 5); IEnumerator Stay(Vector3 at, float seconds, System.Action<float, int> done) { float lost = 0, last = 0, end = Time.time + 40 + seconds, there = 0; int guns = 0, n = 0; double3 was = 0; while (Time.time < end && there < seconds && !g.Down && v.Alive) { Vector3 to = v.ship.transform.TransformPoint(at) - g.ship.transform.position; if (to.magnitude > 220) { float a = Aim(to); next.throttle = g.ship.throttle < 0.97f ? 1 : 0; next.boost = a < 20 && to.magnitude > 700; } else { /* keeps its place beside her, and has the speed that goes with it: gunners aim ahead of what they see moving */ double3 here = v.position + (double3)(float3)(v.ship.transform.rotation * at); there += Time.deltaTime; var me = g.ship; me.transform.SetPositionAndRotation(WorldSpace.ToLocal(here), Quaternion.LookRotation(v.ship.transform.position - me.transform.position)); me.state.rotation = me.transform.rotation; me.state.angularVelocity = 0; me.state.velocity = n > 0 && Time.deltaTime > 0 ? (float3)(here - was) / Time.deltaTime : v.velocity; was = here; guns += FireArc.Guns(v.def, v.systems, at); n++; } float now = g.fighter.Body.hull + g.fighter.Body.shield; if (there > 0) lost += Mathf.Max(0, last - now); last = now; if (g.fighter.Body.Strength < 0.4f) { g.DevHeal(); last = g.fighter.Body.hull + g.fighter.Body.shield; } yield return null; } Rest(); done(lost, n == 0 ? 0 : guns / n); }
            float front = 0, below = 0; int gf = 0, gb = 0; yield return Stay(new Vector3(0, 160, 480), 20, (l, k) => { front = l; gf = k; }); yield return Shot("war-04-in-front"); g.DevHeal(); g.ship.Teleport(v.position + (double3)(float3)(v.ship.transform.rotation * new Vector3(0, -500, 40)), Quaternion.identity); yield return Stay(new Vector3(0, -500, 40), 20, (l, k) => { below = l; gb = k; }); yield return Shot("war-05-below"); Check("In front of the guns it hurts, under the belly it does not", gf >= 3 && gb == 0 && front > 60 && below < front * 0.15f, $"in front {gf} guns bear and take {front:0} points in 20 s, below {gb} guns and {below:0} points");
        }

        /// <summary>Shoots one system of each kind on a ship that fights back, and looks at what it can do afterwards.</summary>
        IEnumerator Parts()
        {
            yield return Away(); var v = Bring("harrow_refit", false); yield return WaitFor(() => v.ship, 5); g.DevReadAll(); var y = v.systems; float shield = v.body.shieldMax; int frames = Time.frameCount; float began = Time.time, worst = 0; bool pictured = false; foreach (var kind in new[] { SystemKind.Shield, SystemKind.Turret, SystemKind.Vent, SystemKind.Sensor, SystemKind.Engine })
            {
                var s = y.all.Where(x => x.kind == kind && x.Working).OrderBy(x => FireArc.Guns(v.def, y, Spot(v, x, 420))).First(); float thrust = y.Thrust, power = y.Power, track = y.Tracking; float t0 = Time.time, end = Time.time + 150; while (Time.time < end && v.Alive && s.Working && !g.Down) { AssaultTick(v, s); worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (g.fighter.Body.Strength < 0.3f) g.DevHeal(); if (!pictured && next.fire && s.Condition < 0.6f) { pictured = true; yield return Shot("war-06-aimed-fire"); } yield return null; } Rest();
                bool changed = kind switch { SystemKind.Shield => v.body.shieldMax < shield * 0.5f, SystemKind.Turret => !s.module.online, SystemKind.Vent => y.Power < power - 0.1f, SystemKind.Sensor => y.Tracking < track - 0.1f, _ => y.Thrust < thrust - 0.1f }; Check($"Shoots out a {kind.ToString().ToLowerInvariant()}, and it matters", !s.Working && changed && v.Alive, $"{Tactical.Name(v.def, s)} in {Time.time - t0:0} s, thrust {y.Thrust * 100:0}%, power {y.Power * 100:0}%, tracking {y.Tracking * 100:0}%, shield {v.body.shieldMax:0}, hull {v.body.HullShare * 100:0}%"); yield return Shot("war-07-lost-" + kind.ToString().ToLowerInvariant());
            }
            Debug.Log($"[HS] Warship fight: {(Time.frameCount - frames) / Mathf.Max(1, Time.time - began):0} fps on average, worst frame {worst * 1000:0} ms, on {SystemInfo.graphicsDeviceName}"); foreach (var s in y.all.Where(s => s.kind == SystemKind.Engine && s.Working).ToArray()) yield return Shoot(v, s, 120); if (v.Alive && v.ship) { var turn0 = v.heading; yield return Wait(8); Check("Without engines it hardly moves or turns", v.Alive && y.Thrust == 0 && Quaternion.Angle(turn0, v.heading) < 12, $"{Quaternion.Angle(turn0, v.heading):0.0} degrees in 8 s, {math.length(v.velocity):0.0} m/s; {Sum(y)}"); } yield return Away();
        }

        IEnumerator Hired(Objective goal)
        {
            yield return Away(); var c = g.DevContract(ContractKind.Warship, goal); if (c == null) { Check($"Warship contract: {goal}", false, "none on the board"); yield break; } long was = g.save.credits; int hulks = g.save.hulkSerial, heals = 0; g.ship.Teleport(c.Place + new double3(0, 1500, -9000), Quaternion.identity); yield return Wait(1); float end = Time.time + 480; Vessel v = null; string last = ""; float began = Time.time, report = 0; g.fx.HitsWith.Clear();
            while (Time.time < end && c.Open && !g.Down)
            {
                var step = g.Step(c); if (step.key != last) { last = step.key; Debug.Log($"[HS]   {step.text}: {step.detail}"); } v = g.missions.Prize(c) ?? v; if (v == null || !v.ship || !v.Alive || v.holdFire) { Rest(); if (v == null || !v.ship) { Aim(g.DirectionTo(step.target ?? g.target)); next.throttle = g.ship.throttle < 0.97f ? 1 : 0; } yield return null; continue; }
                if (v.systems.all.All(s => s.detail == 0) && Vector3.Distance(v.ship.transform.position, g.ship.transform.position) < 2600) { yield return ScanShip(v, 25); foreach (var s in v.systems.all.Where(s => s.detail == 0)) s.detail = 1; } if (g.fighter.Body.Strength < 0.25f) { g.DevHeal(); heals++; }
                if (Time.time > report) { report = Time.time + 15; var t = Threat(1600); Debug.Log($"[HS]   {Time.time - began:0} s: hull {v.body.HullShare * 100:0}%, shield {v.body.shield:0}, {Sum(v.systems)}; {Vector3.Distance(v.ship.transform.position, g.ship.transform.position):0} m, on {(t == null ? "nobody" : t.name)}, picked {(g.Picked == null ? "the hull" : Tactical.Name(v.def, g.Picked))}, {g.fx.HitsWith.Values.Sum()} hits, capacitor {g.fighter.Body.energy:0}, {g.tools.Blocked}"); } var pest = Threat(1600); if (pest != null && pest.systems == null) { FightTick(pest); yield return null; continue; } var kind = goal == Objective.Propulsion ? SystemKind.Engine : goal == Objective.Sensors ? SystemKind.Sensor : SystemKind.Turret; var part = v.systems.all.Where(s => s.Working && s.kind == (v.systems.Count(SystemKind.Shield) > 0 && goal != Objective.Sensors ? SystemKind.Shield : kind)).OrderBy(s => Paused(s) ? 1 : 0).ThenBy(s => s == g.Picked ? 0 : 1).ThenBy(s => FireArc.Guns(v.def, v.systems, s.Centre * 4)).FirstOrDefault(); if (part != null && Paused(part) && goal != Objective.Sensors) part = v.systems.all.FirstOrDefault(s => s.Working && s.kind == SystemKind.Engine && !Paused(s)) ?? part; AssaultTick(v, part); yield return null;
            }
            Rest(); yield return Wait(1); yield return Shot("war-1" + (int)goal + "-" + goal.ToString().ToLowerInvariant()); Check($"Warship contract: {goal}", c.state == ContractState.Completed && g.save.credits >= was + c.reward && !Contracts.Complete(g.save, g.assets, c, "again"), $"{g.Describe(c)} ({g.assets.Npc(c.vessel).displayName}), {c.state}, {c.note}, {c.reward} credits in {Time.time - began:0} s, restored {heals} times; {(v == null ? "" : Sum(v.systems))}; {Shape}"); if (goal == Objective.Propulsion || goal == Objective.Sensors) Check("The crew leaves the ship in one piece", g.save.hulkSerial > hulks && g.save.hulks.Last().intact && g.save.hulks.Last().modules.Length > 0, string.Join(", ", g.save.hulks.Last().modules));
            if (goal == Objective.Propulsion) yield return Plunder();
        }

        /// <summary>Takes a gun off the abandoned ship and mounts it.</summary>
        IEnumerator Plunder()
        {
            var h = g.save.hulks.LastOrDefault(x => x.modules.Length > 0); var w = h == null ? null : g.world.wrecks.Find(x => x.def.id == h.id); if (w == null) { Check("Equipment that was spared can be recovered", false, "no wreck"); yield break; } if (g.ship.cruise != CruiseState.Off) next.cruise = true; g.SetTarget(w.target ?? g.target); yield return WaitFor(() => w.Shown, 10); Salvage.Discover(g.save, w.def).scanned = true; var l = w.loot.Where(x => x.find.module && x.find.module.role == ModuleRole.Turret && x.find.module.size == MountSize.Medium).OrderBy(x => Vector3.Distance(x.root.position, g.ship.transform.position)).FirstOrDefault(); if (l == null) { Check("Equipment that was spared can be recovered", false, "no gun left"); yield break; }
            // from outside, straight at it: never through the hull
            Vector3 outside = (l.home - w.def.items.Aggregate(Vector3.zero, (a, b) => a + b.position) / w.def.items.Length); outside.z *= 0.1f; outside = outside.normalized; g.ship.Teleport(w.position + (double3)(float3)(w.transform.rotation * (l.home + outside * 160)), Quaternion.LookRotation(w.transform.rotation * -outside)); yield return Wait(1); next.tool = 3; yield return null; int stores = g.save.stores.Count, left = w.loot.Count; yield return Approach(() => l.root ? l.root.position : g.ship.transform.position, 66, 30); yield return Shot("war-20-plunder"); float end = Time.time + 60; while (Time.time < end && w.loot.Count == left) { if (l.root) Aim(l.root.position - g.ship.transform.position); next.fire = true; yield return null; } next.fire = false; yield return null; Check("Equipment that was spared can be recovered", g.save.stores.Count == stores + 1 && g.save.stores.Any(s => s.module == l.find.module.id), $"{l.find.Name}; {g.hud.LastMessage}"); g.Save(); Check("What was taken is gone from the wreck", !Salvage.Left(g.save, w.def).Any(f => f.index == l.find.index), $"{Salvage.Left(g.save, w.def).Count} left");
        }

        IEnumerator AfterWar()
        {
            var was = JsonUtility.FromJson<SaveData>(conflict); var now = g.save; was.hulks.RemoveAll(h => h.expires < now.clock); /* old wrecks are cleared away on loading */ Check("Loading keeps contracts, wrecks and captured equipment", Differs(was, now) == null && now.contracts.Count(c => c.kind == ContractKind.Warship && c.state == ContractState.Completed) == was.contracts.Count(c => c.kind == ContractKind.Warship && c.state == ContractState.Completed) && now.hulks.Count == was.hulks.Count && now.hulks.Zip(was.hulks, (a, b) => a.modules.SequenceEqual(b.modules)).All(x => x) && now.stores.Count == was.stores.Count, $"{now.hulks.Count} wrecks, {string.Join(", ", now.stores.Select(s => s.module))}; {Differs(was, now) ?? "nothing lost"}"); foreach (var c in now.contracts.Where(c => c.kind == ContractKind.Warship && !c.Open)) if (Contracts.Complete(now, g.assets, c, "again")) Check("A finished contract cannot be paid again", false, c.id);
            next.any = true; g.traffic.Raids = false; g.ReturnToDock(); yield return Wait(2); var gun = now.stores.Select(s => g.assets.Module(s.module)).FirstOrDefault(m => m && m.id.StartsWith("turret_w") && m.size == MountSize.Medium); if (gun) { var r = g.InstallModule("wing_s", gun); yield return Wait(1); g.rig.mode = ViewMode.Chase; Check("A captured gun works on the own ship", r == FitResult.Ok && g.ship.turrets.Any(t => t.Weapon == gun.defaultComponents[0]), $"{gun.displayName}: {r}"); } else Check("A captured gun works on the own ship", false, "none in the store"); yield return Shot("war-30-captured-gun");
        }
    }
}
