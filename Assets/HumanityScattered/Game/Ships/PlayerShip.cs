using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Models;
using HumanityScattered.Space;
using HumanityScattered.Voxels;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Ships
{
    public enum CruiseState { Off, Spooling, Active }

    /// <summary>
    /// A flyable ship built from a <see cref="ShipDefinition"/>: hull, mounts, interior parts, flight and collision.
    /// The ship moves through the floating-origin window; rooms, doors and people live in its local space.
    /// </summary>
    public sealed class PlayerShip : MonoBehaviour
    {
        public sealed class Door { public DoorPlacement def; public Transform left, right; public float open; public bool wasOpen; }

        public ShipDefinition def; public FlightValues tuning; public ShipHardware hardware; public VoxelModel hull; public Material hullMaterial;
        public readonly List<Door> doors = new List<Door>(); public Transform hatch; public float hatchOpen, hatchTarget;
        public FlightState state; public FlightInput input; public FlightPerformance performance = FlightPerformance.Nominal;
        public float throttle, boostCharge = 1; public bool boosting; public bool controlsLocked;
        public CruiseState cruise; public float cruiseTimer, cruiseSpeed; public string cruiseBlock;
        public TurretController turret;
        public Vector3 acceleration; // world, for camera and thruster effects
        public float lastImpact; public event System.Action<float, Vector3> Impact; public event System.Action<CruiseState, CruiseState> CruiseChanged;
        readonly List<BoxCollider> boxes = new List<BoxCollider>(); readonly Collider[] hits = new Collider[24];
        GameAssets assets; List<VoxelLight> lights;
        readonly Dictionary<string, VoxelModel> interiorCache = new Dictionary<string, VoxelModel>();
        public const int ShipLayer = 8;

        public Vector3 Velocity { get => state.velocity; set => state.velocity = value; }
        public float Speed => cruise == CruiseState.Active ? cruiseSpeed : math.length(state.velocity);
        public double3 WorldPosition => WorldSpace.ToWorld(transform.position);

        public void Build(ShipDefinition d, GameAssets a)
        {
            def = d; assets = a; tuning = d.flight.values; hull = ModelLibrary.Model(d.hullModel);
            lights = ModelLibrary.Get(d.hullModel).make().lights;
            hullMaterial = new Material(ModelLibrary.LitMaterial(hull.cell)) { name = "Hull" };
            var body3d = new GameObject("Hull"); body3d.transform.SetParent(transform, false); int lods = ModelLibrary.Get(d.hullModel).lods; var groups = new List<Renderer>[lods];
            for (int l = 0; l < lods; l++) groups[l] = ModelLibrary.AddRenderers(body3d.transform, ModelLibrary.Model(d.hullModel, l), hullMaterial, true);
            if (lods > 1) ModelLibrary.SetLods(body3d, groups, hull.cell, hull.bounds, 0.002f);
            hardware = new ShipHardware(d, transform, SpawnPart);
            hardware.Changed += Refresh; Refresh();
            Interior("pilot_seat", d.seatPosition, 0, 1);
            foreach (var p in d.props) Interior(p.modelId, p.position, p.yaw, p.scale <= 0 ? 1 : p.scale);
            foreach (var dd in d.doors)
                doors.Add(new Door { def = dd, left = Interior("door_leaf", new Vector3(0, 0, dd.z), 180, 1).transform, right = Interior("door_leaf", new Vector3(0, 0, dd.z), 0, 1).transform });
            hatch = Interior("hatch_door", d.hatchPosition, 0, 1).transform;
            var body = gameObject.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
            var shell = new GameObject("Collision") { layer = ShipLayer }; shell.transform.SetParent(transform, false);
            foreach (var b in d.collision) { var c = shell.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size; boxes.Add(c); }
            state.rotation = transform.rotation;
        }

        GameObject SpawnPart(string model, Transform parent, bool interior)
        {
            if (interior) return Interior(model, transform.InverseTransformPoint(parent.position), 0, 1, parent);
            return ModelLibrary.Spawn(model, parent);
        }

        /// <summary>Spawns a separate model inside the ship, lit by the ship's own lamps through the hull's voxels.</summary>
        GameObject Interior(string model, Vector3 pos, float yaw, float scale, Transform parent = null)
        {
            string key = $"{model}@{pos}{yaw}{scale}";
            var e = ModelLibrary.Get(model);
            if (!interiorCache.TryGetValue(key, out var m))
            {
                var s = BuildSettings.Default(e.cell); s.chunk = 1024; s.litBy = hull; s.aoRadius = 0.3f; s.toLitBy = Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale);
                m = new VoxelBuild(e.make(), s).LitWith(lights).Complete(); interiorCache[key] = m;
            }
            var go = new GameObject(model); go.transform.SetParent(parent ? parent : transform, false);
            if (!parent) { go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * scale; }
            // Interior parts cast no sun shadow (the hull does) and vanish once they are too small to see through the canopy.
            var parts = ModelLibrary.AddRenderers(go.transform, m, InteriorMaterial(e.cell), false); ModelLibrary.SetLods(go, new[] { parts }, e.cell, m.bounds, Mathf.Clamp(Mathf.Max(m.bounds.size.x, m.bounds.size.y, m.bounds.size.z) * scale / 22, 0.004f, 0.08f));
            return go;
        }

        readonly Dictionary<float, Material> interiorMats = new Dictionary<float, Material>(); float cabinLight = 1;
        Material InteriorMaterial(float cell)
        {
            if (!interiorMats.TryGetValue(cell, out var m)) { m = new Material(ModelLibrary.LitMaterial(cell)) { name = "Interior " + cell }; m.SetFloat("_LampScale", cabinLight); interiorMats[cell] = m; }
            return m;
        }

        /// <summary>Brightness of the baked cabin lamps, 0..1.</summary>
        public float CabinLight
        {
            get => cabinLight;
            set { if (Mathf.Approximately(cabinLight, value)) return; cabinLight = value; hullMaterial.SetFloat("_LampScale", value); foreach (var m in interiorMats.Values) m.SetFloat("_LampScale", value); }
        }

        void OnDestroy() { foreach (var m in interiorCache.Values) m.Dispose(); }

        void Refresh()
        {
            if (hardware == null) return;
            performance = hardware.Performance(def, tuning);
            var t = hardware.mounts.Find(m => m.module?.def.role == ModuleRole.Turret)?.module;
            if (t == null) turret = null; else if (turret == null || turret.module != t) turret = new TurretController(t);
        }

        public void ApplyTuning(FlightValues v) { tuning = v; Refresh(); }

        // ------------------------------------------------------------------ flight
        public void Teleport(double3 world, Quaternion rot)
        {
            transform.SetPositionAndRotation(WorldSpace.ToLocal(world), rot); state.rotation = rot; state.velocity = 0; state.angularVelocity = 0; throttle = 0; SetCruise(CruiseState.Off);
            Recenter(true);
        }

        void Recenter(bool force = false) { if (force || transform.position.sqrMagnitude > WorldSpace.ShiftDistance * WorldSpace.ShiftDistance) { WorldSpace.Recenter(transform.position); } }
        public void OnShift(Vector3 delta) => transform.position += delta;

        public void Tick(float dt)
        {
            state.rotation = transform.rotation;
            float3 before = state.velocity;
            boosting = false;
            if (controlsLocked) { acceleration = Vector3.zero; TickHatchAndDoors(dt); Recenter(); return; }

            if (cruise == CruiseState.Active) TickCruise(dt);
            else
            {
                if (cruise == CruiseState.Spooling) { cruiseTimer += dt; input.throttle = Mathf.Max(input.throttle, 0.6f); if (cruiseTimer >= tuning.cruiseSpool) { cruiseSpeed = math.length(state.velocity); SetCruise(CruiseState.Active); } }
                boosting = input.boost && boostCharge > 0.02f && performance.boost > 0 && !input.brake;
                var i = input; i.boost = boosting;
                boostCharge = Mathf.Clamp01(boostCharge + (boosting ? -dt / tuning.boostSeconds : dt / tuning.boostRecharge));
                int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(math.length(state.velocity) * dt / 1.5f, dt / 0.02f)), 1, 12); float h = dt / steps;
                for (int s = 0; s < steps; s++)
                {
                    FlightModel.Step(ref state, i, tuning, performance, h);
                    transform.SetPositionAndRotation(transform.position + (Vector3)state.velocity * h, state.rotation);
                    Collide();
                }
            }
            acceleration = dt > 0 ? (Vector3)((float3)state.velocity - before) / dt : Vector3.zero;
            TickHatchAndDoors(dt);
            Recenter();
        }

        void TickHatchAndDoors(float dt)
        {
            hatchOpen = Mathf.MoveTowards(hatchOpen, hatchTarget, dt * 0.55f);
            hatch.localPosition = def.hatchPosition + Vector3.up * Mathf.SmoothStep(0, 1.86f, hatchOpen);
        }

        public void TickDoors(Vector3 localPerson, bool personAboard, float dt, System.Action<Door, bool> sound)
        {
            foreach (var d in doors)
            {
                bool want = personAboard && Mathf.Abs(localPerson.z - d.def.z) < 1.35f && Mathf.Abs(localPerson.x) < 1.6f;
                if (want != d.wasOpen) { d.wasOpen = want; sound?.Invoke(d, want); }
                d.open = Mathf.MoveTowards(d.open, want ? 1 : 0, dt * 2.6f);
                float x = Mathf.SmoothStep(0, 0.455f, d.open);
                d.right.localPosition = new Vector3(x, 0, d.def.z); d.left.localPosition = new Vector3(-x, 0, d.def.z);
            }
        }

        void Collide()
        {
            Physics.SyncTransforms();
            Vector3 p0 = transform.position; bool any = false; Vector3 normal = Vector3.zero;
            foreach (var b in boxes)
            {
                Vector3 c = b.transform.TransformPoint(b.center);
                int n = Physics.OverlapBoxNonAlloc(c, b.size * 0.5f, hits, b.transform.rotation, 1);
                for (int k = 0; k < n; k++)
                {
                    var o = hits[k];
                    if (!Physics.ComputePenetration(b, b.transform.position, b.transform.rotation, o, o.transform.position, o.transform.rotation, out var dir, out float dist) || dist < 0.0005f) continue;
                    transform.position += dir * (dist + 0.002f); normal += dir; any = true;
                }
            }
            if (!any) return;
            normal = normal.sqrMagnitude > 1e-6f ? normal.normalized : (p0 - transform.position).normalized;
            float into = -Vector3.Dot(state.velocity, normal);
            if (into <= 0) return;
            state.velocity += (float3)(normal * into * 1.25f);
            state.velocity *= Mathf.Lerp(1, 0.75f, Mathf.Clamp01(into / 40));
            Vector3 kick = transform.InverseTransformDirection(Vector3.Cross(normal, transform.forward)) * Mathf.Clamp(into * 0.012f, 0, 0.6f);
            state.angularVelocity += (float3)kick;
            if (into > 1.5f) { throttle *= into > 25 ? 0 : 0.6f; Impact?.Invoke(into, transform.position - normal * 2.5f); lastImpact = Time.time; }
        }

        // ------------------------------------------------------------------ in-system cruise (conventional drive)
        public void ToggleCruise() { if (cruise != CruiseState.Off) SetCruise(CruiseState.Off); else if (cruiseBlock == null) { cruiseTimer = 0; SetCruise(CruiseState.Spooling); } }

        void SetCruise(CruiseState s)
        {
            if (cruise == s) return; var old = cruise; cruise = s;
            if (old == CruiseState.Active) { state.velocity = math.mul(state.rotation, new float3(0, 0, tuning.maxSpeed)); throttle = 0.35f; }
            CruiseChanged?.Invoke(old, s);
        }

        /// <summary>Set each frame by the game: how fast cruise may go here, and whether it must drop out.</summary>
        public float cruiseLimit = 40000; public bool cruiseMustDrop;

        void TickCruise(float dt)
        {
            if (cruiseMustDrop || input.brake) { SetCruise(CruiseState.Off); return; }
            float target = Mathf.Min(tuning.cruiseSpeed * Mathf.Max(0.05f, throttle), cruiseLimit);
            // Exponential climb: every second multiplies the speed, so departure is dramatic and arrival controllable.
            cruiseSpeed = target > cruiseSpeed ? Mathf.Min(target, cruiseSpeed + (cruiseSpeed * 1.1f + 60) * dt) : Mathf.Lerp(cruiseSpeed, target, 1 - Mathf.Exp(-3.5f * dt));
            var i = input; i.boost = false; i.pitch *= 0.4f; i.yaw *= 0.4f; i.roll *= 0.6f; i.strafeX = i.strafeY = 0;
            var s = state; s.velocity = 0; FlightModel.Step(ref s, i, tuning, performance, dt); state.rotation = s.rotation; state.angularVelocity = s.angularVelocity;
            state.velocity = math.mul(state.rotation, new float3(0, 0, cruiseSpeed));
            transform.SetPositionAndRotation(transform.position + transform.forward * cruiseSpeed * dt, state.rotation);
        }
    }
}
