using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Models;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using HumanityScattered.Voxels;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace HumanityScattered.Tests
{
    static class Load { public static GameAssets Assets => AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/HumanityScattered/Data/GameAssets.asset"); }

    public class VoxelTests
    {
        static VoxelRecipe Box() { var r = new VoxelRecipe("box"); r.hard = true; r.Box(Mat.HullPaint, 0, new float3(1, 0.5f, 0.75f)); return r; }

        static VoxelModel Build(VoxelRecipe r, float cell, bool grid = false) { var s = BuildSettings.Default(cell); s.keepGrid = grid; s.keepReadable = true; return new VoxelBuild(r, s).Complete(); }
        static void Free(VoxelModel m) { m.grid?.Dispose(); m.volume?.Dispose(); foreach (var c in m.chunks) Object.DestroyImmediate(c); }

        [Test] public void BoxHasExactBoundsAndClosedSurface()
        {
            var m = Build(Box(), 0.125f); Vector3 sum = Vector3.zero; float volume = 0;
            foreach (var c in m.chunks) { var v = c.vertices; var t = c.GetTriangles(0); for (int i = 0; i < t.Length; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], d = v[t[i + 2]]; sum += Vector3.Cross(b - a, d - a) / 2; volume += Vector3.Dot(a, Vector3.Cross(b, d)) / 6; } }
            Assert.Less(sum.magnitude, 1e-3f, "area vectors of a closed surface cancel"); Assert.AreEqual(0.375f, Mathf.Abs(volume), 0.01f); Assert.AreEqual(1, m.bounds.size.x, 0.01f); Free(m);
        }

        [Test] public void GreedyMergingKeepsFlatFacesCheap() { var m = Build(Box(), 0.0625f); int unmerged = 2 * 2 * (16 * 8 + 16 * 12 + 8 * 12); Assert.Less(m.triangles, unmerged * 0.4f, "merging must save most of the two triangles per voxel face"); Free(m); }

        [Test] public void SameRecipeGivesSameMesh()
        {
            AsteroidField.RegisterModels(); var a = ModelLibrary.Begin(AsteroidField.ModelId(2), 2).Complete(); var b = ModelLibrary.Begin(AsteroidField.ModelId(2), 2).Complete();
            Assert.AreEqual(a.vertices, b.vertices); Assert.AreEqual(a.triangles, b.triangles); Assert.AreEqual(a.bounds, b.bounds); Free(a); Free(b);
        }

        [Test] public void EveryModelIdInDataHasARecipe()
        {
            StationModels.Register(); AsteroidField.RegisterModels(); var g = Load.Assets; var ids = new List<string> { g.starterShip.hullModel }; ids.AddRange(g.modules.SelectMany(m => m.parts).Select(p => p.model)); ids.AddRange(g.components.Select(c => c.model)); ids.AddRange(g.starterShip.props.Select(p => p.modelId)); ids.AddRange(Station.ModelIds); ids.AddRange(StationModels.Layout().Select(p => p.model));
            foreach (var id in ids.Where(i => !string.IsNullOrEmpty(i)).Distinct()) { Assert.IsTrue(ModelLibrary.Has(id), id); Assert.Greater(ModelLibrary.Get(id).make().ops.Count, 0, id); }
        }
    }

    public class ShipLayoutTests
    {
        VoxelModel hull; ShipDefinition def;
        [OneTimeSetUp] public void Build() { def = Load.Assets.starterShip; hull = ModelLibrary.Begin(def.hullModel).Complete(); }
        [OneTimeTearDown] public void Free() { hull.grid.Dispose(); hull.volume?.Dispose(); foreach (var c in hull.chunks) Object.DestroyImmediate(c); }

        bool Fits(float3 p) => !hull.grid.Overlaps(p + new float3(-0.2f, 0.01f, -0.2f), p + new float3(0.2f, 1.74f, 0.2f));

        [Test] public void WholeInteriorIsReachableOnFoot()
        {
            // Flood fill of standing positions on the deck, starting where the player wakes up.
            const float step = 0.1f; var seen = new HashSet<int2>(); var open = new Queue<int2>(); int2 start = (int2)math.round(new float2(def.wakePosition.x, def.wakePosition.z) / step); open.Enqueue(start); seen.Add(start); Assert.IsTrue(Fits(def.wakePosition), "wake position is free");
            while (open.Count > 0) { var c = open.Dequeue(); foreach (var d in new[] { new int2(1, 0), new int2(-1, 0), new int2(0, 1), new int2(0, -1) }) { var n = c + d; if (n.y * step > 8 || n.y * step < -8 || math.abs(n.x * step) > 1.62f && n.y * step > -0.4f || seen.Contains(n) || !Fits(new float3(n.x * step, 0, n.y * step))) continue; seen.Add(n); open.Enqueue(n); } }
            bool Near(float x, float z) => seen.Any(c => math.distance(new float2(c) * step, new float2(x, z)) < 0.25f);
            Assert.IsTrue(Near(0, 4.2f), "pilot seat"); Assert.IsTrue(Near(-1.2f, 0.55f), "docking hatch"); Assert.IsTrue(Near(0, -2.2f), "cargo hold"); Assert.IsTrue(Near(-0.2f, -5.2f), "engineering"); Assert.IsTrue(Near(0.5f, 2.5f), "berth"); Assert.Less(seen.Count, 6000, "the hull must be closed: nobody walks out into space");
        }

        [Test] public void DockingHatchIsClearFromCabinToGangway()
        {
            for (float x = -1.2f; x > -3.6f; x -= 0.05f) Assert.IsTrue(Fits(new float3(x, 0, 0.55f)), $"a person fits through the hatch at x {x:0.00}");
            Assert.IsFalse(hull.grid.Overlaps(new float3(-3.6f, 0.05f, -0.2f), new float3(-2.35f, 2.1f, 1.3f)), "room for the gangway's end frame");
        }

        [Test] public void HullIsSizedLikeACamper() { var s = hull.bounds.size; Assert.That(s.z, Is.InRange(14f, 18f), "length in metres"); Assert.Less(s.y, 6); }

        [Test] public void PilotSeesOutsideThroughGlass()
        {
            float3 eye = def.pilotEye; var grid = hull.grid; Assert.IsFalse(grid.SolidAt(eye)); int clear = 0, total = 0;
            for (int yaw = -30; yaw <= 30; yaw += 5) for (int pitch = -2; pitch <= 14; pitch += 4) { total++; float3 d = math.mul(quaternion.Euler(math.radians(-pitch), math.radians(yaw), 0), new float3(0, 0, 1)); bool blocked = false; for (float t = 0.1f; t < 6; t += 0.02f) { var m = grid.MatAt(eye + d * t); if (m != Mat.Air && m != Mat.Glass) { blocked = true; break; } } if (!blocked) clear++; }
            Assert.Greater(clear / (float)total, 0.7f, $"{clear}/{total} forward sight lines are clear");
        }

        [Test] public void ExteriorMountsTouchTheHullAndPointIntoFreeSpace()
        {
            foreach (var m in def.mounts.Where(m => m.type == MountType.Weapon || m.type == MountType.Utility)) { float3 p = m.position; Assert.IsTrue(Enumerable.Range(0, 5).Any(i => hull.grid.SolidAt(p + new float3(0.38f, -0.03f - i * 0.05f, 0))), m.id + " sits on hull"); Assert.IsFalse(hull.grid.SolidAt(p + new float3(0, 0.6f, 0)), m.id + " is clear above"); }
        }
    }

    public class HardwareTests
    {
        [Test] public void DefinitionsAreComplete()
        {
            var g = Load.Assets; Assert.IsTrue(g && g.system && g.starterShip && g.starterShip.flight);
            foreach (var f in typeof(GameAssets).GetFields()) { var v = f.GetValue(g); if (v is Object o) Assert.IsTrue(o, f.Name); if (v is System.Array a) { Assert.Greater(a.Length, 0, f.Name); foreach (var e in a) Assert.IsTrue((Object)e, f.Name); } }
            foreach (var m in g.starterShip.mounts) Assert.IsTrue(m.defaultModule == null || ShipHardware.Compatible(m, m.defaultModule, out _), m.id);
            foreach (var m in g.modules) foreach (var p in m.parts) { Assert.IsTrue(string.IsNullOrEmpty(p.parent) || m.parts.Any(q => q.id == p.parent), m.id + "/" + p.id); if (!string.IsNullOrEmpty(p.slot)) Assert.IsTrue(m.defaultComponents.Any(c => c.slot == p.slot), m.id + " fills slot " + p.slot); }
        }

        [Test] public void MountsRejectWrongTypeAndSize()
        {
            var g = Load.Assets; var weapon = g.starterShip.mounts.First(m => m.type == MountType.Weapon); var engine = g.modules.First(m => m.role == ModuleRole.MainEngine); var turret = g.modules.First(m => m.role == ModuleRole.Turret);
            Assert.IsFalse(ShipHardware.Compatible(weapon, engine, out var why)); StringAssert.Contains("fit", why); var big = Object.Instantiate(turret); big.size = MountSize.Large; Assert.IsFalse(ShipHardware.Compatible(weapon, big, out _)); var bigMount = weapon; bigMount.size = MountSize.Large; Assert.IsTrue(ShipHardware.Compatible(bigMount, turret, out _), "small modules fit large mounts"); Object.DestroyImmediate(big);
        }

        [Test] public void InstalledTurretSitsOnItsMountAndTracks()
        {
            var g = Load.Assets; var root = new GameObject("ship"); root.transform.SetPositionAndRotation(new Vector3(120, -40, 300), Quaternion.Euler(20, 130, -35));
            try
            {
                var hw = new ShipHardware(g.starterShip, root.transform, (id, parent, inside) => { var o = new GameObject(id); o.transform.SetParent(parent, false); return o; }); var mount = hw.mounts.Find(m => m.point.type == MountType.Weapon); var t = new TurretController(mount.module);
                Assert.Less(Vector3.Distance(mount.module.root.transform.position, root.transform.TransformPoint(mount.point.position)), 1e-3f);
                foreach (var local in new[] { new Vector3(50, 40, 80), new Vector3(-60, 15, -90), new Vector3(5, 90, 40) }) { var target = root.transform.TransformPoint(local); for (int i = 0; i < 400; i++) t.Aim(target, 0.02f); Assert.IsTrue(t.OnTarget, "tracks " + local); }
                var below = root.transform.TransformPoint(new Vector3(0, -80, 30)); for (int i = 0; i < 400; i++) t.Aim(below, 0.02f); Assert.IsFalse(t.OnTarget, "cannot fire through its own hull"); Assert.GreaterOrEqual(t.PitchAngle, -7.01f);
                int shots = 0; for (int i = 0; i < 100; i++) if (t.TryFire(true, 0.01f, out _, out _)) shots++; Assert.That(shots, Is.InRange(8, 10), "fire rate does not depend on frame rate");
                Assert.AreEqual(1, mount.module.parts.Count(p => p.component)); var cannon = t.Weapon; Assert.IsTrue(hw.SwapComponent(mount.module, g.components.First(c => c != cannon))); Assert.AreNotEqual(cannon, t.Weapon);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }

    public class FlightTests
    {
        static FlightState New => new FlightState { rotation = quaternion.identity };
        static FlightState Run(FlightInput i, float seconds, float dt, FlightState s, FlightPerformance? perf = null) { var v = FlightValues.Default; for (float t = 0; t < seconds - 1e-4f; t += dt) FlightModel.Step(ref s, i, v, perf ?? FlightPerformance.Nominal, dt); return s; }

        [Test] public void ThrottleReachesButDoesNotJumpToMaxSpeed() { var v = FlightValues.Default; Assert.Less(Run(new FlightInput { throttle = 1 }, 0.25f, 0.02f, New).velocity.z, v.maxSpeed * 0.15f); Assert.AreEqual(v.maxSpeed, Run(new FlightInput { throttle = 1 }, 12, 0.02f, New).velocity.z, 1); }
        [Test] public void BoostIsFasterThanCruising() => Assert.Greater(Run(new FlightInput { throttle = 1, boost = true }, 8, 0.02f, New).velocity.z, FlightValues.Default.maxSpeed * 1.8f);
        [Test] public void BrakeStops() { var s = Run(new FlightInput { throttle = 1 }, 8, 0.02f, New); Assert.Less(math.length(Run(new FlightInput { brake = true }, 7, 0.02f, s).velocity), 0.5f); }
        [Test] public void AssistRemovesDriftAfterATurn() { var s = Run(new FlightInput { throttle = 1 }, 8, 0.02f, New); s = Run(new FlightInput { throttle = 1, yaw = 1 }, 2, 0.02f, s); s = Run(new FlightInput { throttle = 1 }, 6, 0.02f, s); var l = math.mul(math.conjugate(s.rotation), s.velocity); Assert.Less(math.length(l.xy), 1); Assert.Less(math.length(s.angularVelocity), 0.01f); }
        [Test] public void FeelDoesNotDependOnFrameRate() { var i = new FlightInput { throttle = 1, yaw = 0.5f, pitch = -0.3f }; var a = Run(i, 3, 1 / 30f, New); var b = Run(i, 3, 1 / 144f, New); Assert.Less(math.distance(a.velocity, b.velocity), 9); Assert.Less(Quaternion.Angle(a.rotation, b.rotation), 4); }
        [Test] public void ControlsTurnTheExpectedWay() { var s = Run(new FlightInput { yaw = 1 }, 0.5f, 0.02f, New); Assert.Greater(math.mul(s.rotation, new float3(0, 0, 1)).x, 0.05f, "right"); s = Run(new FlightInput { pitch = 1 }, 0.5f, 0.02f, New); Assert.Less(math.mul(s.rotation, new float3(0, 0, 1)).y, -0.05f, "nose down"); s = Run(new FlightInput { roll = 1 }, 0.5f, 0.02f, New); Assert.Greater(math.mul(s.rotation, new float3(0, 1, 0)).x, 0.05f, "roll right"); }
        [Test] public void HeavierShipsAreSlowerToMove() { var heavy = FlightPerformance.Nominal; heavy.massFactor = 6; Assert.Less(Run(new FlightInput { throttle = 1 }, 1, 0.02f, New, heavy).velocity.z, Run(new FlightInput { throttle = 1 }, 1, 0.02f, New).velocity.z * 0.3f); }
        [Test] public void LosingHardwareCostsPerformance() { var v = FlightValues.Default; var one = FlightModel.Evaluate(v, 32000, 1, 1, 1, 2); Assert.AreEqual(0.5f, one.boost); var none = FlightModel.Evaluate(v, 32000, 0, 0, 2, 2); Assert.LessOrEqual(Run(new FlightInput { throttle = 1 }, 20, 0.02f, New, none).velocity.z, v.strafeSpeed + 0.5f); }
    }

    public class SpaceTests
    {
        [Test] public void PlanetsKeepTheirRealOrderAndProportions()
        {
            var s = Load.Assets.system; CollectionAssert.AreEqual(new[] { "Barnard d", "Barnard b", "Barnard c", "Barnard e" }, s.planets.Select(p => p.displayName)); for (int i = 1; i < s.planets.Length; i++) { Assert.Greater(s.OrbitKm(s.planets[i]), s.OrbitKm(s.planets[i - 1])); Assert.Greater(s.planets[i].astronomy.periodDays, s.planets[i - 1].astronomy.periodDays); Assert.AreEqual(s.planets[i].astronomy.semiMajorAxisAU / s.planets[0].astronomy.semiMajorAxisAU, s.OrbitKm(s.planets[i]) / s.OrbitKm(s.planets[0]), 1e-9); }
            Assert.Greater(s.belt.orbitKm - s.belt.halfWidthKm, s.OrbitKm(s.planets[3]), "the fictional belt lies outside the known planets");
        }

        [Test] public void OrbitsMatchKeplersThirdLaw() { var s = Load.Assets.system; foreach (var p in s.planets) { double a = System.Math.Pow(s.star.astronomy.massSun * System.Math.Pow(p.astronomy.periodDays / 365.25, 2), 1 / 3.0); Assert.AreEqual(a, p.astronomy.semiMajorAxisAU, a * 0.03, p.displayName); } }

        [Test] public void FloatingOriginIsExactFarFromTheStar()
        {
            var far = new double3(3120000.123, 400.25, -2286000.5); WorldSpace.Reset(far); var p = WorldSpace.ToWorld(new Vector3(0.125f, 0.25f, -0.5f)); Assert.Less(math.distance(p, far + new double3(0.125, 0.25, -0.5)), 1e-9);
            double3 ship = far; Vector3 local = Vector3.zero; WorldSpace.Shifted += d => local += d; for (int i = 0; i < 20000; i++) { local += new Vector3(1.25f, 0.5f, -0.75f); ship += new double3(1.25, 0.5, -0.75); if (local.sqrMagnitude > 1e6f) WorldSpace.Recenter(local); } Assert.Less(math.distance(WorldSpace.ToWorld(local), ship), 0.01, "25 km of flight loses less than a centimetre"); Assert.Less(local.magnitude, 1100);
        }

        [Test] public void FarBodiesKeepTheirAngularSizeAndOrder() { var go = new GameObject(); double last = 0; foreach (double d in new[] { 1e5, 5e5, 2e6, 4e6 }) { FarScale.Place(go.transform, new double3(0, 0, d), 1e5, Vector3.zero); float z = go.transform.position.z; Assert.AreEqual(1e5 / d, go.transform.localScale.x / z, 1e-4); Assert.Greater(z, last); Assert.Less(z, 100000); last = z; } Object.DestroyImmediate(go); }

        [Test] public void AsteroidCellsAreDeterministicAndKeepClearOfTheOutpost()
        {
            var s = Load.Assets.system; var b = s.belt; double3 site = s.OutpostPosition; var a = new NativeArray<AsteroidField.Rock>(400, Allocator.Temp); var c = new NativeArray<AsteroidField.Rock>(400, Allocator.Temp); int3 cell = (int3)math.floor(site / AsteroidField.CellSize); int total = 0;
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) { int n = AsteroidField.CellRocks(cell + new int3(x, 0, z), b.seed, b.orbitKm * 1000, b.halfWidthKm * 1000, b.halfHeightKm * 1000, site, 620, a, 0), m = AsteroidField.CellRocks(cell + new int3(x, 0, z), b.seed, b.orbitKm * 1000, b.halfWidthKm * 1000, b.halfHeightKm * 1000, site, 620, c, 0); Assert.AreEqual(n, m); total += n; for (int i = 0; i < n; i++) { Assert.AreEqual(a[i].position, c[i].position); Assert.Greater(math.distance(a[i].position, site), 620); } }
            Assert.Greater(total, 40, "the belt around the outpost is populated"); a.Dispose(); c.Dispose(); Assert.AreEqual(0, Empty(b), "no rocks far outside the belt");
        }
        static int Empty(BeltDefinition b) { var a = new NativeArray<AsteroidField.Rock>(100, Allocator.Temp); int n = AsteroidField.CellRocks(new int3(100, 0, 0), b.seed, b.orbitKm * 1000, b.halfWidthKm * 1000, b.halfHeightKm * 1000, 0, 0, a, 0); a.Dispose(); return n; }
    }
}
