using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

using Security = HumanityScattered.Combat.Security;
using Task = HumanityScattered.Combat.Task;

namespace HumanityScattered.Dev
{
    /// <summary>
    /// Silent running, played through the same input as a person's: a loud and a quiet approach to the same ship, a whole
    /// retrieval contract from the first scan to the payment, a visit that goes wrong, one that is given up, an abandoned
    /// freighter with a saved game in the middle, and sabotage.
    /// </summary>
    public sealed partial class AutoPlaytest
    {
        Boarding B => g.boarding; Infiltration R => g.boarding.Rules; static string mission;
        string Quietness => $"signature {g.hiding.now.Total:0.0}, watcher {(g.hiding.Closest == null ? "nobody" : g.hiding.Closest.name + " " + g.hiding.State + $" {g.hiding.Level * 100:0}%")}";

        // ---- flying unseen ----
        /// <summary>Flies to a point beside another ship and stops there.</summary>
        IEnumerator Creep(System.Func<Vector3> point, float near, float timeout, System.Func<bool> stop = null)
        {
            var s = g.ship; float end = Time.time + timeout; while (Time.time < end && !g.Down && stop?.Invoke() != true)
            {
                Vector3 to = point() - s.transform.position; float d = to.magnitude; if (d < near && s.Speed < 12) break; float a = Aim(to), want = d < near ? 0 : a > 25 ? 0.05f : Mathf.Clamp(d / 420, 0.08f, 1); next.throttle = Mathf.Abs(s.throttle - want) < 0.03f || s.throttle >= PlayerShip.QuietThrottle - 0.01f && want > s.throttle && s.quiet ? 0 : Mathf.Sign(want - s.throttle); yield return null;
            }
            next.throttle = 0; yield return Throttle(0);
        }
        /// <summary>Until a ship that was chasing somebody has stopped and does not turn any more.</summary>
        IEnumerator AtRest(Vessel v) { float end = Time.time + 90; while (Time.time < end) { var p = v.position; var q = v.heading; yield return Wait(2); if (v.cruise <= 0 && math.distance(p, v.position) < 2 && Quaternion.Angle(q, v.heading) < 1) yield break; } Debug.Log($"[HS]   {v.name} does not come to rest: {v.phase}"); }
        BoardingPoint PortOf(Vessel v) => B.Points().Where(p => p.vessel == v).OrderBy(p => Vector3.Distance(p.WorldEnd, g.ship.transform.position)).FirstOrDefault();
        Vector3 Beside(Vessel v, float metres) { var m = v.def.mounts.First(x => x.defaultModule && x.defaultModule.role == ModuleRole.Port); return v.ship.transform.TransformPoint(Boarding.Mouth(m) + Boarding.Outward(m) * metres); }

        /// <summary>From wherever the ship is to the port: quiet, on the side of the port, and only as fast as it stays unseen.</summary>
        IEnumerator Alongside(Vessel v)
        {
            if (!g.ship.quiet) { next.quiet = true; yield return null; yield return null; } foreach (float m in new[] { 1100f, 420f, 120f }) yield return Creep(() => Beside(v, m), m * 0.3f, 90, () => v.watch.state == Alertness.Detected); if (v.watch.state == Alertness.Detected) yield break;
            if (!v.portSeen) { yield return ScanShip(v, 20); if (!v.portSeen) yield return ScanShip(v, 20); } yield return Creep(() => Beside(v, 90), 40, 30); yield return WaitFor(() => B.Near != null && B.Block(B.Near) == null, 6); next.dock = true; float t0 = Time.time; yield return null; yield return null; string began = B.Progress; yield return WaitFor(() => B.Sealed || B.State == BoardState.None, 40); if (!B.Sealed) Debug.Log($"[HS]   docking: {began} at first, after {Time.time - t0:0.0} s {B.Progress}; {B.Distance:0} m, {B.Block(B.Near)}");
        }

        /// <summary>Scans until the port is known, out of the ship's sight.</summary>
        IEnumerator Reconnoitre(Vessel v, float metres) { g.Lock(v); yield return Creep(() => Beside(v, metres), 260, 90); for (int i = 0; i < 30 && !v.portSeen; i++) { if (g.tools.scanning == ScanKind.None) yield return ScanShip(v, 20); yield return null; } }

        // ---- on foot in another ship ----
        /// <summary>Writes down when the guards change their mind, where, and who it was.</summary>
        IEnumerator Journal() { var was = Security.Calm; while (true) { var r = R; if (r != null && r.state != was) Debug.Log($"[HS]   {Time.time:0} s: {was} > {r.state} at {Feet}, seen by {string.Join(", ", r.cameras.Select((c, i) => (c.sees, n: "camera " + i)).Concat(r.drones.Select((d, i) => (d.sees, n: $"guard {i} at {d.at}, looking {d.yaw:0}"))).Where(x => x.sees).Select(x => x.n))}"); was = r?.state ?? Security.Calm; yield return null; } }
        Vector3 Feet => B.InPlace;
        bool Watched(Vector3 at, float ahead) { foreach (var c in R.cameras) { float yaw = c.yaw; if (R.CameraSees(c, at)) return true; c.yaw = Mathf.LerpUnclamped(before.TryGetValue(c, out float was) ? was : yaw, yaw, 1 + ahead / 0.25f); bool soon = R.CameraSees(c, at); c.yaw = yaw; if (soon) return true; } foreach (var d in R.drones) if (R.DroneSees(d, at)) return true; return false; }
        readonly Dictionary<Infiltration.Camera, float> before = new Dictionary<Infiltration.Camera, float>(); float beforeAt;
        void Remember() { if (R == null || Time.time < beforeAt) return; beforeAt = Time.time + 0.25f; foreach (var c in R.cameras) before[c] = c.yaw; }

