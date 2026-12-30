using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Tests
{
    /// <summary>Shared by the tests of M004: a new game without anything on screen.</summary>
    static class Work
    {
        public static GameAssets G => Load.Assets; public static SaveData New(long credits = SaveData.StartCredits) { var s = SaveData.New(G.starterShip.id, G.system.id); s.credits = credits; return s; }
        public static SettlementDefinition Site(string id) => G.Sites.First(s => s.id == id); public static string Json(SaveData s) => JsonUtility.ToJson(s);
        public static SaveData Reload(SaveData s) { var r = JsonUtility.FromJson<SaveData>(Json(s)); Assert.IsTrue(r.Repair()); return r; }
        /// <summary>Every module the player owns, by id, wherever it is.</summary>
        public static Dictionary<string, int> Census(SaveData s) { foreach (var o in s.ships) Equipment.Fit(s, G.Ship(o.id)); return s.ships.SelectMany(o => o.hardware).Select(r => r.module).Concat(s.stores.Select(m => m.module)).Where(m => !string.IsNullOrEmpty(m)).GroupBy(m => m).ToDictionary(x => x.Key, x => x.Count()); }
        public static List<AsteroidField.Rock> Rocks(int span = 4)
        {
            var b = G.system.belt; var list = new List<AsteroidField.Rock>(); var a = new NativeArray<AsteroidField.Rock>(200, Allocator.Temp); var mid = (int3)math.floor(G.system.OutpostPosition / AsteroidField.CellSize);
            for (int x = -span; x <= span; x++) for (int z = -span; z <= span; z++) { int n = AsteroidField.CellRocks(mid + new int3(x, 0, z), b.seed, b.orbitKm * 1000, b.halfWidthKm * 1000, b.halfHeightKm * 1000, 0, 0, a, 0); for (int i = 0; i < n; i++) list.Add(a[i]); } a.Dispose(); return list;
        }
    }

    /// <summary>Weeks of business without flying a metre: the rules of trade, contracts, deadlines and saved games, played directly.</summary>
    public class SeasonTests
    {
        static GameAssets G => Work.G;

        /// <summary>A trader who buys, sells, signs, delivers, forgets and gives up, by the numbers of a seed. Every credit is entered into a ledger kept outside the game.</summary>
        static SaveData Season(uint seed, int visits, bool reload)
        {
            var r = new Unity.Mathematics.Random(seed | 1); var s = Work.New(20000); var m = new Markets(s, G.Sites); long ledger = s.credits; var paid = new HashSet<string>(); var ports = G.system.sites; const int Hold = 30;
            for (int v = 0; v < visits; v++)
            {
                s.clock += r.NextFloat(1, 14); m.Advance(); foreach (var c in Contracts.Expire(s, G) ?? new List<Contract>()) { Assert.IsFalse(paid.Contains(c.id)); ledger -= System.Math.Min(ledger, c.penalty); } Assert.AreEqual(ledger, s.credits, "deadlines"); var site = ports[r.NextInt(ports.Length)]; var market = m.At(site.id);
                foreach (var c in Contracts.Open(s).ToArray())
                {
                    long had = s.credits; float what = r.NextFloat(); if (c.Security) { if (what < 0.5f) { Assert.IsTrue(Contracts.Complete(s, G, c, "Done")); Assert.IsTrue(paid.Add(c.id), "paid twice: " + c.id); ledger += c.reward; } else if (what < 0.65f) { Contracts.Fail(s, c, "Lost", G); ledger -= System.Math.Min(had, c.penalty); } }
                    else if (Contracts.Deliverable(s, c, site.id) > 0) { Assert.AreEqual(ContractResult.Ok, Contracts.Deliver(s, c, site.id)); if (!c.Open) { Assert.IsTrue(paid.Add(c.id), "paid twice: " + c.id); ledger += c.reward; } } Assert.AreEqual(ledger, s.credits, c.id); Assert.IsFalse(!c.Open && Contracts.Complete(s, G, c, "again"));
                }
                foreach (var kind in new[] { ContractKind.Freight, ContractKind.Bounty, ContractKind.Warship, ContractKind.Recovery }) foreach (var c in Contracts.Offers(s, G, site, kind)) if (r.NextFloat() < 0.4f && Contracts.CanAccept(s, c, Hold) == ContractResult.Ok) { Assert.IsFalse(paid.Contains(c.id), "offered again: " + c.id); Assert.AreEqual(ContractResult.Ok, Contracts.Accept(s, c, Hold)); }
                for (int i = 0; i < site.market.Length; i++)
                {
                    int own = s.Units(site.market[i].commodity.id); if (own > 0 && r.NextFloat() < 0.6f) { long pay = market.PaidForSelling(i, own); if (market.Sell(s, i, own) == TradeResult.Ok) ledger += pay; } else if (r.NextFloat() < 0.3f) { int n = System.Math.Min(4, market.MostToBuy(s, Hold, i)); if (n > 0) { long cost = market.CostToBuy(i, n); Assert.AreEqual(TradeResult.Ok, market.Buy(s, Hold, i, n)); ledger -= cost; } }
                }
                Assert.AreEqual(ledger, s.credits, $"visit {v}"); Assert.GreaterOrEqual(s.credits, 0); Assert.LessOrEqual(s.CargoUnits, Hold); if (reload) { s = Work.Reload(s); m = new Markets(s, G.Sites); Assert.AreEqual(ledger, s.credits, "after loading"); }
            }
            Assert.Greater(paid.Count, 5, "a season without work proves nothing"); return s;
        }

        [Test] public void WeeksOfBusinessKeepEveryCreditAccountedFor() { for (uint seed = 1; seed <= 12; seed++) Season(seed * 7919, 80, false); }
        [Test] public void SavingAndLoadingAtEveryStopChangesNothing()
        {
            for (uint seed = 1; seed <= 6; seed++) { SaveData a = Season(seed * 104729, 60, false), b = Season(seed * 104729, 60, true); Assert.AreEqual(a.credits, b.credits); Assert.AreEqual(a.clock, b.clock, 1e-9, "a saved number keeps 15 digits"); CollectionAssert.AreEqual(a.contracts.Select(c => c.id + c.state), b.contracts.Select(c => c.id + c.state)); CollectionAssert.AreEqual(a.cargo.Select(l => l.id + l.units + l.contract), b.cargo.Select(l => l.id + l.units + l.contract)); }
        }
        [Test] public void TheSameSeedGivesTheSameSeason() => Assert.AreEqual(Work.Json(Season(4711, 60, false)), Work.Json(Season(4711, 60, false)));
    }

    public class ContractTests
    {
        static GameAssets G => Work.G;
        static Contract Offer(SaveData s, string site, ContractKind k, System.Func<Contract, bool> ok = null) { for (int i = 0; i < 60; i++) { var c = Contracts.Offers(s, G, Work.Site(site), k).FirstOrDefault(ok ?? (_ => true)); if (c != null) return c; s.clock += Contracts.BoardHours; } Assert.Fail("no such offer at " + site); return null; }

        [Test] public void BoardsAreFullSensibleAndNeverRerolled()
        {
            for (int day = 0; day < 40; day++) foreach (var site in G.Sites) foreach (var k in new[] { ContractKind.Freight, ContractKind.Mining })
            {
                var s = Work.New(); s.clock = day * 11.3; var a = Contracts.Offers(s, G, site, k); var b = Contracts.Offers(s, G, site, k); bool office = site.Offers(k == ContractKind.Freight ? ServiceKind.Freight : ServiceKind.Mining); Assert.AreEqual(office ? k == ContractKind.Freight ? Contracts.FreightOffers : Contracts.MiningOffers : 0, a.Count, site.id); Assert.AreEqual(a.Count, a.Select(c => c.id).Distinct().Count()); if (!office) continue;
                for (int i = 0; i < a.Count; i++) { var c = a[i]; Assert.AreEqual(JsonUtility.ToJson(c), JsonUtility.ToJson(b[i]), "reloading shows the same board"); Assert.IsNotNull(G.Commodity(c.commodity)); Assert.Greater(c.units, 0); Assert.Greater(c.reward, 100); Assert.That(c.difficulty, Is.InRange(1, 4)); Assert.IsTrue(G.Sites.Any(x => x.id == c.destination)); if (k == ContractKind.Freight) { Assert.AreNotEqual(c.origin, c.destination); Assert.LessOrEqual(c.units, G.Ship("drayhorse").cargoCapacity); } }
                if (k == ContractKind.Freight) Assert.GreaterOrEqual(a.Count(c => c.units <= G.starterShip.cargoCapacity), 3, "a starter ship always finds work");
            }
        }

        [Test] public void BoardsHaveLocalAndDistantWorkWithAndWithoutDeadline()
        {
            var all = new List<Contract>(); for (int i = 0; i < 20; i++) { var s = Work.New(); s.clock = i * 8 + 1; all.AddRange(Contracts.Offers(s, G, Work.Site("kessler7"), ContractKind.Freight)); }
            var near = G.systems[0].sites.Select(d => d.id).ToArray(); Assert.GreaterOrEqual(all.Where(c => !near.Contains(c.destination)).Select(c => G.SystemOf(c.destination).id).Distinct().Count(), 6, "work leads to most of the other stars"); Assert.IsTrue(all.Any(c => c.destination == "anvil")); Assert.IsTrue(all.Any(c => c.hours == 0)); Assert.IsTrue(all.Any(c => c.hours > 0)); Assert.Greater(all.Where(c => !near.Contains(c.destination)).Average(c => c.reward / (double)c.units), all.Where(c => near.Contains(c.destination)).Average(c => c.reward / (double)c.units), "distance pays");
        }

        [Test] public void FreightIsSealedDeliveredOnceAndPaidOnce()
        {
            var s = Work.New(); s.Add("ore", 2, 80); var c = Offer(s, "kessler7", ContractKind.Freight, x => x.units <= 12); long money = s.credits; Assert.AreEqual(ContractResult.Ok, Contracts.Accept(s, c, 16)); Assert.AreEqual(2 + c.units, s.CargoUnits); Assert.AreEqual(c.commodity == "ore" ? 2 : 0, s.Units(c.commodity), "sealed goods are not the player's");
            // No market sees them, not even the one that trades the same thing.
            var all = new Markets(s, G.Sites); foreach (var site in G.Sites) { var m = all.At(site.id); int i = m.Find(c.commodity); if (i >= 0) Assert.AreEqual(TradeResult.NoCargo, m.Sell(s, i, c.units)); }
            Assert.AreEqual(ContractResult.Taken, Contracts.Accept(s, c, 1000)); Assert.IsFalse(Contracts.Offers(s, G, Work.Site("kessler7"), ContractKind.Freight).Any(o => o.id == c.id), "taken offers leave the board"); string wrong = G.Sites.First(x => x.id != c.destination).id; Assert.AreEqual(ContractResult.WrongPlace, Contracts.Deliver(s, c, wrong)); Assert.AreEqual(money, s.credits);
            s = Work.Reload(s); c = Contracts.Find(s, c.id); Assert.IsTrue(c.Open); Assert.AreEqual(c.units, Contracts.Deliverable(s, c, c.destination)); Assert.AreEqual(ContractResult.Ok, Contracts.Deliver(s, c, c.destination)); Assert.AreEqual(money + c.reward, s.credits); Assert.AreEqual(2, s.CargoUnits); Assert.AreEqual(ContractState.Completed, c.state);
            Assert.AreEqual(ContractResult.NotAccepted, Contracts.Deliver(s, c, c.destination)); s = Work.Reload(s); Assert.AreEqual(ContractResult.NotAccepted, Contracts.Deliver(s, Contracts.Find(s, c.id), c.destination)); Assert.AreEqual(money + c.reward, s.credits); Assert.AreEqual(ContractResult.Taken, Contracts.CanAccept(s, new Contract { id = c.id, units = c.units, commodity = c.commodity }, 1000)); Assert.AreEqual(c.reward, s.fromFreight);
        }

        [Test] public void SeveralContractsRunSideBySideUpToTheLimit()
        {
            var s = Work.New(); int n = 0; foreach (var site in new[] { "kessler7", "anvil", "emberline" }) foreach (var c in Contracts.Offers(s, G, Work.Site(site), ContractKind.Freight)) { var r = Contracts.Accept(s, c, 100000); if (n < Contracts.MostOpen) Assert.AreEqual(ContractResult.Ok, r); else Assert.AreEqual(ContractResult.TooMany, r); n += r == ContractResult.Ok ? 1 : 0; }
            Assert.AreEqual(Contracts.MostOpen, Contracts.Open(s).Count()); Assert.AreEqual(Contracts.Open(s).Sum(c => c.units), s.CargoUnits); var one = Contracts.Open(s).First(); int others = s.CargoUnits - one.units; Contracts.Deliver(s, one, one.destination); Assert.AreEqual(others, s.CargoUnits, "only its own goods are handed over"); Assert.IsNotNull(Contracts.Tracked(s), "the next contract is tracked");
        }

        [Test] public void FreightNeedsRoomAndOldBoardsAreGone() { var s = Work.New(); var c = Contracts.Offers(s, G, Work.Site("kessler7"), ContractKind.Freight).Last(); string before = Work.Json(s); Assert.AreEqual(ContractResult.NoSpace, Contracts.Accept(s, c, c.units - 1)); Assert.AreEqual(before, Work.Json(s)); s.clock += Contracts.BoardHours; Assert.AreEqual(ContractResult.Gone, Contracts.Accept(s, c, 1000)); }

        [Test] public void MissedDeadlinesFailTakeTheGoodsAndCostTheFee()
        {
            var s = Work.New(); var c = Offer(s, "kessler7", ContractKind.Freight, x => x.hours > 0 && x.units <= 16); Contracts.Accept(s, c, 16); long money = s.credits; s.clock = c.deadline - 0.01; Assert.IsNull(Contracts.Expire(s, G)); s.clock = c.deadline + 0.01; Assert.AreEqual(1, Contracts.Expire(s, G).Count); Assert.AreEqual(ContractState.Failed, c.state); Assert.AreEqual(0, s.CargoUnits, "nobody keeps the goods"); Assert.AreEqual(money - c.penalty, s.credits); Assert.IsNull(Contracts.Expire(s, G)); Assert.AreEqual(ContractResult.NotAccepted, Contracts.Deliver(s, c, c.destination));
            s.credits = 3; c = Offer(s, "kessler7", ContractKind.Freight, x => x.units <= 16); Contracts.Accept(s, c, 16); Contracts.Fail(s, c, "Given up", G); Assert.AreEqual(0, s.credits, "debts do not exist");
        }

        [Test] public void MiningOrdersTakeOnlyWhatThePlayerMined()
        {
            var s = Work.New(100000); var c = Offer(s, "kessler7", ContractKind.Mining, x => x.commodity == "ore"); Contracts.Accept(s, c, 16); Assert.AreEqual(0, s.CargoUnits); s.Add("ore", 40, 1600); Assert.AreEqual(ContractResult.NothingToDeliver, Contracts.Deliver(s, c, "kessler7"), "bought ore does not count");
            s.Add("ore", 3, 0, 3); long money = s.credits; Assert.AreEqual(ContractResult.Ok, Contracts.Deliver(s, c, "kessler7")); Assert.AreEqual(3, c.delivered); Assert.AreEqual(money, s.credits, "paid when complete"); s = Work.Reload(s); c = Contracts.Find(s, c.id); Assert.AreEqual(3, c.delivered); s.Add("ore", 50, 0, 50); int hold = s.CargoUnits; Contracts.Deliver(s, c, "kessler7"); Assert.AreEqual(ContractState.Completed, c.state); Assert.AreEqual(hold - (c.units - 3), s.CargoUnits, "takes no more than it asked for"); Assert.AreEqual(money + c.reward, s.credits); Assert.AreEqual(40, s.Units("ore") - s.Mined("ore"), "bought ore stays");
        }

        [Test] public void DamagedSavesCannotMintGoodsOrRewards()
        {
            var s = Work.New(); var c = Offer(s, "kessler7", ContractKind.Freight, x => x.units <= 16); Contracts.Accept(s, c, 16); s.cargo.Add(new CargoLot { id = "platinoids", units = 50, contract = "F-none-0-0" }); s.cargo.Find(l => l.contract == c.id).units = 9999; var r = Work.Reload(s); Assert.AreEqual(c.units, r.CargoUnits);
            s.cargo.Clear(); r = Work.Reload(s); Assert.AreEqual(ContractState.Failed, Contracts.Find(r, c.id).state, "goods gone, contract failed"); r = Work.New(); r.contracts.Add(c); r.contracts.Add(c); r.cargo.Add(new CargoLot { id = c.commodity, units = c.units, contract = c.id }); r = Work.Reload(r); Assert.AreEqual(1, r.contracts.Count);
        }

        [Test] public void HistoryStaysShortWithoutReopeningAnOffer()
        {
            var s = Work.New(); for (int i = 0; i < 200; i++) { var c = Offer(s, "kessler7", ContractKind.Freight, x => x.units <= 16); string id = c.id; Assert.AreEqual(ContractResult.Ok, Contracts.Accept(s, c, 16)); Contracts.Deliver(s, c, c.destination); Assert.IsFalse(Contracts.Offers(s, G, Work.Site("kessler7"), ContractKind.Freight).Any(o => o.id == id)); s.clock += 1.7; } Assert.LessOrEqual(s.contracts.Count, Contracts.History + 20);
        }
    }

    public class EquipmentTests
    {
        static GameAssets G => Work.G; static ModuleDefinition M(string id) => G.modules.First(m => m.id == id);

        [Test] public void EverythingHasAPriceATierAndSomewhereToGo()
        {
            foreach (var m in G.modules)
            {
                // Rare equipment is found aboard other ships. Warships are built from parts of their own: what works is salvaged from them, some of it too large for any other ship, and drives and vents are worth nothing.
                bool war = !m.forSale && G.npcShips.Any(s => (s.Capital || m.price == 0) && s.mounts.Any(p => p.defaultModule == m)); if (!war) Assert.Greater(m.price, 0, m.id); Assert.Greater(m.mass, 0, m.id); Assert.IsFalse(string.IsNullOrEmpty(m.description), m.id); if (!war) Assert.IsTrue(G.ships.Any(s => s.mounts.Any(p => ShipHardware.Compatible(p, m, out _))), m.id + " fits something"); bool shelf = G.Sites.Any(s => s.equipment.Contains(m)), wreck = G.systems.SelectMany(s => s.salvage).Any(w => w.items.Any(i => i.modules.Contains(m)));
                Assert.AreEqual(m.forSale, shelf, m.id + " on a shelf"); if (!m.forSale) Assert.IsTrue(wreck || war || G.systems.Any(s => s.discoveries.Any(d => d.prize == m || d.items.Any(i => i.modules != null && i.modules.Contains(m)))) || (m.tier == EquipmentTier.Prototype || m.tier == EquipmentTier.Legacy) && Boardings.Rare(G, m.tier).Contains(m), m.id + " can be found"); if (m.tier >= EquipmentTier.Prototype) Assert.IsFalse(m.forSale, m.id);
                if (m.role == ModuleRole.Scanner) Assert.IsTrue(m.scanRange > 0 && m.scanSeconds > 0 && m.signalKm > 0 && m.seams > 0, m.id); if (m.role == ModuleRole.Salvage) Assert.IsTrue(m.salvageRange > 0 && m.salvageRate > 0, m.id); if (m.role == ModuleRole.Cargo) Assert.Greater(m.cargoUnits, 0, m.id);
            }
            foreach (var role in new[] { ModuleRole.Turret, ModuleRole.Scanner, ModuleRole.Salvage, ModuleRole.MainEngine, ModuleRole.Booster, ModuleRole.Reactor, ModuleRole.Cargo, ModuleRole.Shield, ModuleRole.Armour }) Assert.GreaterOrEqual(G.modules.Count(m => m.role == role), 2, role + " offers a choice"); Assert.AreEqual(G.modules.Length, G.modules.Select(m => m.id).Distinct().Count());
        }

        [Test] public void ExchangingPartsNeverMakesOrLosesOne()
        {
            var s = Work.New(10000000); foreach (var d in G.ships) if (s.Ship(d.id) == null) Ownership.Acquire(s, d.id, d.price); var r = new System.Random(5); foreach (var m in G.modules) Equipment.Store(s, m); var all = Work.Census(s); int ok = 0;
            for (int i = 0; i < 4000; i++)
            {
                var d = G.ships[r.Next(G.ships.Length)]; string mount = d.mounts[r.Next(d.mounts.Length)].id; var m = G.modules[r.Next(G.modules.Length)]; string before = Work.Json(s); var result = r.Next(4) == 0 ? Equipment.Remove(s, d, G, mount) : Equipment.Install(s, d, G, mount, m); if (result == FitResult.Ok) ok++; else Assert.AreEqual(before, Work.Json(s), "a refusal changes nothing: " + result);
                if (i % 200 == 0) { s = Work.Reload(s); CollectionAssert.AreEquivalent(all, Work.Census(s)); }
            }
            Assert.Greater(ok, 200); CollectionAssert.AreEquivalent(all, Work.Census(s)); foreach (var o in s.ships) { var d = G.Ship(o.id); Assert.AreEqual(d.mounts.Length, o.hardware.Count); foreach (var h in o.hardware) if (h.module != "") Assert.IsTrue(ShipHardware.Compatible(d.mounts[d.FindMount(h.mount)], M(h.module), out _)); Assert.IsTrue(o.hardware.Where(h => h.mount.StartsWith("engine") || h.mount == "reactor").All(h => h.module != ""), "every ship can still fly"); }
        }

        [Test] public void EachShipKeepsItsOwnEquipment()
        {
            var s = Work.New(1000000); Ownership.Acquire(s, "delver", 46000); var way = G.Ship("wayfarer"); var del = G.Ship("delver"); Assert.AreEqual(FitResult.Ok, Equipment.BuyAndInstall(s, del, G, "pod_s", M("mining_m3"), true)); Assert.AreEqual(FitResult.Ok, Equipment.BuyAndInstall(s, way, G, "utility_2", M("recovery_r1"), true)); s = Work.Reload(s);
            Assert.AreEqual("mining_m3", s.Ship("delver").hardware.Find(h => h.mount == "pod_s").module); Assert.AreEqual("mining_m1", s.Ship("delver").hardware.Find(h => h.mount == "pod_p").module); Assert.AreEqual("recovery_r1", s.Ship("wayfarer").hardware.Find(h => h.mount == "utility_2").module); Assert.AreEqual("", s.Ship("delver").hardware.Find(h => h.mount == "utility_2").module); Assert.AreEqual(1, Equipment.Stored(s, "mining_m1")); Assert.AreEqual(FitResult.DoesNotFit, Equipment.CanInstall(s, way, G, "dorsal", M("mining_m2")), "a starter ship has no medium mount");
        }

        [Test] public void TradingEquipmentOrShipsForPartsNeverPays()
        {
            foreach (var m in G.modules.Where(m => m.forSale)) { var s = Work.New(100000); Assert.AreEqual(FitResult.Ok, Equipment.Buy(s, m, true)); Assert.AreEqual(FitResult.Ok, Equipment.Sell(s, m)); Assert.Less(s.credits, 100000); Assert.AreEqual(FitResult.NotStored, Equipment.Sell(s, m)); }
            foreach (var d in G.ships.Where(d => d != G.starterShip)) { Assert.Greater(d.price, 0, d.id); Assert.Less(d.mounts.Where(m => m.defaultModule).Sum(m => Equipment.ResaleValue(m.defaultModule)), d.price * 0.6, d.id + " is worth more than her parts"); }
            var p = Work.New(100); string before = Work.Json(p); Assert.AreEqual(FitResult.NoCredits, Equipment.Buy(p, M("mining_m3"), true)); Assert.AreEqual(FitResult.NotForSale, Equipment.Buy(p, M("mining_m1"), false)); Assert.AreEqual(FitResult.NotForSale, Equipment.Buy(p, M("engine_kestrel"), true)); Assert.AreEqual(before, Work.Json(p));
        }

        [Test] public void EquipmentChangesWhatTheShipCanDo()
        {
            var s = Work.New(1000000); var d = G.starterShip; FitSheet Now() => Equipment.Sheet(s, d, G); var a = Now(); Assert.AreEqual(16, a.cargo); Assert.AreEqual(0, a.mining, "guns are not mining tools"); Assert.AreEqual(1, a.Power); Assert.IsNull(a.salvage);
            Equipment.BuyAndInstall(s, d, G, "hold", M("rack_r12"), true); Equipment.BuyAndInstall(s, d, G, "dorsal", M("mining_m1"), true); Equipment.BuyAndInstall(s, d, G, "utility", M("scanner_s2"), true); Equipment.BuyAndInstall(s, d, G, "engine", M("engine_hd44"), true); var b = Now(); Assert.AreEqual(28, b.cargo); Assert.AreEqual(8, b.mining, 0.01f); Assert.AreEqual("scanner_s2", b.scanner.id); Assert.Greater(b.thrust, a.thrust); Assert.Greater(b.cruise, a.cruise); Assert.Less(b.Power, 1, "the standard reactor cannot feed all that"); Equipment.BuyAndInstall(s, d, G, "reactor", M("reactor_c4"), true); Assert.AreEqual(1, Now().Power);
            s.Add("ore", 20); Assert.AreEqual(FitResult.CargoInTheWay, Equipment.Remove(s, d, G, "hold")); Assert.AreEqual(FitResult.Essential, Equipment.Remove(s, d, G, "engine")); s.Take("ore", 10); Assert.AreEqual(FitResult.Ok, Equipment.Remove(s, d, G, "hold")); Assert.AreEqual(16, Now().cargo);
            var v = d.flight.values; var strong = FlightModel.Evaluate(v, 32000, 1, 1.2f, 2, 2, 1.15f); var weak = FlightModel.Evaluate(v, 32000, 1, 1.2f, 2, 2, 1.15f, 0.5f); Assert.Greater(strong.speed, 1); Assert.Greater(strong.cruise, weak.cruise); Assert.Greater(strong.thrust, weak.thrust);
        }

        [Test] public void EveryShipHasAPurposeAndNoneIsBestAtEverything()
        {
            var ships = G.ships; Assert.AreEqual(5, ships.Length); float Speed(ShipDefinition d) => d.flight.values.maxSpeed; float Turn(ShipDefinition d) => d.flight.values.pitchRate; float Side(ShipDefinition d) => d.flight.values.strafeSpeed; float Dig(ShipDefinition d) => d.mounts.Count(m => m.type == MountType.Weapon) * d.miningBonus; ShipDefinition Best(System.Func<ShipDefinition, float> f) => ships.OrderByDescending(f).First();
            Assert.AreEqual("shrike", Best(Speed).id); Assert.AreEqual("shrike", Best(Turn).id); Assert.AreEqual("wayfarer", Best(d => d.flight.values.cruiseSpeed).id); Assert.AreEqual("wayfarer", Best(d => d.flight.values.boostSeconds).id); Assert.IsTrue(ships.OrderBy(d => d.cargoCapacity).Take(2).Select(d => d.id).OrderBy(x => x).SequenceEqual(new[] { "nightjar", "shrike" }), "those who fight or hide pay with their hold"); Assert.AreEqual("nightjar", ships.OrderBy(d => d.stealth).First().id); Assert.AreEqual("drayhorse", Best(d => d.hullPoints).id); Assert.AreEqual("drayhorse", Best(d => d.cargoCapacity).id); Assert.AreEqual("delver", Best(Dig).id); Assert.AreEqual("delver", Best(Side).id); Assert.AreEqual(5, ships.Select(d => d.sound).Distinct().Count(), "five soundscapes"); Assert.AreEqual(5, ships.Select(d => d.purpose).Distinct().Count());
        }

        [Test] public void OlderSavesGetTheirEquipmentWrittenDown()
        {
            // What an M003 game looks like: two ships, one with a changed gun, no lists for work at all.
            string old = "{\"version\":1,\"clock\":77.5,\"credits\":9100,\"activeShip\":\"drayhorse\",\"ships\":[{\"id\":\"wayfarer\",\"hardware\":[{\"mount\":\"dorsal\",\"module\":\"turret_mk1\",\"components\":[\"mining_beam\"]},{\"mount\":\"engine\",\"module\":\"engine_hd40\",\"components\":[]},{\"mount\":\"utility\",\"module\":\"\",\"components\":[]}]},{\"id\":\"drayhorse\",\"hardware\":[]}],\"cargo\":[{\"id\":\"energy_cells\",\"units\":40,\"paid\":4800}],\"markets\":[],\"system\":\"barnard\",\"qw\":1}";
            var s = JsonUtility.FromJson<SaveData>(old); Assert.IsTrue(s.Repair()); Assert.AreEqual(9100, s.credits); Assert.AreEqual(40, s.Units("energy_cells")); Assert.AreEqual(0, s.Mined("energy_cells")); var w = Equipment.Sheet(s, G.starterShip, G); Assert.AreEqual(8, w.mining, 0.01f, "the exchanged head still works"); Assert.IsNull(w.scanner, "what was taken off stays off"); Assert.AreEqual(64, Equipment.Capacity(s, G.Ship("drayhorse"), G)); Assert.AreEqual(1, Equipment.Sheet(s, G.Ship("drayhorse"), G).Power); Assert.AreEqual(0, s.contracts.Count); Assert.IsFalse(s.developer);
        }
    }

    public class MiningTests
    {
        static GameAssets G => Work.G;
        [Test] public void RocksHaveTheirOwnLastingComposition()
        {
            var rocks = Work.Rocks(); Assert.Greater(rocks.Count, 60); Assert.AreEqual(rocks.Count, rocks.Select(r => r.id).Distinct().Count(), "every rock has its own number"); var kinds = new HashSet<RockKind>(); var grades = new HashSet<string>();
            foreach (var r in rocks) { var a = Minerals.Of(r.id, r.variant, r.full); var b = Minerals.Of(r.id, r.variant, r.full); Assert.AreEqual(a.units, b.units); CollectionAssert.AreEqual(a.shares, b.shares); Assert.AreEqual(1, a.shares.Sum(), 1e-4f); Assert.Greater(a.units, 0); kinds.Add(a.kind); grades.Add(a.Grade); }
            Assert.AreEqual(5, kinds.Count); Assert.GreaterOrEqual(grades.Count, 3); float Value(RockKind k) => rocks.Select(r => Minerals.Of(r.id, r.variant, r.full)).Where(c => c.kind == k).Average(c => Minerals.Value(c, G)); Assert.Greater(Value(RockKind.Metallic), Value(RockKind.Stony) * 1.4f, "classes differ in value"); Assert.Greater(Minerals.Of(5, 6, 60, 0.3f).grade, Minerals.Of(5, 6, 60).grade); foreach (var id in Minerals.Ids) { Assert.IsNotNull(G.Commodity(id), id); Assert.IsTrue(G.Sites.Count(s => s.market.Any(e => e.commodity.id == id)) >= 2, id + " can be sold"); }
        }

        [Test] public void SeamsAreRicherAndSharesStayWhole()
        {
            foreach (var r in Work.Rocks(1)) { var c = Minerals.Of(r.id, r.variant, r.full); float sum = 0; for (int i = 0; i < 5; i++) { sum += Minerals.Share(c, i, true); if (i >= 3 && c.shares[i] > 0) Assert.Greater(Minerals.Share(c, i, true), c.shares[i]); } Assert.AreEqual(1, sum, 1e-4f); for (int i = 0; i < Minerals.Seams; i++) Assert.IsTrue(Minerals.OnSeam(r.id, Minerals.Seam(r.id, i))); int hit = 0; var q = new Unity.Mathematics.Random(3); for (int i = 0; i < 400; i++) if (Minerals.OnSeam(r.id, q.NextFloat3Direction(), 1)) hit++; Assert.Less(hit, 60, "a seam is a small part of the surface"); }
        }

        [Test] public void AnEmptiedRockGivesNothingMoreAndIsRemembered()
        {
            var go = new GameObject("field"); go.AddComponent<Camera>(); var f = go.AddComponent<AsteroidField>(); try
            {
                var home = G.system.OutpostPosition; f.Init(G.system.belt, G, home, 620); f.Prime(home); int i = Enumerable.Range(0, f.Count).First(k => f[k].radius > 20 && f[k].radius < 60); var r = f[i]; var c = f.Content(r); float got = 0; for (int k = 0; k < 10000; k++) got += f.Cut(i, 0.5f); Assert.AreEqual(c.units, got, 0.02f); Assert.AreEqual(0, f.Cut(i, 5)); Assert.Less(f[i].radius, r.radius); Assert.AreEqual(c.units, f.Content(f[i]).units, 1e-4f, "composition does not depend on what is left");
                f.Prime(home + new double3(40000, 0, 0)); Assert.AreEqual(-1, f.Find(r.id)); f.Prime(home); i = f.Find(r.id); Assert.GreaterOrEqual(i, 0); Assert.AreEqual(0, f.Cut(i, 5), "coming back does not refill it"); int small = Enumerable.Range(0, f.Count).First(k => f[k].radius > 0 && f[k].radius < 10); f.Cut(small, 10000); Assert.AreEqual(0, f[small].radius, "small rocks break up");
            }
            finally { Object.DestroyImmediate(go); }
            var s = Work.New(); for (int k = 0; k < 2000; k++) s.SetTaken(Minerals.Key((ulong)k), 1); s.SetTaken(Minerals.Key(1999), 5); Assert.LessOrEqual(s.rocks.Count, SaveData.RockMemory); Assert.AreEqual(5, Work.Reload(s).Taken(Minerals.Key(1999)));
        }

        [Test] public void ProspectingFieldsLieInTheBeltAndAreRicher() { var s = G.system; Assert.GreaterOrEqual(s.fields.Length, 2); foreach (var f in s.fields) { double3 p = s.OutpostPosition + (double3)(float3)f.offsetKm * 1000; Assert.Less(math.abs(math.length(p.xz) / 1000 - s.belt.orbitKm), s.belt.halfWidthKm, f.displayName); Assert.Less(math.abs(p.y) / 1000, s.belt.halfHeightKm); Debug.Log($"[HS] {f.displayName}: {f.offsetKm}, {math.length((float3)f.offsetKm):0} km from {s.sites[0].displayName}"); } }
    }

    public class SalvageTests
    {
        static GameAssets G => Work.G; static IEnumerable<SalvageSiteDefinition> Sites => G.systems.SelectMany(s => s.salvage);
        [Test] public void EveryWreckIsCompleteAndAlwaysHasSomething()
        {
            Assert.GreaterOrEqual(Sites.Count(), 4); foreach (var w in Sites) { Assert.IsTrue(w.items.All(i => i.commodity || i.modules.Length > 0 && i.modules.All(m => m)), w.id); foreach (var i in w.items) Assert.Less(i.position.magnitude, w.radius, w.id + ": " + i.label); foreach (var p in w.pieces) Models.ModelLibrary.Get(p.model); for (int c = 0; c < 50; c++) { var list = Salvage.Contents(w, c); Assert.GreaterOrEqual(list.Count, 3, w.id); Assert.AreEqual(JsonUtility.ToJson(list[0]), JsonUtility.ToJson(Salvage.Contents(w, c)[0])); } }
        }

        [Test] public void NothingIsTakenTwiceAndGoodsNeedRoom()
        {
            var w = Sites.First(); var beam = G.modules.First(m => m.role == ModuleRole.Salvage); var s = Work.New(); var all = Salvage.Left(s, w); int modules = 0; var goods = all.First(f => f.commodity); Assert.IsFalse(Salvage.Take(s, w, goods, beam, 0)); Assert.AreEqual(all.Count, Salvage.Left(s, w).Count);
            foreach (var f in all) { Assert.IsTrue(Salvage.Take(s, w, f, beam, 1000)); int cargo = s.CargoUnits, stores = s.stores.Count; Assert.IsFalse(Salvage.Take(s, w, f, beam, 1000)); Assert.AreEqual(cargo, s.CargoUnits); Assert.AreEqual(stores, s.stores.Count); if (f.module) modules++; s = Work.Reload(s); } Assert.AreEqual(0, Salvage.Left(s, w).Count); Assert.AreEqual(modules, s.stores.Count);
            Assert.IsFalse(Salvage.Restock(s, w)); s.clock += w.restockHours + 1; Assert.IsTrue(Salvage.Restock(s, w)); Assert.Greater(Salvage.Left(s, w).Count, 0); Assert.IsFalse(Salvage.Restock(s, w));
        }

        [Test] public void FunctionalComponentsAreFoundNowAndThen() { int found = 0, rare = 0, runs = 0; foreach (var w in Sites) for (int c = 0; c < 100; c++) { runs++; var l = Salvage.Contents(w, c); if (l.Any(f => f.module)) found++; if (l.Any(f => f.module && !f.module.forSale)) rare++; } Debug.Log($"[HS] Salvage: {found} of {runs} visits held a component, {rare} one that is not sold"); Assert.Greater(rare, runs / 20); Assert.Less(rare, runs * 0.75f); }
    }

    /// <summary>Rough income per game day and per real minute, printed for the balance table in the documentation.</summary>
    public class ProgressionTests
    {
        static GameAssets G => Work.G;
        static long Sell(SaveData s, string[] sites) { long before = s.credits; var all = new Markets(s, G.Sites); foreach (var l in s.cargo.Where(c => c.Own).ToArray()) { var at = sites.Select(all.At).Where(m => m.Find(l.id) >= 0).OrderByDescending(m => m.Bid(m.Find(l.id))).FirstOrDefault(); if (at != null) at.Sell(s, at.Find(l.id), math.min(l.units, at.MostToSell(s, at.Find(l.id)))); } return s.credits - before; }

        /// <summary>One hold of the better rocks near Kessler 7, sold there. A pilot who scans takes the best third.</summary>
        static (long credits, float minutes) MiningTrip(ShipDefinition d, string laser)
        {
            var s = Work.New(1000000); if (s.Ship(d.id) == null) s.ships.Add(new OwnedShip { id = d.id }); s.activeShip = d.id; if (laser != null) foreach (var m in d.mounts.Where(m => m.type == MountType.Weapon)) Equipment.BuyAndInstall(s, d, G, m.id, G.modules.First(x => x.id == laser), true); var sheet = Equipment.Sheet(s, d, G); float room = sheet.cargo, minutes = 0; var goods = new float[5];
            foreach (var r in Work.Rocks().Where(r => r.full < 90).Select(r => Minerals.Of(r.id, r.variant, r.full)).OrderByDescending(c => Minerals.Value(c, G) * math.min(c.units, 20)).Take(1000).Where((_, i) => i % 3 == 0)) { if (room <= 0) break; float n = math.min(room, r.units * sheet.miningYield); minutes += n / (sheet.mining * sheet.miningYield * d.miningBonus * sheet.Power * 1.35f) + 0.35f; for (int i = 0; i < 5; i++) goods[i] += n * r.shares[i]; room -= n; }
            for (int i = 0; i < 5; i++) if ((int)goods[i] > 0) s.Add(Minerals.Ids[i], (int)goods[i], 0, (int)goods[i]); return (Sell(s, new[] { "kessler7" }), minutes);
        }

        [Test] public void EveryOccupationPaysAndBetterEquipmentPaysMore()
        {
            var way = MiningTrip(G.starterShip, "mining_m1"); var dig = MiningTrip(G.Ship("delver"), null); var top = MiningTrip(G.Ship("delver"), "mining_m3"); var dray = MiningTrip(G.Ship("drayhorse"), "mining_m1"); var offers = new List<Contract>(); for (int i = 0; i < 30; i++) { var s = Work.New(); s.clock = i * 8 + 1; foreach (var x in G.Sites) offers.AddRange(Contracts.Offers(s, G, x, ContractKind.Freight)); }
            double Pay(int lo, int hi, bool far) => offers.Where(c => c.units >= lo && c.units <= hi && (G.SystemOf(c.destination) != G.SystemOf(c.origin)) == far).Average(c => c.reward); double salvage = G.systems.SelectMany(s => s.salvage).Average(w => Enumerable.Range(0, 40).Average(c => Salvage.Contents(w, c).Sum(f => f.module ? Equipment.ResaleValue(f.module) : f.units * f.commodity.basePrice * 0.8)));
            Debug.Log($"[HS] Balance: mining trip Wayfarer M1 {way.credits} cr in {way.minutes:0.0} min, Drayhorse M1 {dray.credits} in {dray.minutes:0.0}, Delver 2xM1 {dig.credits} in {dig.minutes:0.0}, Delver 2xM3 {top.credits} in {top.minutes:0.0} | freight local small {Pay(1, 13, false):0}, local large {Pay(30, 64, false):0}, lane small {Pay(1, 13, true):0}, lane large {Pay(30, 64, true):0} | salvage per wreck {salvage:0}");
            Assert.That(way.credits, Is.InRange(500, 4000)); Assert.Greater(dig.credits / dig.minutes, way.credits / way.minutes * 1.5, "the mining ship mines better"); Assert.Greater(dig.credits / dig.minutes, dray.credits / dray.minutes, "even than the larger freighter"); Assert.Less(top.minutes, dig.minutes); Assert.That(Pay(1, 13, false), Is.InRange(400, 2500)); Assert.Greater(Pay(30, 64, true), Pay(30, 64, false)); Assert.That(salvage, Is.InRange(1500, 16000)); Assert.GreaterOrEqual(SaveData.StartCredits, G.modules.First(m => m.id == "mining_m1").price, "a new pilot can start mining"); Assert.GreaterOrEqual(SaveData.StartCredits, G.modules.First(m => m.id == "recovery_r1").price);
        }
    }
}
