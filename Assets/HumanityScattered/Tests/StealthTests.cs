using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using HumanityScattered.Voxels;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

using Security = HumanityScattered.Combat.Security;
using Task = HumanityScattered.Combat.Task;

namespace HumanityScattered.Tests
{
    public class StealthTests
    {
        static GameAssets G => Work.G; static List<InstalledModule> Fit(ShipDefinition d, params string[] more) => d.mounts.Where(m => m.defaultModule && m.type != MountType.Utility || more.Length == 0 && m.defaultModule).Select(m => m.defaultModule).Concat(more.Select(G.Module)).Select(m => new InstalledModule { def = m }).ToList();
        static float Total(ShipDefinition d, Conduct c, params string[] more) => Signature.Of(d, Fit(d, more), c).Total; static readonly Conduct Cruising = new Conduct { throttle = 1, heat = 0.7f, shield = 1 }, Hidden = new Conduct { throttle = 0.3f, heat = 0.15f, quiet = true };

        [Test] public void EverythingAShipDoesShowsAndNothingHidesItCompletely()
        {
            var d = G.Ship("wayfarer"); float calm = Total(d, Cruising); void Louder(Conduct c, string what) => Assert.Greater(Total(d, c), calm, what); var a = Cruising; a.boost = true; Louder(a, "boost"); a = Cruising; a.scanning = true; Louder(a, "scanner"); a = Cruising; a.firing = true; Louder(a, "guns"); a = Cruising; a.cruise = true; Louder(a, "cruise"); a = Cruising; a.lights = true; Louder(a, "lights"); a = Cruising; a.heat = 1; Louder(a, "heat");
            foreach (var s in G.ships) { Assert.Less(Total(s, Hidden), Total(s, Cruising) * 0.6f, s.id); Assert.GreaterOrEqual(Total(s, Hidden, "damper_px", "damper_lx", "damper_e2"), Signature.Floor * 0.99f, s.id + " is never invisible"); }
            Assert.AreEqual("nightjar", G.ships.OrderBy(s => Total(s, Cruising)).First().id); Assert.AreEqual("nightjar", G.ships.OrderBy(s => Total(s, Hidden)).First().id);
        }

        [Test] public void DampersWorkOnWhatTheyAreMadeForAndCostSomething()
        {
            var d = G.Ship("nightjar"); var none = Signature.Of(d, Fit(d, "scanner_s1"), Cruising); var e = Signature.Of(d, Fit(d, "scanner_s1", "damper_e2"), Cruising); var h = Signature.Of(d, Fit(d, "scanner_s1", "damper_h1"), Cruising); Assert.Less(e.engine, none.engine * 0.6f); Assert.Less(h.heat, none.heat * 0.6f); Assert.AreEqual(none.engine, h.engine, 0.01f);
            var all = G.modules.Where(m => m.role == ModuleRole.Damper && m.quirk == Quirk.None).ToArray(); Assert.GreaterOrEqual(all.Length, 6); foreach (var m in all) { Assert.Greater(m.mass, 100, m.id); Assert.Less(m.power, 0, m.id + " needs power"); Assert.Greater(m.dampEngine + m.dampHeat + m.dampField, 0.3f); Assert.Less(Mathf.Max(m.dampEngine, m.dampHeat, m.dampField), 0.75f); Assert.IsTrue(G.ships.All(s => s.mounts.Any(p => ShipHardware.Compatible(p, m, out _))), m.id + " fits every ship"); }
        }

        [Test] public void CoverageComesFromTheSensorsThatAreFitted()
        {
            foreach (var id in new[] { "harrow", "harrow_refit", "palisade", "raider", "brute", "patrol" })
            {
                var v = new Vessel { def = G.Npc(id), side = Side.Pirate, name = id, seed = 5 }; v.Equip(); var eyes = Coverage.Of(v.def, v.loadout, v.systems); Assert.Greater(eyes.Count, 0, id + " can see"); float loud = Total(G.Ship("drayhorse"), Cruising), soft = Total(G.Ship("nightjar"), Hidden); var ranges = Coverage.Sides.Select(s => Coverage.RangeFrom(v.def, eyes, s.dir, loud)).ToArray(); Assert.Greater(ranges.Max(), ranges.Min() * 1.4f, id + " has a side that sees less"); foreach (var s in Coverage.Sides) Assert.LessOrEqual(Coverage.RangeFrom(v.def, eyes, s.dir, soft), Coverage.RangeFrom(v.def, eyes, s.dir, loud) + 1);
                if (v.systems == null) continue; float best = Coverage.Sides.Max(s => Coverage.RangeFrom(v.def, eyes, s.dir, loud)); foreach (var x in v.systems.all.Where(x => x.kind == SystemKind.Sensor)) v.systems.Damage(x, x.hpMax); eyes = Coverage.Of(v.def, v.loadout, v.systems); Assert.Less(Coverage.Sides.Max(s => Coverage.RangeFrom(v.def, eyes, s.dir, loud)), best * 0.05f, id + " without sensors is blind");
            }
        }

