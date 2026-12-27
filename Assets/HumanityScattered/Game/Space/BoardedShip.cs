using System.Collections.Generic;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Fx;
using HumanityScattered.Models;
using HumanityScattered.Player;
using HumanityScattered.Voxels;
using Unity.Mathematics;
using UnityEngine;

using Security = HumanityScattered.Combat.Security;

namespace HumanityScattered.Space
{
    /// <summary>
    /// The inside of a boarded ship, as seen and walked in: rooms, doors, cameras and drones of an <see cref="Infiltration"/>.
    /// Hangs on the player's ship, so the deck stays still whatever both ships do.
    /// </summary>
    public sealed class BoardedShip : MonoBehaviour, IDeck
    {
        public Infiltration rules; public InteriorLayout layout => rules.layout; VoxelModel model; LitProps props; Transform detail; readonly List<(Transform left, Transform right, bool open)> leaves = new List<(Transform, Transform, bool)>(); readonly List<Transform> heads = new List<Transform>(), guards = new List<Transform>(); readonly List<Sight> sights = new List<Sight>(); int turn;
        sealed class Sight { public Mesh mesh; public Material mat; public Transform t, eye; public Material eyeMat; public bool camera; public int index; }
        public Transform prize { get; private set; } Vector3 prizeHome; public System.Action<Infiltration.Door, bool> DoorMoved;
        /// <summary>Metres from the middle of the player's ship to the outer end of a boarding port.</summary>
        public const float Gap = 8.2f;

        // ---- places. The player's hatch side faces the other hull; x runs along the player's ship. ----
        public static Vector3 FromShip(Vector3 p, ShipDefinition d) => new Vector3(p.z - d.hatchPosition.z, p.y - d.hatchPosition.y, -p.x - Gap);
        public static Vector3 ToShip(Vector3 h, ShipDefinition d) => new Vector3(-h.z - Gap, h.y + d.hatchPosition.y, h.x + d.hatchPosition.z);
        public Vector3 From(Vector3 p, ShipDefinition d) => FromShip(p, d); public float EntryZ => InteriorKit.PortDoorZ; public float EntryOpen => rules.doors[0].open; public Mat MatAt(float3 p) => model.grid.MatAt(p);
        public bool Blocked(float3 lo, float3 hi) { foreach (var d in rules.doors) if (d.Shut && In(d.plan, lo, hi)) return true; return model.grid.Overlaps(lo, hi); }
        static bool In(in DoorPlan d, float3 lo, float3 hi) => d.across ? lo.x < d.x + 0.07f && hi.x > d.x - 0.07f && lo.z < d.z + 0.6f && hi.z > d.z - 0.6f : lo.z < d.z + 0.07f && hi.z > d.z - 0.07f && lo.x < d.x + 0.6f && hi.x > d.x - 0.6f;

        public void Build(InteriorLayout l, GameAssets assets, ModuleDefinition item, bool crew)
        {
            model = ModelLibrary.Model(l.Model); rules = new Infiltration(l, (a, b) => model.grid.Overlaps(a, b), crew); ModelLibrary.Spawn(l.Model, transform); props = new LitProps(l.Model); detail = new GameObject("Details").transform; detail.SetParent(transform, false);
            foreach (var d in rules.doors) { var r = Quaternion.Euler(0, d.plan.across ? 90 : 0, 0); leaves.Add((props.Spawn("door_leaf", d.plan.At, r * Quaternion.Euler(0, 180, 0), 1, detail).transform, props.Spawn("door_leaf", d.plan.At, r, 1, detail).transform, false)); }
            for (int i = 0; i < rules.cameras.Count; i++) { var t = props.Spawn("board_camera", rules.cameras[i].plan.at, Quaternion.Euler(Infiltration.Pitch, rules.cameras[i].yaw, 0), 1, detail).transform; heads.Add(t); sights.Add(See(assets, t, new Vector3(0, -0.01f, 0.22f), true, i)); }
            for (int i = 0; i < rules.drones.Count; i++) { var t = props.Spawn("board_drone", rules.drones[i].at, Quaternion.Euler(0, rules.drones[i].yaw, 0), 1, detail).transform; guards.Add(t); sights.Add(See(assets, t, new Vector3(0, 0.02f, 0.34f), false, i)); }
            if (item) { prize = new GameObject("Prize").transform; prize.SetParent(transform, false); var body = new GameObject("Equipment").transform; body.SetParent(prize, false); Wreck.Show(item, body); Fit(body, 1.05f); prizeHome = l.cradle; Rest(); } Tick(0, null); foreach (var s in sights) Draw(s);
        }

        /// <summary>Makes any piece of equipment fit into the cradle and into two arms: it is shown in its transport frame.</summary>
        void Fit(Transform body, float size)
        {
            bool any = false; var b = new Bounds(); foreach (var f in body.GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh) continue; var m = transform.worldToLocalMatrix * f.transform.localToWorldMatrix; var q = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { Vector3 p = m.MultiplyPoint3x4(q.center + Vector3.Scale(q.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); } }
            if (!any) return; float k = Mathf.Min(size / Mathf.Max(b.size.x, b.size.y, b.size.z), 1); body.localScale = Vector3.one * k; body.localPosition = -b.center * k; Low = b.extents.y * k;
        }
        public Transform Guard(int i) => guards[i];
        /// <summary>Half the height of the equipment as shown.</summary>
        public float Low { get; private set; }

        Sight See(GameAssets a, Transform on, Vector3 lens, bool camera, int index)
        {
            var mesh = new Mesh { name = "Sight" }; mesh.MarkDynamic(); var mat = new Material(a.fx); var t = ShipEffects.Render("Sight", transform, mesh, mat); var e = new Material(a.fx); e.SetTexture("_Tex", a.glow); var eye = ShipEffects.Render("Eye", on, SolarSystemView.QuadMesh(), e); eye.localPosition = lens; return new Sight { mesh = mesh, mat = mat, t = t, eye = eye, eyeMat = e, camera = camera, index = index };
        }

