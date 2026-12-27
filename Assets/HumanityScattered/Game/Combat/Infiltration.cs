using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Models;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Combat
{
    public enum Security { Calm, Curious, Searching, Alarm }
    public enum Task { None, Bypass, Terminal, Cover, Breaker, Records, Coupling, Clamps, Lift, SetDown }

    /// <summary>
    /// Security aboard a boarded ship, without any graphics: doors, cameras, guard drones and what they know. Everything
    /// watches with a cone that is drawn exactly as it works, and everything can be switched off for a while. Positions are
    /// in the space of the <see cref="InteriorLayout"/>, feet on the deck.
    /// </summary>
    public sealed class Infiltration
    {
        public sealed class Door { public DoorPlan plan; public bool unlocked; public float open; public bool wanted; public bool Shut => open < 0.6f; }
        public sealed class Camera { public CameraPlan plan; public float yaw; public bool covered, sees; }
        public sealed class Drone { public DronePlan plan; public Vector3 at; public float yaw, offFor, pause, wait; public int leg; public bool sees; public List<Vector3> way = new List<Vector3>(); public Vector3 goal; public float replan; public bool On => offFor <= 0; }

        public const float CameraRange = 7, CameraHalf = 28, DroneRange = 6, DroneHalf = 35, Pitch = 24; /* degrees a camera looks down */ public const float ChestHeight = 1.25f;
        public const float CamerasOff = 40, DroneOff = 35, Countdown = 60, Patrol = 0.95f, Hunt = 1.9f, Grab = 0.95f; public const float Fade = 0.13f; const float Cell = 0.25f;
        public readonly InteriorLayout layout; public readonly List<Door> doors; public readonly List<Camera> cameras; public readonly List<Drone> drones; /* somebody aboard who comes when the alarm goes */ public readonly bool crew;
        /// <summary>0..1: how much the system has noticed. 1 sets off the alarm.</summary>
        public float level { get; private set; } public Security state { get; private set; } public float camerasOff { get; private set; } public float alarmLeft { get; private set; } public bool Caught { get; private set; } public bool cancelUsed { get; private set; } public Vector3 lastSeen { get; private set; } public bool Seen { get; private set; } public int alarms { get; private set; } float held;
        readonly System.Func<float3, float3, bool> solid; bool[] free; int nx, nz; float x0, z0;

        public Infiltration(InteriorLayout l, System.Func<float3, float3, bool> solidBox, bool crewAboard)
        {
            layout = l; solid = solidBox; crew = crewAboard; doors = l.doors.Select(d => new Door { plan = d, unlocked = d.lockKind == DoorLock.Open }).ToList(); cameras = l.cameras.Select(c => new Camera { plan = c, yaw = c.yaw }).ToList(); drones = l.drones.Select(d => new Drone { plan = d, at = d.path[0], yaw = d.path.Length > 1 ? Yaw(d.path[1] - d.path[0]) : d.yaw, leg = d.path.Length > 1 ? 1 : 0 }).ToList(); Chart();
        }

        static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        // ------------------------------------------------------------------ seeing
        /// <summary>Nothing solid and no shut door between two points.</summary>
        public bool Open(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 0.09f)); for (int i = 1; i < n; i++) { Vector3 p = a + d * i / n; if (solid((float3)p - 0.02f, (float3)p + 0.02f)) return false; } foreach (var k in doors) if (k.Shut && Crosses(k.plan, a, b)) return false; return true;
        }
        static bool Crosses(in DoorPlan d, Vector3 a, Vector3 b)
        {
            float p = d.across ? a.x - d.x : a.z - d.z, q = d.across ? b.x - d.x : b.z - d.z; if (p * q > 0 || p == q) return false; Vector3 c = Vector3.Lerp(a, b, p / (p - q)); return Mathf.Abs(d.across ? c.z - d.z : c.x - d.x) < InteriorKit.DoorHalf + 0.1f;
        }
        /// <summary>Is a point inside the cone of an eye that looks this way? Up and down a little more than sideways, so nobody is missed for being close.</summary>
        static bool InCone(Vector3 eye, float yaw, float pitch, float range, float half, Vector3 at) { Vector3 d = at - eye; return d.magnitude < range && Vector3.Angle(Quaternion.Euler(pitch, yaw, 0) * Vector3.forward, d) < half; }
        public bool CameraSees(Camera c, Vector3 feet) { if (c.covered || camerasOff > 0) return false; Vector3 at = feet + Vector3.up * ChestHeight; return InCone(c.plan.at, c.yaw, Pitch, CameraRange, CameraHalf, at) && Open(c.plan.at, at); }
        public bool DroneSees(Drone d, Vector3 feet) { if (!d.On) return false; Vector3 at = feet + Vector3.up * ChestHeight; return InCone(d.at, d.yaw, 0, DroneRange, DroneHalf, at) && Open(d.at, at); }

        /// <summary>Will somebody at this place be in view in a while, if everything goes on as it does now? Cameras and standing guards keep a rhythm; a guard on its round is taken where it is.</summary>
        public bool WillSee(Vector3 feet, float ahead)
        {
            Vector3 at = feet + Vector3.up * ChestHeight; foreach (var c in cameras) if (!c.covered && camerasOff <= ahead && InCone(c.plan.at, c.plan.yaw + c.plan.sweep * Mathf.Sin((clock + ahead) * 2 * Mathf.PI / c.plan.seconds), Pitch, CameraRange, CameraHalf, at) && Open(c.plan.at, at)) return true;
            foreach (var d in drones) if (d.offFor <= ahead && InCone(d.at, d.plan.path.Length == 1 && state < Security.Searching ? d.plan.yaw + 40 * Mathf.Sin((clock + ahead) * 0.55f) : d.yaw, 0, DroneRange, DroneHalf, at) && Open(d.at, at)) return true; return false;
        }

        // ------------------------------------------------------------------ time
        /// <summary>One step. feet: where the visitor is; aboard: inside the ship and not in the tunnel. Returns true when the state changed.</summary>
        public bool Tick(Vector3 feet, bool aboard, float dt)
        {
            if (dt <= 0 || Caught) return false; camerasOff = Mathf.Max(0, camerasOff - dt); clock += dt; Doors(feet, aboard, dt); float rate = 0;
            foreach (var c in cameras) { c.yaw = c.plan.yaw + c.plan.sweep * Mathf.Sin(clock * 2 * Mathf.PI / c.plan.seconds); c.sees = aboard && CameraSees(c, feet); if (c.sees) rate = Mathf.Max(rate, Mathf.Lerp(1.1f, 0.4f, Vector3.Distance(c.plan.at, feet) / CameraRange)); }
            foreach (var d in drones) { Fly(d, feet, dt); d.sees = aboard && DroneSees(d, feet); if (d.sees) rate = Mathf.Max(rate, Mathf.Lerp(1.5f, 0.5f, Vector3.Distance(d.at, feet) / DroneRange)); }
            Seen = rate > 0; if (Seen) { level = Mathf.Min(1, level + rate * dt); lastSeen = feet; } else if (state != Security.Alarm) level = Mathf.Max(0, level - Fade * dt);
            if (state == Security.Alarm)
            {
                if (crew) { alarmLeft -= dt; if (alarmLeft <= 0) Caught = true; } bool grabbed = aboard && drones.Any(d => d.On && Flat(d.at - feet).magnitude < Grab && Open(d.at, feet + Vector3.up * ChestHeight)); held = grabbed ? held + dt : Mathf.Max(0, held - dt); if (held > 0.7f) Caught = true; return Caught;
            }
            var want = level >= 1 ? Security.Alarm : level >= 0.6f ? Security.Searching : level >= 0.28f ? state == Security.Searching && level > 0.35f ? Security.Searching : Security.Curious : level > 0.08f && state != Security.Calm ? Security.Curious : Security.Calm; if (want == state) return false; state = want; if (state == Security.Alarm) { alarmLeft = Countdown; alarms++; } foreach (var d in drones) d.replan = 0; return true;
        }
        float clock;

        void Doors(Vector3 feet, bool aboard, float dt)
        {
            foreach (var d in doors)
            {
                bool near = d.unlocked && Mathf.Abs(d.plan.across ? feet.x - d.plan.x : feet.z - d.plan.z) < 1.25f && Mathf.Abs(d.plan.across ? feet.z - d.plan.z : feet.x - d.plan.x) < 1.1f; foreach (var g in drones) near |= g.On && Flat(g.at - d.plan.At).magnitude < 1.1f && (g.way.Count > 0 || g.plan.path.Length > 1); d.wanted = near; d.open = Mathf.MoveTowards(d.open, near ? 1 : 0, dt * 2.6f);
            }
        }

        void Fly(Drone d, Vector3 feet, float dt)
        {
            if (d.offFor > 0) { d.offFor -= dt; d.way.Clear(); return; } bool hunt = state == Security.Alarm, search = state == Security.Searching; if (hunt || search)
            {
                d.replan -= dt; Vector3 goal = hunt && Seen ? feet : lastSeen; if (d.replan <= 0) { d.replan = hunt ? 0.5f : 1.2f; d.goal = goal; d.way = Route(d.at, goal, true) ?? new List<Vector3>(); }
                if (!Along(d, hunt ? Hunt : Patrol * 1.3f, dt)) { d.yaw += dt * 85; /* at the spot: looks round */ } else if (d.sees) d.yaw = Mathf.MoveTowardsAngle(d.yaw, Yaw(feet - d.at), dt * 220); return;
            }
            if (d.plan.path.Length == 1)
            {
                if (Flat(d.at - d.plan.path[0]).magnitude > 0.3f) { Home(d, d.plan.path[0], dt); return; } d.yaw = Mathf.MoveTowardsAngle(d.yaw, d.plan.yaw + 40 * Mathf.Sin(clock * 0.55f), dt * 60); return;
            }
            var to = d.plan.path[d.leg]; if (Flat(to - d.at).magnitude > 0.12f) { if (d.way.Count > 0 || !Open(d.at, to)) { Home(d, to, dt); return; } if (d.pause > 0) { d.pause -= dt; d.yaw = Mathf.MoveTowardsAngle(d.yaw, Yaw(to - d.at), dt * 95); return; } Step(d, to, Patrol, dt); } else { d.leg = (d.leg + 1) % d.plan.path.Length; d.pause = 1.3f; }
        }
        void Home(Drone d, Vector3 to, float dt) { if (d.way.Count == 0) d.way = Route(d.at, to, true) ?? new List<Vector3> { to }; Along(d, Patrol, dt); }
        bool Along(Drone d, float speed, float dt) { while (d.way.Count > 0 && Flat(d.way[0] - d.at).magnitude < 0.15f) d.way.RemoveAt(0); if (d.way.Count == 0) return false; Step(d, d.way[0], speed, dt); return true; }
        void Step(Drone d, Vector3 to, float speed, float dt)
        {
            Vector3 way = Flat(to - d.at); float yaw = Yaw(way); d.yaw = Mathf.MoveTowardsAngle(d.yaw, yaw, dt * 200); foreach (var k in doors) if (k.Shut && Flat(k.plan.At - d.at).magnitude < 0.75f && Crosses(k.plan, d.at, d.at + way.normalized)) return; /* waits for the door */ d.at += way.normalized * Mathf.Min(way.magnitude, speed * dt); d.at.y = d.plan.path[0].y;
        }

        // ------------------------------------------------------------------ what a visitor can do
        Task doing; int which; float need; Vector3 from; public float done { get; private set; } public Task Doing => doing; public int Which => which; public float Progress => doing == Task.None ? 0 : Mathf.Clamp01(done / need);
        public static float Seconds(Task t, DoorLock l = DoorLock.Locked) => t switch { Task.Bypass => l == DoorLock.Secure ? 9 : 5, Task.Terminal => 3, Task.Cover => 1.2f, Task.Breaker => 1.5f, Task.Records => 8, Task.Coupling => 5, Task.Clamps => 6, Task.Lift => 1.5f, Task.SetDown => 0.6f, _ => 0 };

        /// <summary>Starts something that takes time. Walking away stops it.</summary>
        public void Begin(Task t, int index, Vector3 feet) { doing = t; which = index; done = 0; from = feet; need = Seconds(t, t == Task.Bypass ? doors[index].plan.lockKind : DoorLock.Locked); }
        public void Stop() { doing = Task.None; done = 0; }
        /// <summary>Carries on with the work. Returns what was finished in this step.</summary>
        public Task Work(Vector3 feet, float dt) { if (doing == Task.None) return Task.None; if (Flat(feet - from).magnitude > 0.45f) { Stop(); return Task.None; } done += dt; if (done < need) return Task.None; var t = doing; doing = Task.None; Finish(t, which); return t; }
        void Finish(Task t, int i)
        {
            switch (t)
            {
                case Task.Bypass: doors[i].unlocked = true; break;
                case Task.Cover: cameras[i].covered = true; break;
                case Task.Breaker: drones[i].offFor = DroneOff; drones[i].way.Clear(); drones[i].sees = false; break;
                case Task.Terminal: if (state == Security.Alarm) { if (cancelUsed) break; cancelUsed = true; state = Security.Curious; level = 0.27f; held = 0; foreach (var d in drones) { d.way.Clear(); d.replan = 0; } } camerasOff = CamerasOff; break;
            }
        }
        /// <summary>The terminal obeys a stranger's order to call off an alarm only once.</summary>
        public bool TerminalUseful => state == Security.Alarm ? !cancelUsed : camerasOff < 5;
        /// <summary>A drone can be switched off by hand from behind.</summary>
        public bool Behind(Drone d, Vector3 feet) { Vector3 v = Flat(feet - d.at); return d.On && v.magnitude < 1.5f && Mathf.Abs(Mathf.DeltaAngle(d.yaw, Yaw(v))) > 95 && Open(d.at, feet + Vector3.up * ChestHeight); }
        /// <summary>Cameras hang high: they can be reached from right below, where they do not look.</summary>
        public bool Under(Camera c, Vector3 feet) => !c.covered && Flat(feet - c.plan.at).magnitude < 1.05f;
        /// <summary>Sets off the alarm from outside, for tests and for things that go wrong.</summary>
        public void Trip(Vector3 at) { if (state == Security.Alarm) return; level = 1; lastSeen = at; state = Security.Alarm; alarmLeft = Countdown; alarms++; foreach (var d in drones) d.replan = 0; }

        // ------------------------------------------------------------------ finding a way
        /// <summary>The floor in quarter metres, once for drones and once for people, who are taller and wider at the bottom.</summary>
        void Chart()
        {
            x0 = layout.rooms.Min(r => r.x0) - 0.5f; z0 = -0.2f; nx = Mathf.CeilToInt((layout.rooms.Max(r => r.x1) + 0.5f - x0) / Cell); nz = Mathf.CeilToInt((layout.rooms.Max(r => r.z1) + 0.5f - z0) / Cell); free = new bool[nx * nz * 2]; for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) { float3 p = Spot(x, z); free[z * nx + x] = !solid(p + math.float3(-0.27f, 1.12f, -0.27f), p + math.float3(0.27f, 1.58f, 0.27f)) && Inside(p); free[nx * nz + z * nx + x] = !solid(p + math.float3(-0.22f, 0.02f, -0.22f), p + math.float3(0.22f, 1.74f, 0.22f)) && Inside(p); }
        }
        bool Inside(Vector3 p) { foreach (var r in layout.rooms) if (r.Contains(p)) return true; foreach (var d in layout.doors) if (Mathf.Abs((d.across ? p.x : p.z) - (d.across ? d.x : d.z)) < 0.6f && Mathf.Abs((d.across ? p.z : p.x) - (d.across ? d.z : d.x)) < InteriorKit.DoorHalf) return true; return false; }
        Vector3 Spot(int x, int z) => new Vector3(x0 + x * Cell, 0, z0 + z * Cell);

        /// <summary>A way over the floor, or null. Drones pass every door, people only those in keys or already open.</summary>
        public List<Vector3> Route(Vector3 a, Vector3 b, bool drone, System.Func<Door, bool> passable = null)
        {
            int layer = drone ? 0 : nx * nz; int Near(Vector3 p) { int best = -1; float d = 1.3f; int cx = Mathf.RoundToInt((p.x - x0) / Cell), cz = Mathf.RoundToInt((p.z - z0) / Cell); for (int z = cz - 5; z <= cz + 5; z++) for (int x = cx - 5; x <= cx + 5; x++) { if (x < 0 || z < 0 || x >= nx || z >= nz || !free[layer + z * nx + x]) continue; float q = Flat(Spot(x, z) - p).magnitude; if (q < d) { d = q; best = z * nx + x; } } return best; }
            int s = Near(a), t = Near(b); if (s < 0 || t < 0) return null; var shut = drone ? new List<Door>() : doors.Where(d => !(passable?.Invoke(d) ?? d.unlocked)).ToList(); var prev = new int[nx * nz]; for (int i = 0; i < prev.Length; i++) prev[i] = -1; var queue = new Queue<int>(); queue.Enqueue(s); prev[s] = s;
            while (queue.Count > 0 && prev[t] < 0)
            {
                int i = queue.Dequeue(), x = i % nx, z = i / nx; for (int k = 0; k < 4; k++) { int u = x + (k == 0 ? 1 : k == 1 ? -1 : 0), w = z + (k == 2 ? 1 : k == 3 ? -1 : 0); if (u < 0 || w < 0 || u >= nx || w >= nz) continue; int j = w * nx + u; if (prev[j] >= 0 || !free[layer + j]) continue; bool stop = false; foreach (var d in shut) stop |= Crosses(d.plan, Spot(x, z), Spot(u, w)); if (stop) continue; prev[j] = i; queue.Enqueue(j); }
            }
            if (prev[t] < 0) return null; var cells = new List<Vector3>(); for (int i = t; i != s; i = prev[i]) cells.Add(Spot(i % nx, i / nx)); cells.Add(Spot(s % nx, s / nx)); cells.Reverse();
            // Straight pieces where nothing is in the way, so nobody walks in steps.
            var way = new List<Vector3>(); int at = 0; while (at < cells.Count - 1) { int far = at + 1; for (int j = cells.Count - 1; j > at + 1; j--) if (Straight(cells[at], cells[j], layer)) { far = j; break; } way.Add(cells[far]); at = far; } if (way.Count == 0) way.Add(cells[0]); return way;
        }
        bool Straight(Vector3 a, Vector3 b, int layer) { float d = Flat(b - a).magnitude; int n = Mathf.CeilToInt(d / 0.1f); for (int i = 1; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n); int x = Mathf.RoundToInt((p.x - x0) / Cell), z = Mathf.RoundToInt((p.z - z0) / Cell); if (!free[layer + z * nx + x]) return false; } return true; }
    }
}
