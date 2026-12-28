using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using HumanityScattered.UI;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Tests
{
    /// <summary>M008, part A: short ways in port, the extraction meter, cruise through rocks, tabs of the menus.</summary>
    public class RefinementTests
    {
        static readonly Vector3 Tunnel = new Vector3(0, 0, -2), Lock = new Vector3(0, 0, 3), Hall = new Vector3(0, 0, 10);

        [Test] public void TheWheelOpensOnlyInsideTheHall()
        {
            Assert.IsNull(StationAccess.WheelBlock(true, true, Hall)); Assert.IsNotNull(StationAccess.WheelBlock(true, true, Lock), "the airlock is not the settlement"); Assert.IsNotNull(StationAccess.WheelBlock(true, false, Tunnel)); Assert.IsNotNull(StationAccess.WheelBlock(false, true, Hall), "not docked"); Assert.IsTrue(StationAccess.Within(StationAccess.Entrance));
        }

        [Test] public void TheWheelHasEveryServiceOnceAndAWayBack()
        {
            CollectionAssert.AllItemsAreUnique(StationAccess.Wheel); foreach (var k in new[] { ServiceKind.ShipBroker, ServiceKind.Commodities, ServiceKind.Engineer, ServiceKind.Mining, ServiceKind.Freight, ServiceKind.Mercenary, ServiceKind.None }) CollectionAssert.Contains(StationAccess.Wheel, k);
            foreach (var site in Work.G.Sites) foreach (var k in StationAccess.Wheel) Assert.AreEqual(k == ServiceKind.None || site.left.Concat(site.right).Any(b => b.service == k), StationAccess.Open(site, k), site.id + " " + k); Assert.IsTrue(Work.G.Sites.Any(s => StationAccess.Wheel.Any(k => !StationAccess.Open(s, k))), "some port lacks something, or the rule is not tested");
        }

        [Test] public void FieldsOfTheWheelFollowTheClock()
        {
            Assert.AreEqual(0, Menus.FieldAt(new Vector2(0, 100), 50)); Assert.AreEqual(2, Menus.FieldAt(new Vector2(100, 0), 50)); Assert.AreEqual(4, Menus.FieldAt(new Vector2(0, -100), 50)); Assert.AreEqual(6, Menus.FieldAt(new Vector2(-100, 0), 50)); Assert.AreEqual(0, Menus.FieldAt(new Vector2(-10, 100), 50)); Assert.AreEqual(-1, Menus.FieldAt(new Vector2(20, 20), 50));
        }

        [Test] public void TheShortWayIsEarnedOncePerPortAndKept()
        {
            var s = Work.New(); Assert.IsNotNull(StationAccess.DirectBlock(s, true, true, "kessler7")); Assert.IsTrue(StationAccess.Visit(s, "kessler7")); Assert.IsFalse(StationAccess.Visit(s, "kessler7")); s = Work.Reload(s);
            Assert.IsNull(StationAccess.DirectBlock(s, true, true, "kessler7")); Assert.IsNotNull(StationAccess.DirectBlock(s, true, true, "anvil"), "each port for itself"); Assert.IsNotNull(StationAccess.DirectBlock(s, true, false, "kessler7"), "the gangway is still moving"); Assert.IsNotNull(StationAccess.DirectBlock(s, false, false, "kessler7"));
        }

        [Test] public void TheMeterNamesTheUnitThatIsReadyFirst()
        {
            var loose = new[] { 0.2f, 0.9f, 0, 0.5f, 0 }; var rate = new[] { 0.4f, 0.01f, 0, 0.1f, 0 }; Assert.AreEqual(0, Extraction.Next(loose, rate, out float s)); Assert.AreEqual(2, s, 1e-4f); Assert.AreEqual(5, Extraction.Seconds(0.5f, 0.1f), 1e-4f); Assert.AreEqual(-1, Extraction.Next(loose, new float[5], out s)); Assert.IsTrue(float.IsInfinity(s));
            // Cut in small steps, the unit falls out when the meter said it would.
            float at = 0.2f, t = 0; while (at < 1) { at += 0.4f / 60; t += 1f / 60; } Assert.AreEqual(2, t, 0.05f);
        }

        [Test] public void NobodyComesOutOfCruiseInsideARock()
        {
            var r = new Random(77); for (int n = 0; n < 60; n++)
            {
                var rocks = new List<double4>(); for (int i = 0; i < 40; i++) rocks.Add(new double4(r.NextDouble3(-900, 900), r.NextDouble(8, 160))); rocks.Add(new double4(r.NextDouble3(-20, 20), r.NextDouble(20, 330))); // the last one all around the ship
                Assert.IsFalse(CruisePassage.Free(0, rocks)); var at = CruisePassage.Clear(0, rocks); Assert.IsTrue(CruisePassage.Free(at, rocks), $"case {n}: {CruisePassage.Gap(at, rocks):0} m"); Assert.Less(math.length(at), 2400);
            }
            var open = new List<double4> { new double4(0, 0, 500, 100) }; Assert.AreEqual(double3.zero, CruisePassage.Clear(0, open), "a free place is not changed"); Assert.AreEqual(double3.zero, CruisePassage.Clear(0, new List<double4>()));
        }

        [Test] public void TheShipCanBrakeForWhatLiesAheadAfterCruise()
        {
            const double Full = 200, Brake = 100; var ahead = new List<double4> { new double4(0, 0, 400, 100) }; double3 z = new double3(0, 0, 1); double v = CruisePassage.ExitSpeed(0, z, Full, Brake, ahead); double gap = 400 - 100 * CruisePassage.Lumps; Assert.Less(v * v / (2 * Brake), gap); Assert.Greater(v, 0);
            Assert.AreEqual(Full, CruisePassage.ExitSpeed(0, -z, Full, Brake, ahead), "behind the ship"); Assert.AreEqual(Full, CruisePassage.ExitSpeed(0, new double3(1, 0, 0), Full, Brake, ahead), "beside the path"); Assert.Less(CruisePassage.ExitSpeed(0, z, Full, Brake, new List<double4> { new double4(0, 0, 160, 80) }), 40);
        }

        [Test] public void ControlsAreSortedIntoTheEightTabs()
        {
            CollectionAssert.AreEqual(new[] { "ON FOOT", "SPACEFLIGHT", "NAVIGATION AND DOCKING", "MINING AND SALVAGE", "COMBAT", "STEALTH AND BOARDING", "INTERFACE", "DEVELOPER OPTIONS" }, Menus.ControlTabs.Select(t => t.title).ToArray());
            var all = Menus.ControlTabs.SelectMany(t => t.lines).ToArray(); foreach (var l in all) Assert.LessOrEqual(l.Split('|').Length, 2, l); foreach (var k in new[] { "J|", "K|", "G|", "R|", "Z|", "H|", "U|", "B|", "T|", "L|", "V|", "Tab|", "M|", "F1|", "F2|", "F3|", "F4|", "F5|", "F6|", "F12|", "Esc|", "Q|", "1|", "2|", "3|", "F|", "X|" }) Assert.IsTrue(all.Any(l => l.StartsWith(k)), "no tab explains " + k);
        }

        [Test] public void HelpOpensAtWhatThePilotIsDoing()
        {
            Assert.AreEqual(0, Menus.ControlsFor(false, false, false, false, Tool.Guns, false, true)); Assert.AreEqual(5, Menus.ControlsFor(false, true, true, false, Tool.Guns, false, false)); Assert.AreEqual(4, Menus.ControlsFor(true, false, false, true, Tool.Guns, true, false)); Assert.AreEqual(3, Menus.ControlsFor(true, false, false, false, Tool.Mining, true, false)); Assert.AreEqual(2, Menus.ControlsFor(true, false, false, false, Tool.Mining, false, true)); Assert.AreEqual(1, Menus.ControlsFor(true, false, false, false, Tool.Guns, false, false));
        }

        [Test] public void OldSettingsFilesKeepTheirValuesAndGetTheNewOnes()
        {
            var s = JsonUtility.FromJson<GameSettings>("{\"quality\":1,\"music\":0.25,\"voice\":0.4}"); Assert.AreEqual(Quality.Medium, s.quality); Assert.AreEqual(0.25f, s.music); Assert.AreEqual(0.4f, s.voice); Assert.IsTrue(s.subtitles); Assert.AreEqual(2, s.chatter);
        }
    }
}
