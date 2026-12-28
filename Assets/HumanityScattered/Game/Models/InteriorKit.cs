using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Voxels;
using Unity.Mathematics;
using UnityEngine;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    public enum RoomKind { Airlock, Corridor, Checkpoint, Cargo, Engineering, Chamber, Service }
    /// <summary>Open: opens for anybody. Locked: has to be bypassed. Secure: takes longer, or the security terminal.</summary>
    public enum DoorLock { Open, Locked, Secure }

    public struct RoomPlan { public RoomKind kind; public string name; public float x0, x1, z0, z1, height; public Vector3 Centre => new Vector3((x0 + x1) / 2, 0, (z0 + z1) / 2); public bool Contains(Vector3 p, float edge = 0) => p.x > x0 - edge && p.x < x1 + edge && p.z > z0 - edge && p.z < z1 + edge; }
    /// <summary>across: the wall runs along Z and the door is passed in X.</summary>
    public struct DoorPlan { public string id; public float x, z; public bool across; public DoorLock lockKind; public Vector3 At => new Vector3(x, 0, z); }
    /// <summary>A camera under the ceiling: heading of the middle of its sweep and how far it turns to each side.</summary>
    public struct CameraPlan { public Vector3 at; public float yaw, sweep, seconds; }
    /// <summary>A floating guard. One point: stands there and looks to both sides of its heading. Several: goes round them.</summary>
    public struct DronePlan { public Vector3[] path; public float yaw; }

    /// <summary>
    /// The rooms behind a boarding port. x runs along the hull, z leads inside from the outer end of the port, the deck is y 0.
    /// Everything the game needs to know about a place is here, so the voxels, the rules and the tests share one source.
    /// </summary>
    public sealed class InteriorLayout
    {
        public string id, title; public RoomPlan[] rooms; public DoorPlan[] doors; public CameraPlan[] cameras; public DronePlan[] drones; public bool dead; /* emergency light only */
        /// <summary>Where things are done: the security terminal, the ship's records, the power couplings, and the cradle with the equipment.</summary>
        public Vector3 terminal, records, cradle; public Vector3[] couplings;
        public string Model => "hall_board_" + id; public RoomPlan? RoomAt(Vector3 p) { foreach (var r in rooms) if (r.Contains(p, 0.25f)) return r; return null; }
    }

    /// <summary>
    /// Modular ship interiors: a layout is a list of rooms and doors, and every kind of room brings its own fittings. New
    /// ships need a new layout, not new models.
    /// </summary>
    public static class InteriorKit
    {
        public const float Wall = 0.35f, DoorHalf = 0.48f, DoorHeight = 2.0f, PortDoorZ = 1.4f;
        static RoomPlan R(RoomKind k, string n, float x0, float x1, float z0, float z1, float h) => new RoomPlan { kind = k, name = n, x0 = x0, x1 = x1, z0 = z0, z1 = z1, height = h };
        static DoorPlan D(string id, float x, float z, DoorLock l = DoorLock.Open, bool across = false) => new DoorPlan { id = id, x = x, z = z, lockKind = l, across = across };
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Frigates: one corridor, a checkpoint on the way to the hold, and a locked service passage straight to the chamber.</summary>
        static InteriorLayout Frigate() => new InteriorLayout
        {
            id = "frigate", title = "RAIDER FRIGATE, DECK TWO",
            rooms = new[] { R(RoomKind.Airlock, "Airlock", -0.85f, 0.85f, 0, 4.4f, 2.35f), R(RoomKind.Corridor, "Main corridor", -10, 10, 4.9f, 7.1f, 2.5f), R(RoomKind.Checkpoint, "Security checkpoint", -10, -2.7f, 7.6f, 12.2f, 2.65f), R(RoomKind.Cargo, "Hold", -10, -2.7f, 12.7f, 18.6f, 3.2f), R(RoomKind.Engineering, "Engineering", 2.7f, 10, 7.6f, 18.6f, 3.2f), R(RoomKind.Service, "Service passage", -1.1f, 1.1f, 7.6f, 12.2f, 2.3f), R(RoomKind.Chamber, "Equipment chamber", -2.2f, 2.2f, 12.7f, 18.6f, 2.8f) },
            doors = new[] { D("port", 0, PortDoorZ), D("lock", 0, 4.65f), D("checkpoint", -6.3f, 7.35f), D("hold", -8.4f, 12.45f), D("engineering", 6.3f, 7.35f, DoorLock.Locked), D("service", 0, 7.35f, DoorLock.Locked), D("service_in", 0, 12.45f, DoorLock.Secure), D("chamber", -2.45f, 15.4f, DoorLock.Locked, true), D("chamber_2", 2.45f, 15.4f, DoorLock.Locked, true) },
            cameras = new[] { new CameraPlan { at = V(-9.8f, 2.3f, 5.1f), yaw = 78, sweep = 42, seconds = 10 }, new CameraPlan { at = V(-2.9f, 2.95f, 18.4f), yaw = 225, sweep = 38, seconds = 11 }, new CameraPlan { at = V(2.0f, 2.55f, 18.4f), yaw = 214, sweep = 54, seconds = 14 } /* looks away long enough to get below it */ },
            drones = new[] { new DronePlan { path = new[] { V(-3.4f, 1.35f, 8.5f) }, yaw = 290 }, new DronePlan { path = new[] { V(3.6f, 1.35f, 8.9f), V(3.6f, 1.35f, 17.4f), V(8.6f, 1.35f, 17.4f), V(8.6f, 1.35f, 8.9f) } } },
            terminal = V(-9.6f, 1.2f, 9.7f), records = V(-6.4f, 1.2f, 11.85f), cradle = V(0, 0.95f, 16.9f), couplings = new[] { V(9.65f, 1.2f, 10.6f), V(9.65f, 1.2f, 15.4f) }
        };

        /// <summary>Monitors: the same trade the other way round, no service passage, more eyes and a guard in the corridor.</summary>
        static InteriorLayout Monitor()
        {
            var l = Mirror(Frigate()); l.id = "monitor"; l.title = "SIEGE MONITOR, GUN DECK"; l.rooms = l.rooms.Where(r => r.kind != RoomKind.Service).ToArray(); l.doors = l.doors.Where(d => !d.id.StartsWith("service")).Select(d => { if (d.id.StartsWith("chamber")) d.lockKind = DoorLock.Secure; return d; }).ToArray();
            l.cameras = l.cameras.Concat(new[] { new CameraPlan { at = V(-9.8f, 2.95f, 7.8f), yaw = 45, sweep = 40, seconds = 12 } }).ToArray(); l.drones = l.drones.Concat(new[] { new DronePlan { path = new[] { V(9.0f, 1.35f, 6.0f), V(-9.0f, 1.35f, 6.0f) } } }).ToArray(); return l;
        }

        /// <summary>An abandoned freighter: dark, cramped, and somebody left the guard switched on.</summary>
        static InteriorLayout Derelict() => new InteriorLayout
        {
            id = "derelict", title = "LANE FREIGHTER, ABANDONED", dead = true,
            rooms = new[] { R(RoomKind.Airlock, "Airlock", -0.85f, 0.85f, 0, 3.2f, 2.35f), R(RoomKind.Corridor, "Spine corridor", -8, 8, 3.7f, 5.7f, 2.35f), R(RoomKind.Cargo, "Hold", -8, -1.8f, 6.2f, 11.4f, 2.7f), R(RoomKind.Chamber, "Strongroom", -1.3f, 2.8f, 6.2f, 11.4f, 2.6f), R(RoomKind.Engineering, "Engineering", 3.3f, 8, 6.2f, 11.4f, 2.7f) },
            doors = new[] { D("port", 0, PortDoorZ), D("lock", 0, 3.45f), D("hold", -6.4f, 5.95f), D("engineering", 5.6f, 5.95f, DoorLock.Locked), D("chamber", -1.55f, 8.2f, DoorLock.Locked, true), D("chamber_2", 1.0f, 5.95f, DoorLock.Secure) },
            cameras = new[] { new CameraPlan { at = V(7.8f, 2.15f, 3.9f), yaw = 285, sweep = 40, seconds = 12 } }, drones = new[] { new DronePlan { path = new[] { V(-7.2f, 1.35f, 7.0f), V(-2.6f, 1.35f, 7.0f), V(-2.6f, 1.35f, 10.2f) } } },
            terminal = V(-7.7f, 1.2f, 8.8f), records = V(5.6f, 1.2f, 11.05f), cradle = V(0.75f, 0.95f, 9.9f), couplings = new[] { V(7.65f, 1.2f, 8.0f) }
        };

        /// <summary>A research station that was switched off and left. The lights are on, the air is good, and nobody has been here for a long time.</summary>
        static InteriorLayout Facility() => new InteriorLayout
        {
            id = "facility", title = "NO NAME ON THE DOOR",
            rooms = new[] { R(RoomKind.Airlock, "Airlock", -0.85f, 0.85f, 0, 4.4f, 2.35f), R(RoomKind.Corridor, "Reception", -9, 9, 4.9f, 7.1f, 2.5f), R(RoomKind.Cargo, "Sleeping hall", -9, -3.1f, 7.6f, 13.4f, 3.0f), R(RoomKind.Engineering, "Machine hall", 3.1f, 9, 7.6f, 16.6f, 3.2f), R(RoomKind.Service, "Glass passage", -1.1f, 1.1f, 7.6f, 9.7f, 2.3f), R(RoomKind.Chamber, "Quiet room", -2.6f, 2.6f, 10.2f, 16.6f, 3.0f) },
            doors = new[] { D("port", 0, PortDoorZ), D("lock", 0, 4.65f), D("hold", -6.4f, 7.35f), D("engineering", 6.05f, 7.35f, DoorLock.Locked), D("service", 0, 7.35f, DoorLock.Locked), D("service_in", 0, 9.95f, DoorLock.Secure), D("chamber", 2.85f, 13.4f, DoorLock.Locked, true) },
            cameras = new[] { new CameraPlan { at = V(-8.8f, 2.3f, 5.1f), yaw = 78, sweep = 42, seconds = 10 }, new CameraPlan { at = V(-3.3f, 2.75f, 13.2f), yaw = 225, sweep = 38, seconds = 11 } },
            drones = new[] { new DronePlan { path = new[] { V(4.0f, 1.35f, 8.9f), V(4.0f, 1.35f, 15.6f), V(8.1f, 1.35f, 15.6f), V(8.1f, 1.35f, 8.9f) } } },
            terminal = V(-8.65f, 1.2f, 10.4f), records = V(6.05f, 1.2f, 16.25f), cradle = V(0, 0.95f, 14.6f), couplings = new[] { V(8.65f, 1.2f, 10.4f) }
        };

        static InteriorLayout Mirror(InteriorLayout l)
        {
            Vector3 M(Vector3 p) => new Vector3(-p.x, p.y, p.z); l.rooms = l.rooms.Select(r => { (r.x0, r.x1) = (-r.x1, -r.x0); return r; }).ToArray(); l.doors = l.doors.Select(d => { d.x = -d.x; return d; }).ToArray(); l.cameras = l.cameras.Select(c => { c.at = M(c.at); c.yaw = 360 - c.yaw; return c; }).ToArray(); l.drones = l.drones.Select(d => { d.path = d.path.Select(M).ToArray(); d.yaw = 360 - d.yaw; return d; }).ToArray(); l.terminal = M(l.terminal); l.records = M(l.records); l.cradle = M(l.cradle); l.couplings = l.couplings.Select(M).ToArray(); return l;
        }

        static readonly Dictionary<string, InteriorLayout> Layouts = new[] { Frigate(), Monitor(), Derelict(), Facility() }.ToDictionary(l => l.id);
        public static IEnumerable<string> Ids => Layouts.Keys; public static InteriorLayout Get(string id) => id != null && Layouts.TryGetValue(id, out var l) ? l : null;

        // ------------------------------------------------------------------ building
        public static VoxelRecipe Build(string id)
        {
            var l = Get(id); var r = new VoxelRecipe(l.Model); Mat wall = l.dead ? Mat.Rust : Mat.HullDark, trim = l.dead ? Mat.DarkMetal : Mat.StationDark; string lamp = l.dead ? "#FF6A3A" : "#FFD9B0";
            foreach (var q in l.rooms) { float t = q.kind == RoomKind.Airlock ? 0.4f : Wall; r.Box(wall, float3(q.x0 - t, -0.3f, q.z0 - (q.kind == RoomKind.Airlock ? 0 : t)), float3(q.x1 + t, q.height + 0.3f, q.z1 + t)); }
            foreach (var q in l.rooms) { r.Paint(Skin(q.kind, l.dead), float3(q.x0 - 0.1f, 0, q.z0 - 0.1f), float3(q.x1 + 0.1f, q.height + 0.1f, q.z1 + 0.1f)); r.Paint(trim, float3(q.x0 - 0.1f, 0, q.z0 - 0.1f), float3(q.x1 + 0.1f, 0.2f, q.z1 + 0.1f)); }
            foreach (var q in l.rooms) r.Cut(float3(q.x0, 0, q.z0 - (q.kind == RoomKind.Airlock ? 0.2f : 0)), float3(q.x1, q.height, q.z1));
            foreach (var q in l.rooms) Fit(r, l, q, lamp);
            r.Box(trim, float3(-1.25f, -0.3f, 0), float3(1.25f, 2.65f, 0.3f)); r.Cut(float3(-0.46f, 0, -0.1f), float3(0.46f, 2.06f, 0.4f)); // the collar the sleeve seals against
            foreach (var d in l.doors) Frame(r, d, trim);
            foreach (var q in l.rooms) r.Paint(Floor(q.kind), float3(q.x0 - 0.2f, -0.25f, q.z0 - 0.2f), float3(q.x1 + 0.2f, 0, q.z1 + 0.2f));
            Console(r, l.terminal, l, Mat.GlowAmber); Console(r, l.records, l, Mat.GlowCool); foreach (var c in l.couplings) Coupling(r, c, l); foreach (var c in l.cameras) Bracket(r, l, c); return r;
        }

        static Mat Skin(RoomKind k, bool dead) => dead ? Mat.Rust : k switch { RoomKind.Checkpoint => Mat.StationPaint, RoomKind.Engineering => Mat.StationDark, RoomKind.Cargo => Mat.HullDark, RoomKind.Chamber => Mat.Ceramic, RoomKind.Service => Mat.DarkMetal, _ => Mat.CabinTrim };
        static Mat Floor(RoomKind k) => k == RoomKind.Engineering || k == RoomKind.Service || k == RoomKind.Airlock ? Mat.Grating : Mat.CabinFloor;

        static void Frame(VoxelRecipe r, DoorPlan d, Mat trim)
        {
            Mat mark = d.lockKind == DoorLock.Open ? Mat.StationAccent : d.lockKind == DoorLock.Locked ? Mat.ClothRed : Mat.Hazard; float w = 0.95f, t = 0.3f; if (d.id == "port") { w = 1.05f; t = 0.2f; }
            void B(Mat m, float a0, float y0, float b0, float a1, float y1, float b1, OpMode o = OpMode.Add) { var p = d.across ? float3(d.x + b0, y0, d.z + a0) : float3(d.x + a0, y0, d.z + b0); var q = d.across ? float3(d.x + b1, y1, d.z + a1) : float3(d.x + a1, y1, d.z + b1); r.Box(m, p, q, 0, o); }
            B(trim, -w, 0, -t, w, 2.35f, t); B(Mat.Air, -DoorHalf, 0, -0.55f, DoorHalf, DoorHeight, 0.55f, OpMode.Cut); B(mark, -0.62f, 2.08f, -t - 0.05f, 0.62f, 2.2f, t + 0.05f); B(Mat.Air, -DoorHalf, 0, -0.55f, DoorHalf, DoorHeight, 0.55f, OpMode.Cut);
        }

        /// <summary>Which way a wall fitting looks: away from the nearest wall of its room.</summary>
        public static Vector3 Facing(InteriorLayout l, Vector3 p)
        {
            var q = l.RoomAt(p) ?? l.rooms[0]; float a = p.x - q.x0, b = q.x1 - p.x, c = p.z - q.z0, d = q.z1 - p.z, m = Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d)); return m == a ? Vector3.right : m == b ? Vector3.left : m == c ? Vector3.forward : Vector3.back;
        }
        /// <summary>Where somebody stands to use a fitting.</summary>
        public static Vector3 Front(InteriorLayout l, Vector3 p) { var f = Facing(l, p); return new Vector3(p.x, 0, p.z) + f * 0.75f; }

        static void Oriented(VoxelRecipe r, Vector3 at, Vector3 f, Mat m, float side0, float y0, float out0, float side1, float y1, float out1, float round = 0)
        {
            float3 s = new float3(f.z, 0, -f.x), o = new float3(f.x, 0, f.z), b = new float3(at.x, 0, at.z); float3 p = b + s * side0 + o * out0 + float3(0, y0, 0), q = b + s * side1 + o * out1 + float3(0, y1, 0); r.Box(m, min(p, q), max(p, q), round);
        }
        static void Console(VoxelRecipe r, Vector3 at, InteriorLayout l, Mat glow)
        {
            var f = Facing(l, at); Oriented(r, at, f, Mat.DarkMetal, -0.6f, 0, -0.45f, 0.6f, 0.85f, 0.12f, 0.02f); Oriented(r, at, f, Mat.CabinPanel, -0.65f, 0.85f, -0.45f, 0.65f, 0.92f, 0.18f); Oriented(r, at, f, Mat.DarkMetal, -0.6f, 0.92f, -0.45f, 0.6f, 1.6f, -0.14f, 0.02f); Oriented(r, at, f, Mat.ScreenGlass, -0.52f, 1.0f, -0.2f, 0.52f, 1.52f, -0.1f); Oriented(r, at, f, glow, -0.44f, 1.08f, -0.12f, 0.1f, 1.44f, -0.08f); for (int i = 0; i < 4; i++) Oriented(r, at, f, i == 2 ? Mat.GlowRed : glow, 0.2f, 1.1f + i * 0.09f, -0.12f, 0.44f, 1.14f + i * 0.09f, -0.08f);
            for (int i = 0; i < 9; i++) Oriented(r, at, f, i % 4 == 0 ? glow : Mat.BareMetal, -0.45f + i * 0.1f, 0.9f, 0.0f, -0.4f + i * 0.1f, 0.96f, 0.06f); var p = at + f * 0.35f; r.Light(float3(p.x, 1.35f, p.z), glow == Mat.GlowAmber ? "#FFA54A" : "#8FC8FF", 0.8f, 2.6f, 0.15f);
        }
        static void Coupling(VoxelRecipe r, Vector3 at, InteriorLayout l)
        {
            var f = Facing(l, at); Oriented(r, at, f, Mat.DarkMetal, -0.5f, 0, -0.4f, 0.5f, 1.9f, 0.0f, 0.04f); Oriented(r, at, f, Mat.Hazard, -0.52f, 0.62f, -0.4f, 0.52f, 0.72f, 0.03f); Oriented(r, at, f, Mat.Copper, -0.3f, 0.85f, -0.05f, -0.12f, 1.6f, 0.08f); Oriented(r, at, f, Mat.Copper, 0.12f, 0.85f, -0.05f, 0.3f, 1.6f, 0.08f); Oriented(r, at, f, Mat.GlowEngine, -0.08f, 0.9f, -0.04f, 0.08f, 1.55f, 0.03f); var p = at + f * 0.4f; r.Light(float3(p.x, 1.3f, p.z), "#7FC4FF", 0.8f, 2.4f, 0.12f);
        }
        static void Bracket(VoxelRecipe r, InteriorLayout l, CameraPlan c) { float top = l.RoomAt(c.at)?.height ?? 2.5f; r.Box(Mat.DarkMetal, float3(c.at.x - 0.07f, c.at.y + 0.08f, c.at.z - 0.07f), float3(c.at.x + 0.07f, top + 0.05f, c.at.z + 0.07f)); }

        static void Fit(VoxelRecipe r, InteriorLayout l, RoomPlan q, string lamp)
        {
            float w = q.x1 - q.x0, d = q.z1 - q.z0, h = q.height; bool dead = l.dead; float power = dead ? 0.55f : 1; Mat strip = dead ? Mat.GlowRed : Mat.GlowWindow;
            void Lamp(float x, float z, string hex, float p, float range) { r.Box(Mat.DarkMetal, float3(x - 0.5f, h - 0.1f, z - 0.14f), float3(x + 0.5f, h + 0.05f, z + 0.14f), 0.02f); r.Box(strip, float3(x - 0.42f, h - 0.13f, z - 0.07f), float3(x + 0.42f, h - 0.08f, z + 0.07f)); r.Light(float3(x, h - 0.3f, z), hex, p * power, range, 0.25f); }
            switch (q.kind)
            {
                case RoomKind.Airlock: r.Mirrored(() => { r.Box(Mat.GlowAmber, float3(q.x1 - 0.06f, 2.12f, 1.9f), float3(q.x1 + 0.02f, 2.2f, q.z1 - 0.4f)); r.Pipe(Mat.BareMetal, 0.03f, float3(q.x1 - 0.06f, 0.95f, 1.9f), float3(q.x1 - 0.06f, 0.95f, q.z1 - 0.4f)); }); r.Light(float3(0, 2.1f, (1.8f + q.z1) / 2), "#FFB060", 1.4f * power, 3.6f, 0.2f); r.Light(float3(0, 2.1f, 0.6f), "#CFE2FF", 0.6f, 2.6f, 0.2f); break;
                case RoomKind.Corridor:
                    for (float x = q.x0 + 0.1f; x < q.x1; x += 2.85f) if (l.doors.All(k => k.across || Mathf.Abs(k.x - x) > 1.1f)) { r.Box(Mat.DarkMetal, float3(x - 0.09f, 0, q.z0), float3(x + 0.09f, h, q.z0 + 0.12f), 0.02f); r.Box(Mat.DarkMetal, float3(x - 0.09f, 0, q.z1 - 0.12f), float3(x + 0.09f, h, q.z1), 0.02f); r.Box(Mat.DarkMetal, float3(x - 0.09f, h - 0.14f, q.z0), float3(x + 0.09f, h, q.z1)); }
                    r.Pipe(Mat.Copper, 0.05f, float3(q.x0, h - 0.12f, q.z0 + 0.3f), float3(q.x1, h - 0.12f, q.z0 + 0.3f)); r.Pipe(Mat.BareMetal, 0.07f, float3(q.x0, h - 0.13f, q.z1 - 0.3f), float3(q.x1, h - 0.13f, q.z1 - 0.3f)); for (float x = q.x0 + 1.9f; x < q.x1 - 1; x += 4) Lamp(x, (q.z0 + q.z1) / 2, lamp, 2.0f, 5.2f); r.Paint(Mat.ClothRed, float3(q.x0, 1.05f, q.z1 - 0.02f), float3(q.x1, 1.15f, q.z1 + 0.08f)); r.Paint(Mat.ClothRed, float3(q.x0, 1.05f, q.z0 - 0.08f), float3(q.x1, 1.15f, q.z0 + 0.02f)); break;
                case RoomKind.Checkpoint:
                    { var g = l.doors.First(k => k.id == "checkpoint"); foreach (int s in new[] { -1, 1 }) r.Box(Mat.Hazard, float3(g.x + s * 0.82f - 0.09f, 0, 8.4f), float3(g.x + s * 0.82f + 0.09f, 2.25f, 8.7f), 0.03f); r.Box(Mat.DarkMetal, float3(g.x - 0.91f, 2.12f, 8.4f), float3(g.x + 0.91f, 2.35f, 8.7f), 0.03f); r.Box(Mat.GlowRed, float3(g.x - 0.6f, 2.18f, 8.36f), float3(g.x + 0.6f, 2.26f, 8.42f)); float e = q.x0 < 0 ? q.x1 : q.x0, i = q.x0 < 0 ? -1 : 1; r.Box(Mat.DarkMetal, float3(min(e, e + i * 0.45f), 0, 10.2f), float3(max(e, e + i * 0.45f), 2.0f, 12.0f), 0.03f); for (int k = 0; k < 3; k++) r.Box(Mat.BareMetal, float3(min(e + i * 0.44f, e + i * 0.5f), 0.9f, 10.4f + k * 0.55f), float3(max(e + i * 0.44f, e + i * 0.5f), 1.1f, 10.45f + k * 0.55f)); Lamp(q.Centre.x - 1.8f, q.Centre.z, "#E8F0FF", 2.6f, 5.5f); Lamp(q.Centre.x + 1.8f, q.Centre.z, "#E8F0FF", 2.6f, 5.5f); break; }
                case RoomKind.Cargo:
                    { float s = q.x0 < 0 ? 1 : -1, near = q.x0 < 0 ? q.x0 : q.x1; void Crate(float a, float z, float size, float tall, Mat m) { float x = near + s * a; r.Box(m, float3(x - size / 2, 0, z - size / 2), float3(x + size / 2, tall, z + size / 2), 0.04f); r.Box(Mat.DarkMetal, float3(x - size / 2 - 0.02f, tall * 0.45f, z - size / 2 - 0.02f), float3(x + size / 2 + 0.02f, tall * 0.55f, z + size / 2 + 0.02f)); }
                      if (dead) { Crate(0.8f, q.z1 - 0.8f, 1.2f, 1.2f, Mat.PaintBlue); Crate(3.2f, q.z0 + 2.4f, 1.1f, 1.8f, Mat.StationAccent); Crate(2.6f, q.z1 - 0.75f, 1.2f, 1.0f, Mat.Rust); }
                      else { Crate(0.85f, q.z1 - 0.9f, 1.4f, 1.9f, Mat.StationAccent); Crate(2.5f, q.z1 - 0.8f, 1.3f, 1.1f, Mat.PaintGreen); Crate(3.9f, q.z0 + 2.4f, 1.3f, 1.9f, Mat.Rust); Crate(5.4f, q.z0 + 0.9f, 1.3f, 1.2f, Mat.PaintBlue); Crate(4.6f, q.z1 - 0.8f, 1.2f, 1.7f, Mat.StationPaint); }
                      Lamp(q.Centre.x, q.z0 + d * 0.3f, lamp, 2.4f, 6); Lamp(q.Centre.x, q.z0 + d * 0.78f, lamp, 1.6f, 5); break; }
                case RoomKind.Engineering:
                    { float x = q.Centre.x, z = dead ? q.z1 - 1.6f : q.Centre.z, rad = dead ? 0 : 1.35f; if (rad > 0) { r.Cyl(Mat.DarkMetal, float3(x, 0, z), float3(x, 0.35f, z), rad + 0.15f); r.Cyl(Mat.HullAccent, float3(x, 0.35f, z), float3(x, h, z), rad - 0.15f); for (int k = 0; k < 4; k++) r.Ring(Mat.Copper, float3(x, 0.7f + k * 0.6f, z), float3(0, 1, 0), rad - 0.08f, 0.07f); r.Cyl(Mat.GlowEngine, float3(x, 1.2f, z), float3(x, 1.75f, z), rad - 0.1f); for (int k = 0; k < 4; k++) { sincos(k * PI / 2 + 0.78f, out float sn, out float cs); r.Light(float3(x + cs * 2.0f, 1.5f, z + sn * 2.0f), "#6FC0FF", 1.1f, 3.6f, 0.3f); } }
                      r.Pipe(Mat.BareMetal, 0.09f, float3(q.x0 + 0.2f, h - 0.3f, q.z0 + 0.2f), float3(q.x0 + 0.2f, h - 0.3f, q.z1 - 0.2f)); r.Pipe(Mat.Copper, 0.07f, float3(q.x1 - 0.2f, h - 0.3f, q.z0 + 0.2f), float3(q.x1 - 0.2f, h - 0.3f, q.z1 - 0.2f)); Lamp(x, q.z0 + 1.6f, lamp, 1.8f, 5); if (!dead) Lamp(x, q.z1 - 1.6f, lamp, 1.8f, 5); break; }
                case RoomKind.Service: r.Mirrored(() => { r.Pipe(Mat.Copper, 0.08f, float3(q.x1 - 0.12f, 1.7f, q.z0 + 0.6f), float3(q.x1 - 0.12f, 1.7f, q.z1 - 0.6f)); r.Pipe(Mat.PaintBlue, 0.1f, float3(q.x1 - 0.12f, 0.4f, q.z0 + 0.6f), float3(q.x1 - 0.12f, 0.4f, q.z1 - 0.6f)); }); r.Box(Mat.GlowRed, float3(-0.1f, h - 0.06f, q.Centre.z - 0.4f), float3(0.1f, h, q.Centre.z + 0.4f)); r.Light(float3(0, h - 0.3f, q.Centre.z), "#FF6040", 1.3f, 3.8f, 0.2f); break;
                case RoomKind.Chamber:
                    { var c = l.cradle; r.Box(Mat.DarkMetal, float3(c.x - 0.75f, 0, c.z - 0.5f), float3(c.x + 0.75f, 0.55f, c.z + 0.5f), 0.04f); r.Box(Mat.Hazard, float3(c.x - 0.8f, 0.55f, c.z - 0.55f), float3(c.x + 0.8f, 0.65f, c.z + 0.55f), 0.02f); foreach (int s in new[] { -1, 1 }) r.Box(Mat.BareMetal, float3(c.x + s * 0.7f - 0.06f, 0.6f, c.z - 0.3f), float3(c.x + s * 0.7f + 0.06f, 1.0f, c.z + 0.3f), 0.02f); r.Box(Mat.GlowGreen, float3(c.x - 0.3f, 0.35f, c.z - 0.54f), float3(c.x + 0.3f, 0.4f, c.z - 0.48f));
                      for (int k = 0; k < 3; k++) r.Box(Mat.BareMetal, float3(q.x0 + 0.4f, 0.5f + k * 0.7f, q.z1 - 0.35f), float3(q.x1 - 0.7f, 0.55f + k * 0.7f, q.z1)); r.Spot(float3(c.x, h - 0.3f, c.z - 0.2f), float3(0, -1, 0.05f), "#FFFFFF", 6 * power, 4, 70, 0.15f); /* below its housing */ r.Light(float3(c.x, h - 0.4f, q.z0 + 1.2f), dead ? lamp : "#DCEBFF", 1.8f * power, 5, 0.2f); r.Light(float3(q.x0 + 0.7f, h - 0.5f, q.z1 - 0.9f), dead ? lamp : "#DCEBFF", 1.0f * power, 3.6f, 0.2f); r.Box(Mat.DarkMetal, float3(c.x - 0.25f, h - 0.1f, c.z - 0.45f), float3(c.x + 0.25f, h, c.z + 0.05f)); break; }
            }
        }

        /// <summary>Hardware of boarding: the port outside on a hull, a camera head and a guard drone.</summary>
        public static VoxelRecipe Port()
        {
            // Stands on the hull and grows along +Y for 2.6 m; mounts turn that outwards. The deck of the passage is at z -1.2.
            var r = new VoxelRecipe("war_port"); r.Box(Mat.DarkMetal, float3(-1.6f, -0.6f, -1.7f), float3(1.6f, 0.5f, 1.7f), 0.2f); r.Box(Mat.StationPaint, float3(-1.3f, 0, -1.5f), float3(1.3f, 2.6f, 1.45f), 0.12f); r.Box(Mat.Hazard, float3(-1.35f, 2.3f, -1.55f), float3(1.35f, 2.5f, 1.5f), 0.05f); r.Cut(float3(-0.85f, 1.3f, -1.2f), float3(0.85f, 3, 1.15f)); r.Box(Mat.HullDark, float3(-0.9f, 1.0f, -1.25f), float3(0.9f, 1.25f, 1.2f)); r.Box(Mat.BareMetal, float3(-0.48f, 1.2f, -1.2f), float3(0.48f, 1.32f, 0.8f), 0.02f); r.Box(Mat.GlowAmber, float3(-0.6f, 1.24f, 0.88f), float3(0.6f, 1.32f, 0.96f));
            r.Mirrored(() => { r.Box(Mat.GlowGreen, float3(1.28f, 2.0f, -0.4f), float3(1.4f, 2.2f, 0.4f)); r.BoxRot(Mat.BareMetal, float3(1.45f, 0.9f, 0), float3(0.3f, 1.6f, 0.5f), float3(0, 0, 18), 0.05f); }); return r;
        }
        /// <summary>Camera head. Looks along +Z.</summary>
        public static VoxelRecipe Camera() { var r = new VoxelRecipe("board_camera"); r.Ball(Mat.DarkMetal, float3(0, 0.06f, 0), 0.09f); r.Box(Mat.White, float3(-0.07f, -0.07f, -0.12f), float3(0.07f, 0.05f, 0.14f), 0.02f); r.Cyl(Mat.ScreenGlass, float3(0, -0.01f, 0.12f), float3(0, -0.01f, 0.2f), 0.055f); r.Ring(Mat.BareMetal, float3(0, -0.01f, 0.19f), float3(0, 0, 1), 0.055f, 0.012f); return r; }
        /// <summary>Guard drone: a flattened ball with an eye, a belt and two stubby rotors. Looks along +Z.</summary>
        public static VoxelRecipe Drone()
        {
            var r = new VoxelRecipe("board_drone"); r.Ball(Mat.HullDark, 0, float3(0.26f, 0.2f, 0.26f)); r.Ring(Mat.Hazard, 0, float3(0, 1, 0), 0.26f, 0.025f); r.Cyl(Mat.DarkMetal, float3(0, 0.02f, 0.2f), float3(0, 0.02f, 0.3f), 0.1f); r.Cyl(Mat.GlowRed, float3(0, 0.02f, 0.29f), float3(0, 0.02f, 0.315f), 0.06f); r.Mirrored(() => { r.Cyl(Mat.DarkMetal, float3(0.36f, -0.05f, 0), float3(0.36f, 0.06f, 0), 0.12f, 0.12f, 0.085f); r.Box(Mat.BareMetal, float3(0.22f, -0.02f, -0.03f), float3(0.3f, 0.03f, 0.03f)); }); r.Box(Mat.GlowGreen, float3(-0.05f, 0.06f, -0.27f), float3(0.05f, 0.1f, -0.22f)); r.Pipe(Mat.BareMetal, 0.012f, float3(0.08f, 0.16f, -0.08f), float3(0.1f, 0.36f, -0.12f)); return r;
        }
    }
}