        [Test] public void EveryBoardingPortCanBeReachedByAQuietShipAndByEveryHull()
        {
            var jar = G.Ship("nightjar"); float soft = Total(jar, Hidden, "damper_e2", "damper_h1"); foreach (var d in G.npcShips.Where(s => s.interior != ""))
            {
                Assert.IsNotNull(InteriorKit.Get(d.interior), d.id); var ports = d.mounts.Where(m => m.defaultModule && m.defaultModule.role == ModuleRole.Port).ToArray(); Assert.Greater(ports.Length, 0, d.id); var v = new Vessel { def = d, side = Side.Pirate, name = d.id, seed = 5 }; v.Equip(); var eyes = Coverage.Of(d, v.loadout, v.systems);
                foreach (var p in ports)
                {
                    foreach (var mine in G.ships) { var pose = Boarding.Berth(p, mine); Vector3 hatch = pose.position + pose.rotation * mine.hatchPosition; Vector3 end = Boarding.Mouth(p); Assert.Less(Mathf.Abs(hatch.y - end.y), 0.01f, "decks are level"); Assert.Less(Mathf.Abs(hatch.z - end.z), 0.01f); Assert.Greater(Vector3.Dot(pose.rotation * Vector3.left, -Boarding.Outward(p)), 0.99f, "the hatch faces her"); foreach (var b in mine.collision) foreach (var q in d.collision) { Vector3 c = pose.position + pose.rotation * b.center; Vector3 e = pose.rotation * b.extents; e = new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z)); Assert.IsFalse(Mathf.Abs(c.x - q.center.x) < e.x + q.extents.x && Mathf.Abs(c.y - q.center.y) < e.y + q.extents.y && Mathf.Abs(c.z - q.center.z) < e.z + q.extents.z, $"{mine.id} lies inside {d.id} at {p.id}"); } }
                    if (!d.Capital) continue;
                    // The straight way in at the speed silent running allows, until the boarding computer takes over: how sure is she at worst?
                    float Sure(Vector3 dir, float sig, float speed) { var w = new Watcher(); float peak = 0; for (float m = 4500; m > Boarding.Reach; m -= speed * 0.1f) { w.Tick(Coverage.Exposure(d, eyes, Boarding.Mouth(p) + dir * m, sig), 0, 0.1f); peak = Mathf.Max(peak, w.level); } return peak; }
                    Vector3 o = Boarding.Outward(p); var way = G.Ship("wayfarer"); float jarQuiet = Sure(o, Total(jar, Hidden), 50), geared = Sure(o, soft, 50), bare = Sure(o, Total(way, Hidden), 40), dressed = Sure(o, Total(way, Hidden, "damper_s1", "damper_e2"), 40), loud = Sure(o, Total(way, Cruising), 110), ahead = Sure((Vector3.forward * 6 + o).normalized, Total(jar, Hidden), 50);
                    Debug.Log($"[HS] {d.id} {p.id}, certainty on the way in: Nightjar {jarQuiet:0.00}, with dampers {geared:0.00}, from ahead {ahead:0.00}; Wayfarer quiet {bare:0.00}, with dampers {dressed:0.00}, loud {loud:0.00}");
                    string at = d.id + " " + p.id; Assert.Less(jarQuiet, Watcher.Search, at + ": a quiet infiltrator gets there"); Assert.LessOrEqual(geared, jarQuiet, at); Assert.GreaterOrEqual(ahead, 1, at + ": but not from ahead"); Assert.GreaterOrEqual(loud, 1, at + ": nobody gets there loud"); Assert.Less(dressed, 1, at + ": equipment gets an ordinary ship there"); Assert.Less(dressed, bare * 0.7f, at + ": and makes a difference");
                }
            }
        }

        /// <summary>Straight at the bow with the throttle open, from every height and side: her own hull must not hide that.</summary>
        [Test] public void NobodyFliesLoudIntoHerBowUnseen()
        {
            var jar = G.Ship("nightjar"); float loud = Total(jar, Cruising, "damper_e2", "damper_h1"); foreach (var d in G.npcShips.Where(s => s.Capital))
            {
                var v = new Vessel { def = d, side = Side.Pirate, name = d.id, seed = 5 }; v.Equip(); var eyes = Coverage.Of(d, v.loadout, v.systems); float worst = 9999; string where = "";
                foreach (float x in new[] { -900f, -80, 0, 80, 900 }) foreach (float y in new[] { -900f, -80, 0, 80, 900 })
                {
                    var w = new Watcher(); Vector3 from = new Vector3(x, y, 7000); float sure = 0; for (float m = from.magnitude; m > 60 && sure == 0; m -= 15) { w.Tick(Coverage.Exposure(d, eyes, from.normalized * m, loud, w.state >= Alertness.Investigating ? Coverage.Searching : 1), 0, 0.1f); if (w.state == Alertness.Detected) sure = m; } if (sure < worst) { worst = sure; where = $"{x:0}/{y:0}"; }
                }
                Debug.Log($"[HS] {d.id}: a loud ship from ahead is found at {worst:0} m at the latest (from {where})"); Assert.Greater(worst, 500, $"{d.id}, coming from {where}");
            }
        }

        [Test] public void CrewsBecomeSureInStepsAndForgetSlowly()
        {
            var w = new Watcher(); var seen = new List<Alertness> { w.state }; float t = 0; while (w.state != Alertness.Detected && t < 60) { if (w.Tick(1.5f, new double3(1, 2, 3), 0.1f)) seen.Add(w.state); t += 0.1f; } CollectionAssert.AreEqual(new[] { Alertness.Undetected, Alertness.Suspicious, Alertness.Investigating, Alertness.Detected }, seen); Assert.Greater(t, 4, "there is time to do something"); Assert.AreEqual(2, w.lastSeen.y);
            float gone = 0; while (w.state != Alertness.Undetected && gone < 120) { w.Tick(0, 0, 0.1f); gone += 0.1f; } Assert.Greater(gone, 12); Assert.Less(gone, 60); Assert.AreEqual(2, w.lastSeen.y, "they look where they saw it last"); Assert.IsTrue(w.Alarm(5)); Assert.AreEqual(Alertness.Detected, w.state); w.Reset(); Assert.AreEqual(Alertness.Undetected, w.state); for (int i = 0; i < 600; i++) w.Tick(0.95f, 0, 0.1f); Assert.AreEqual(Alertness.Undetected, w.state, "outside the coverage nothing adds up");
        }

        // ------------------------------------------------------------------ inside
        static readonly Dictionary<string, VoxelGrid> grids = new Dictionary<string, VoxelGrid>(); static VoxelGrid Grid(string id) { if (!grids.TryGetValue(id, out var g)) grids[id] = g = Bake(id); return g; }
        static VoxelGrid Bake(string id) { var e = ModelLibrary.Get(InteriorKit.Get(id).Model); var b = BuildSettings.Default(e.cell); b.keepGrid = true; var m = new VoxelBuild(e.make(), b).Complete(); m.volume?.Dispose(); foreach (var c in m.chunks) Object.DestroyImmediate(c); return m.grid; }
        [OneTimeTearDown] public void Free() { foreach (var g in grids.Values) g.Dispose(); grids.Clear(); }
        static Infiltration Inside(string id, bool crew = true) { var g = Grid(id); return new Infiltration(InteriorKit.Get(id), (a, b) => g.Overlaps(a, b), crew); }

        /// <summary>The camera above the equipment has to be covered or blinded first. Getting below it must be a matter of watching it, not of luck.</summary>
        [Test] public void TheCameraOverTheCradleCanBeReachedByWatchingIt()
        {
            foreach (var id in InteriorKit.Ids)
            {
                var l = InteriorKit.Get(id); var room = l.rooms.First(q => q.kind == RoomKind.Chamber); int e = System.Array.FindIndex(l.cameras, k => l.RoomAt(k.at)?.kind == RoomKind.Chamber); if (e < 0) continue; var cam = l.cameras[e]; Vector3 below = new Vector3(cam.at.x - Mathf.Sign(cam.at.x) * 0.2f, 0, cam.at.z - 0.65f); float best = 0;
                foreach (var door in l.doors.Where(d => d.id == "service_in" || d.id.StartsWith("chamber")))
                {
                    int calm = 0, starts = 0; for (float wait = 0; wait < cam.seconds; wait += 0.5f)
                    {
                        var r = Inside(id); r.drones.Clear(); foreach (var d in r.doors) d.unlocked = true; float side = door.x < room.Centre.x ? -1 : 1; Vector3 at = door.across ? new Vector3(door.x + side * 1.25f, 0, door.z) : new Vector3(door.x, 0, door.z - 1.25f); for (float t = 0; t < wait; t += 0.05f) r.Tick(at, true, 0.05f); float peak = 0; var way = r.Route(at, below, false, d => true); Assert.IsNotNull(way); int k = 0;
                        for (float t = 0; t < 14; t += 0.05f) { if (k < way.Count) { Vector3 to = new Vector3(way[k].x, 0, way[k].z); at = Vector3.MoveTowards(at, to, 2.2f * 0.05f); if ((to - at).magnitude < 0.02f) k++; } r.Tick(at, true, 0.05f); peak = Mathf.Max(peak, r.level); } starts++; if (peak < 0.6f) calm++; Assert.IsTrue(r.Under(r.cameras[e], at));
                    }
                    Debug.Log($"[HS] {id}, from {door.id} to below the camera: {calm} of {starts} moments to start go without a search"); best = Mathf.Max(best, calm / (float)starts);
                }
                Assert.Greater(best, 0.3f, id); var c = Inside(id); c.drones.Clear(); Vector3 cradle = new Vector3(l.cradle.x, 0, l.cradle.z - 1.15f); for (int i = 0; i < 600 && c.state != Security.Alarm; i++) c.Tick(cradle, true, 0.05f); Assert.AreEqual(Security.Alarm, c.state, id + ": the camera is there for a reason");
            }
        }

        /// <summary>The guard at the checkpoint sees whoever copies the records. It can be switched off by somebody who waits for it to look away.</summary>
        [Test] public void TheGuardAtTheCheckpointCanBeReachedFromBehind()
        {
            foreach (var id in new[] { "frigate", "monitor" })
            {
                var l = InteriorKit.Get(id); var door = l.doors.First(d => d.id == "checkpoint"); int good = 0, starts = 0; for (float wait = 0; wait < 11.4f; wait += 0.5f)
                {
                    var r = Inside(id); var g = r.drones[0]; r.drones.RemoveAll(d => d != g); Vector3 at = new Vector3(door.x, 0, door.z - 1.35f); foreach (var c in r.cameras) c.covered = true; for (float t = 0; t < wait; t += 0.05f) r.Tick(at, true, 0.05f); float peak = 0; bool reached = false;
                    for (float t = 0; t < 8 && !reached; t += 0.05f) { Vector3 back = new Vector3(g.at.x, 0, g.at.z) - Quaternion.Euler(0, g.yaw, 0) * Vector3.forward * 0.7f; back.z = Mathf.Max(back.z, 7.9f); back.x = l.rooms.First(q => q.kind == RoomKind.Checkpoint) is var q0 ? Mathf.Clamp(back.x, q0.x0 + 0.3f, q0.x1 - 0.3f) : back.x; var way = at.z < 7.8f ? new Vector3(door.x, 0, 7.95f) : back; at = Vector3.MoveTowards(at, way, 2.2f * 0.05f); r.Tick(at, true, 0.05f); peak = Mathf.Max(peak, r.level); reached = r.Behind(g, at); }
                    starts++; if (reached && peak < 0.6f) good++;
                }
                Debug.Log($"[HS] {id}: {good} of {starts} moments to start lead behind the guard without a search"); Assert.Greater(good / (float)starts, 0.3f, id); var s = Inside(id); Vector3 desk = InteriorKit.Front(l, l.records); foreach (var c in s.cameras) c.covered = true; for (int i = 0; i < 500 && s.state != Security.Alarm; i++) s.Tick(desk, true, 0.05f); Assert.AreEqual(Security.Alarm, s.state, id + ": it guards the records");
            }
        }

        [Test] public void EveryRoomAndTaskCanBeReachedOnFoot()
        {
            foreach (var id in InteriorKit.Ids)
            {
                var l = InteriorKit.Get(id); var r = Inside(id); Vector3 lockIn = new Vector3(0, 0, 2.2f); Assert.IsNotNull(r.Route(lockIn, InteriorKit.Front(l, l.terminal), false), id + ": the terminal without opening a lock"); foreach (var (name, at) in new[] { ("records", InteriorKit.Front(l, l.records)), ("cradle", new Vector3(l.cradle.x, 0, l.cradle.z - 1.15f)) }.Concat(l.couplings.Select((c, i) => ("coupling " + i, InteriorKit.Front(l, c))))) Assert.IsNotNull(r.Route(lockIn, at, false, d => true), $"{id}: {name}"); Assert.IsNull(r.Route(lockIn, new Vector3(l.cradle.x, 0, l.cradle.z - 1.15f), false), id + ": the equipment is locked away");
                foreach (var q in l.rooms) Assert.IsNotNull(r.Route(lockIn, q.Centre, false, d => true) ?? r.Route(lockIn, q.Centre + new Vector3(0.9f, 0, 0.9f), false, d => true) ?? r.Route(lockIn, q.Centre - new Vector3(0.9f, 0, 0.9f), false, d => true), $"{id}: {q.name}"); foreach (var d in r.drones) for (int i = 1; i < d.plan.path.Length; i++) Assert.IsNotNull(r.Route(d.plan.path[i - 1], d.plan.path[i], true), $"{id}: the guard's round"); Assert.Greater(l.cameras.Length, 0); Assert.Greater(l.drones.Length, 0);
            }
        }

        [Test] public void SecurityNoticesInStepsAndCanBeAvoidedOrSwitchedOff()
        {
            var r = Inside("frigate"); Vector3 dark = new Vector3(0, 0, 2.2f); for (int i = 0; i < 600; i++) r.Tick(dark, true, 0.1f); Assert.AreEqual(Security.Calm, r.state, "the airlock is safe"); var cam = r.cameras[0]; Vector3 open = new Vector3(cam.plan.at.x + 3, 0, 6); var seen = new List<Security> { r.state }; for (int i = 0; i < 900 && r.state != Security.Alarm; i++) if (r.Tick(open, true, 0.05f)) seen.Add(r.state); Assert.AreEqual(Security.Alarm, r.state); CollectionAssert.Contains(seen, Security.Searching); Assert.AreEqual(1, r.alarms); Assert.Greater(r.alarmLeft, 50);
            r.Begin(Task.Terminal, 0, open); for (int i = 0; i < 40; i++) r.Work(open, 0.1f); Assert.AreNotEqual(Security.Alarm, r.state, "called off"); Assert.Greater(r.camerasOff, 30); Assert.IsFalse(r.CameraSees(cam, open)); r.Trip(open); Assert.IsFalse(r.TerminalUseful, "but only once");
            var s = Inside("frigate"); s.Begin(Task.Cover, 0, open); for (int i = 0; i < 20; i++) s.Work(open, 0.1f); for (int i = 0; i < 400; i++) s.Tick(open, true, 0.05f); Assert.IsFalse(s.cameras[0].sees); s.Begin(Task.Records, 0, open); s.Work(open, 1); s.Work(open + Vector3.right, 1); Assert.AreEqual(Task.None, s.Doing, "walking away stops the work");
        }

        [Test] public void GuardsWalkTheirRoundsHuntAndCanBeSwitchedOffFromBehind()
        {
            foreach (var id in InteriorKit.Ids)
            {
                var r = Inside(id); Vector3 lockIn = new Vector3(0, 0, 2.2f); foreach (var d in r.drones.Where(d => d.plan.path.Length > 1)) { var visited = new HashSet<int>(); for (int i = 0; i < 2400; i++) { r.Tick(lockIn, false, 0.05f); for (int k = 0; k < d.plan.path.Length; k++) if (Vector3.Distance(d.at, d.plan.path[k]) < 0.3f) visited.Add(k); } Assert.AreEqual(d.plan.path.Length, visited.Count, $"{id}: walks the whole round"); }
                var g = r.drones[0]; Vector3 back = new Vector3(g.at.x, 0, g.at.z) - Quaternion.Euler(0, g.yaw, 0) * Vector3.forward * 1.0f; Assert.IsFalse(r.DroneSees(g, back), id + ": blind behind"); if (r.Behind(g, back)) { r.Begin(Task.Breaker, 0, back); for (int i = 0; i < 20; i++) r.Work(back, 0.1f); Assert.IsFalse(g.On); for (int i = 0; i < 800; i++) r.Tick(lockIn, false, 0.05f); Assert.IsTrue(g.On, "it starts again"); }
                var h = Inside(id, false); var corridor = h.layout.rooms.First(q => q.kind == RoomKind.Corridor).Centre; h.Trip(corridor); for (int i = 0; i < 1600 && !h.Caught; i++) h.Tick(corridor, true, 0.05f); Assert.IsTrue(h.Caught, id + ": a guard comes for somebody who stays"); var e = Inside(id); e.Trip(lockIn); for (int i = 0; i < 1300 && !e.Caught; i++) e.Tick(lockIn, false, 0.05f); Assert.IsTrue(e.Caught, "her crew comes in the end");
            }
        }

        [Test] public void BigShipsThatCarryNothingToTheCameraStillKeepHeadroom()
        {
            foreach (var id in InteriorKit.Ids) { var g = Grid(id); Assert.IsFalse(g.Overlaps(new float3(-0.3f, 0.05f, 0.05f), new float3(0.3f, 1.8f, 1.2f)), id + ": the collar is open"); Assert.IsTrue(g.Overlaps(new float3(0.55f, 0.5f, 0.05f), new float3(0.75f, 1.5f, 0.25f)), id + ": and closed beside the sleeve"); }
        }

        // ------------------------------------------------------------------ equipment and contracts
        [Test] public void RareEquipmentIsNotForSaleAndComesOutOfShips()
        {
            var proto = Boardings.Rare(G, EquipmentTier.Prototype); var legacy = Boardings.Rare(G, EquipmentTier.Legacy); Assert.GreaterOrEqual(proto.Length, 2); Assert.GreaterOrEqual(legacy.Length, 2); foreach (var m in proto.Concat(legacy)) { Assert.IsFalse(G.Sites.Any(s => s.equipment.Contains(m) && m.forSale), m.id); Assert.IsTrue(G.ships.Any(s => s.mounts.Any(p => ShipHardware.Compatible(p, m, out _))), m.id + " can be used"); } Assert.IsFalse(proto.Concat(legacy).Any(m => m.tier == EquipmentTier.Anomaly), "those are placed by hand, see DiscoveryTests");
            var ids = Enumerable.Range(0, 60).Select(i => Boardings.Prize(G, "ship " + i, i % 2 == 0).id).ToArray(); Assert.Greater(ids.Distinct().Count(), 3); CollectionAssert.AreEqual(ids, Enumerable.Range(0, 60).Select(i => Boardings.Prize(G, "ship " + i, i % 2 == 0).id).ToArray(), "always the same thing in the same ship");
        }

        [Test] public void FindsKeepTheirPartsFillTheHoldAndAreNeverDoubled()
        {
            var s = Work.New(); var m = Boardings.Rare(G, EquipmentTier.Prototype)[0]; var r = Boardings.Record(s, "hulk_9"); s.hulks.Add(new HulkRecord { id = "hulk_9", name = "x", system = s.system, vessel = "harrow", expires = 1e9 }); int units = s.CargoUnits; Assert.IsFalse(Boardings.Stow(s, r, m, "", 0), "no space"); Assert.IsFalse(r.taken); Assert.IsTrue(Boardings.Stow(s, r, m, "", 40)); Assert.IsFalse(Boardings.Stow(s, r, m, "", 40), "only once"); Assert.AreEqual(units + Boardings.Units(m), s.CargoUnits);
            var t = Work.Reload(s); Assert.AreEqual(1, t.aboard.Count); Assert.IsTrue(t.boarded.Single().taken); int stores = t.stores.Count; var own = Boardings.Unload(t); Assert.AreEqual(1, own.Count); Assert.AreEqual(0, Boardings.Unload(t).Count); Assert.AreEqual(stores + 1, t.stores.Count); CollectionAssert.AreEqual(Equipment.Components(m), t.stores.Last().components); Assert.AreEqual(units, t.CargoUnits);
        }

        static Contract Take(SaveData s, ContractKind k, out SettlementDefinition site) { site = G.Sites.First(x => x.Offers(ServiceKind.Mercenary)); Standing.Add(s, s.system, 100); for (int i = 0; i < 40; i++) { var c = Contracts.SecurityBoard(s, G, site).Find(x => x.kind == k); if (c != null) { Assert.AreEqual(ContractResult.Ok, Contracts.Accept(s, c, 100)); return Contracts.Find(s, c.id); } s.clock += Contracts.BoardHours; } Assert.Fail("no " + k); return null; }

        [Test] public void BoardingContractsAreOfferedDescribedAndPaidOnce()
        {
            foreach (var k in new[] { ContractKind.Retrieval, ContractKind.Intelligence, ContractKind.Sabotage, ContractKind.Recovery })
            {
                var s = Work.New(); var c = Take(s, k, out var site); var d = G.Npc(c.vessel); Assert.IsNotNull(d, c.vessel); Assert.AreNotEqual("", d.interior, k.ToString()); Assert.AreNotEqual("", Missions.Describe(c, G)); Assert.Greater(Missions.Brief(c).Length, 40); if (k == ContractKind.Retrieval || k == ContractKind.Recovery) { var m = G.Module(c.item); Assert.IsTrue(m.tier == EquipmentTier.Prototype || m.tier == EquipmentTier.Legacy); }
                if (k == ContractKind.Sabotage) { Boardings.Record(s, c.id).cut = 2; c.step = 1; Assert.IsTrue(Contracts.Complete(s, G, c, "dark")); Assert.IsFalse(s.boarded.Exists(r => r.key == c.id), "a finished contract leaves no boarding record behind"); continue; } Assert.IsFalse(Boardings.HandIn(s, G, c, site.id), "nothing to hand in yet"); if (c.item != "") Assert.IsTrue(Boardings.Stow(s, Boardings.Record(s, c.id), G.Module(c.item), c.id, 100)); c.step = 1; s = Work.Reload(s); c = Contracts.Find(s, c.id); Assert.AreEqual(1, c.step); Assert.AreEqual(0, Boardings.Unload(s).Count, "the client's property does not go into the store"); long had = s.credits; Assert.IsFalse(Boardings.HandIn(s, G, c, "somewhere")); Assert.IsTrue(Boardings.HandIn(s, G, c, site.id)); Assert.AreEqual(had + c.reward, s.credits); Assert.IsFalse(Boardings.HandIn(s, G, c, site.id)); Assert.AreEqual(had + c.reward, s.credits); Assert.AreEqual(0, s.aboard.Count);
            }
        }

        [Test] public void LosingTheShipLosesTheFindButNotTheContract()
        {
            var s = Work.New(); var c = Take(s, ContractKind.Retrieval, out _); Boardings.Stow(s, Boardings.Record(s, c.id), G.Module(c.item), c.id, 100); c.step = 1; Boardings.Lost(s); Assert.AreEqual(0, s.aboard.Count); Assert.AreEqual(0, c.step); Assert.IsTrue(c.Open); Assert.IsFalse(s.boarded.Exists(r => r.key == c.id), "she has another one in the cradle");
            Boardings.Stow(s, Boardings.Record(s, c.id), G.Module(c.item), c.id, 100); c.step = 1; Contracts.Fail(s, c, "Given up", G); Assert.AreEqual(0, s.aboard.Count, "given up: the client's property goes back"); var broken = Work.New(); broken.aboard = null; broken.boarded = null; Assert.IsTrue(broken.Repair()); Assert.AreEqual(0, broken.aboard.Count);
        }

        [Test] public void GamesFromEarlierMilestonesLoad()
        {
            var s = JsonUtility.FromJson<SaveData>("{\"version\":1,\"clock\":50,\"credits\":900,\"activeShip\":\"shrike\",\"ships\":[{\"id\":\"wayfarer\"},{\"id\":\"shrike\",\"damage\":0.25}],\"system\":\"barnard\",\"qw\":1,\"kills\":3,\"hulks\":[{\"id\":\"hulk_1\",\"name\":\"Harrow\",\"system\":\"barnard\",\"vessel\":\"harrow\",\"seed\":5,\"expires\":70,\"intact\":true,\"modules\":[\"turret_w1\"]}]}"); Assert.IsTrue(s.Repair()); Assert.AreEqual(0, s.aboard.Count); Assert.AreEqual(0, s.boarded.Count); Assert.AreEqual(900, s.credits); Assert.AreEqual("shrike", s.activeShip); var site = Hulks.Site(s.hulks[0], G); Assert.IsTrue(site.pieces.Any(p => p.model == "war_port"), "an older wreck can be boarded too");
        }
    }
}
