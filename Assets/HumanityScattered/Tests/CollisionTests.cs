using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Models;
using HumanityScattered.Ships;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Tests
{
    /// <summary>Flies hulls into real wreck geometry and back out, with the flight model and the collision code of the game.</summary>
    public class CollisionTests
    {
        const int Mask = 1 << 30; static GameAssets G => Work.G;

        [Test] public void NoShipCanBeTrappedInAWreck()
        {
            int runs = 0, touched = 0, held = 0, turned = 0; float worst = 0; var stuck = new List<string>();
            foreach (var w in G.systems.SelectMany(s => s.salvage))
            {
                var root = new GameObject(w.id); try
                {
                    foreach (var p in w.pieces)
                    {
                        int lod = ModelLibrary.CollisionLod(p.model); if (lod < 0) continue; var o = new GameObject(p.model) { layer = 30 }; o.transform.SetParent(root.transform, false); o.transform.localPosition = p.position; o.transform.localEulerAngles = p.euler; o.transform.localScale = Vector3.one * (p.scale <= 0 ? 1 : p.scale);
                        foreach (var m in ModelLibrary.Require(p.model, lod).chunks) o.AddComponent<MeshCollider>().sharedMesh = m;
                    }
                    Physics.SyncTransforms(); var r = new Unity.Mathematics.Random((uint)w.seed + 17);
                    foreach (var d in G.ships) for (int i = 0; i < 6; i++)
                    {
                        // Aim at something worth having, as a player would, and keep pushing and steering after the first contact.
                        Vector3 goal = w.items[i % w.items.Length].position, from = goal + (Vector3)r.NextFloat3Direction() * (w.radius + 60); var hull = new GameObject(d.id); hull.transform.SetPositionAndRotation(from, Quaternion.LookRotation(goal - from)); hull.transform.position = from; var boxes = new List<BoxCollider>(); foreach (var b in d.collision) { var c = hull.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size; boxes.Add(c); }
                        hull.layer = 8; var solid = new HullCollision(hull.transform, boxes); var s = new FlightState { rotation = hull.transform.rotation }; const float dt = 1 / 30f; bool hit = false;
                        void Fly(FlightInput f) { FlightModel.Step(ref s, f, d.flight.values, FlightPerformance.Nominal, dt); hull.transform.SetPositionAndRotation(hull.transform.position + (Vector3)s.velocity * dt, s.rotation); solid.Touch(ref s, Mask, out var n); if (n != Vector3.zero) hit = true; if (solid.Held) held++; }
                        for (int k = 0; k < 600; k++) Fly(new FlightInput { throttle = 0.3f, pitch = hit ? r.NextFloat(-1, 1) : 0, yaw = hit ? r.NextFloat(-1, 1) : 0, strafeY = hit ? 1 : 0 });
                        if (hit) touched++; Vector3 at = hull.transform.position; float t = 0; var ways = new[] { new Vector3(0, 0, -1), Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward }; while ((hull.transform.position - at).magnitude < 60 && t < 60) { var way = ways[(int)(t / 5) % ways.Length]; Fly(new FlightInput { throttle = way.z, strafeX = way.x, strafeY = way.y }); t += dt; }
                        runs++; if (t >= 60) { turned++; for (t = 0; (hull.transform.position - at).magnitude < 60 && t < 60; t += dt) { var way = ways[(int)(t / 5) % ways.Length]; Fly(new FlightInput { throttle = way.z, strafeX = way.x, strafeY = way.y, yaw = Mathf.Sin(t * 0.9f), pitch = Mathf.Cos(t * 0.53f) }); } } /* pushing straight was not enough: turn as well, as a pilot would */ worst = Mathf.Max(worst, t); if (t >= 60) stuck.Add($"{d.id} at {w.id} run {i}, {at}"); Object.DestroyImmediate(hull);
                    }
                }
                finally { Object.DestroyImmediate(root); }
            }
            Debug.Log($"[HS] Collision: {runs} approaches, {touched} with contact, {held} steps taken back, slowest way out {worst:0.0} s, {turned} had to turn"); Assert.LessOrEqual(turned, runs / 40, "pushing away is nearly always enough"); Assert.Greater(touched, runs / 3, "the approaches must reach the wrecks"); Assert.IsEmpty(stuck, string.Join("\n", stuck));
        }

        [Test] public void AHullBetweenTwoWallsStopsAndCanLeaveTheWayItCame()
        {
            var made = new List<GameObject>(); GameObject Wall(Vector3 at, Vector3 size, float yaw) { var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.layer = 30; o.transform.position = at; o.transform.localScale = size; o.transform.rotation = Quaternion.Euler(0, yaw, 0); made.Add(o); return o; }
            try
            {
                Wall(new Vector3(8, 0, 0), new Vector3(2, 40, 60), -12); Wall(new Vector3(-8, 0, 0), new Vector3(2, 40, 60), 12); var hull = new GameObject("hull") { layer = 8 }; made.Add(hull); hull.transform.position = new Vector3(0, 0, -60); var box = hull.AddComponent<BoxCollider>(); box.size = new Vector3(9, 4, 14); Physics.SyncTransforms();
                var solid = new HullCollision(hull.transform, new List<BoxCollider> { box }); var s = new FlightState { rotation = quaternion.identity }; var v = FlightValues.Default; void Fly(float throttle, int steps) { for (int i = 0; i < steps; i++) { FlightModel.Step(ref s, new FlightInput { throttle = throttle }, v, FlightPerformance.Nominal, 0.02f); hull.transform.SetPositionAndRotation(hull.transform.position + (Vector3)s.velocity * 0.02f, s.rotation); solid.Touch(ref s, Mask, out _); } }
                Fly(0.4f, 500); Assert.Less(hull.transform.position.z, 30, "it does not pass through"); Assert.Less(math.length(s.velocity), 5); float z = hull.transform.position.z; Fly(-1, 250); Assert.Less(hull.transform.position.z, z - 30, "backing out works");
            }
            finally { foreach (var o in made) Object.DestroyImmediate(o); }
        }
    }
}