        /// <summary>Walks through the rooms to a place, opens what is locked on the way, and waits while somebody looks.</summary>
        IEnumerator Sneak(Vector3 to, float timeout = 90, bool careful = true)
        {
            float end = Time.time + timeout, patience = 0; while (B.Sealed && Time.time < end && !R.Caught)
            {
                Vector3 me = Feet; if (new Vector2(to.x - me.x, to.z - me.z).magnitude < 0.3f) break; var way = R.Route(me, to, false) ?? R.Route(me, to, false, d => true); /* open doors first */ if (way == null || way.Count == 0) { Debug.Log($"[HS]   no way from {me} to {to}"); break; } Vector3 step = way[0]; if (Vector3.Distance(step, me) < 0.2f && way.Count > 1) step = way[1];
                // a shut lock on this leg?
                var lockd = R.doors.FirstOrDefault(d => !d.unlocked && Vector3.Distance(new Vector3(d.plan.x, 0, d.plan.z), new Vector3(me.x, 0, me.z)) < 1.35f && Between(d, me, step)); if (lockd != null) { yield return Use(new Vector3(lockd.plan.x, 1.2f, lockd.plan.z) + (lockd.plan.across ? new Vector3(0.3f * Mathf.Sign(me.x - lockd.plan.x), 0, 0) : new Vector3(0, 0, 0.3f * Mathf.Sign(me.z - lockd.plan.z))), "Bypass", 14); if (!lockd.unlocked) patience += 1; if (patience > 40) break; continue; }
                Remember(); Vector3 dir = new Vector3(step.x - me.x, 0, step.z - me.z); float far = dir.magnitude; dir /= Mathf.Max(0.01f, far); if (careful && patience < 14 && !Watched(me, 0) && (Watched(me + dir * Mathf.Min(far, 0.7f), 0.4f) || Watched(me + dir * Mathf.Min(far, 1.4f), 0.8f))) { patience += Time.deltaTime; next.move = Vector2.zero; yield return null; continue; }
                Vector3 p = BoardedShip.ToShip(step, g.ship.def); Vector3 q = new Vector3(p.x - g.walker.position.x, 0, p.z - g.walker.position.z); float turn = Mathf.DeltaAngle(g.walker.yaw, Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg); next.look = new Vector2(Mathf.Clamp(turn, -6, 6) / 2.1f, 0); next.move = Mathf.Abs(turn) < 25 ? new Vector2(0, Mathf.Clamp(q.magnitude * 3, 0.25f, 1)) : Vector2.zero; yield return null;
            }
            next.move = Vector2.zero; yield return null;
        }
        static bool Between(Infiltration.Door d, Vector3 me, Vector3 step) { float a = d.plan.across ? me.x - d.plan.x : me.z - d.plan.z, b = d.plan.across ? step.x - d.plan.x : step.z - d.plan.z; return a * b < 0 || Mathf.Abs(b) < 0.7f; }

        /// <summary>Looks at a thing, presses the use key, and stays until the work is done.</summary>
        IEnumerator Use(Vector3 at, string label, float seconds)
        {
            next.move = Vector2.zero; yield return LookAt(BoardedShip.ToShip(at, g.ship.def)); yield return null; yield return null; if (g.Prompt == null || !g.Prompt.Contains(label)) { Debug.Log($"[HS]   wanted '{label}', prompt is '{g.Prompt}' at {Feet}"); yield break; } next.interact = true; yield return null; yield return null; float end = Time.time + seconds; while (Time.time < end && B.Sealed && R.Doing != Task.None) yield return null; yield return null;
        }

