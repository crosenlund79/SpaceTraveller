using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using HumanityScattered.Player;
using HumanityScattered.Space;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Tests
{
    /// <summary>The eleven systems of M009, checked as data: every way between them, every port, every market and every saved game, without flying one of the 110 journeys.</summary>
    public class WorldsTests
    {
        static GameAssets G => Load.Assets;
        static IEnumerable<(StarSystemDefinition a, StarSystemDefinition b)> Pairs => from a in G.systems from b in G.systems where a != b select (a, b);
        static float Net(MarketEntry e) => e.production - e.consumption;

        // ------------------------------------------------------------------ the map
        [Test] public void AllElevenSystemsAreOnTheMapAndOpen()
        {
            Assert.AreEqual(11, G.systems.Length); Assert.AreEqual("barnard", G.systems[0].id); Assert.AreEqual("gliese687", G.systems[1].id); CollectionAssert.AreEquivalent(G.systems, G.catalogue.entries.Select(e => e.system), "one entry of the map for every system");
            foreach (var e in G.catalogue.entries) { Assert.AreEqual(e.system.displayName, e.displayName); double off = math.distance(StarSystemDefinition.Galactic(e.astronomy), StarSystemDefinition.Galactic(e.system.star.astronomy)); Assert.Less(off, e.system.id == "alphacen" ? 0.35 : 0.02, e.displayName + " stands where the map shows it"); }
            foreach (var s in G.systems) { Assert.GreaterOrEqual(s.sites.Length, 1, s.id); CollectionAssert.Contains(s.sites, s.arrivalSite, s.id); foreach (var text in new[] { s.purpose, s.economy, s.people, s.danger, s.description, s.starClass }) Assert.IsNotEmpty(text, s.id); Assert.LessOrEqual(s.purpose.Length, 28, s.id + ": the line in the list is short"); Assert.Greater(s.traffic.haulers + s.traffic.patrols, 0, s.id); }
            CollectionAssert.AllItemsAreUnique(G.systems.Select(s => s.purpose));
        }

        [Test] public void EveryIdentifierIsUsedOnce()
        {
            var ids = G.systems.Select(s => "system " + s.id).Concat(G.Sites.Select(s => "site " + s.id)).Concat(G.systems.SelectMany(s => s.planets.Append(s.star)).Select(b => "body " + b.id)).Concat(G.systems.SelectMany(s => s.Wrecks).Select(w => "wreck " + w.id)).Concat(G.commodities.Select(c => "good " + c.id)).Concat(G.environments.Select(e => "ground " + e.id)).ToArray(); CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AllItemsAreUnique(G.Sites.Select(s => s.displayName)); CollectionAssert.AllItemsAreUnique(G.Sites.Select(s => s.marketSeed)); CollectionAssert.AllItemsAreUnique(G.Sites.SelectMany(s => s.left.Concat(s.right)).Where(b => b.kind == BayKind.Counter).Select(b => b.clerk), "nobody works in two places"); foreach (var s in G.Sites) Assert.IsFalse(s.id.Contains("-"), s.id);
        }

        [Test] public void EveryFoldOfThe110IsPossibleAndArrivesInFreeSpace()
        {
            Assert.AreEqual(110, Pairs.Count()); foreach (var (a, b) in Pairs) { double ly = a.LightYearsTo(b); Assert.That(ly, Is.InRange(1, 30), a.id + " to " + b.id); Assert.AreEqual(ly, b.LightYearsTo(a), 1e-9); Assert.That(a.FoldHoursTo(b), Is.InRange(2.4, 14), a.id + " to " + b.id); }
            foreach (var s in G.systems) for (int h = 0; h < 60; h += 3)
                {
                    var (at, turn) = s.Place(s.arrivalSite, h); double3 p = at + (double3)(float3)(turn * s.arrivalOffsetKm) * 1000; Assert.Greater(math.length(p), s.star.radiusKm * 1700, s.id + ": the star"); foreach (var b in s.planets) Assert.Greater(math.distance(p, s.PositionOf(b)), b.radiusKm * 1350, $"{s.id} after {h} h: inside the gravity well of {b.displayName}");
                    foreach (var d in s.sites) Assert.Greater(math.distance(p, s.Place(d, h).position), 5000, $"{s.id}: {d.id}"); Assert.Less(math.distance(p, at), 130000, s.id + ": the port is in reach");
                    // Nothing but free space between the ship and the port, so the autopilot may go straight.
                    foreach (var b in s.planets) if (s.arrivalSite.body != b || s.arrivalSite.placement != SitePlacement.Surface) { double3 c = s.PositionOf(b), d = at - p; double t = math.saturate(math.dot(c - p, d) / math.lengthsq(d)); Assert.Greater(math.distance(p + d * t, c), b.radiusKm * 1050, $"{s.id} after {h} h: {b.displayName} is in the way"); }
                }
        }

        [Test] public void DistancesAgreeWithTheCatalogues()
        {
            double From(string id) => StarSystemDefinition.LightYearsBetween(G.FindSystem("sol").star.astronomy, G.FindSystem(id).star.astronomy);
            foreach (var (id, ly) in new[] { ("alphacen", 4.246), ("barnard", 5.96), ("lalande", 8.304), ("gliese887", 10.72), ("gliese1061", 11.98), ("yzceti", 12.11), ("teegarden", 12.49), ("wolf1061", 14.04), ("gliese687", 14.84), ("gliese876", 15.25) }) Assert.AreEqual(ly, From(id), 0.02, id);
        }

        [Test] public void PlanetsKeepTheirOrderObeyKeplerAndDoNotTouch()
        {
            foreach (var s in G.systems)
            {
                var around = s.planets.Where(p => !p.parent).ToArray(); for (int i = 0; i < around.Length; i++)
                {
                    var p = around[i]; var a = p.astronomy; double axis = System.Math.Pow(s.star.astronomy.massSun * System.Math.Pow(a.periodDays / 365.25, 2), 1 / 3.0); Assert.AreEqual(axis, a.semiMajorAxisAU, axis * 0.05, p.displayName + ": year and distance belong together"); Assert.Less(a.eccentricity, 0.6, p.displayName); Assert.AreEqual(BodyKind.Planet, p.kind);
                    if (i == 0) { Assert.Greater(s.OrbitKm(p) - p.radiusKm, s.star.radiusKm * 1.6, p.displayName + " and its star"); continue; } var q = around[i - 1]; Assert.Greater(a.semiMajorAxisAU, q.astronomy.semiMajorAxisAU, p.displayName); Assert.Greater(s.OrbitKm(p) - s.OrbitKm(q), (p.radiusKm + q.radiusKm) * 1.15, $"{q.displayName} and {p.displayName}");
                }
                foreach (var m in s.planets.Where(p => p.parent)) { CollectionAssert.Contains(s.planets, m.parent); Assert.Greater(m.moonOrbitKm, m.parent.radiusKm * 1.5 + m.radiusKm); Assert.AreEqual(m.moonOrbitKm * 1000, math.distance(s.PositionOf(m), s.PositionOf(m.parent)), 1); }
                if (s.HasBelt) foreach (var p in around) Assert.Greater(math.abs(s.OrbitKm(p) - s.belt.orbitKm), s.belt.halfWidthKm + p.radiusKm, p.displayName + " and the belt");
            }
        }

        [Test] public void SolIsAsItIsAndNobodyLandsOnEarth()
        {
            var s = G.FindSystem("sol"); CollectionAssert.AreEqual(new[] { "Mercury", "Venus", "Earth", "The Moon", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune" }, s.planets.Select(p => p.displayName)); Assert.IsFalse(G.Sites.Any(d => d.placement == SitePlacement.Surface && d.body.id == "earth")); var mars = s.planets.First(p => p.id == "mars"); Assert.IsFalse(mars.synchronous); Assert.AreEqual(24.7f, mars.dayHours, 0.01f); Assert.IsTrue(s.sites.Any(d => d.body == mars && d.placement == SitePlacement.Surface)); Assert.Greater(s.planets.First(p => p.id == "saturn").look.rings.y, 2);
            // Everywhere: a tilted globe would move the ground under a settlement, and giants have no ground.
            foreach (var d in G.Sites.Where(d => d.placement == SitePlacement.Surface)) { Assert.AreEqual(0, d.body.look.tilt, d.id); Assert.AreEqual(SurfaceClass.Rocky, d.body.surface, d.id); }
        }

        // ------------------------------------------------------------------ ports
        [Test] public void PortsOfASystemKeepTheirDistanceAndMinersLiveInTheBelt()
        {
            foreach (var s in G.systems)
            {
                for (int h = 0; h < 48; h += 5) for (int i = 0; i < s.sites.Length; i++) { double3 p = s.Place(s.sites[i], h).position; Assert.Greater(math.length(p), s.star.radiusKm * 1700, s.sites[i].id); foreach (var b in s.planets) Assert.GreaterOrEqual(math.distance(p, s.PositionOf(b)), b.radiusKm * (s.sites[i].body == b && s.sites[i].placement == SitePlacement.Surface ? 1000 : 1300), s.sites[i].id + " and " + b.displayName); for (int k = 0; k < i; k++) Assert.Greater(math.distance(p, s.Place(s.sites[k], h).position), s.id == "barnard" ? 70000 : 100000 /* Anvil Landing and Emberline have shared a planet since M002 */, s.sites[i].id + " and " + s.sites[k].id); }
                if (!s.HasBelt) { Assert.AreEqual(0, s.fields.Length, s.id); Assert.AreEqual(0, s.traffic.miners, s.id); Assert.IsFalse(s.sites.Any(d => d.placement == SitePlacement.StarOrbit), s.id); continue; }
                Assert.AreEqual(SitePlacement.StarOrbit, s.sites[0].placement, s.id + ": fields are measured from the first port"); Assert.Less(math.abs(s.sites[0].orbitKm - s.belt.orbitKm), s.belt.halfWidthKm, s.id); Assert.IsTrue(s.sites.Any(d => d.Offers(ServiceKind.Mining)), s.id); Assert.Greater(s.traffic.miners, 0, s.id); Assert.GreaterOrEqual(s.fields.Length, 2, s.id);
                foreach (var f in s.fields) { double3 p = s.OutpostPosition + (double3)(float3)f.offsetKm * 1000; Assert.Less(math.abs(math.length(p.xz) / 1000 - s.belt.orbitKm), s.belt.halfWidthKm, f.displayName); Assert.Less(math.abs(p.y) / 1000, s.belt.halfHeightKm, f.displayName); }
            }
        }

        [Test] public void EveryPortLooksLikeNoOther()
        {
            CollectionAssert.AllItemsAreUnique(G.Sites.Select(s => s.layout)); CollectionAssert.AllItemsAreUnique(G.Sites.Select(s => s.KitStyle)); CollectionAssert.AreEquivalent(StationModels.Layouts, G.Sites.Select(s => s.layout), "no layout is left over"); var ground = G.Sites.Where(s => s.placement == SitePlacement.Surface).ToArray(); Assert.GreaterOrEqual(ground.Length, 5); CollectionAssert.AllItemsAreUnique(ground.Select(s => s.environment)); foreach (var s in ground) Assert.AreNotEqual(EnvironmentKind.Orbital, s.environment.kind, s.id); foreach (var s in G.Sites.Except(ground)) Assert.AreEqual(EnvironmentKind.Orbital, s.environment.kind, s.id);
            foreach (var id in StationModels.Layouts) foreach (var p in StationModels.Layout(id).parts) { Assert.IsTrue(ModelLibrary.Has(p.model), $"{id}: {p.model}"); if (p.collide) Assert.GreaterOrEqual(ModelLibrary.CollisionLod(p.model), 0, $"{id}: {p.model} cannot be collided with"); }
        }

        [Test] public void NothingStandsInTheWayOfALandingShip()
        {
            // The corridor the largest ship needs: over the pad, up, and out along +Z. The largest of the player's ships is narrower than this.
            var pad = StationModels.PadCenter; var corridor = new Bounds(); corridor.SetMinMax(new Vector3(-7.5f, pad.y + 1.5f, pad.z - 9.5f), new Vector3(7.5f, pad.y + 14, 130)); var size = new Dictionary<string, Bounds>();
            foreach (var id in StationModels.Layouts) foreach (var p in StationModels.Layout(id).parts)
                {
                    if (p.model == "st_pad" || p.track != StationModels.Track.None) continue; if (!size.TryGetValue(p.model, out var b)) { var m = ModelLibrary.Begin(p.model, 2).Complete(); b = size[p.model] = m.bounds; m.grid?.Dispose(); m.volume?.Dispose(); foreach (var c in m.chunks) Object.DestroyImmediate(c); } var turn = p.ring ? Quaternion.Euler(p.euler) : Quaternion.Euler(p.euler); Vector3 lo = Vector3.one * 1e9f, hi = -lo; for (int i = 0; i < 8; i++) { var c = p.position + (p.ring ? Vector3.up * StationModels.RingHeight : Vector3.zero) + turn * (b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); lo = Vector3.Min(lo, c); hi = Vector3.Max(hi, c); }
                    var box = new Bounds(); box.SetMinMax(lo, hi); if (p.ring) continue; Assert.IsFalse(box.Intersects(corridor), $"{id}: {p.model} at {p.position} stands in the approach");
                }
        }

        // ------------------------------------------------------------------ markets
        [Test] public void MarketsAreCompleteAndNoTwoAreAlike()
        {
            foreach (var c in G.commodities) { Assert.IsTrue(ModelLibrary.Has(c.model), c.id); Assert.IsTrue(G.Sites.Any(s => s.market.Any(e => e.commodity == c && Net(e) > 0.05f)), c.id + " is made somewhere"); var need = G.systems.Where(y => y.sites.Any(s => s.market.Any(e => e.commodity == c && Net(e) < -0.05f))).ToArray(); Assert.GreaterOrEqual(need.Length, 2, c.id + " is needed in more than one system"); }
            var profiles = new HashSet<string>(); foreach (var s in G.Sites)
            {
                CollectionAssert.AllItemsAreUnique(s.market.Select(e => e.commodity.id), s.id); Assert.That(s.market.Length, Is.InRange(7, 11), s.id + ": the list has room for eleven"); foreach (var e in s.market) { Assert.IsTrue(e.commodity, s.id); Assert.Greater(e.target, 0); Assert.Greater(e.capacity, e.target * 1.5f, s.id + " " + e.commodity.id); Assert.That(e.Balance / e.capacity, Is.InRange(0.01f, 0.99f), s.id + " " + e.commodity.id + " never settles at an empty or a full store"); }
                Assert.AreEqual(s.id != "exchange", s.market.Any(e => Net(e) > 0.05f), s.id + " makes something, except the Exchange, which only trades"); Assert.GreaterOrEqual(s.market.Count(e => Net(e) < -0.05f), 3, s.id + " needs things"); Assert.IsTrue(profiles.Add(string.Join(" ", s.market.Where(e => Mathf.Abs(Net(e)) > 0.05f).Select(e => (Net(e) > 0 ? "+" : "-") + e.commodity.id).OrderBy(x => x))), s.id + " trades exactly like another port");
            }
        }

        [Test] public void EverySystemDependsOnOthers()
        {
            foreach (var y in G.systems)
            {
                bool Made(CommodityDefinition c, IEnumerable<SettlementDefinition> by) => by.Any(s => s.market.Any(e => e.commodity == c && Net(e) > 0.05f)); var others = G.Sites.Except(y.sites).ToArray(); var needs = y.sites.SelectMany(s => s.market).Where(e => Net(e) < -0.05f).Select(e => e.commodity).Distinct().ToArray(); var import = needs.Where(c => !Made(c, y.sites)).ToArray(); Assert.GreaterOrEqual(import.Length, 2, y.id + " has to import"); foreach (var c in import) Assert.IsTrue(Made(c, others), c.id);
                Assert.IsTrue(y.sites.SelectMany(s => s.market).Any(e => Net(e) > 0.05f && others.Any(o => o.market.Any(t => t.commodity == e.commodity && Net(t) < -0.05f))), y.id + " has something to export");
            }
        }

        [Test] public void PricesDifferEnoughToTravelForAndNotSoMuchThatOneTripMakesARichPilot()
        {
            var p = Work.New(1000000); var all = new Markets(p, G.Sites, G.systems); p.clock += 200; all.Advance(); var best = new List<string>(); foreach (var y in G.systems)
            {
                // The best a pilot with the starter's sixteen units can do from here in one direction.
                double top = 0; string how = ""; foreach (var s in y.sites) foreach (var e in s.market) { var m = all.At(s.id); int i = m.Find(e.commodity.id); int n = math.min(16, (int)m.Stock(i)); if (n < 4) continue; long cost = m.CostToBuy(i, n); foreach (var z in G.systems.Where(z => z != y)) foreach (var d in z.sites) { var t = all.At(d.id); int j = t.Find(e.commodity.id); if (j < 0 || t.Stock(j) + n > d.market[j].capacity) continue; double gain = t.PaidForSelling(j, n) - cost; if (gain > top) { top = gain; how = $"{n} {e.commodity.id} {s.id} to {d.id}: {gain:0}"; } } } best.Add(how);
                Assert.That(top, Is.InRange(600, 9000), y.id + ": " + how);
            }
            Debug.Log("[HS] Best single trips with 16 units: " + string.Join(" | ", best)); foreach (var c in G.commodities) { var asks = G.Sites.Select(s => all.At(s.id)).Where(m => m.Find(c.id) >= 0).Select(m => (double)m.Ask(m.Find(c.id))).ToArray(); Assert.Greater(asks.Max() / asks.Min(), 1.35, c.id + " costs nearly the same everywhere"); }
        }

        [Test] public void LanesGiveTheSameResultHoweverOftenSomebodyLooks()
        {
            var a = Work.New(); var b = Work.New(); var ma = new Markets(a, G.Sites, G.systems); var mb = new Markets(b, G.Sites, G.systems); ma.Advance(); mb.Advance(); double to = a.clock + 61.3; while (a.clock < to - 0.17) { a.clock += 0.17; ma.Advance(); if (((int)(a.clock * 10)) % 90 == 0) { a = Work.Reload(a); ma = new Markets(a, G.Sites, G.systems); } } a.clock = b.clock = to; ma.Advance(); mb.Advance(); foreach (var s in G.Sites) for (int i = 0; i < s.market.Length; i++) Assert.AreEqual(mb.At(s.id).Stock(i), ma.At(s.id).Stock(i), 1e-6, s.id);
            var c = Work.New(); var without = new Markets(c, G.Sites); c.clock = to; without.Advance(); int moved = 0; foreach (var s in G.Sites) for (int i = 0; i < s.market.Length; i++) { if (math.abs(without.At(s.id).Stock(i) - mb.At(s.id).Stock(i)) > 0.5) moved++; Assert.That(mb.At(s.id).Stock(i), Is.InRange(0, (double)s.market[i].capacity)); } Assert.That(moved, Is.InRange(4, 120), "some goods travel by themselves"); Assert.AreEqual(b.credits, Work.New().credits, "and the pilot neither pays nor earns");
        }

        [Test] public void HalfAYearOfTradeLeavesNoMarketStuck()
        {
            var p = Work.New(); var all = new Markets(p, G.Sites, G.systems); p.clock += 24 * 180; var watch = System.Diagnostics.Stopwatch.StartNew(); all.Advance(); watch.Stop(); Debug.Log($"[HS] 180 days of {G.Sites.Count()} markets: {watch.ElapsedMilliseconds} ms"); Assert.Less(watch.ElapsedMilliseconds, 20000); int empty = 0, full = 0; foreach (var s in G.Sites) for (int i = 0; i < s.market.Length; i++) { double q = all.At(s.id).Stock(i) / s.market[i].capacity; if (q < 0.01) empty++; if (q > 0.99) full++; } Assert.LessOrEqual(empty + full, 2);
        }

        [Test] public void TheTradeBoardNamesRealCustomersAndTheirRealPrices()
        {
            var p = Work.New(); var all = new Markets(p, G.Sites, G.systems); foreach (var s in G.Sites) foreach (var e in s.market.Where(e => Mathf.Abs(Net(e)) > 0.05f)) { bool sell = Net(e) > 0; var list = TradeNews.Best(G.systems, all, s, e.commodity.id, sell); Assert.IsNotEmpty(list, s.id + " " + e.commodity.id); foreach (var q in list) { Assert.AreNotEqual(s, q.site); var m = all.At(q.site.id); int i = m.Find(e.commodity.id); Assert.AreEqual(sell ? m.Bid(i) : m.Ask(i), q.price); Assert.AreEqual(G.SystemOf(q.site.id), q.system); Assert.AreEqual(q.system.sites.Contains(s) ? 0 : 1, q.lightYears > 0 ? 1 : 0); } for (int i = 1; i < list.Count; i++) Assert.IsTrue(sell ? list[i].price <= list[i - 1].price : list[i].price >= list[i - 1].price); }
        }

        // ------------------------------------------------------------------ work
        [Test] public void ContractsLeadToRealPortsAndLeaveTimeForTheFold()
        {
            var reached = new HashSet<string>(); int far = 0, near = 0; foreach (var site in G.Sites) for (int i = 0; i < 40; i++)
                {
                    var s = Work.New(); s.clock = i * 8 + 1; foreach (var c in Contracts.Offers(s, G, site, ContractKind.Freight))
                    {
                        var to = G.Site(c.destination); Assert.IsNotNull(to, c.id); Assert.AreNotEqual(site, to, c.id); Assert.IsTrue(to.Offers(ServiceKind.Freight), c.id); Assert.IsNotNull(G.Commodity(c.commodity), c.id); Assert.Greater(c.reward, 300, c.id); Assert.Less(c.reward, 30000, c.id); reached.Add(to.id); var a = G.SystemOf(site.id); var b = G.SystemOf(to.id); if (a == b) { near++; continue; } far++; if (c.hours > 0) Assert.Greater(c.hours, a.FoldHoursTo(b) + 5, c.id + " leaves no time to land");
                    }
                    foreach (var c in Contracts.Offers(s, G, site, ContractKind.Mining)) { Assert.AreEqual(site.id, c.destination); CollectionAssert.Contains(Minerals.Ids, c.commodity); }
                    foreach (var c in Contracts.SecurityBoard(s, G, site)) { var y = G.SystemOf(site.id); CollectionAssert.Contains(y.sites, G.Site(c.destination), c.id); if (c.kind != ContractKind.Escort) foreach (var b in y.planets) Assert.Greater(math.distance(c.Place, y.PositionOf(b)), b.radiusKm * 1000, $"{c.id} lies inside {b.displayName}"); }
                }
            CollectionAssert.AreEquivalent(G.Sites.Where(s => s.Offers(ServiceKind.Freight)).Select(s => s.id), reached, "somebody sends freight to every port"); Assert.Greater(far, near / 2, "there is work between the stars");
        }

        [Test] public void EveryBeltHasItsOwnMixtureAndTheOldOneIsUntouched()
        {
            Assert.AreEqual(0, G.systems[0].belt.mixture.Total, "rocks remembered in old saves keep their shape"); foreach (int drawn in Enumerable.Range(0, 8)) Assert.AreEqual(drawn, Minerals.Shape(drawn, 12345, default)); foreach (var s in G.systems.Where(s => s.HasBelt && s.belt.mixture.Total > 0))
            {
                var m = s.belt.mixture; var n = new Dictionary<RockKind, int>(); foreach (RockKind k in System.Enum.GetValues(typeof(RockKind))) n[k] = 0; var a = new NativeArray<AsteroidField.Rock>(200, Allocator.Temp); var mid = (int3)math.floor(s.OutpostPosition / AsteroidField.CellSize); int all = 0; for (int x = -5; x <= 5; x++) for (int z = -5; z <= 5; z++) { int c = AsteroidField.CellRocks(mid + new int3(x, 0, z), s.belt.seed, s.belt.orbitKm * 1000, s.belt.halfWidthKm * 1000, s.belt.halfHeightKm * 1000, 0, 0, a, 0, m); for (int i = 0; i < c; i++) { n[Minerals.Kind(a[i].variant)]++; all++; } } a.Dispose();
                Assert.Greater(all, 100, s.id + " has rocks near its port"); foreach (var (k, share) in new[] { (RockKind.Stony, m.stony), (RockKind.StonyIron, m.stonyIron), (RockKind.Metallic, m.metallic), (RockKind.Carbonaceous, m.carbonaceous), (RockKind.Icy, m.icy) }) Assert.AreEqual(share / (double)m.Total, n[k] / (double)all, 0.12, $"{s.id}: {k}");
            }
        }

        // ------------------------------------------------------------------ saved games
        /// <summary>Unity's JSON reader can miss the last of 17 digits, so numbers are compared to 13.</summary>
        static string Plain(string json) => System.Text.RegularExpressions.Regex.Replace(json, @"-?\d+\.\d+(e[-+]?\d+)?", m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture).ToString("G13", System.Globalization.CultureInfo.InvariantCulture));

        [Test] public void ASavedGameRemembersEveryPlaceItCanBeMadeIn()
        {
            foreach (var y in G.systems) foreach (var d in y.sites) { var s = Work.New(5000); s.system = y.id; s.dockedAt = s.lastDock = d.id; s.jumps = 7; s.SetSky(d.id, 13.5); StationAccess.Visit(s, d.id); foreach (var c in G.commodities) s.Add(c.id, 1, 10); var all = new Markets(s, G.Sites, G.systems); s.clock += 31; all.Advance(); Standing.Add(s, y.id, 5); var r = Work.Reload(s); Assert.AreEqual(Plain(Work.Json(s)), Plain(Work.Json(r))); Assert.AreEqual(y, G.FindSystem(r.system)); Assert.IsNotNull(G.FindSystem(r.system).Site(r.dockedAt)); var again = new Markets(r, G.Sites, G.systems); s.clock += 20; r.clock += 20; all.Advance(); again.Advance(); foreach (var x in G.Sites) for (int i = 0; i < x.market.Length; i++) Assert.AreEqual(all.At(x.id).Ask(i), again.At(x.id).Ask(i), x.id); }
        }

        [Test] public void SavesFromBeforeM009MeetTheNewPorts()
        {
            var old = Work.New(); var four = G.Sites.Take(4).ToArray(); var before = new Markets(old, four); old.clock += 50; before.Advance(); foreach (var m in old.markets) { int at = m.ids.IndexOf("machinery"); if (at >= 0) { m.ids.RemoveAt(at); m.stock.RemoveAt(at); } } double ore = before.At("kessler7").Stock(0); string json = Work.Json(old).Replace("\"lanes\":0.0,", ""); Assert.IsFalse(json.Contains("lanes")); var s = JsonUtility.FromJson<SaveData>(json); Assert.IsTrue(s.Repair()); Assert.AreEqual(4, s.markets.Count);
            var now = new Markets(s, G.Sites, G.systems); Assert.AreEqual(G.Sites.Count(), s.markets.Count); Assert.AreEqual(ore, now.At("kessler7").Stock(0), 1e-6, "old stores are as they were left"); int k = now.At("kessler7").Find("machinery"); Assert.Greater(now.At("kessler7").Stock(k), 0, "and the new goods have arrived"); now.Advance(); s.clock += 40; now.Advance(); Assert.Greater(s.lanes, 0); foreach (var x in G.Sites) Assert.AreEqual(x.market.Length, s.markets.First(m => m.site == x.id).ids.Distinct().Count(), x.id);
        }

        // ------------------------------------------------------------------ words
        [Test] public void NewTextsAreWrittenLikeTheOthers()
        {
            var all = G.systems.SelectMany(s => new[] { s.description, s.purpose, s.economy, s.people, s.danger, s.belt.description ?? "" }).Concat(G.Sites.SelectMany(s => new[] { s.description, s.administration ?? "" }.Concat(s.left.Concat(s.right).Select(b => b.greeting ?? "")))).Concat(G.systems.SelectMany(s => s.planets.Append(s.star)).SelectMany(b => new[] { b.description, b.unknown, b.assumption ?? "" })).Concat(G.commodities.Select(c => c.description)).Concat(G.environments.SelectMany(e => new[] { e.hazards, e.shielding, e.known, e.assumed, e.styled })).Concat(G.systems.SelectMany(s => s.Wrecks).SelectMany(w => new[] { w.description, w.log ?? "" }));
            foreach (var t in all) { StringAssert.DoesNotMatch("[\u2013\u2014]", t); Assert.IsFalse(t.Contains("  "), t); }
        }
    }
}
