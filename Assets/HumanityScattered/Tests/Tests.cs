using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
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

    public class ReleaseTests
    {
        [Test] public void TitleScreenChangelogAndVersionNameTheSameMilestone()
        {
            string top = System.Array.Find(System.IO.File.ReadAllLines("CHANGELOG.md"), l => l.StartsWith("## ")); var m = System.Text.RegularExpressions.Regex.Match(top, @"^## (\S+), (M\d+): (.+?) \("); Assert.IsTrue(m.Success, top);
            Assert.AreEqual(m.Groups[1].Value, PlayerSettings.bundleVersion, "version"); Assert.AreEqual($"{m.Groups[2].Value}  {m.Groups[3].Value}".ToUpperInvariant(), UI.Menus.Milestone, "title screen");
        }
    }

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

        [Test] public void FinishedModelsComeBackFromDiskUnchanged()
        {
            string old = ModelCache.Folder, dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hs-model-test-" + System.Guid.NewGuid().ToString("N")); System.IO.Directory.CreateDirectory(dir);
            try
            {
                ModelCache.Folder = dir; var a = Build(Box(), 0.0625f, true); float until = Time.realtimeSinceStartup + 10; string[] files; do { System.Threading.Thread.Sleep(50); files = System.IO.Directory.GetFiles(dir, "*.hsm"); } while (files.Length == 0 && Time.realtimeSinceStartup < until);
                Assert.AreEqual(1, files.Length, "the model was written"); int hits = ModelCache.Hits; var b = Build(Box(), 0.0625f, true); Assert.AreEqual(hits + 1, ModelCache.Hits, "the second one came from disk"); Same(a, b);
                var bytes = System.IO.File.ReadAllBytes(files[0]); bytes[bytes.Length / 2] ^= 0x5A; System.IO.File.WriteAllBytes(files[0], bytes); var c = Build(Box(), 0.0625f, true); Assert.AreEqual(hits + 1, ModelCache.Hits, "a damaged file is not used"); Same(a, c); Free(a); Free(b); Free(c); System.Threading.Thread.Sleep(300);
            }
            finally { ModelCache.Folder = old; System.IO.Directory.Delete(dir, true); }
        }

        static void Same(VoxelModel a, VoxelModel b)
        {
            Assert.AreEqual(a.bounds, b.bounds); Assert.AreEqual(a.chunks.Count, b.chunks.Count); for (int i = 0; i < a.chunks.Count; i++) { CollectionAssert.AreEqual(a.chunks[i].vertices, b.chunks[i].vertices); CollectionAssert.AreEqual(a.chunks[i].triangles, b.chunks[i].triangles); }
            Assert.IsTrue(a.grid.dims.Equals(b.grid.dims)); CollectionAssert.AreEqual(a.grid.mats.ToArray(), b.grid.mats.ToArray()); CollectionAssert.AreEqual(a.grid.dist.ToArray(), b.grid.dist.ToArray());
        }

        [Test] public void EveryModelIdInDataHasARecipe()
        {
            StationModels.Register(); AsteroidField.RegisterModels(); var g = Load.Assets; var ids = new List<string> { g.starterShip.hullModel }; ids.AddRange(g.modules.SelectMany(m => m.parts).Select(p => p.model)); ids.AddRange(g.components.Select(c => c.model)); ids.AddRange(g.starterShip.props.Select(p => p.modelId)); foreach (var s in g.Sites) { ConcourseKit.Register(s); ids.AddRange(Station.ModelIds(s)); } foreach (var s in g.ships) { ids.Add(s.hullModel); ids.AddRange(s.props.Select(p => p.modelId)); } ids.AddRange(g.commodities.Select(c => c.model)); for (int i = 0; i < PeopleModels.Looks; i++) foreach (var part in new[] { "body", "seated", "head", "armr", "arml" }) ids.Add($"npc_{part}_{i}");
            foreach (var id in ids.Where(i => !string.IsNullOrEmpty(i)).Distinct()) { Assert.IsTrue(ModelLibrary.Has(id), id); Assert.Greater(ModelLibrary.Get(id).make().ops.Count, 0, id); }
        }
    }

    [TestFixture("wayfarer")] [TestFixture("drayhorse")] [TestFixture("delver")] [TestFixture("shrike")] [TestFixture("nightjar")]
    public class ShipLayoutTests
    {
        readonly string id; VoxelModel hull; ShipDefinition def; public ShipLayoutTests(string ship) { id = ship; }
        [OneTimeSetUp] public void Build() { def = Load.Assets.Ship(id); hull = ModelLibrary.Begin(def.hullModel).Complete(); }
        [OneTimeTearDown] public void Free() { hull.grid.Dispose(); hull.volume?.Dispose(); foreach (var c in hull.chunks) Object.DestroyImmediate(c); }

        bool Fits(float3 p) => !hull.grid.Overlaps(p + new float3(-0.2f, 0.01f, -0.2f), p + new float3(0.2f, 1.74f, 0.2f));

        [Test] public void WholeInteriorIsReachableOnFoot()
        {
            // Flood fill of standing positions on the deck, starting where the player wakes up.
            const float step = 0.1f; var seen = new HashSet<int2>(); var open = new Queue<int2>(); int2 start = (int2)math.round(new float2(def.wakePosition.x, def.wakePosition.z) / step); open.Enqueue(start); seen.Add(start); Assert.IsTrue(Fits(def.wakePosition), "wake position is free"); float side = -def.hatchPosition.x - 0.36f;
            while (open.Count > 0) { var c = open.Dequeue(); foreach (var d in new[] { new int2(1, 0), new int2(-1, 0), new int2(0, 1), new int2(0, -1) }) { var n = c + d; if (n.y * step > 11 || n.y * step < -11 || n.x * step < -side && math.abs(n.y * step - def.hatchPosition.z) < 0.7f || math.abs(n.x) > 40 || seen.Contains(n) || !Fits(new float3(n.x * step, 0, n.y * step))) continue; seen.Add(n); open.Enqueue(n); } }
            bool Near(float x, float z, float reach = 0.25f) => seen.Any(c => math.distance(new float2(c) * step, new float2(x, z)) < reach);
            Assert.IsTrue(Near(def.standUpPosition.x, def.standUpPosition.z), "pilot seat"); Assert.IsTrue(Near(def.hatchPosition.x + 0.8f, def.hatchPosition.z), "docking hatch"); Assert.IsTrue(Near(0, def.cargoZone.x + 1.5f, 0.6f), "cargo hold"); Assert.IsTrue(Near(-0.2f, def.reactorZone.y - 0.9f, 0.6f), "engineering"); Assert.IsTrue(Near(def.bunk.x, def.bunk.z, 1.2f), "berth"); Assert.Less(seen.Count, 12000, "the hull must be closed: nobody walks out into space"); Assert.IsFalse(seen.Any(c => math.abs(c.x) >= 40 || c.y <= -109 || c.y >= 109), "nobody walks out into space");
        }

        [Test] public void DockingHatchIsClearFromCabinToGangway()
        {
            float x0 = def.hatchPosition.x, z = def.hatchPosition.z; for (float x = x0 + 0.7f; x > x0 - 1.6f; x -= 0.05f) Assert.IsTrue(Fits(new float3(x, 0, z)), $"a person fits through the hatch at x {x:0.00}");
            Assert.IsFalse(hull.grid.Overlaps(new float3(x0 - 1.6f, 0.05f, z - 0.75f), new float3(x0 - 0.37f, 2.1f, z + 0.75f)), "room for the gangway's end frame");
        }

        [Test] public void HullHasItsClassSize() { var s = hull.bounds.size; Assert.That(s.z, id != "drayhorse" ? Is.InRange(14f, 18.5f) : Is.InRange(19f, 28f), "length in metres"); Assert.Less(s.y, 8); }

        [Test] public void PilotSeesOutsideThroughGlass()
        {
            float3 eye = def.pilotEye; var grid = hull.grid; Assert.IsFalse(grid.SolidAt(eye)); int clear = 0, total = 0;
            for (int yaw = -30; yaw <= 30; yaw += 5) for (int pitch = -2; pitch <= 14; pitch += 4) { total++; float3 d = math.mul(quaternion.Euler(math.radians(-pitch), math.radians(yaw), 0), new float3(0, 0, 1)); bool blocked = false; for (float t = 0.1f; t < 6; t += 0.02f) { var m = grid.MatAt(eye + d * t); if (m != Mat.Air && m != Mat.Glass) { blocked = true; break; } } if (!blocked) clear++; }
            Assert.Greater(clear / (float)total, id == "wayfarer" ? 0.7f : 0.6f, $"{clear}/{total} forward sight lines are clear");
        }

        [Test] public void ExteriorMountsTouchTheHullAndPointIntoFreeSpace()
        {
            foreach (var m in def.mounts.Where(m => m.type == MountType.Weapon || m.type == MountType.Utility)) { float3 p = m.position; Assert.IsTrue(Enumerable.Range(0, 5).Any(i => hull.grid.SolidAt(p + new float3(0.38f, -0.03f - i * 0.05f, 0))), m.id + " sits on hull"); Assert.IsFalse(hull.grid.SolidAt(p + new float3(0, 0.6f, 0)), m.id + " is clear above"); }
        }

        [Test] public void CargoStandsInFreeSpaceBesideTheAisle()
        {
            foreach (var p in def.cargoSlots) { Assert.IsFalse(hull.grid.Overlaps((float3)p + new float3(-0.3f, 0.06f, -0.3f), (float3)p + new float3(0.3f, 0.6f, 0.3f)), "slot " + p + " is free"); Assert.Greater(math.abs(p.x), 0.6f, "the aisle stays open"); }
        }
    }

    public class HardwareTests
    {
        [Test] public void DefinitionsAreComplete()
        {
            var g = Load.Assets; Assert.IsTrue(g && g.system && g.starterShip && g.starterShip.flight);
            foreach (var f in typeof(GameAssets).GetFields()) { var v = f.GetValue(g); if (v is Object o) Assert.IsTrue(o, f.Name); if (v is System.Array a) { if (f.Name != nameof(GameAssets.voiceLines)) /* recordings are not in the repository */ Assert.Greater(a.Length, 0, f.Name); foreach (var e in a) Assert.IsTrue((Object)e, f.Name); } }
            foreach (var d in g.ships) foreach (var m in d.mounts) Assert.IsTrue(m.defaultModule == null || ShipHardware.Compatible(m, m.defaultModule, out _), m.id);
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
        [Test] public void CruiseOnlySlowsForWhatIsInTheWay()
        {
            double Aim(double d, double pass) => System.Math.Sqrt(1 - pass / d * (pass / d)); // cosine of the angle that passes this far from the middle
            Assert.AreEqual(double.MaxValue, Game.ClearAhead(1e6, Aim(1e6, 3e5), 2e5, 0, false), "rounding a star clear of it costs no speed"); Assert.AreEqual(double.MaxValue, Game.ClearAhead(3e5, -0.5, 2e5, 0, false), "nor does leaving it behind");
            foreach (float turn in new[] { 20f, 48f }) foreach (double d in new[] { 2e4, 1e5, 2e5 }) Assert.Less(Game.TurnSpeed(d, turn) / math.radians(turn * Ships.PlayerShip.CruiseTurn), d * 0.75, "a ship beside its target turns in towards it and does not circle it");
            foreach (double k in new[] { Space.SystemWorld.BodyClearance, Space.SystemWorld.StarClearance }) Assert.AreEqual(double.MaxValue, Game.ClearAhead(1e6, Aim(1e6, 1e5 * k), 1e5, 0, false), "the plotted course never leads through the slow zone"); Assert.Greater(Space.SystemWorld.BodyClearance, Game.SlowInside);
            double hit = Game.ClearAhead(1e6, 1, 2e5, 0, false); Assert.AreEqual(7.2e5, hit, 1, "straight at it, the space ends before the surface"); Assert.AreEqual(1e6 - 2e5 - 5e4, Game.ClearAhead(1e6, 1, 2e5, 5e4, true), 1, "a goal is approached up to its arrival distance");
        }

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

    public class SettlementTests
    {
        static IEnumerable<string> SiteIds => new[] { "kessler7", "anvil", "emberline", "farlight", "breakers", "meridian", "hellas", "exchange", "keelhaven", "deeptally", "crucible", "ninefold", "greenshore", "flarewall", "rimewatch", "lowerclaims", "halden", "cloudmill" };
        [Test] public void EveryPortIsOnTheListOfTheTests() => CollectionAssert.AreEquivalent(SiteIds, Load.Assets.Sites.Select(s => s.id));
        static SettlementDefinition Site(string id) => Load.Assets.Sites.First(s => s.id == id);

        [Test] public void EveryConcourseIsWalkableFromTheTunnelToEveryCounter([ValueSource(nameof(SiteIds))] string id)
        {
            var s = Site(id); ConcourseKit.Register(s); var hall = ModelLibrary.Begin(ConcourseKit.ModelId(id)).Complete();
            try
            {
                bool Fits(float3 p) => !hall.grid.Overlaps(p + new float3(-0.2f, 0.02f, -0.2f), p + new float3(0.2f, 1.74f, 0.2f)); const float step = 0.1f; var seen = new HashSet<int2>(); var open = new Queue<int2>(); open.Enqueue(new int2(0, 3)); seen.Add(new int2(0, 3)); Assert.IsTrue(Fits(new float3(0, 0, 0.3f)), "the airlock is free");
                while (open.Count > 0) { var c = open.Dequeue(); foreach (var d in new[] { new int2(1, 0), new int2(-1, 0), new int2(0, 1), new int2(0, -1) }) { var n = c + d; if (n.y < 0 || math.abs(n.x) > 80 || n.y > 500 || seen.Contains(n) || !Fits(new float3(n.x * step, 0, n.y * step))) continue; seen.Add(n); open.Enqueue(n); } }
                float end = ConcourseKit.HallEnd(ConcourseKit.Bays(s)); Assert.IsFalse(seen.Any(c => math.abs(c.x * step) > 6 || c.y * step > end + 1), "the hall is closed"); int desks = 0;
                foreach (var (list, side) in new[] { (s.left, -1), (s.right, 1) }) for (int i = 0; i < list.Length; i++) if (list[i].kind == BayKind.Counter) { desks++; var at = new float2(2.2f * side, ConcourseKit.BayCentre(i)); Assert.IsTrue(seen.Any(c => math.distance(new float2(c) * step, at) < 0.5f), $"{list[i].service} can be reached"); Assert.IsFalse(seen.Any(c => c.x * step * side > ConcourseKit.CounterFront + 0.2f && math.abs(c.y * step - ConcourseKit.BayCentre(i)) < 1.2f), $"nobody walks behind the {list[i].service} counter"); Assert.IsFalse(string.IsNullOrEmpty(list[i].clerk) || string.IsNullOrEmpty(list[i].greeting), "every counter is staffed"); }
                Assert.GreaterOrEqual(desks, 3); Assert.IsTrue(s.Offers(ServiceKind.Commodities));
            }
            finally { hall.grid?.Dispose(); hall.volume?.Dispose(); foreach (var c in hall.chunks) Object.DestroyImmediate(c); }
        }

        [Test] public void EveryServiceIsStaffedSomewhere() { foreach (ServiceKind k in System.Enum.GetValues(typeof(ServiceKind))) if (k != ServiceKind.None) Assert.IsTrue(Load.Assets.Sites.Any(s => s.Offers(k)), k.ToString()); }
        [Test] public void OnlyRockyWorldsHaveLandingSites() { foreach (var s in Load.Assets.Sites) if (s.placement == SitePlacement.Surface) Assert.AreEqual(SurfaceClass.Rocky, s.body.surface, s.id); foreach (var sys in Load.Assets.systems) foreach (var p in sys.planets) if (p.astronomy.minMassEarth > 10) Assert.AreEqual(SurfaceClass.Giant, p.surface, p.displayName); }

        [Test] public void OrbitsStayOutsideTheirPlanetAndCloseUp()
        {
            foreach (var sys in Load.Assets.systems) foreach (var s in sys.sites.Where(s => s.placement == SitePlacement.PlanetOrbit))
                {
                    double3 c = sys.PositionOf(s.body); for (int h = 0; h <= 24; h++) Assert.AreEqual(s.orbitKm * 1000, math.distance(sys.Place(s, h).position, c), 0.5, s.id); Assert.Greater(s.orbitKm, s.body.radiusKm * 1.3); Assert.Less(math.distance(sys.Place(s, 0).position, sys.Place(s, s.orbitHours).position), 1, "one period leads back");
                }
        }

        [Test] public void LockedWorldsKeepTheirLightAndTurningWorldsHaveSunriseAndSunset()
        {
            var sys = Load.Assets.system; var s = Site("anvil"); float Up(double hours, float turned) { var (p, r) = sys.Place(s, hours, turned); return Vector3.Dot(r * Vector3.up, (Vector3)(float3)math.normalize(-p)); }
            Assert.IsTrue(s.body.synchronous); float first = Up(0, 0); for (int h = 0; h < 500; h += 7) Assert.AreEqual(first, Up(h, 0), 1e-4f, "permanent evening"); Assert.Greater(first, 0.05f); Assert.Less(first, 0.6f, "a low star");
            var turning = Object.Instantiate(s.body); turning.synchronous = false; turning.dayHours = 24; var site = Object.Instantiate(s); site.body = turning; int rises = 0, sets = 0; float last = float.NaN; Vector3 f0 = default;
            for (float h = 0; h <= 48; h += 0.25f) { var up = StarSystemDefinition.BodyTurn(turning, h) + s.fromSubstellarDeg; float now = Mathf.Cos(up * Mathf.Deg2Rad); if (!float.IsNaN(last)) { if (last < 0 && now >= 0) rises++; if (last >= 0 && now < 0) sets++; } last = now; }
            Assert.AreEqual(2, rises); Assert.AreEqual(2, sets); for (float a = -180; a <= 180; a += 5) { var r = sys.Place(s, 0, a).rotation; if (a > -180) Assert.Less(Vector3.Angle(f0, r * Vector3.forward), 7, "the pad never flips over"); f0 = r * Vector3.forward; } Object.DestroyImmediate(turning); Object.DestroyImmediate(site);
        }

        [Test] public void GroundIsLevelAtThePadAndClearUnderTheApproach()
        {
            var s = Site("anvil"); foreach (var e in Load.Assets.environments.Where(e => e.kind != EnvironmentKind.Orbital))
            {
                var g = SurfaceShape.From(e.terrain, s.body, s.heightKm); for (int a = 0; a < 360; a += 15) for (float d = 0; d < 95; d += 12) { float h = g.At(SurfaceShape.Middle + new float2(math.cos(math.radians(a)), math.sin(math.radians(a))) * d).x; Assert.That(h, Is.InRange(-2.5f, 0.4f), $"{e.id}: level ground {d} m from the middle"); }
                foreach (var p in new[] { new float3(0, 6, 118), new float3(0, 3, 58), new float3(0, 40, 400), new float3(0, 450, 3000), new float3(0, 1500, 8500) }) Assert.Greater(g.Clearance(p), 5, $"{e.id}: approach at {p}"); Assert.AreEqual(4000, g.Clearance(new float3(0, 4000 + StationModels.GroundY + g.At(0).x, 0)), 2, "clearance is a height");
            }
        }
    }

    public class EconomyTests
    {
        static GameAssets G => Load.Assets; static SaveData New(long credits = SaveData.StartCredits) { var s = SaveData.New(G.starterShip.id, G.system.id); s.credits = credits; return s; }
        static int Hold => G.starterShip.cargoCapacity;

        [Test] public void BuyingAndSellingAtOnceAlwaysLosesMoney()
        {
            foreach (var site in G.Sites) for (int h = 0; h < 200; h += 13) { var p = New(10000000); var all = new Markets(p, G.Sites); p.clock += h; all.Advance(); var m = all.At(site.id); for (int i = 0; i < site.market.Length; i++) { Assert.Greater(m.Ask(i), m.Bid(i), site.id); foreach (int n in new[] { 1, 7, 40 }) { long before = p.credits; if (m.Buy(p, 1000, i, n) != TradeResult.Ok) continue; Assert.AreEqual(TradeResult.Ok, m.Sell(p, i, n)); Assert.Less(p.credits, before, $"{site.id} {site.market[i].commodity.id} x{n}"); } } }
        }

        [Test] public void EveryRefusalLeavesEverythingAsItWas()
        {
            var p = New(100); var all = new Markets(p, G.Sites); var m = all.At("emberline"); int cells = m.Find("energy_cells"); string Snap() => JsonUtility.ToJson(p); var s = Snap();
            Assert.AreEqual(TradeResult.NoCredits, m.Buy(p, Hold, cells, 5)); Assert.AreEqual(TradeResult.NoSpace, m.Buy(p, Hold, cells, Hold + 1)); Assert.AreEqual(TradeResult.NoStock, m.Buy(p, 100000, cells, 5000)); Assert.AreEqual(TradeResult.NoCargo, m.Sell(p, cells, 1)); Assert.AreEqual(TradeResult.Invalid, m.Buy(p, Hold, cells, 0)); Assert.AreEqual(TradeResult.Invalid, m.Buy(p, Hold, cells, -3)); Assert.AreEqual(TradeResult.Invalid, m.Sell(p, cells, -3)); Assert.AreEqual(TradeResult.NotTraded, m.Buy(p, Hold, -1, 1)); Assert.AreEqual(s, Snap());
            p.credits = 10000000; int most = m.MostToBuy(p, 100000, cells); Assert.AreEqual((int)m.Stock(cells), most); Assert.AreEqual(TradeResult.Ok, m.Buy(p, 100000, cells, most)); Assert.GreaterOrEqual(m.Stock(cells), 0); Assert.AreEqual(TradeResult.NoStock, m.Buy(p, 100000, cells, 1));
        }

        [Test] public void PricesRiseWhenYouBuyAndFallWhenYouSell() { var p = New(1000000); var m = new Markets(p, G.Sites).At("emberline"); int i = m.Find("energy_cells"); int a = m.Ask(i); m.Buy(p, 1000, i, 60); Assert.Greater(m.Ask(i), a); int b = m.Bid(i); m.Sell(p, i, 60); Assert.Less(m.Bid(i), b); }

        [Test] public void MarketsMoveWithTimeButNotWithHowOftenYouLook()
        {
            var a = New(); var b = New(); var ma = new Markets(a, G.Sites); var mb = new Markets(b, G.Sites); for (int i = 0; i < 480; i++) { a.clock += 0.1; ma.Advance(); } b.clock += 48; mb.Advance(); a.clock = b.clock; ma.Advance(); int moved = 0;
            foreach (var s in G.Sites) for (int i = 0; i < s.market.Length; i++) { Assert.AreEqual(ma.At(s.id).Stock(i), mb.At(s.id).Stock(i), 1e-6); Assert.AreEqual(ma.At(s.id).Ask(i), mb.At(s.id).Ask(i)); var fresh = new Markets(New(), G.Sites).At(s.id); if (fresh.Ask(i) != ma.At(s.id).Ask(i)) moved++; } Assert.Greater(moved, 8, "prices change over two days");
        }

        [Test] public void MarketsNeverRunAwayAndRecoverAfterATrader()
        {
            var p = New(100000000); var all = new Markets(p, G.Sites); var m = all.At("emberline"); int c = m.Find("energy_cells"); double normal = m.Stock(c); m.Buy(p, 100000, c, (int)m.Stock(c)); p.clock += 24 * 7; all.Advance(); Assert.Greater(m.Stock(c), normal * 0.6, "the store fills again"); p.clock += 24 * 120; all.Advance();
            foreach (var s in G.Sites) for (int i = 0; i < s.market.Length; i++) { double q = all.At(s.id).Stock(i); Assert.That(q, Is.InRange(0, (double)s.market[i].capacity)); Assert.Greater(all.At(s.id).Bid(i), 0); }
        }

        /// <summary>The route the milestone is about: energy cells to the dark, something else back, more than once.</summary>
        [Test] public void EnergyRunWithReturnCargoPaysOnEveryTrip()
        {
            var p = New(); var all = new Markets(p, G.Sites); var a = all.At("emberline"); var b = all.At("farlight"); int hold = G.Ship("drayhorse").cargoCapacity; var log = new List<string>(); double fold = 6;
            for (int trip = 0; trip < 4; trip++)
            {
                long start = p.credits; int c = a.Find("energy_cells"), n = a.MostToBuy(p, hold, c); Assert.Greater(n, 5); a.Buy(p, hold, c, n); p.clock += fold; all.Advance(); long mid = p.credits; b.Sell(p, b.Find("energy_cells"), n); Assert.Greater(p.credits, start, "the outward leg pays"); long out_ = p.credits - start; Assert.AreEqual(0, p.CargoUnits);
                int best = -1; double margin = 0; for (int i = 0; i < b.site.market.Length; i++) { string id = b.site.market[i].commodity.id; int j = a.Find(id); if (id == "energy_cells" || j < 0) continue; double q = a.Bid(j) - b.Ask(i); if (q > margin) { margin = q; best = i; } } Assert.GreaterOrEqual(best, 0, "something is worth taking back");
                string back = b.site.market[best].commodity.id; int k = a.Find(back), m = 0; for (int u = 1; u <= b.MostToBuy(p, hold, best); u++) if (a.PaidForSelling(k, u) - b.CostToBuy(best, u) > (m == 0 ? 0 : a.PaidForSelling(k, m) - b.CostToBuy(best, m))) m = u; long before = p.credits; b.Buy(p, hold, best, m); p.clock += fold; all.Advance(); a.Sell(p, k, m); Assert.Greater(p.credits, before, "the way back pays: " + back); log.Add($"{n} cells +{out_}, {m} {back} +{p.credits - before}, now {p.credits}");
            }
            Assert.Greater(p.credits, SaveData.StartCredits * 2); Debug.Log("[HS] Trade route: " + string.Join(" | ", log));
        }

        [Test] public void ShipsCannotBeDuplicatedAndCargoMovesOrTheSwitchIsRefused()
        {
            var p = New(); Assert.AreEqual(OwnershipResult.NoCredits, Ownership.Acquire(p, "drayhorse", G.Ship("drayhorse").price)); Assert.AreEqual(OwnershipResult.NotOwned, Ownership.Switch(p, "drayhorse", 64)); Assert.AreEqual(OwnershipResult.Ok, Ownership.Acquire(p, "drayhorse", 0)); Assert.AreEqual(OwnershipResult.AlreadyOwned, Ownership.Acquire(p, "drayhorse", 0)); Assert.AreEqual(OwnershipResult.AlreadyOwned, Ownership.Acquire(p, "wayfarer", 0)); Assert.AreEqual(2, p.ships.Count); Assert.AreEqual(SaveData.StartCredits, p.credits);
            Assert.AreEqual(OwnershipResult.Ok, Ownership.Switch(p, "drayhorse", 64)); Assert.AreEqual(OwnershipResult.AlreadyActive, Ownership.Switch(p, "drayhorse", 64)); p.cargo.Add(new CargoLot { id = "energy_cells", units = 17, paid = 100 }); Assert.AreEqual(OwnershipResult.CargoDoesNotFit, Ownership.Switch(p, "wayfarer", Hold)); Assert.AreEqual("drayhorse", p.activeShip); Assert.AreEqual(17, p.CargoUnits); p.cargo[0].units = 16; Assert.AreEqual(OwnershipResult.Ok, Ownership.Switch(p, "wayfarer", Hold)); Assert.AreEqual(16, p.CargoUnits); Assert.AreEqual(2, p.ships.Count);
        }

        [Test] public void SavedGameComesBackExactlyAndDamageIsSurvived()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hs-test-" + System.Guid.NewGuid()), path = System.IO.Path.Combine(dir, "save.json"); System.IO.Directory.CreateDirectory(dir);
            try
            {
                Assert.IsNull(SaveData.Read(path)); var p = New(50000); var all = new Markets(p, G.Sites); Ownership.Acquire(p, "drayhorse", 0); Ownership.Switch(p, "drayhorse", 64); all.At("emberline").Buy(p, 64, 0, 20); p.clock = 51.37; all.Advance(); p.SetSky("emberline", 12.5); p.dockedAt = "emberline"; p.x = 1234567.891; p.qw = 0.5f; p.qx = 0.8660254f; p.Write(path);
                var q = SaveData.Read(path); Assert.AreEqual(p.credits, q.credits); Assert.AreEqual(p.clock, q.clock, 1e-9); Assert.AreEqual(p.x, q.x, 1e-6); Assert.AreEqual(p.activeShip, q.activeShip); Assert.AreEqual(2, q.ships.Count); Assert.AreEqual(p.CargoUnits, q.CargoUnits); Assert.AreEqual(p.SkyHours("emberline"), q.SkyHours("emberline"), 1e-9); Assert.AreEqual(p.markets.Count, q.markets.Count); Assert.AreEqual(p.dockedAt, q.dockedAt); var again = new Markets(q, G.Sites); foreach (var s in G.Sites) for (int i = 0; i < s.market.Length; i++) Assert.AreEqual(all.At(s.id).Ask(i), again.At(s.id).Ask(i), "loading never rerolls a price");
                p.credits = 7; p.Write(path); System.IO.File.WriteAllText(path, "{ broken"); UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; var backup = SaveData.Read(path); Assert.IsNotNull(backup, "the previous version is used"); Assert.AreEqual(q.credits, backup.credits);
            }
            finally { System.IO.Directory.Delete(dir, true); }
        }
    }

    public class AstronomyTests
    {
        [Test] public void CatalogueHasSolAndTheTenChosenSystems()
        {
            var e = Load.Assets.catalogue.entries; Assert.AreEqual(11, e.Length); var names = string.Join("|", e.Select(x => x.displayName)); foreach (var n in new[] { "Sol", "Alpha Centauri", "Barnard", "Lalande", "Gliese 887", "Gliese 1061", "YZ Ceti", "Teegarden", "Wolf 1061", "Gliese 687", "Gliese 876" }) StringAssert.Contains(n, names); Assert.IsFalse(names.Contains("Tau Ceti") || names.Contains("Groombridge"));
            foreach (var x in e.Where(x => x.displayName != "Sol")) { Assert.Greater(x.astronomy.distanceLightYears, 4, x.displayName); Assert.Less(x.astronomy.distanceLightYears, 16, x.displayName); Assert.IsFalse(string.IsNullOrEmpty(x.astronomy.source), x.displayName); }
        }

        [Test] public void ImplementedWorldsNameTheirSourceAndTheirAssumptions() { foreach (var s in Load.Assets.systems) { StringAssert.StartsWith("http", s.star.astronomy.url); foreach (var p in s.planets) { StringAssert.StartsWith("http", p.astronomy.url, p.displayName); if (p.astronomy.measured) Assert.AreEqual("sol", s.id, "only the planets of the Sun have been measured"); else Assert.Greater(p.astronomy.massError, 0, p.displayName); Assert.IsFalse(string.IsNullOrEmpty(p.unknown) || string.IsNullOrEmpty(p.assumption), p.displayName); } } }
        [Test] public void DistanceBetweenTheTwoStarsIsReal() { var g = Load.Assets; double d = StarSystemDefinition.LightYearsBetween(g.systems[0].star.astronomy, g.systems[1].star.astronomy); Assert.That(d, Is.InRange(13.1, 13.5)); Debug.Log($"[HS] Barnard to Gliese 687: {d:0.00} ly"); }
        [Test] public void GiantOrbitsMatchKepler() { var s = Load.Assets.FindSystem("gliese687"); foreach (var p in s.planets) { double a = System.Math.Pow(s.star.astronomy.massSun * System.Math.Pow(p.astronomy.periodDays / 365.25, 2), 1 / 3.0); Assert.AreEqual(a, p.astronomy.semiMajorAxisAU, a * 0.04, p.displayName); } }
    }
}