        /// <summary>Goes in one piece to a place, at a moment when nobody will be looking on the way: what a person does who has watched the cones for a while.</summary>
        IEnumerator Dash(Vector3 to, float timeout = 40)
        {
            float start = Time.time, allowed = 0.12f; while (B.Sealed && !R.Caught && Time.time - start < timeout)
            {
                var way = R.Route(Feet, to, false) ?? R.Route(Feet, to, false, d => true); if (way == null) break; float t = 0.2f, seen = 0; Vector3 at = Feet; foreach (var leg in way) { Vector3 q = new Vector3(leg.x, 0, leg.z); at.y = 0; t += 0.12f; while ((q - at).magnitude > 0.02f) { at = Vector3.MoveTowards(at, q, 0.2f); t += 0.1f; if (R.WillSee(at, t)) seen += 0.1f; } } for (int i = 1; i < 6; i++) if (R.WillSee(at, t + i * 0.2f)) seen += 0.2f;
                allowed = Time.time - start > 25 ? 0.6f : Time.time - start > 14 ? 0.35f : 0.12f; if (seen <= allowed) break; for (float e = Time.time + 0.2f; Time.time < e;) yield return null;
            }
            yield return Sneak(to, 14, false);
        }
        /// <summary>Waits for a good moment, walks until right below a camera, and covers it.</summary>
        IEnumerator Blindfold(int index, Vector3 wait)
        {
            yield return Sneak(wait, 40); var c = R?.cameras[index]; if (c == null) yield break; Vector3 at = c.plan.at; var room = B.Inside.layout.RoomAt(at).Value.Centre; Vector3 below = new Vector3(at.x + Mathf.Sign(room.x - at.x) * 0.2f, 0, at.z + Mathf.Sign(room.z - at.z) * 0.65f);
            yield return Dash(below); yield return Use(at, "Cover", 4); Debug.Log($"[HS]   camera {index} covered: {c.covered}, {(B.Sealed ? $"{R.state} {R.level * 100:0}%, at {Feet}" : "thrown out")}");
        }
        /// <summary>Gets behind a guard and pulls its breaker. A standing one is reached beside the wall at its back, one on its round is followed.</summary>
        IEnumerator SwitchOff(int index)
        {
            var d = R?.drones[index]; if (d == null) yield break; bool still = d.plan.path.Length == 1; if (still) { var room = B.Inside.layout.RoomAt(d.at).Value.Centre; yield return Dash(new Vector3(d.at.x + Mathf.Sign(room.x - d.at.x) * 0.1f, 0, d.at.z + Mathf.Sign(d.at.z - room.z) * 0.6f)); }
            else { for (float e = Time.time + 60; Time.time < e && B.Sealed && !(d.leg == 1 && d.pause <= 0 && d.at.z > 9.6f && d.at.z < 13);) yield return null; }
            for (float e = Time.time + 25; Time.time < e && B.Sealed && d.On;)
            {
                if (R.Behind(d, Feet)) { yield return Use(d.at, "breaker", 3); continue; } if (still) { yield return null; continue; }
                Vector3 back = d.at - Quaternion.Euler(0, d.yaw, 0) * Vector3.forward * 0.9f; back.y = 0; yield return Sneak(back, 0.5f, false);
            }
            Debug.Log($"[HS]   {Time.time:0} s: guard {index} switched off: {!d.On}, for {d.offFor:0} s, {(B.Sealed ? $"{R.state} {R.level * 100:0}%, at {Feet}" : "thrown out")}");
        }
        /// <summary>Opens a lock and stays on this side of it.</summary>
        IEnumerator Unlock(string id, Vector3 from) { yield return Sneak(from, 60); var d = R?.doors.FirstOrDefault(x => x.plan.id == id); if (d == null || d.unlocked) yield break; Vector3 to = (from - d.plan.At).normalized * 0.3f; yield return Use(new Vector3(d.plan.x, 1.2f, d.plan.z) + new Vector3(to.x, 0, to.z), "Bypass", 14); }

        /// <summary>Out of the seat, through the hatch and the sleeve, into the airlock.</summary>
        IEnumerator Cross()
        {
            var d = g.ship.def; if (g.Seated) { next.interact = true; yield return Wait(1.3f); } float hx = d.hatchPosition.x, hz = d.hatchPosition.z; yield return WalkTo(0, d.standUpPosition.z - 1.2f); yield return WalkTo(0, hz, 10); yield return WalkTo(hx + 1.35f, hz); yield return LookAt(new Vector3(hx + 0.23f, 1.15f, hz)); yield return null; if (g.ship.hatchTarget < 1) next.interact = true; yield return WaitFor(() => B.Open, 8); yield return WalkInside(0, 2.6f, 16);
        }
        IEnumerator WalkInside(float x, float z, float timeout) { var p = BoardedShip.ToShip(new Vector3(x, 0, z), g.ship.def); yield return WalkTo(p.x, p.z, timeout); }
        /// <summary>Back through the sleeve and into the seat.</summary>
        IEnumerator Return() { var d = g.ship.def; float hz = d.hatchPosition.z; if (B.Sealed && B.Aboard) { yield return Sneak(new Vector3(0, 0, 2.4f), 90); yield return WalkInside(0, 0.6f, 6); } yield return WalkTo(d.hatchPosition.x + 1.35f, hz, 16); yield return WalkTo(0, hz); yield return WalkTo(0, d.standUpPosition.z, 10); yield return LookAt(d.seatPosition + Vector3.up * 0.85f); yield return null; next.interact = true; yield return Wait(1.3f); }
        IEnumerator LetGo() { next.dock = true; yield return WaitFor(() => B.State == BoardState.None, 25); }
        Vector3 Front(Vector3 p) => InteriorKit.Front(B.Inside.layout, p);

