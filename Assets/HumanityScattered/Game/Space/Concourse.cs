using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Models;
using HumanityScattered.UI;
using HumanityScattered.Voxels;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.Space
{
    /// <summary>
    /// The walkable inside of a settlement: hall model, sliding door, signs and staff. Local space is that of
    /// <see cref="ConcourseKit"/>: the docking tunnel enters at the origin, the aisle runs along +Z.
    /// </summary>
    public sealed class Concourse : MonoBehaviour, Player.IDeck
    {
        public sealed class Desk { public BayDefinition bay; public Vector3 front, person; public Clerk clerk; }

        /// <summary>One person behind a counter: breathes, looks around, looks at visitors and types now and then.</summary>
        public sealed class Clerk
        {
            public Transform body, head, armR, armL; public Quaternion facing; public Vector3 headAt; public float phase, look, nod, typing; Vector3 bodyAt, rAt, lAt; float glance, glanceUntil;

            public void Remember() { bodyAt = body.localPosition; headAt = head.localPosition; rAt = armR.localPosition; lAt = armL.localPosition; }
            public void Tick(float dt, Vector3? visitor)
            {
                float t = Time.time + phase, breath = Mathf.Sin(t * 1.5f), wantYaw, wantNod;
                if (visitor.HasValue)
                {
                    Vector3 d = Quaternion.Inverse(facing) * (visitor.Value - headAt); wantYaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -62, 62); wantNod = Mathf.Clamp(-Mathf.Atan2(d.y - 0.15f, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -20, 22); typing = Mathf.MoveTowards(typing, 0, dt * 2);
                }
                else
                {
                    if (t > glanceUntil) { glanceUntil = t + UnityEngine.Random.Range(2.5f, 7f); glance = UnityEngine.Random.value < 0.55f ? 28 : UnityEngine.Random.Range(-35f, 20f); }
                    bool screen = glance == 28; wantYaw = screen ? 24 : glance; wantNod = screen ? 14 : 3; typing = Mathf.MoveTowards(typing, screen ? 1 : 0, dt * 1.5f);
                }
                look = Mathf.Lerp(look, wantYaw, 1 - Mathf.Exp(-4 * dt)); nod = Mathf.Lerp(nod, wantNod, 1 - Mathf.Exp(-4 * dt));
                float sway = Mathf.Sin(t * 0.43f) * 0.006f; Vector3 move = facing * new Vector3(sway, breath * 0.0035f, 0);
                body.localPosition = bodyAt + facing * new Vector3(sway * 0.5f, 0, 0); body.localScale = new Vector3(1 + breath * 0.004f, 1 + breath * 0.0025f, 1 + breath * 0.012f); head.localPosition = headAt + move; head.localRotation = facing * Quaternion.Euler(nod, look + Mathf.Sin(t * 0.7f) * 1.5f, Mathf.Sin(t * 0.31f) * 1.5f);
                armR.localPosition = rAt + move; armL.localPosition = lAt + move; armR.localRotation = facing * Quaternion.Euler(typing * Mathf.Sin(t * 11) * 2.2f - breath * 0.6f, typing * Mathf.Sin(t * 5.3f) * 3, 0); armL.localRotation = facing * Quaternion.Euler(typing * Mathf.Sin(t * 9.4f + 1) * 2.2f - breath * 0.6f, typing * Mathf.Sin(t * 4.1f) * 3, 0);
            }
        }

        public Station station; public VoxelModel model; public readonly List<Desk> desks = new List<Desk>(); public float doorOpen; public float Length { get; private set; }
        LitProps props; Transform left, right, detail; Text board; float nextBoard; bool wasOpen; VoxelGrid grid;

        // ---- places. A docked ship is turned half round to the station, so all boxes stay axis-aligned. ----
        public static Vector3 FromShip(Vector3 p, ShipDefinition d) => new Vector3(p.z - d.hatchPosition.z, p.y + d.landedHeight - StationModels.HallOffset.y, -p.x - StationModels.HallOffset.x);
        public static Vector3 ToShip(Vector3 h, ShipDefinition d) => new Vector3(-h.z - StationModels.HallOffset.x, h.y - d.landedHeight + StationModels.HallOffset.y, h.x + d.hatchPosition.z);
        /// <summary>Heading in the ship to heading in the hall.</summary>
        public const float YawFromShip = 90;

        public void Build(Station st, GameAssets assets)
        {
            station = st; var s = st.site; string id = ConcourseKit.ModelId(s.id); model = ModelLibrary.Model(id); grid = model.grid; Length = ConcourseKit.HallEnd(ConcourseKit.Bays(s));
            var hall = ModelLibrary.Spawn(id, transform); hall.name = "Hall"; foreach (var m in ModelLibrary.Model(id, ModelLibrary.CollisionLod(id)).chunks) hall.AddComponent<MeshCollider>().sharedMesh = m;
            props = new LitProps(id); detail = new GameObject("Details").transform; detail.SetParent(transform, false);
            left = props.Spawn("door_leaf", new Vector3(0, 0, ConcourseKit.DoorZ), Quaternion.Euler(0, 180, 0), 1, detail).transform; right = props.Spawn("door_leaf", new Vector3(0, 0, ConcourseKit.DoorZ), Quaternion.identity, 1, detail).transform;
            for (int side = 0; side < 2; side++) { var list = side == 0 ? s.left : s.right; for (int i = 0; i < list.Length; i++) if (list[i].kind == BayKind.Counter) AddDesk(list[i], side == 0 ? -1 : 1, i); }
            Sign("Name over the airlock", new Vector3(0, 2.62f, -0.03f), 0, new Vector2(2.3f, 0.24f), s.shortName, null, Tone.Text);
            board = Sign("Local information", new Vector3(0, 2.92f, ConcourseKit.HallStart + 0.02f), 180, new Vector2(3.0f, 0.5f), s.shortName, "", Tone.Accent);
            Tick(0, null, false, false, 0);
        }

        void AddDesk(BayDefinition b, int side, int i)
        {
            float z = ConcourseKit.HallStart + i * ConcourseKit.BayLength; var facing = Quaternion.Euler(0, -90 * side, 0); Vector3 at = new Vector3(3.66f * side, 0, z + 1.9f); float low = b.seated ? 0.28f : 0;
            var c = new Clerk { facing = facing, phase = i * 3.7f + side }; Transform Part(string m, float3 joint) => props.Spawn($"npc_{m}_{b.look}", at + facing * new Vector3(joint.x, joint.y - (m == "body" || m == "seated" ? 0 : low), joint.z), facing, 1, detail).transform;
            var sh = PeopleModels.Shoulder; c.body = Part(b.seated ? "seated" : "body", 0); c.head = Part("head", PeopleModels.Neck); c.armR = Part("armr", sh); c.armL = Part("arml", new float3(-sh.x, sh.y, sh.z)); c.Remember();
            desks.Add(new Desk { bay = b, front = new Vector3(2.75f * side, 1.25f, z + 1.95f), person = at + Vector3.up * (1.6f - low), clerk = c });
            if (b.service == ServiceKind.ShipBroker) Sign("Offer", new Vector3((ConcourseKit.Back - 0.14f) * side, 1.9f, z + (side > 0 ? 2.85f : 1.0f)), 90 * side, new Vector2(1.15f, 0.42f), "SHIPS FOR SALE", "HAULERS  /  MINING VESSELS", Tone.Accent);
            Sign("Sign " + b.service, new Vector3((ConcourseKit.Aisle - 0.075f) * side, 2.725f, z + 2), 90 * side, new Vector2(3.0f, 0.42f), Title(b.service), b.clerk.ToUpperInvariant() + (Works(b.service) ? "" : "   /   NOT TAKING ORDERS"), Works(b.service) ? Tone.Accent : Tone.Dim);
        }

        public static string Title(ServiceKind k) => k switch { ServiceKind.ShipBroker => "SHIP BROKER", ServiceKind.Commodities => "COMMODITIES", ServiceKind.Mercenary => "MERCENARY OFFICE", ServiceKind.Mining => "MINING OFFICE", ServiceKind.Engineer => "SHIP ENGINEER", ServiceKind.Freight => "FREIGHT OFFICE", ServiceKind.Administration => "ADMINISTRATION", _ => "" };
        /// <summary>Services that do something in this version. The others are staffed and say so.</summary>
        public static bool Works(ServiceKind k) => k != ServiceKind.None && k != ServiceKind.Mercenary;

        Text Sign(string n, Vector3 pos, float yaw, Vector2 size, string title, string sub, Color color)
        {
            const float ppm = 400; var c = Ui.World(n, detail, pos, Quaternion.Euler(0, yaw, 0), size, ppm); Ui.Fill(Ui.Box(c.transform, new Color(0.012f, 0.02f, 0.024f, 1))); Ui.Place(Ui.Box(c.transform, color), new Vector2(0, .5f), new Vector2(10, 0), new Vector2(8, size.y * ppm - 26));
            bool two = sub != null; Ui.Place(Ui.Label(c.transform, title, two ? 84 : 74, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, .5f), new Vector2(40, two ? 24 : 0), new Vector2(size.x * ppm - 60, 90)); if (!two) return null;
            return Ui.Place(Ui.Label(c.transform, sub, 36, color, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, .5f), new Vector2(42, -46), new Vector2(size.x * ppm - 60, 40));
        }

        // ---- walking ----
        public Vector3 From(Vector3 p, ShipDefinition d) => FromShip(p, d); public float EntryZ => ConcourseKit.DoorZ; public float EntryOpen => doorOpen; public Mat MatAt(float3 p) => grid.MatAt(p);
        public bool Blocked(float3 lo, float3 hi) => hi.z > ConcourseKit.DoorZ - 0.07f && lo.z < ConcourseKit.DoorZ + 0.07f && doorOpen < 0.6f || grid.Overlaps(lo, hi);
        public Desk Nearest(Vector3 p, float reach) { Desk best = null; float d = reach; foreach (var k in desks) { float q = Vector3.Distance(k.front, p); if (q < d) { d = q; best = k; } } return best; }

        /// <summary>visitor: the player's eyes in hall space, or null when they are elsewhere.</summary>
        public void Tick(float dt, Vector3? visitor, bool sealedShut, bool close, double clock, System.Action<bool> door = null)
        {
            if (detail.gameObject.activeSelf != close) detail.gameObject.SetActive(close); if (!close) return;
            bool want = visitor.HasValue && !sealedShut && Mathf.Abs(visitor.Value.z - ConcourseKit.DoorZ) < 1.7f && Mathf.Abs(visitor.Value.x) < 2; if (want != wasOpen) { wasOpen = want; door?.Invoke(want); }
            doorOpen = Mathf.MoveTowards(doorOpen, want ? 1 : 0, dt * 2.6f); float x = Mathf.SmoothStep(0, 0.455f, doorOpen); right.localPosition = new Vector3(x, 0, ConcourseKit.DoorZ); left.localPosition = new Vector3(-x, 0, ConcourseKit.DoorZ);
            foreach (var d in desks) d.clerk.Tick(dt, visitor.HasValue && Vector3.Distance(visitor.Value, d.person) < 3.6f ? visitor : null);
            if (Time.time < nextBoard) return; nextBoard = Time.time + 0.5f; board.text = $"{Clock(clock)}   {Light}";
        }

        /// <summary>One line about the light outside, from the same state that lights the scene.</summary>
        public string Light { get; set; } = "";
        public static string Clock(double hours) => $"DAY {(int)(hours / 24) + 1}   {(int)(hours % 24):00}:{(int)(hours * 60 % 60):00}";

        void OnDestroy() => props?.Dispose();
    }
}
