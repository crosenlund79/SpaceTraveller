using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Ships;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Tests
{
    public class CombatRuleTests
    {
        static GameAssets G => Work.G;
        static Combatant Body(string ship) { var d = G.Npc(ship) ?? G.Ship(ship); var l = Loadout.Of(d); var b = new Combatant(); b.Fit(d, l, Loadout.PowerShare(l), true); return b; }

        [Test] public void ShieldsTakeHitsFirstBreakAndComeBack()
        {
            var b = Body("wayfarer"); Assert.Greater(b.shieldMax, 0, "every ship leaves the yard with a shield"); float hull = b.hull; var blow = new Blow { damage = 10, shieldFactor = 1, hullFactor = 1 }; Assert.AreEqual(HitResult.Shield, b.Take(blow)); Assert.AreEqual(hull, b.hull); HitResult r; int n = 0; do r = b.Take(blow); while (r == HitResult.Shield && ++n < 1000); Assert.AreEqual(HitResult.ShieldDown, r); Assert.AreEqual(0, b.shield); Assert.AreEqual(HitResult.Hull, b.Take(blow)); Assert.Less(b.hull, hull);
            b.Tick(b.shieldDelay); Assert.AreEqual(0, b.shield, "a broken shield needs longer"); b.Tick(Combatant.BrokenPause + 0.1f); b.Tick(1); Assert.Greater(b.shield, 0); float left = b.hull; b.Tick(1000); Assert.AreEqual(b.shieldMax, b.shield, 0.01f); Assert.AreEqual(left, b.hull, "a hull does not heal"); b.Take(new Blow { damage = 1e6f, shieldFactor = 1, hullFactor = 1 }); Assert.IsTrue(b.Dead); Assert.AreEqual(HitResult.None, b.Take(blow)); Assert.AreEqual(HitResult.None, Body("wayfarer").Take(new Blow { damage = float.NaN }));
        }

        [Test] public void EquipmentChangesAFight()
        {
            var s = Work.New(1000000); Ownership.Acquire(s, "shrike", 58000); var d = G.Ship("shrike"); var plain = Equipment.Sheet(s, d, G); float Mod(string mount, string m, System.Func<FitSheet, float> f) => f(Equipment.Sheet(s, d, G, mount, G.Module(m))); Assert.Greater(Mod("shield", "shield_m1", f => f.shield), plain.shield * 2); Assert.Greater(Mod("shield_2", "armour_a2", f => f.hull), plain.hull + 400); Assert.Greater(Mod("shield_2", "armour_a2", f => f.mass), plain.mass + 2000, "armour is heavy"); Assert.Greater(Mod("wing_s", "turret_h9", f => f.damage), 0);
            var guns = G.components.Where(c => c.damage > 0).ToArray(); Assert.GreaterOrEqual(guns.Length, 5); foreach (var g in guns) { Assert.IsTrue(g.range > 500 && g.shotsPerSecond > 0 && g.projectileSpeed > 300 && g.shieldFactor > 0 && g.hullFactor > 0 && g.energy > 0, g.id); } var pulse = G.Component("pulse_lance"); var heavy = G.Component("cannon_heavy"); Assert.Greater(pulse.shieldFactor, 1.3f); Assert.Less(pulse.hullFactor, 0.8f); Assert.Greater(heavy.damage, 5 * pulse.damage); Assert.Greater(pulse.projectileSpeed, 2 * heavy.projectileSpeed); float rate = Body("shrike").energyRate; Assert.Less(Combatant.Sustained(pulse, rate * 0.5f), Combatant.Dps(pulse), "hungry guns run dry");
        }

        [Test] public void TheLeadMarkMeetsAMovingTarget()
        {
            var r = new Unity.Mathematics.Random(7); for (int i = 0; i < 300; i++) { float3 at = r.NextFloat3Direction() * r.NextFloat(200, 2500), v = r.NextFloat3Direction() * r.NextFloat(0, 300), mine = r.NextFloat3Direction() * r.NextFloat(0, 200); float t = Lead.Time(at, v - mine, 900); Assert.Greater(t, 0); float3 aim = Lead.Point(0, mine, at, v, 900), dir = math.normalize(aim); if (t < 6) Assert.Less(math.distance(dir * 900 * t + mine * t, at + v * t), 1.5f + 0.01f * math.length(at)); } Assert.Less(Lead.Time(new float3(0, 0, 100), new float3(0, 0, 1000), 900), 0, "nothing catches a faster target");
        }

        [Test] public void PilotsPressAttacksTurnAwayAndNeverSpinOnTheSpot()
        {
            foreach (string id in new[] { "raider", "patrol", "brute" })
            {
                var d = G.Npc(id); var v = d.flight.values; var p = new Pilot(3) { skill = 0.5f, heavy = v.pitchRate < 40 }; var s = new FlightState { rotation = quaternion.LookRotationSafe(new float3(0, 0, -1), new float3(0, 1, 0)) }; float3 at = new float3(0, 0, 2500), foe = 0, foeV = new float3(60, 0, 0); float fired = 0, near = 1e9f, spin = 0; var did = new System.Collections.Generic.HashSet<Manoeuvre>(); const float dt = 1 / 30f;
                for (int i = 0; i < 30 * 90; i++) { var q = p.Fight(s, new Contact { position = at, velocity = s.velocity, radius = 8 }, new Contact { position = foe, velocity = foeV, radius = 8 }, 1, 1, 850, dt); if (i % 200 == 100) p.Struck(0.3f); FlightModel.Step(ref s, q, v, FlightPerformance.Nominal, dt); at += s.velocity * dt; foe += foeV * dt; did.Add(p.doing); if (p.Firing && Pilot.Angle(s, math.normalize(p.Aim - at)) < 25) fired += dt; near = math.min(near, math.distance(at, foe)); spin = math.max(spin, math.degrees(math.length(s.angularVelocity))); Assert.IsTrue(math.all(math.isfinite(at)), id); }
                Assert.Greater(fired, 6, id + " gets shots in"); Assert.Less(near, 1500, id + " closes in"); Assert.Greater(near, 12, id + " does not ram"); Assert.Greater(did.Count, 1, id + " varies its flying"); Assert.Less(spin, math.length(new float3(v.pitchRate, v.yawRate, v.rollRate)) * 1.05f, id + " turns as its hull allows"); p.Fight(s, new Contact { position = at }, new Contact { position = foe }, 0.1f, 1, 850, dt); if (id == "raider") { p.nerve = 0.3f; p.Fight(s, new Contact { position = at }, new Contact { position = foe }, 0.1f, 1, 850, dt); Assert.AreEqual(Manoeuvre.Retreat, p.doing); }
            }
        }

        [Test] public void AStrayBurstIsAWarningAndOnlyShootingOnIsAnAssault()
        {
            var o = new Sides.Offences(); Assert.AreEqual(Sides.Offences.Verdict.Warning, o.Hit(7, 100)); for (float t = 100.1f; t < 102; t += 0.1f) Assert.AreEqual(Sides.Offences.Verdict.Same, o.Hit(7, t), "the rest of the burst");
            Assert.AreEqual(Sides.Offences.Verdict.Warning, o.Hit(8, 101), "every crew warns for itself"); Assert.AreEqual(Sides.Offences.Verdict.Assault, o.Hit(7, 103), "shooting on after the warning"); Assert.AreEqual(Sides.Offences.Verdict.Assault, o.Hit(8, 200), "later as well"); o.Clear(); Assert.AreEqual(Sides.Offences.Verdict.Warning, o.Hit(7, 201));
        }

        [Test] public void EveryVesselCanBeBuiltAndHasItsPlace()
        {
            foreach (string id in new[] { "hauler", "digger", "patrol", "raider", "brute" }) { var d = G.Npc(id); Assert.IsNotNull(d, id); Assert.IsTrue(Models.ModelLibrary.Has(d.hullModel)); Assert.Greater(d.collision.Length, 0); Assert.IsTrue(d.mounts.Any(m => m.type == MountType.MainEngine && m.defaultModule)); foreach (var m in d.mounts) if (m.defaultModule) Assert.IsTrue(ShipHardware.Compatible(m, m.defaultModule, out _), id + " " + m.id); var l = Loadout.Of(d); Assert.AreEqual(1, Loadout.PowerShare(l), 0.001f, id + " can feed itself"); Assert.AreEqual(id == "hauler" || id == "digger", Loadout.Dps(l) <= 0, id); } foreach (var y in G.systems) Assert.Greater(y.traffic.haulers + y.traffic.patrols, 0, y.id);
            Assert.IsTrue(Sides.Enemies(Side.Pirate, Side.Civil)); Assert.IsFalse(Sides.Enemies(Side.Law, Side.Civil)); Assert.IsFalse(Sides.Enemies(Side.Pirate, Side.Pirate)); Assert.AreEqual(Stance.Neutral, Sides.Toward(Side.Civil, false)); Assert.AreEqual(Stance.Hostile, Sides.Toward(Side.Law, true)); Assert.AreEqual(Stance.Hostile, Sides.Toward(Side.Pirate, false));
        }
    }

    public class SecurityTests
    {
        static GameAssets G => Work.G; static readonly SettlementDefinition[] Offices = Work.G.Sites.Where(s => s.Offers(ServiceKind.Mercenary)).ToArray();

        [Test] public void SecurityBoardsAreFullReachableAndNeverRerolled()
        {
            Assert.Greater(Offices.Length, 1); for (int day = 0; day < 60; day++) foreach (var site in Offices)
            {
                var s = Work.New(); s.clock = day * 9.7; var a = Contracts.SecurityBoard(s, G, site); var b = Contracts.SecurityBoard(s, G, site); Assert.AreEqual(Contracts.SecurityOffers, a.Count); var sys = G.SystemOf(site.id); Assert.IsTrue(a.Any(c => Standing.Needed(c.difficulty) <= Standing.Least), "there is always something for a stranger, or for somebody in disgrace"); if (site.id == "kessler7") Assert.AreEqual(9, a.Select(c => c.kind).Distinct().Count());
                for (int i = 0; i < a.Count; i++) { var c = a[i]; Assert.AreEqual(JsonUtility.ToJson(c), JsonUtility.ToJson(b[i])); Assert.IsTrue(c.Security); if (c.kind != ContractKind.Recovery) Assert.Greater(c.foes, 0); Assert.Greater(c.reward, 500); Assert.IsTrue(sys.Site(c.destination), "never leads out of the system"); Assert.IsTrue(math.all(math.isfinite(c.Place))); if (c.kind == ContractKind.Escort) Assert.AreNotEqual(c.origin, c.destination); else { Assert.Greater(math.length(c.Place), sys.star.radiusKm * 1000 * 1.5, "not in the star"); foreach (var p in sys.planets) Assert.Greater(math.distance(c.Place, sys.PositionOf(p)), p.radiusKm * 1000 * 1.5, $"{c.id} not in {p.displayName}"); } }
            }
            foreach (var site in G.Sites.Where(x => !x.Offers(ServiceKind.Mercenary))) Assert.AreEqual(0, Contracts.SecurityBoard(Work.New(), G, site).Count);
        }

        [Test] public void EveryKindPaysExactlyOnceAndSurvivesSaving()
        {
            foreach (var kind in new[] { ContractKind.Bounty, ContractKind.Escort, ContractKind.Protection, ContractKind.Distress })
            {
                var s = Work.New(); Standing.Add(s, "barnard", 60); var offer = Contracts.SecurityBoard(s, G, Work.Site("kessler7")).First(c => c.kind == kind); long money = s.credits; Assert.IsFalse(Contracts.Complete(s, G, offer, "not signed")); Assert.AreEqual(ContractResult.Ok, Contracts.Accept(s, offer, 16)); Assert.AreNotEqual(ContractResult.Ok, Contracts.Accept(s, offer, 16)); Assert.IsFalse(Contracts.SecurityBoard(s, G, Work.Site("kessler7")).Any(c => c.id == offer.id), "a signed contract leaves the board"); Assert.AreEqual(0, s.CargoUnits, "nothing is loaded"); s = Work.Reload(s); var c1 = Contracts.Find(s, offer.id); Assert.IsTrue(c1.Open); Assert.AreEqual(offer.Place, c1.Place); Assert.AreEqual(offer.foe, c1.foe); Assert.AreNotEqual(ContractResult.Ok, Contracts.Deliver(s, c1, c1.destination), "cannot be handed over at a counter");
                float name = Standing.Of(s, "barnard"); Assert.IsTrue(Contracts.Complete(s, G, c1, "Done")); Assert.AreEqual(money + c1.reward, s.credits); Assert.AreEqual(c1.reward, s.fromSecurity); Assert.Greater(Standing.Of(s, "barnard"), name); Assert.IsFalse(Contracts.Complete(s, G, c1, "again")); s = Work.Reload(s); Assert.IsFalse(Contracts.Complete(s, G, Contracts.Find(s, offer.id), "after loading")); Assert.AreEqual(money + c1.reward, s.credits); Assert.IsFalse(Contracts.SecurityBoard(s, G, Work.Site("kessler7")).Any(c => c.id == offer.id), "and does not come back");
            }
        }

        [Test] public void BrokenPromisesCostMoneyAndStandingButThereIsAWayBack()
        {
            var s = Work.New(); for (int i = 0; i < 40; i++) { s.clock = i * 8 + 0.5; var c = Contracts.SecurityBoard(s, G, Work.Site("kessler7")).First(x => Standing.Needed(x.difficulty) <= Standing.Least); Assert.AreEqual(ContractResult.Ok, Contracts.Accept(s, c, 16)); Contracts.Fail(s, Contracts.Find(s, c.id), "Lost", G); } Assert.GreaterOrEqual(s.credits, 0); Assert.AreEqual(Standing.Least, Standing.Of(s, "barnard")); Assert.AreEqual("DISTRUSTED", Standing.Name(Standing.Of(s, "barnard")));
            var hard = Contracts.SecurityBoard(s, G, Work.Site("kessler7")).First(x => x.difficulty >= 3); Assert.AreEqual(ContractResult.NoTrust, Contracts.CanAccept(s, hard, 16)); for (int i = 40; i < 80; i++) { s.clock = i * 8 + 0.5; var c = Contracts.SecurityBoard(s, G, Work.Site("kessler7")).First(x => Standing.Needed(x.difficulty) <= Standing.Least); Assert.AreEqual(ContractResult.Ok, Contracts.Accept(s, c, 16)); Assert.IsTrue(Contracts.Complete(s, G, Contracts.Find(s, c.id), "Done")); } Assert.Greater(Standing.Of(s, "barnard"), Standing.Trusted); Assert.AreEqual(0, Standing.Of(s, "gliese687"), "reputation is local");
        }

        [Test] public void DefeatIsExpensiveNeverFinal()
        {
            foreach (long money in new long[] { 0, 7, 2400, 900000 })
            {
                var s = Work.New(money); s.Add("ore", 5, 100); var f = Contracts.Offers(s, G, Work.Site("kessler7"), ContractKind.Freight).First(c => c.units <= 8); Assert.AreEqual(ContractResult.Ok, Contracts.Accept(s, f, 16)); var kept = Work.Census(s); s.contracts.Add(new Contract { id = "S-kessler7-1-0", kind = ContractKind.Bounty, origin = "kessler7", destination = "kessler7", units = 1, state = ContractState.Accepted, reward = 500 }); long fee = Hull.Lost(s, G); Assert.LessOrEqual(fee, Hull.MostRescueFee); Assert.GreaterOrEqual(s.credits, 0); Assert.AreEqual(0, s.CargoUnits); Assert.AreEqual(ContractState.Failed, Contracts.Find(s, f.id).state); Assert.IsTrue(Contracts.Find(s, "S-kessler7-1-0").Open, "a bounty can be tried again"); CollectionAssert.AreEquivalent(kept, Work.Census(s)); Assert.AreEqual(1, s.ships.Count); Assert.AreEqual(0.6f, s.Ship("wayfarer").damage, 0.001f);
                s = Work.Reload(s); Assert.AreEqual(0.6f, s.Ship("wayfarer").damage, 0.001f); long before = s.credits; long paid = Hull.Repair(s, s.Ship("wayfarer"), 420); Assert.AreEqual(before - paid, s.credits); Assert.GreaterOrEqual(s.credits, 0); if (before >= Hull.RepairCost(252)) Assert.AreEqual(0, s.Ship("wayfarer").damage); Assert.LessOrEqual(s.Ship("wayfarer").damage, 0.6f); 
            }
        }

        [Test] public void WrecksOfDestroyedShipsAreRememberedSalvagedOnceAndForgotten()
        {
            var s = Work.New(); var ids = new System.Collections.Generic.List<string>(); for (int i = 0; i < 9; i++) ids.Add(Hulks.Leave(s, "barnard", "Test " + i, i % 2 == 0 ? "raider" : "hauler", i % 2 == 0 ? "" : "metals", 20, new double3(i * 1e6, 5, 6)).id); Assert.AreEqual(Hulks.Most, s.hulks.Count); Assert.AreEqual(9, ids.Distinct().Count()); s = Work.Reload(s); Assert.AreEqual(Hulks.Most, s.hulks.Count);
            var h = s.hulks.Last(); var a = Hulks.Site(h, G); var b = Hulks.Site(h, G); Assert.AreEqual(JsonUtility.ToJson(a), JsonUtility.ToJson(b), "the same wreck every time"); Assert.Greater(a.items.Length, 1); foreach (var i in a.items) Assert.IsTrue(i.commodity || i.modules != null && i.modules.Length > 0 && i.modules.All(m => m)); foreach (var hk in s.hulks) foreach (var p in Hulks.Site(hk, G).pieces) Assert.IsTrue(Models.ModelLibrary.Has(p.model));
            Salvage.Discover(s, a); Assert.IsNotNull(s.Wreck(h.id)); s.clock += Hulks.Hours + 1; Hulks.Expire(s); Assert.AreEqual(0, s.hulks.Count); Assert.IsNull(s.Wreck(h.id));
        }

        [Test] public void GamesFromM004LoadAndGetAShield()
        {
            string old = "{\"version\":1,\"clock\":120,\"credits\":5000,\"activeShip\":\"wayfarer\",\"ships\":[{\"id\":\"wayfarer\",\"hardware\":[{\"mount\":\"dorsal\",\"module\":\"mining_m1\",\"components\":[\"mining_beam\"]}]}],\"cargo\":[],\"markets\":[],\"system\":\"barnard\",\"qw\":1,\"contracts\":[{\"id\":\"M-kessler7-3-1\",\"kind\":1,\"origin\":\"kessler7\",\"destination\":\"kessler7\",\"commodity\":\"ore\",\"units\":20,\"delivered\":4,\"state\":1,\"reward\":900}]}";
            var s = JsonUtility.FromJson<SaveData>(old); Assert.IsTrue(s.Repair()); Assert.AreEqual(5000, s.credits); Assert.AreEqual(0, s.Ship("wayfarer").damage); Assert.AreEqual(0, Standing.Of(s, "barnard")); Assert.AreEqual(0, s.hulks.Count); var c = Contracts.Find(s, "M-kessler7-3-1"); Assert.IsTrue(c.Open); Assert.IsFalse(c.Security); Assert.AreEqual(4, c.delivered); var f = Equipment.Sheet(s, G.starterShip, G); Assert.Greater(f.shield, 0); Assert.AreEqual(8, f.mining, 0.01f); Assert.AreEqual(1, f.Power, 0.001f);
            s.standing = null; s.hulks = null; s.ships[0].damage = float.NaN; Assert.IsTrue(s.Repair()); Assert.IsNotNull(s.standing); Assert.IsNotNull(s.hulks); Assert.AreEqual(0, s.ships[0].damage);
        }
    }
}