        /// <summary>A contract of a kind, for a kind of ship if one is named; waits for a board that has it.</summary>
        Contract Order(ContractKind kind, string vessel = "")
        {
            var site = g.system.sites.First(s => s.Offers(ServiceKind.Mercenary)); for (int i = 0; i < 60 && !Contracts.SecurityBoard(g.save, g.assets, site).Exists(x => x.kind == kind && (vessel == "" || x.vessel == vessel)); i++) g.save.clock += Contracts.BoardHours; return g.DevContract(kind);
        }
        /// <summary>To the place of a contract: a few kilometres out, on the side of the port. The flight there is what the other playtests check.</summary>
        IEnumerator Arrive(Contract c, System.Func<Vessel> find, float metres)
        {
            g.ship.Teleport(c.Place + new double3(0, 900, -9000), Quaternion.identity); yield return WaitFor(() => find() != null && find().ship, 12); yield return Wait(0.5f); var v = find(); if (v == null || !v.ship) yield break; Vector3 at = Beside(v, metres) + v.ship.transform.up * 260; g.ship.Teleport(WorldSpace.ToWorld(at), Quaternion.LookRotation(v.ship.transform.position - at)); yield return Wait(0.5f);
        }
        Vessel Hers(Contract c) => g.traffic.all.Find(v => v.contract == c.id && Boarding.Boardable(v));

        // ------------------------------------------------------------------ the run
        IEnumerator Stealth()
        {
            if (stage == 1) { yield return AfterStealth(); yield break; }
            StartCoroutine(Journal()); next.any = true; yield return Wait(1.5f); g.save.lastDock = "kessler7"; g.traffic.Raids = false; g.ReturnToDock(); yield return Wait(1.5f); g.DevCredits(200000); if (Part("broker")) { yield return GoAshore(); yield return Visit(ServiceKind.ShipBroker); yield return Shot("stealth-01-broker"); long had = g.save.credits; var got = g.Acquire("nightjar"); var again = g.Acquire("nightjar"); Check("Buys the infiltrator once", got == OwnershipResult.Ok && again == OwnershipResult.AlreadyOwned && had - g.save.credits == g.assets.Ship("nightjar").price, $"{got}, then {again}"); yield return Switch("nightjar"); yield return Visit(ServiceKind.Engineer); g.menus.ShowShelf("utility_2", "damper_e1"); yield return Wait(0.4f); yield return Shot("stealth-02-dampers"); yield return Leave(); yield return GoAboard(); }
            else { g.DevShip("nightjar"); g.SwitchShip("nightjar"); yield return WaitFor(() => g.ship.def.id == "nightjar" && g.hud.FadeLevel < 0.05f, 40); yield return Wait(1); if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } }
            foreach (var (m, id) in new[] { ("utility_2", "damper_e2"), ("utility_3", "damper_h1"), ("utility", "scanner_s2") }) { g.DevModule(g.assets.Module(id)); var r = g.InstallModule(m, g.assets.Module(id)); if (r != FitResult.Ok) Check("Fits " + id, false, r.ToString()); } Check("Flies the infiltrator", g.ship.def.id == "nightjar" && g.Seated, Shape); yield return Shot("stealth-03-cockpit"); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(0.6f); yield return Shot("stealth-04-nightjar"); g.rig.mode = ViewMode.Cockpit; yield return Depart(); yield return ClearOf(1500); g.ship.Teleport(g.ship.WorldPosition + new double3(0, 26000, 52000), Quaternion.identity); yield return Wait(2);
            if (Part("signature")) yield return Loudness(); if (Part("approach")) yield return Approaches(); if (Part("retrieval")) yield return Heist(); if (Part("caught")) yield return CaughtAndBack(); if (Part("sabotage")) yield return Saboteur(); if (Part("derelict")) yield return Abandoned();
            g.Save(); conflict = JsonUtility.ToJson(g.save); stage = 1; reloading = true; Application.logMessageReceived -= OnLog; g.Reload();
        }

        /// <summary>What makes the ship loud, one thing after the other.</summary>
        IEnumerator Loudness()
        {
            yield return Away(); if (g.shipFx.headlights) next.lights = true; yield return Throttle(1); yield return Wait(12); float full = g.hiding.now.Total, engine = g.hiding.now.engine; yield return Shot("stealth-05-loud"); next.boost = true; yield return Wait(1); float boosted = g.hiding.now.Total; next.boost = false; yield return Throttle(0); next.quiet = true; yield return null; yield return null; bool on = g.ship.quiet; float shield = g.fighter.Body.shield; yield return Wait(20); float still = g.hiding.now.Total; yield return Throttle(1); yield return Wait(4); float slow = g.hiding.now.Total, speed = g.ship.Speed; yield return Shot("stealth-06-silent"); bool down = g.fighter.Body.shield < 1; next.scan = true; yield return WaitFor(() => g.tools.scanning != ScanKind.None, 2); yield return WaitFor(() => g.tools.scanning == ScanKind.None, 10); float listening = g.hiding.now.sensors; next.quiet = true; yield return null; yield return null; yield return Wait(0.5f); next.scan = true; float scan = 0; for (float e = Time.time + 2; Time.time < e;) { scan = Mathf.Max(scan, g.hiding.now.sensors); yield return null; } yield return Throttle(0);
            Check("Every use of the ship shows, and silent running hides most of it", boosted > full && full > slow * 1.5f && slow >= still && still > 0, $"boost {boosted:0}, full throttle {full:0} ({engine:0} of it drive), silent at speed {slow:0.0}, silent and drifting {still:0.0}"); Check("Silent running costs speed, shield and active scanning", on && down && speed < g.ship.tuning.maxSpeed * 0.5f && listening == 0 && scan > 20 && !g.ship.quiet, $"{speed:0} m/s, shield {shield:0} to zero: {down}, scanner {listening:0} silent and {scan:0} active");
        }

