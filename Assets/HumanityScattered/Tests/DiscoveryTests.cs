using System.Linq;
using System.Text.RegularExpressions;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using HumanityScattered.Ships;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Tests
{
    /// <summary>M008, part C: hidden places, and equipment of the anomaly class.</summary>
    public class DiscoveryTests
    {
        static GameAssets G => Work.G; static SalvageSiteDefinition Site(string id) => G.systems.SelectMany(s => s.discoveries).First(d => d.id == id); static ModuleDefinition[] Strange => G.modules.Where(m => m.tier == EquipmentTier.Anomaly).ToArray();
        static ModuleDefinition Of(Quirk q) => Strange.First(m => m.quirk == q);

        [Test] public void EveryKindOfPlaceExistsAndIsComplete()
        {
            var all = G.systems.SelectMany(s => s.discoveries).ToArray(); foreach (var k in new[] { DiscoveryKind.Transmission, DiscoveryKind.Cache, DiscoveryKind.Facility, DiscoveryKind.Derelict }) Assert.IsTrue(all.Any(d => d.discovery == k), k.ToString()); CollectionAssert.AllItemsAreUnique(G.systems.SelectMany(s => s.Wrecks).Select(w => w.id));
            foreach (var d in all)
            {
                Assert.AreNotEqual(DiscoveryKind.None, d.discovery, d.id); Assert.AreEqual(0, d.restockHours, d.id + " must not refill"); Assert.Greater(d.description.Length, 40, d.id); foreach (var p in d.pieces) ModelLibrary.Get(p.model); foreach (var i in d.items) Assert.Less(i.position.magnitude, d.radius, d.id + ": " + i.label); Assert.IsTrue(d.items.All(i => i.commodity || i.modules.All(m => m)), d.id);
                if (d.discovery == DiscoveryKind.Transmission) { Assert.IsFalse(d.hidden, d.id); Assert.IsNotEmpty(d.log, d.id); Assert.IsNotNull(d.leadsTo, d.id); } if (d.vessel) { Assert.IsNotNull(InteriorKit.Get(d.vessel.interior), d.id); Assert.IsTrue(d.vessel.mounts.Any(m => m.defaultModule && m.defaultModule.role == ModuleRole.Port), d.id); Assert.IsNotEmpty(d.log, d.id); } if (d.leadsTo) Assert.IsTrue(G.systems.Any(s => s.discoveries.Contains(d) && s.discoveries.Contains(d.leadsTo)), d.id + " names a place in its own system");
                if (d.hidden) Assert.IsTrue(all.Any(o => o.leadsTo == d), d.id + ": nobody could ever find it");
            }
        }

        [Test] public void PlacesKeepClearOfPlanetsPortsAndEachOther()
        {
            foreach (var s in G.systems) foreach (var d in s.discoveries) { double3 At(SalvageSiteDefinition w) => (w.body ? s.PositionOf(w.body) : s.OutpostPosition) + (double3)(float3)w.offsetKm * 1000; var at = At(d); foreach (var b in s.planets) Assert.Greater(math.distance(at, s.PositionOf(b)), b.radiusKm * 1300, d.id + " and " + b.id); Assert.Greater(math.length(at), s.star.radiusKm * 1700, d.id); foreach (var p in s.sites) Assert.Greater(math.distance(at, s.Place(p).position), 25000, d.id + " and " + p.id); foreach (var o in s.Wrecks) if (o != d) Assert.Greater(math.distance(at, At(o)), 12000, d.id + " and " + o.id); }
        }

        [Test] public void TransmissionsAreHeardWithoutASurveyAndHiddenPlacesNever()
        {
            var s1 = G.modules.First(m => m.id == "scanner_s1"); var murmur = Site("murmur"); Assert.IsTrue(Discoveries.Unasked(murmur, s1)); Assert.That(Discoveries.Heard(murmur, s1), Is.InRange(40000, 80000)); Assert.AreEqual(0, Discoveries.Heard(murmur, null)); var ship = Site("patience"); Assert.IsFalse(Discoveries.Unasked(ship, s1), "a dead ship needs a survey"); Assert.Greater(Discoveries.Heard(ship, s1), 30000); Assert.IsTrue(Discoveries.Unasked(ship, Of(Quirk.Listener)), "but not with a listener"); foreach (var d in G.systems.SelectMany(s => s.discoveries).Where(d => d.hidden)) { Assert.AreEqual(0, Discoveries.Heard(d, Of(Quirk.Listener)), d.id); Assert.IsFalse(Discoveries.Unasked(d, Of(Quirk.Listener)), d.id); }
            var tally = G.systems[0].fields[0].offsetKm; Assert.Less((tally - murmur.offsetKm).magnitude * 1000, Discoveries.Heard(murmur, s1), "a new miner hears it from the first field"); Assert.Greater(murmur.offsetKm.magnitude * 1000, Discoveries.Heard(murmur, s1), "but not from the port");
        }

        [Test] public void ALogIsCopiedOnceNamesAPlaceAndSurvivesSaving()
        {
            var s = Work.New(); var a = Site("murmur"); var lead = a.leadsTo; Assert.IsNull(s.Wreck(lead.id)); Assert.IsTrue(Discoveries.Copy(s, a)); Assert.IsFalse(Discoveries.Copy(s, a)); s = Work.Reload(s); Assert.IsTrue(Discoveries.Read(s, a)); Assert.IsTrue(Discoveries.Known(s, a)); Assert.IsNotNull(s.Wreck(lead.id), "on the chart"); Assert.IsFalse(Discoveries.Known(s, lead), "but not yet visited"); Assert.IsTrue(Discoveries.Reach(s, lead)); Assert.IsFalse(Discoveries.Reach(s, lead)); CollectionAssert.AreEqual(new[] { a.id, lead.id }, Discoveries.List(s, G).Select(p => p.site.id)); Assert.IsFalse(Discoveries.Reach(s, G.systems[0].salvage[0]), "an ordinary wreck is not a discovery");
        }

        [Test] public void WhatWasTakenFromAPlaceStaysTaken()
        {
            var s = Work.New(); var d = Site("blind_drop"); var beam = G.modules.First(m => m.role == ModuleRole.Salvage); foreach (var f in Salvage.Left(s, d)) Assert.IsTrue(Salvage.Take(s, d, f, beam, 1000)); Assert.AreEqual(1, Equipment.Stored(s, "anomaly_listener")); s.clock += 10000; Assert.IsFalse(Salvage.Restock(s, d)); s = Work.Reload(s); Assert.AreEqual(0, Salvage.Left(s, d).Count); Assert.AreEqual(1, Equipment.Stored(s, "anomaly_listener"));
            var home = Site("unlisted_station"); var r = Boardings.Record(s, Discoveries.Key(home)); Assert.IsTrue(Boardings.Stow(s, r, home.prize, "", 1000)); r.records = true; s = Work.Reload(s); r = Boardings.Record(s, Discoveries.Key(home)); Assert.IsTrue(r.taken && r.records, "the record of a permanent place is kept"); Assert.AreEqual("anomaly_echo", Boardings.Unload(s)[0].module);
        }

        [Test] public void TheRequestWithoutASenderIsOrdinaryWorkAndComesOnce()
        {
            var s = Work.New(); var d = Site("answer"); Assert.IsNull(Discoveries.Request(s, G, d), "not before it is read"); Discoveries.Copy(s, d); var c = Discoveries.Request(s, G, d); Assert.IsNotNull(c); Assert.AreEqual(ContractKind.Recovery, c.kind); Assert.AreEqual(0, c.penalty); Assert.AreEqual("farlight", c.origin); Assert.AreNotEqual(EquipmentTier.Anomaly, G.Module(c.item).tier); Assert.AreEqual(JsonUtility.ToJson(c), JsonUtility.ToJson(Discoveries.Request(s, G, d)), "always the same");
            Assert.AreEqual(ContractResult.Ok, Discoveries.Accept(s, G, d)); Assert.AreEqual(ContractResult.Gone, Discoveries.Accept(s, G, d)); s = Work.Reload(s); var open = Contracts.Find(s, c.id); Assert.IsTrue(open.Open); Contracts.Fail(s, open, "Given up", G); Assert.IsNull(Discoveries.Request(s, G, d), "it does not ask twice");
        }

        [Test] public void TheClassificationIsWrittenExactlyLikeThis() => CollectionAssert.AreEqual(new[] { "ANOMALY CLASS", "Suspected AI technology", "Safety certification: 99% safe" }, Discoveries.Certificate);

        [Test] public void AnomaliesAreFoundNeverSoldAndNeverRandom()
        {
            Assert.AreEqual(3, Strange.Length); foreach (var m in Strange) { Assert.IsFalse(m.forSale, m.id); Assert.AreNotEqual(Quirk.None, m.quirk, m.id); Assert.IsNotEmpty(Discoveries.Explain(m.quirk)); Assert.IsFalse(G.Sites.Any(s => s.equipment.Contains(m)), m.id); Assert.AreEqual(1, G.systems.SelectMany(s => s.discoveries).Count(d => d.prize == m || d.items.Any(i => i.modules != null && i.modules.Contains(m))), m.id + " lies in exactly one place"); Assert.IsFalse(G.systems.SelectMany(s => s.salvage).Any(w => w.items.Any(i => i.modules != null && i.modules.Contains(m)))); } foreach (var m in G.modules.Where(m => m.tier != EquipmentTier.Anomaly)) Assert.AreEqual(Quirk.None, m.quirk, m.id);
            for (int i = 0; i < 400; i++) Assert.AreNotEqual(EquipmentTier.Anomaly, Boardings.Prize(G, "x" + i, i % 2 == 0).tier);
        }

        [Test] public void AnomaliesAreATradeNotAnUpgrade()
        {
            var echo = Of(Quirk.Echo); Assert.AreEqual(0, echo.shield + echo.armour); var ear = Of(Quirk.Listener); var s3 = G.modules.First(m => m.id == "scanner_s3"); Assert.Less(ear.scanRange, s3.scanRange); Assert.Greater(ear.signature, s3.signature * 3);
            var d = G.Ship("nightjar"); var with = new[] { new InstalledModule { def = G.modules.First(m => m.id == "engine_hd40") }, new InstalledModule { def = Of(Quirk.Lantern) } }; var without = with.Take(1).ToArray(); var still = new Conduct { heat = 0.3f }; var under = new Conduct { throttle = 0.6f, heat = 0.6f }; Assert.Less(Signature.Of(d, with, still).Total, Signature.Of(d, without, still).Total * 0.25f, "still"); Assert.Greater(Signature.Of(d, with, under).Total, Signature.Of(d, without, under).Total * 1.25f, "under way"); Assert.GreaterOrEqual(Signature.Of(d, with, still).Total, Signature.Floor); with[1].online = false; Assert.AreEqual(Signature.Of(d, without, under).engine, Signature.Of(d, with, under).engine, 0.01f, "switched off it does nothing");
        }

        [Test] public void TheKeelGoesBackAFewSecondsOnceInALongTime()
        {
            var e = new Echo(); Assert.IsFalse(e.Recall(out _), "nothing to go back to"); for (float t = 0; t < 20; t += 0.1f) e.Remember(t, new double3(t * 100, 0, 0), quaternion.identity, 1 - t / 20); Assert.IsTrue(e.Recall(out var m)); Assert.That(20 - m.t, Is.InRange(Echo.Back - 0.6f, Echo.Back + 0.6f)); Assert.AreEqual(m.t * 100, m.at.x, 1); Assert.AreEqual(1 - m.t / 20, m.hull, 0.01f);
            e.Forget(); e.Remember(30, 0, quaternion.identity, 0.01f); e.Recall(out m); Assert.AreEqual(Echo.LeastHull, m.hull, "never back into the same death"); Assert.IsTrue(Echo.Ready(8, 0)); Assert.IsFalse(Echo.Ready(100, 95)); Assert.IsTrue(Echo.Ready(100, 94)); var s = Work.New(); s.clock = 50; s.echoUsed = 48; Assert.IsFalse(Echo.Ready(s.clock, Work.Reload(s).echoUsed), "loading does not reset it");
        }

        [Test] public void AnomaliesStayFittedAfterLoading()
        {
            var s = Work.New(); var d = G.starterShip; var ear = Of(Quirk.Listener); Equipment.Store(s, ear); string mount = d.mounts.First(m => ShipHardware.Compatible(m, ear, out _)).id; Assert.AreEqual(FitResult.Ok, Equipment.Install(s, d, G, mount, ear)); s = Work.Reload(s); Assert.AreEqual(ear.id, Equipment.Fit(s, d).Find(r => r.mount == mount).module); Assert.AreEqual(1, Equipment.Owned(s, G, ear.id));
        }

        [Test] public void NoTextClaimsToKnowWhereItComesFrom()
        {
            foreach (var t in G.systems.SelectMany(s => s.discoveries).SelectMany(d => new[] { d.description, d.log ?? "" }).Concat(Strange.Select(m => m.description))) { StringAssert.DoesNotMatch("(?i)artificial intelligence|\\bAI\\b|was built by|created by|the machines", t); StringAssert.DoesNotMatch("[\u2013\u2014]", t); }
        }
    }
}
