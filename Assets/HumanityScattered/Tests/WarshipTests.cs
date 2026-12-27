using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Tests
{
    public class WarshipTests
    {
        static GameAssets G => Work.G; static ShipDefinition[] Ships => G.npcShips.Where(s => s.Capital).ToArray(); static ShipDefinition Ship(string id) => G.Npc(id);
        static Vessel Launch(string id) { var v = new Vessel { def = Ship(id), side = Side.Pirate, name = id, seed = 5 }; v.Equip(); return v; }
        static HullSystem One(Vessel v, SystemKind k) => v.systems.all.First(s => s.kind == k && s.Working);
        sealed class Dummy : IFighter { public double3 at; public string Name => "dummy"; public Side Side => Side.Player; public Combatant Body { get; } = new Combatant { hull = 1 }; public bool Alive => !Body.Dead; public double3 At => at; public float3 Speed => 0; public float Radius => 8; public void Struck(in Blow b, Vector3 p, Vector3 n, IFighter by, InstalledModule part) { } }

        [Test] public void WarshipsAreBuiltFromSharedSectionsAndFitTheirMounts()
        {
            Assert.GreaterOrEqual(Ships.Length, 3); Assert.GreaterOrEqual(Ships.Select(s => string.Join(",", s.sections.Select(q => q.modelId))).Distinct().Count(), 2, "two different hulls"); var shared = Ship("harrow").sections.Select(q => q.modelId).Intersect(Ship("palisade").sections.Select(q => q.modelId)); Assert.GreaterOrEqual(shared.Count(), 3, "from the same sections");
            foreach (var d in Ships)
            {
                foreach (var q in d.sections) Assert.IsTrue(ModelLibrary.Has(q.modelId), q.modelId); foreach (var m in d.mounts) if (m.defaultModule) { Assert.IsTrue(ShipHardware.Compatible(m, m.defaultModule, out string why), $"{d.id} {m.id}: {why}"); foreach (var p in m.defaultModule.parts) if (!string.IsNullOrEmpty(p.model)) Assert.IsTrue(ModelLibrary.Has(p.model), p.model); foreach (var c in m.defaultModule.defaultComponents) Assert.IsTrue(ModelLibrary.Has(c.model), c.model); }
                var l = Loadout.Of(d); Assert.AreEqual(1, Loadout.PowerShare(l), 0.001f, d.id + " can feed itself"); var b = d.collision[0]; foreach (var c in d.collision) b.Encapsulate(c); Assert.Greater(b.size.z, 100, "as long as a station"); var small = G.Ship("shrike").flight.values; var big = d.flight.values; Assert.Less(big.pitchRate * 8, small.pitchRate); Assert.Less(big.acceleration * 8, small.acceleration);
                foreach (var k in new[] { SystemKind.Turret, SystemKind.Engine, SystemKind.Vent, SystemKind.Sensor, SystemKind.Shield }) Assert.Greater(new ShipSystems(d, l).Fitted(k), 0, d.id + " has a " + k); var where = d.mounts.Where(m => m.defaultModule && m.type != MountType.InteriorReactor).Select(m => m.position).ToArray(); Assert.AreEqual(where.Length, where.Distinct().Count());
            }
        }

        [Test] public void GunsAreDifferentAndFireInTheirOwnPattern()
        {
            var guns = Ships.SelectMany(d => Loadout.Of(d)).Where(m => m != null && m.def.role == ModuleRole.Turret).Select(m => m.Slot("weapon").component).Distinct().ToArray(); Assert.GreaterOrEqual(guns.Length, 4); Assert.AreEqual(4, guns.Select(Tactical.Pattern).Distinct().Count(), string.Join(", ", guns.Select(Tactical.Pattern)));
            var v = Launch("harrow"); var flak = v.systems.all.First(s => s.kind == SystemKind.Turret && s.Weapon.burst > 0); var g = new Gunner(flak, 3); int shots = 0, longest = 0, run = 0; float wait = 0; const float dt = 0.02f; float cool = 0; for (float t = 0; t < 30; t += dt) { cool -= dt; bool ready = g.Ready(dt, true); if (ready && cool <= 0) { g.Fired(); shots++; run++; longest = Mathf.Max(longest, run); cool = 1 / flak.Weapon.shotsPerSecond; wait = 0; } else if (!ready) { wait += dt; if (wait > 0.5f) run = 0; } } Assert.AreEqual(flak.Weapon.burst, longest, "a burst has its length"); Assert.Less(shots, 30 * flak.Weapon.shotsPerSecond * 0.75f, "and a pause after it"); Assert.Greater(shots, 60);
            var chain = Launch("palisade").systems.all.First(s => s.kind == SystemKind.Turret && s.Weapon.chain); var c = new Gunner(chain, 3); Assert.IsFalse(c.Ready(dt, false)); Assert.IsTrue(c.Ready(dt, true));
        }

        [Test] public void EveryShipHasStrongAndBlindSides()
        {
            foreach (var d in Ships)
            {
                var sys = new ShipSystems(d, Loadout.Of(d)); int most = 0, least = 99; float3 worst = 0; var r = new Unity.Mathematics.Random(11); int blind = 0, n = 600; for (int i = 0; i < n; i++) { float3 p = r.NextFloat3Direction() * 700; int k = FireArc.Guns(d, sys, p); most = Mathf.Max(most, k); if (k < least) { least = k; worst = p; } if (k <= 1) blind++; } Assert.GreaterOrEqual(most, 3, d.id + ": overlapping fire somewhere"); Assert.LessOrEqual(least, 1, d.id + ": a side to attack from"); Assert.Greater(blind, n / 40, d.id + ": and it is large enough to find"); Assert.Less(blind, n * 3 / 4, d.id + ": but not everywhere"); Debug.Log($"[HS] {d.id}: up to {most} guns bear, {blind * 100 / n}% of all directions face one or none");
            }
            var h = Ship("harrow"); var hs = new ShipSystems(h, Loadout.Of(h)); Assert.AreEqual(0, FireArc.Guns(h, hs, new Vector3(0, -600, 0)), "nothing on the Harrow points down"); Assert.Greater(FireArc.Guns(h, hs, new Vector3(0, 250, 700)), 2); Assert.Greater(FireArc.Guns(Ship("harrow_refit"), new ShipSystems(Ship("harrow_refit"), Loadout.Of(Ship("harrow_refit"))), new Vector3(0, -600, 200)), 0, "the refit has a gun under the chin");
            var p2 = Ship("palisade"); var ps = new ShipSystems(p2, Loadout.Of(p2)); int Right() => FireArc.Guns(p2, ps, new Vector3(700, 60, 14)); int with = Right(); foreach (var s in ps.all.Where(s => s.mount.id == "side_1" || s.mount.id == "side_2")) ps.Damage(s, 1e5f); Assert.AreEqual(with - 2, Right(), "knocking out a bastion opens that side");
        }

        [Test] public void MostSystemsCanBeSeenAndHitFromSomewhereSafe()
        {
            foreach (var d in Ships) { var sys = new ShipSystems(d, Loadout.Of(d)); var r = new Unity.Mathematics.Random(23); foreach (var s in sys.all) { int least = 99; for (int i = 0; i < 1500; i++) { Vector3 p = r.NextFloat3Direction() * r.NextFloat(250, 700); if (Tactical.Visible(d, s, p)) least = Mathf.Min(least, FireArc.Guns(d, sys, p)); } Assert.LessOrEqual(least, 3, $"{d.id} {s.mount.id} can be reached"); } }
        }

        [Test] public void DamageToASystemChangesWhatTheShipCanDo()
        {
            var v = Launch("palisade"); var y = v.systems; float thrust = y.Thrust, turn = y.Turn, track = y.Tracking, error = y.Error, shield = v.body.shieldMax, power = y.Power; Assert.AreEqual(1, thrust, 0.01f);
            y.Damage(One(v, SystemKind.Engine), 1e5f); Assert.Less(y.Thrust, thrust * 0.75f); foreach (var s in y.all.Where(s => s.kind == SystemKind.Engine)) y.Damage(s, 1e5f); Assert.AreEqual(0, y.Thrust); Assert.Less(y.Turn, turn * 0.15f); Assert.IsTrue(y.Reached(Objective.Propulsion)); Assert.IsFalse(y.Reached(Objective.Weapons)); Assert.IsFalse(y.Crippled);
            foreach (var s in y.all.Where(s => s.kind == SystemKind.Sensor)) y.Damage(s, 1e5f); Assert.Less(y.Tracking, track * 0.5f); Assert.Greater(y.Error, error * 4); Assert.Less(y.Reach, 0.5f); Assert.IsTrue(y.Reached(Objective.Sensors));
            y.Damage(One(v, SystemKind.Shield), 1e5f); y.Fit(v.body); Assert.AreEqual(shield / 2, v.body.shieldMax, 1); y.Damage(One(v, SystemKind.Shield), 1e5f); y.Fit(v.body); Assert.AreEqual(0, v.body.shieldMax); foreach (var s in y.all.Where(s => s.kind == SystemKind.Vent)) y.Damage(s, 1e5f); Assert.Less(y.Power, power * 0.6f);
            foreach (var s in y.all.Where(s => s.kind == SystemKind.Turret)) { Assert.IsFalse(y.Damage(s, s.hpMax * 0.5f)); Assert.AreEqual(0.5f, s.module.condition, 0.01f); Assert.IsTrue(s.module.online); Assert.IsTrue(y.Damage(s, 1e5f)); Assert.IsFalse(s.module.online); Assert.IsFalse(y.Damage(s, 1e5f), "fails only once"); } Assert.IsTrue(y.Crippled); Assert.AreEqual(0, FireArc.Guns(v.def, y, new Vector3(0, 300, 600))); y.Repair(); Assert.IsTrue(y.all.All(s => s.module.online && s.Condition == 1)); Assert.AreEqual(1, y.Thrust, 0.01f);
        }

        [Test] public void AimedShotsHurtTheSystemAndSpareTheHull()
        {
            var v = Launch("harrow"); var gun = One(v, SystemKind.Turret); var blow = new Blow { damage = 20, shieldFactor = 1, hullFactor = 1 }; HullSystem lost = null; v.SystemLost = (a, s, by) => lost = s; v.Struck(blow, Vector3.zero, Vector3.up, null, gun.module); Assert.AreEqual(1, gun.Condition, "the shield has to go first"); v.body.shield = 0; float hull = v.body.hull; v.Struck(blow, Vector3.zero, Vector3.up, null, gun.module); Assert.Less(gun.Condition, 1); Assert.AreEqual(hull - 20 * Vessel.PartShare, v.body.hull, 0.01f); int n = 1; while (gun.Working && n < 100) { v.body.shield = 0; v.Struck(blow, Vector3.zero, Vector3.up, null, gun.module); n++; } Assert.AreSame(gun, lost); Assert.AreEqual(Mathf.CeilToInt(gun.hpMax / 20), n); Assert.IsTrue(v.Alive); hull = v.body.hull; v.body.shield = 0; v.Struck(blow, Vector3.zero, Vector3.up, null, gun.module); Assert.AreEqual(hull - 20, v.body.hull, 0.01f, "a stump protects nothing"); v.Struck(blow, Vector3.zero, Vector3.up, null, null); Assert.IsTrue(v.systems.all.Where(s => s != gun).All(s => s.Condition == 1), "nothing else was touched");
        }

        [Test] public void TheReadoutSaysExactlyWhatIsFittedAndWhatWasFound()
        {
            var h = Launch("harrow"); Assert.IsEmpty(Tactical.Readout(h.def, h.systems)); foreach (var s in h.systems.all) s.detail = 2; string text = string.Join(" ", Tactical.Readout(h.def, h.systems)); StringAssert.Contains("Three forward rapid-fire turrets.", text); StringAssert.Contains("One rear heavy turret.", text); StringAssert.Contains("One ventral sensor array.", text); StringAssert.Contains("Two rear main engines.", text); Debug.Log("[HS] " + text);
            var readouts = Ships.Select(d => { var v = Launch(d.id); foreach (var s in v.systems.all) s.detail = 2; return string.Join(" ", Tactical.Readout(v.def, v.systems)); }).ToArray(); Assert.AreEqual(readouts.Length, readouts.Distinct().Count()); foreach (var t in readouts) Debug.Log("[HS] " + t);
            h.systems.Damage(One(h, SystemKind.Engine), 1e5f); StringAssert.Contains("Two rear main engines, one disabled.", string.Join(" ", Tactical.Readout(h.def, h.systems))); // take a gun away and the text changes with it
            var modules = Loadout.Of(h.def); modules[System.Array.FindIndex(h.def.mounts, m => m.id == "gun_4")] = null; var other = new ShipSystems(h.def, modules); foreach (var s in other.all) s.detail = 2; StringAssert.DoesNotContain("heavy", string.Join(" ", Tactical.Readout(h.def, other)));
        }

        [Test] public void BetterScannersFindMoreFromTheSamePlace()
        {
            foreach (var d in Ships)
            {
                (int found, int known) Scan(int level, Vector3 from) { var y = new ShipSystems(d, Loadout.Of(d)); for (int i = 0; i < 100; i++) { var s = Tactical.Next(d, y, from, level); if (s == null) break; int was = s.detail; s.detail = Tactical.Depth(level, s, from); Assert.Greater(s.detail, was, "every step finds something"); } return (y.all.Count(s => s.detail > 0), y.all.Count(s => s.detail == 2)); }
                var above = new Vector3(120, 900, 500); var one = Scan(1, above); var two = Scan(2, above); var three = Scan(3, above); int all = new ShipSystems(d, Loadout.Of(d)).all.Count; Assert.AreEqual(all, three.known, "the best looks through the hull"); Assert.Less(two.found, all); Assert.Greater(two.known, one.known); Assert.AreEqual(one.found, two.found); var y2 = new ShipSystems(d, Loadout.Of(d)); foreach (var from in new[] { above, new Vector3(-600, -900, 100), new Vector3(0, 100, -1200), new Vector3(900, 0, -300), new Vector3(-900, 0, -300) }) for (int i = 0; i < 100; i++) { var s = Tactical.Next(d, y2, from, 2); if (s == null) break; s.detail = 2; } Assert.AreEqual(0, Tactical.Hidden(y2), d.id + ": flying around finds everything");
            }
            var levels = new[] { "scanner_s1", "scanner_s2", "scanner_s3" }.Select(G.Module).ToArray(); CollectionAssert.AreEqual(new[] { 1, 2, 3 }, levels.Select(m => m.seams).ToArray()); Assert.Less(levels[0].scanRange, levels[2].scanRange);
        }

        [Test] public void GunnersChooseTheirOwnTargets()
        {
            var d = Ship("palisade"); var y = new ShipSystems(d, Loadout.Of(d)); var right = new Dummy(); var left = new Dummy(); var foes = new List<(IFighter, Vector3)> { (right, new Vector3(900, 20, 14)), (left, new Vector3(-900, 20, 14)) }; var picks = y.all.Where(s => s.kind == SystemKind.Turret).Select(s => { var g = new Gunner(s, 5); for (int i = 0; i < 60; i++) g.Pick(d, foes, null, 1, 0.05f); return (s.mount.id, g.target); }).ToDictionary(x => x.id, x => x.target); Assert.AreSame(right, picks["side_1"]); Assert.AreSame(left, picks["side_3"]); right.Body.hull = 0; var gun = new Gunner(y.all.First(s => s.mount.id == "side_1"), 5); for (int i = 0; i < 60; i++) gun.Pick(d, foes, right, 1, 0.05f); Assert.IsNull(gun.target, "its mount cannot turn to the other side");
        }

        [Test] public void WarshipContractsAreFairAndPayOnce()
        {
            var goals = new HashSet<int>(); var hulls = new HashSet<string>(); for (int day = 0; day < 40; day++) { var s = Work.New(); s.clock = day * 8 + 1; foreach (var c in Contracts.SecurityBoard(s, G, Work.Site("kessler7")).Where(c => c.kind == ContractKind.Warship)) { goals.Add(c.objective); hulls.Add(c.vessel); Assert.IsTrue(G.Npc(c.vessel).Capital); Assert.Greater(new ShipSystems(G.Npc(c.vessel), Loadout.Of(G.Npc(c.vessel))).Fitted(c.Goal == Objective.Propulsion ? SystemKind.Engine : c.Goal == Objective.Sensors ? SystemKind.Sensor : SystemKind.Turret), 0); Assert.Greater(c.reward, 3000); Assert.Greater(Standing.Needed(c.difficulty), 0); } } Assert.AreEqual(4, goals.Count); Assert.AreEqual(3, hulls.Count);
            var g = Work.New(); var first = Contracts.SecurityBoard(g, G, Work.Site("kessler7")).First(c => c.kind == ContractKind.Warship); Assert.AreEqual(ContractResult.NoTrust, Contracts.Accept(g, first, 16)); Standing.Add(g, "barnard", 50); Assert.AreEqual(ContractResult.Ok, Contracts.Accept(g, first, 16)); g = Work.Reload(g); var c1 = Contracts.Find(g, first.id); Assert.AreEqual(first.vessel, c1.vessel); Assert.AreEqual(first.objective, c1.objective); long money = g.credits, full = c1.reward; Assert.IsTrue(Contracts.Complete(g, G, c1, "rough", 0.6)); Assert.AreEqual(full * 0.6, g.credits - money, 10); Assert.IsFalse(Contracts.Complete(g, G, c1, "again"));
        }

        [Test] public void WhatWasSparedCanBeSalvagedOnce()
        {
            var v = Launch("palisade"); foreach (var s in v.systems.all.Where(s => s.kind == SystemKind.Engine)) v.systems.Damage(s, 1e5f); var left = Hulks.Surviving(v.systems, true, 7); Assert.AreEqual(7 + 1 + 2, left.Length, "seven guns, a sensor and two generators"); Assert.Less(Hulks.Surviving(v.systems, false, 7).Length, left.Length, "an explosion ruins most of it"); v.systems.Damage(v.systems.all.First(s => s.mount.id == "side_1"), 1e5f); Assert.AreEqual(9, Hulks.Surviving(v.systems, true, 7).Length, "what was shot off is gone");
            var save = Work.New(); var h = Hulks.Leave(save, "barnard", "Test", "palisade", null, 0, new double3(1e7, 0, 0), left, true, new float3(0, 30, 0)); save = Work.Reload(save); h = save.hulks[0]; Assert.AreEqual(left.Length, h.modules.Length); Assert.IsTrue(h.intact); var site = Hulks.Site(h, G); Assert.AreEqual(v.def.sections.Length + v.def.mounts.Count(m => m.defaultModule && m.defaultModule.role == ModuleRole.Port), site.pieces.Length, "her hull, with the boarding ports on it"); Assert.AreEqual(left.Length, site.items.Count(i => i.modules.Length > 0)); var finds = Salvage.Left(save, site); Assert.AreEqual(left.Length, finds.Count(f => f.module)); foreach (var f in finds.Where(f => f.module)) { Assert.Greater(f.module.price, 0); Assert.IsFalse(f.module.forSale); }
            Assert.IsTrue(finds.Any(f => f.module && G.ships.Any(s => s.mounts.Any(m => ShipHardware.Compatible(m, f.module, out _)))), "some of it fits a small ship"); var broken = Hulks.Site(Hulks.Leave(save, "barnard", "T2", "harrow", null, 0, 0, new string[0], false), G); Assert.IsTrue(broken.items.All(i => i.commodity)); Assert.Greater(broken.items.Length, 1);
        }

        [Test] public void GamesFromM005Load()
        {
            var s = JsonUtility.FromJson<SaveData>("{\"version\":1,\"clock\":50,\"credits\":900,\"activeShip\":\"shrike\",\"ships\":[{\"id\":\"wayfarer\"},{\"id\":\"shrike\",\"damage\":0.25}],\"system\":\"barnard\",\"qw\":1,\"kills\":3,\"hulks\":[{\"id\":\"hulk_1\",\"name\":\"Spite\",\"system\":\"barnard\",\"vessel\":\"raider\",\"seed\":5,\"expires\":70}],\"standing\":[{\"with\":\"barnard\",\"value\":22}],\"contracts\":[{\"id\":\"S-kessler7-6-0\",\"kind\":2,\"origin\":\"kessler7\",\"destination\":\"kessler7\",\"foe\":\"Bones Marwick\",\"foes\":1,\"units\":1,\"state\":1,\"reward\":1300}]}"); Assert.IsTrue(s.Repair()); Assert.AreEqual("shrike", s.activeShip); Assert.AreEqual(0.25f, s.Ship("shrike").damage, 0.001f); Assert.AreEqual(ContractKind.Bounty, s.contracts[0].kind); Assert.AreEqual(22, Standing.Of(s, "barnard")); Assert.Greater(Hulks.Site(s.hulks[0], G).items.Length, 1);
        }
    }
}