        /// <summary>The same warship twice: loud from ahead, silent along the side with the port.</summary>
        IEnumerator Approaches()
        {
            yield return Away(); if (g.ship.quiet) next.quiet = true; var v = Bring("harrow", false); g.traffic.StandDown(v); v.job = Job.Scripted; v.phase = Phase.Holding; v.foe = null; v.watch.Reset(); yield return WaitFor(() => v.ship, 5); g.ship.Teleport(v.position + (double3)(float3)(v.ship.transform.rotation * new Vector3(0, 80, 7000)), Quaternion.LookRotation(-v.ship.transform.forward)); yield return Wait(0.5f); v.watch.Reset(); var states = new List<Alertness>(); double at = 0; g.traffic.Raids = true; float end = Time.time + 90; while (Time.time < end && v.watch.state != Alertness.Detected) { Aim(v.ship.transform.position - g.ship.transform.position); next.throttle = g.ship.throttle < 0.97f ? 1 : 0; if (states.Count == 0 || states.Last() != v.watch.state) { states.Add(v.watch.state); if (v.watch.state == Alertness.Investigating) yield return Shot("stealth-07-investigating"); } at = math.distance(v.position, g.ship.WorldPosition); yield return null; } states.Add(v.watch.state); Rest(); yield return Wait(1);
            Check("A loud approach is noticed step by step", states.SequenceEqual(new[] { Alertness.Undetected, Alertness.Suspicious, Alertness.Investigating, Alertness.Detected }) && at > 2 * Boarding.Reach, $"{string.Join(" > ", states)}, sure at {at:0} m, {Quietness}"); yield return Shot("stealth-08-detected"); yield return Wait(4); Check("Once she is sure, she fights", v.foe == g.fighter, v.phase.ToString()); g.traffic.Raids = false;
            // and out of her sight again
            g.DevHeal(); g.ship.Teleport(v.position + new double3(0, -9500, 0), Quaternion.LookRotation(Vector3.down)); if (!g.ship.quiet) next.quiet = true; float t0 = Time.time; yield return WaitFor(() => v.watch.state == Alertness.Undetected, 90); Check("She loses a ship that goes dark, after a while", v.watch.state == Alertness.Undetected && v.foe != g.fighter && Time.time - t0 > 8, $"{Time.time - t0:0} s, {v.phase}");
            g.DevHeal(); yield return AtRest(v); v.watch.Reset(); g.ship.Teleport(WorldSpace.ToWorld(Beside(v, 3600)), Quaternion.LookRotation(-v.ship.transform.right)); yield return Reconnoitre(v, 2300); string said = g.hud.LastMessage; yield return Wait(1); yield return Shot("stealth-09-coverage"); Check("A silent scan finds the port and what she watches, not the rooms", v.portSeen && v.eyesKnown && g.hud.PlanShown && B.Inside == null && !said.ToUpperInvariant().Contains("CHAMBER"), $"{said}; {Quietness}"); var worst = Alertness.Undetected; foreach (float m in new[] { 1100f, 420f, 120f }) yield return Creep(() => Beside(v, m), m * 0.3f, 90, () => { if (v.watch.state > worst) worst = v.watch.state; return worst == Alertness.Detected; }); yield return Shot("stealth-10-port");
            Check("The same ship does not find a silent one from the side", worst < Alertness.Detected && Vector3.Distance(g.ship.transform.position, Beside(v, 0)) < 200, $"worst {worst}, {Vector3.Distance(g.ship.transform.position, Beside(v, 0)):0} m from the port, {Quietness}"); yield return Away();
        }