        /// <summary>carried: where the equipment is held, in the space of the rooms, or null when it lies in its cradle.</summary>
        public void Tick(float dt, Pose? carried)
        {
            for (int i = 0; i < leaves.Count; i++) { var d = rules.doors[i]; var (l, r, was) = leaves[i]; if (was != d.wanted) { leaves[i] = (l, r, d.wanted); DoorMoved?.Invoke(d, d.wanted); } Vector3 side = Quaternion.Euler(0, d.plan.across ? 90 : 0, 0) * new Vector3(Mathf.SmoothStep(0, 0.455f, d.open), 0, 0); r.localPosition = d.plan.At + side; l.localPosition = d.plan.At - side; }
            for (int i = 0; i < heads.Count; i++) heads[i].localRotation = Quaternion.Euler(rules.cameras[i].covered ? 55 : Infiltration.Pitch, rules.cameras[i].yaw, 0);
            for (int i = 0; i < guards.Count; i++) { var d = rules.drones[i]; Vector3 at = d.at; at.y = d.On ? d.at.y + Mathf.Sin(Time.time * 2.1f + i) * 0.03f : Mathf.MoveTowards(guards[i].localPosition.y, 0.24f, dt * 1.4f); guards[i].localPosition = at; guards[i].localRotation = Quaternion.Euler(d.On ? 0 : 14, d.yaw, 0); }
            if (prize) { if (carried is Pose p) { prize.localPosition = p.position; prize.localRotation = p.rotation; } }
            // One view is measured per frame: they turn slowly, and every point of the edge is a look through the real walls.
            if (sights.Count > 0 && dt > 0) Draw(sights[turn = (turn + 1) % sights.Count]); foreach (var s in sights) { bool on = Watching(s), sees = s.camera ? rules.cameras[s.index].sees : rules.drones[s.index].sees; Color c = sees ? new Color(1.5f, 0.12f, 0.05f) : rules.state == Security.Alarm ? new Color(1.1f, 0.2f, 0.08f) : rules.state >= Security.Curious ? new Color(1.1f, 0.6f, 0.1f) : new Color(0.25f, 0.75f, 0.9f); c.a = sees ? 0.34f : 0.2f; s.mat.SetColor("_Color", c); c.a = 1; s.t.gameObject.SetActive(on); s.eyeMat.SetColor("_Color", on ? new Color(c.r * 1.6f, c.g * 1.6f, c.b * 1.6f, 1) : new Color(0.05f, 0.3f, 0.06f)); s.eye.localScale = Vector3.one * (sees ? 0.5f : 0.3f); }
        }
        bool Watching(Sight s) => s.camera ? !rules.cameras[s.index].covered && rules.camerasOff <= 0 : rules.drones[s.index].On;
        public void Look(UnityEngine.Camera cam) { foreach (var s in sights) ShipEffects.Face(s.eye, cam); }
        /// <summary>Puts the equipment back into its cradle, or down where somebody stands.</summary>
        public void Rest(Vector3? at = null) { if (!prize) return; prize.localPosition = at.HasValue ? new Vector3(at.Value.x, Low + 0.02f, at.Value.z) : prizeHome + Vector3.up * (Low - 0.28f); prize.localRotation = Quaternion.identity; }

        const int Rays = 22; const float FloorY = 0.035f; readonly Vector3[] edge = new Vector3[(Rays + 1) * 2]; static int[] strip;
        /// <summary>The floor under everything one eye can see, measured with the same rules that decide whether it sees.</summary>
        void Draw(Sight s)
        {
            if (!Watching(s)) return; Vector3 eye = s.camera ? rules.cameras[s.index].plan.at : rules.drones[s.index].at; float yaw = s.camera ? rules.cameras[s.index].yaw : rules.drones[s.index].yaw, half = (s.camera ? Infiltration.CameraHalf : Infiltration.DroneHalf) + (s.camera ? 6 : 0), range = s.camera ? Infiltration.CameraRange : Infiltration.DroneRange;
            for (int i = 0; i <= Rays; i++)
            {
                Vector3 dir = Quaternion.Euler(0, yaw - half + 2 * half * i / Rays, 0) * Vector3.forward; float near = -1, far = 0; for (float r = 0.1f; r <= range; r += 0.16f) { Vector3 feet = new Vector3(eye.x, 0, eye.z) + dir * r; bool seen = s.camera ? rules.CameraSees(rules.cameras[s.index], feet) : rules.DroneSees(rules.drones[s.index], feet); if (seen) { if (near < 0) near = r; far = r; } else if (near >= 0) break; }
                if (near < 0) near = far = 0; Vector3 b = new Vector3(eye.x, FloorY, eye.z); edge[i * 2] = b + dir * near; edge[i * 2 + 1] = b + dir * far;
            }
            if (strip == null) { strip = new int[Rays * 6]; for (int i = 0; i < Rays; i++) { int k = i * 6, v = i * 2; strip[k] = v; strip[k + 1] = v + 1; strip[k + 2] = v + 2; strip[k + 3] = v + 2; strip[k + 4] = v + 1; strip[k + 5] = v + 3; } } s.mesh.Clear(); s.mesh.vertices = edge; s.mesh.triangles = strip; s.mesh.RecalculateBounds();
        }

        void OnDestroy() { props?.Dispose(); foreach (var s in sights) { Destroy(s.mesh); Destroy(s.mat); Destroy(s.eyeMat); } }
    }
}