        /// <summary>A whole contract: scan, creep up, dock, board, take the thing, leave unseen, get paid.</summary>
        IEnumerator Heist()
        {
            yield return Away(); var c = Order(ContractKind.Retrieval, "harrow"); if (c == null) { Check("Retrieval contract", false, "none on the board"); yield break; } Debug.Log($"[HS]   {g.Describe(c)}, {c.reward} credits"); var item = g.assets.Module(c.item); Vessel v = null; int tries = 0; while (tries < 4 && !B.Sealed && c.Open) { tries++; yield return Arrive(c, () => Hers(c), 3400); v = Hers(c); if (v == null) break; foreach (var q in g.traffic.all) q.watch.Reset(); if (!g.ship.quiet) next.quiet = true; yield return Wait(0.3f); g.DevHeal(); if (tries == 1) { yield return Reconnoitre(v, 2400); yield return Shot("stealth-11-recon"); } yield return Alongside(v); if (!B.Sealed) { Debug.Log($"[HS]   approach {tries}: {g.hud.LastMessage}; {Quietness}"); yield return LoseThem(); } }
            Check("Docks at a hostile ship without being found", B.Sealed && v != null && v.watch.state < Alertness.Detected, $"try {tries}, {Quietness}, {g.hud.LastMessage}"); if (!B.Sealed) yield break; g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(0.8f); yield return Shot("stealth-12-alongside"); g.rig.mode = ViewMode.Cockpit; yield return Cross(); var hatch = g.ship.transform.TransformPoint(g.ship.def.hatchPosition); var port = PortOf(v)?.WorldEnd ?? hatch; Check("The way inside is where the port is outside", B.Aboard && Vector3.Distance(hatch, port) < 12, $"at {Feet}, hatch {Vector3.Distance(hatch, port):0.0} m from the port"); yield return Shot("stealth-13-airlock"); Check("Nothing of the rooms was known before", R.state == Security.Calm && !g.Step(c).detail.Contains("service"), g.Step(c).text + ": " + g.Step(c).detail);
            var l = B.Inside.layout; yield return Sneak(new Vector3(0, 0, 6.2f), 40); yield return LookAt(BoardedShip.ToShip(new Vector3(-9, 1.4f, 6), g.ship.def)); yield return Shot("stealth-14-corridor"); yield return Sneak(new Vector3(0, 0, 10.6f), 60); yield return Shot("stealth-15-service"); Vector3 stand = new Vector3(l.cradle.x, 0, l.cradle.z - 1.15f); int eye = System.Array.FindIndex(l.cameras, k => l.RoomAt(k.at)?.kind == RoomKind.Chamber); if (eye >= 0) { yield return Unlock("service_in", new Vector3(0, 0, 11.7f)); yield return Blindfold(eye, new Vector3(0, 0, 10.8f)); } yield return Sneak(stand, 90); yield return LookAt(BoardedShip.ToShip(l.cradle, g.ship.def)); yield return Shot("stealth-16-cradle"); yield return Use(l.cradle, "Release", 9); yield return Use(l.cradle, "Lift", 4); Check("Disconnects the equipment and lifts it", B.Carrying == item, $"{B.Carrying?.displayName ?? "nothing"}, {R?.state}, {g.Prompt}"); if (!B.Carrying) { yield return Return(); yield return LetGo(); yield break; }
            var s0 = Feet; float w0 = Time.time; yield return Sneak(new Vector3(0, 0, 10.4f), 60); yield return Shot("stealth-17-carrying"); yield return Return(); Check("Carries it through the sleeve into the hold", B.Carrying == null && g.save.aboard.Exists(i => i.contract == c.id && i.module == c.item) && c.step == 1, $"{g.save.CargoUnits} of {g.ship.Capacity} units, {R?.state}, alarms {R?.alarms}"); int alarms = R?.alarms ?? 9; yield return LetGo(); Check("Lets go and drifts away unseen", !B.Busy && !g.ship.controlsLocked && (alarms > 0 || v.watch.state < Alertness.Detected), $"alarms {alarms}, {Quietness}"); yield return Shot("stealth-18-away");
            Vector3 off = (g.ship.transform.position - v.ship.transform.position).normalized; yield return Creep(() => v.ship ? v.ship.transform.position + off * 5200 : g.ship.transform.position, 700, 150); Check("Escapes with it", !g.Down && math.distance(v.position, g.ship.WorldPosition) > 4000 && c.Open, $"{math.distance(v.position, g.ship.WorldPosition):0} m, {Quietness}"); if (g.ship.quiet) next.quiet = true; yield return Wait(0.5f); var home = g.Step(c).target; long was = g.save.credits; Check("The journal leads back to the client", home != null && home.station && home.Site.id == c.origin, g.Step(c).text); yield return Close(home); yield return FlyIn(); yield return Wait(1);
            Check("Handed in and paid, once", c.state == ContractState.Completed && g.save.credits == was + c.reward && !g.save.aboard.Exists(i => i.contract == c.id) && !Boardings.HandIn(g.save, g.assets, c, c.origin), $"{item.displayName} ({item.tier}), {c.state}, {g.save.credits - was} credits"); yield return Shot("stealth-19-paid");
        }
        /// <summary>Breaks off: far away and quiet until nobody is looking any more.</summary>
        IEnumerator LoseThem() { g.ship.Teleport(g.ship.WorldPosition + new double3(0, -20000, 0), Quaternion.identity); yield return WaitFor(() => g.traffic.all.All(q => q.watch.state == Alertness.Undetected), 60); g.DevHeal(); }

        /// <summary>Runs into a camera on purpose, is thrown out, comes back, gives up once, and finishes the job.</summary>
        IEnumerator CaughtAndBack()
        {
            yield return Away(); var c = Order(ContractKind.Intelligence); if (c == null) { Check("Intelligence contract", false, "none on the board"); yield break; } yield return Board(c); if (!B.Sealed) { Check("Boards for the records", false, g.hud.LastMessage + "; " + Quietness); yield break; } yield return Cross(); var l = B.Inside.layout; float ends = Time.time + 40; yield return Sneak(new Vector3(-3.4f, 0, 6), 20, false); while (B.Sealed && R.state != Security.Alarm && Time.time < ends) yield return null; bool alarm = B.Sealed && R.state == Security.Alarm; yield return Shot("stealth-20-alarm"); long credits = g.save.credits; int before = B.Caughts; yield return WaitFor(() => B.Caughts > before, 80); yield return WaitFor(() => g.hud.FadeLevel < 0.05f && g.Seated, 10); var v = Hers(c);
            Check("Being caught ends the visit, not the game", alarm && B.Caughts == before + 1 && g.Seated && !B.Busy && c.Open && c.step == 0 && g.save.credits == credits && !g.Down, $"{c.state}, {g.hud.LastMessage}"); Check("And now she knows", v != null && v.watch.state == Alertness.Detected, Quietness);
            Vector3 clear = v != null && v.ship ? (g.ship.transform.position - v.ship.transform.position).normalized : Vector3.up; float flee = Time.time; while (Time.time - flee < 60 && !g.Down && v != null && math.distance(v.position, g.ship.WorldPosition) < 9000) { Aim(clear); next.throttle = g.ship.throttle < 0.97f ? 1 : 0; next.boost = true; yield return null; } next.boost = false; Rest(); Check("And there is a way out of it", !g.Down && !g.Docked, $"{(v != null ? math.distance(v.position, g.ship.WorldPosition) : 0):0} m after {Time.time - flee:0} s, hull {g.fighter.Body.HullShare * 100:0}%, shield {g.fighter.Body.ShieldShare * 100:0}%"); if (g.Docked) yield return Undock(); yield return LoseThem();
            // Second visit: given up half way.
            yield return Board(c); bool on = B.Sealed; if (on) { yield return Cross(); yield return Sneak(new Vector3(0, 0, 5.8f), 20); yield return Return(); yield return LetGo(); } Check("A visit can be given up at any time", on && !B.Busy && c.Open && !g.ship.controlsLocked && g.save.aboard.Count == 0, $"{c.state}, {Quietness}");
            // Third: blind the cameras, copy the records.
            yield return LoseThem(); yield return Board(c); if (!B.Sealed) { Check("Copies the records", false, g.hud.LastMessage); yield break; } yield return Cross(); yield return Blindfold(0, new Vector3(0, 0, 6)); var gate = l.doors.First(d => d.id == "checkpoint"); yield return Sneak(new Vector3(gate.x, 0, 6), 30); yield return SwitchOff(0); yield return Sneak(Front(l.records), 20, false); yield return Shot("stealth-21-records"); yield return Use(l.records, "Copy", 12); bool copied = c.step == 1; string how = B.Sealed ? $"{R.state}, alarms {R.alarms}, {g.Prompt}" : "thrown out"; if (copied && B.Sealed) { yield return Sneak(Front(l.terminal), 40, false); yield return Use(l.terminal, "", 5); how += $", cameras off {R?.camerasOff:0} s"; } yield return Return(); yield return LetGo(); Check("Copies the records on another visit", copied && !B.Busy, how); if (!copied) yield break; long was = g.save.credits; yield return GoHome(c); Check("Intelligence is paid at the port", c.state == ContractState.Completed && g.save.credits == was + c.reward, $"{c.state}, {g.save.credits - was} credits"); yield return Undock();
        }
        IEnumerator Board(Contract c) { for (int i = 0; i < 4 && !B.Sealed && c.Open; i++) { yield return Arrive(c, () => Hers(c), 1500); var v = Hers(c); if (v == null) yield break; foreach (var q in g.traffic.all) q.watch.Reset(); if (!g.ship.quiet && !v.derelict) next.quiet = true; yield return Wait(0.3f); g.DevHeal(); yield return Alongside(v); if (!B.Sealed) { Debug.Log($"[HS]   {g.hud.LastMessage}; {Quietness}"); yield return LoseThem(); } } }
        /// <summary>Home without the long flight, which other parts show; the last stretch is flown.</summary>
        IEnumerator GoHome(Contract c) { if (g.ship.quiet) next.quiet = true; yield return null; var t = g.world.TargetOf(g.world.Find(c.origin)); g.SetTarget(t); var st = g.world.Find(c.origin); g.ship.Teleport(WorldSpace.ToWorld(st.HoldPose.position) + (double3)(float3)(st.HoldPose.rotation * Vector3.back * 900), st.HoldPose.rotation); yield return Wait(1); yield return Close(t); yield return FlyIn(); yield return Wait(1); }
        IEnumerator Undock() { if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } yield return Depart(); yield return ClearOf(1500); g.ship.Teleport(g.ship.WorldPosition + new double3(0, 26000, 52000), Quaternion.identity); yield return Wait(1); }

        IEnumerator Saboteur()
        {
            yield return Away(); var c = Order(ContractKind.Sabotage, "harrow_refit"); if (c == null) { Check("Sabotage contract", false, "none on the board"); yield break; } yield return Board(c); if (!B.Sealed) { Check("Boards for sabotage", false, g.hud.LastMessage + "; " + Quietness); yield break; } var v = Hers(c); yield return Cross(); var l = B.Inside.layout; var gate = l.doors.First(d => d.id == "engineering"); yield return Unlock("engineering", new Vector3(gate.x, 0, 6.6f)); yield return Sneak(new Vector3(gate.x, 0, 6), 5, false); yield return SwitchOff(1); for (int i = 0; i < l.couplings.Length && B.Sealed; i++) { yield return Sneak(Front(l.couplings[i]), 100, false); if (!B.Sealed) break; if (i == 0) yield return Shot("stealth-22-engineering"); yield return Use(l.couplings[i], "Prepare", 8); } bool cut = c.step == 1; string how = B.Sealed ? $"{B.Record.cut} of {B.Couplings}, {R.state}, alarms {R.alarms}" : "thrown out"; if (B.Sealed) { Debug.Log($"[HS]   {Time.time:0} s: couplings done, guard back in {R.drones[1].offFor:0} s, at {Feet}"); yield return Return(); Debug.Log($"[HS]   back in the seat: {g.Seated}, {B.State}, docked {g.Docked}, {how}"); yield return LetGo(); Debug.Log($"[HS]   let go: {B.State}, docked {g.Docked}, hull {g.fighter.Body.HullShare * 100:0}%, {Quietness}"); } yield return Wait(1); bool dark = v.Alive && v.systems.Thrust == 0 && v.systems.Count(SystemKind.Shield) == 0; long was = g.save.credits; yield return Shot("stealth-23-dark"); Vector3 off = v.ship ? (g.ship.transform.position - v.ship.transform.position).normalized : Vector3.up; float end = Time.time + 90; while (Time.time < end && c.Open && !g.Down) { if (g.ship.quiet && g.traffic.all.Any(q => q.watch.state == Alertness.Detected)) { Debug.Log($"[HS]   found while leaving, runs: {Quietness}"); next.quiet = true; yield return null; yield return null; } /* found: hiding is over, shield up and away */ Aim(off); next.throttle = g.ship.throttle < 0.97f && !g.ship.quiet ? 1 : g.ship.quiet && g.ship.throttle < 0.33f ? 1 : 0; next.boost = !g.ship.quiet; yield return null; } Rest();
            Check("Sabotage from inside takes her drive and shield, and pays", cut && dark && c.state == ContractState.Completed && g.save.credits >= was + c.reward, $"{how}; thrust {v.systems.Thrust * 100:0}%, {c.state}, {g.save.credits - was} credits"); yield return LoseThem();
        }

        /// <summary>A derelict: no crew, one drone. The game is saved with the find in the hold.</summary>
        IEnumerator Abandoned()
        {
            yield return Away(); var c = Order(ContractKind.Recovery); if (c == null) { Check("Recovery contract", false, "none on the board"); yield break; } yield return Board(c); if (!B.Sealed) { Check("Boards an abandoned ship", false, g.hud.LastMessage + "; " + Quietness); yield break; } yield return Shot("stealth-24-derelict"); yield return Cross(); var l = B.Inside.layout; yield return Sneak(new Vector3(0, 0, 4.7f), 30); yield return Shot("stealth-25-dark-corridor"); Vector3 stand = new Vector3(l.cradle.x, 0, l.cradle.z - 1.1f); yield return Sneak(stand, 120); yield return Shot("stealth-26-strongroom"); yield return Use(l.cradle, "Release", 9); yield return Use(l.cradle, "Lift", 4); bool held = B.Carrying; yield return Return(); yield return LetGo(); mission = c.id; Check("Recovers equipment from an abandoned ship", held && c.step == 1 && g.save.aboard.Exists(i => i.contract == c.id), $"{g.assets.Module(c.item).displayName} ({g.assets.Module(c.item).tier}), {c.state}, step {c.step}, {g.hud.LastMessage}");
        }

        IEnumerator AfterStealth()
        {
            var was = JsonUtility.FromJson<SaveData>(conflict); var now = g.save; string A(SaveData s) => string.Join(";", s.aboard.Select(i => i.module + "/" + i.contract + "/" + i.units + "/" + string.Join("+", i.components))); Check("Loading keeps finds, contracts and ship", Differs(was, now) == null && A(was) == A(now) && now.activeShip == "nightjar" && now.boarded.Count == was.boarded.Count, $"{A(now)}; {Differs(was, now) ?? "nothing lost"}"); next.any = true; g.traffic.Raids = false; yield return Wait(2); var c = mission == null ? null : Contracts.Find(now, mission); if (c != null && c.Open && c.step > 0) { if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } long had = now.credits; yield return GoHome(c); Check("A find carried through a saved game is handed in", c.state == ContractState.Completed && now.credits == had + c.reward && now.aboard.Count == 0, $"{c.state}, {now.credits - had} credits"); }
            // Something of one's own: from the cradle of a ship nobody asked about, into the store, onto the ship.
            var own = Boardings.Prize(g.assets, "somebody", false); int stores = now.stores.Count; if (!g.Docked) g.ReturnToDock(); yield return Wait(1); Boardings.Stow(now, new BoardRecord { key = "x" }, own, "", 999); B.Landed(g.station.site.id); yield return Wait(0.5f); string mount = g.ship.def.mounts.First(m => ShipHardware.Compatible(m, own, out _)).id; var fit = g.InstallModule(mount, own); Check("A prototype or legacy find goes to the store and can be fitted", now.stores.Count >= stores && fit == FitResult.Ok && Equipment.Fit(now, g.ship.def).Exists(f => f.module == own.id), $"{own.displayName} ({own.tier}) on {mount}: {fit}"); yield return Shot("stealth-30-fitted");
        }
    }
}
