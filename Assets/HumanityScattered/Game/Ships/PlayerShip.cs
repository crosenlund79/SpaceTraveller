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
        public readonly List<TurretController> turrets = new List<TurretController>(); /* the first one, for sound and the workshop */ public TurretController turret => turrets.Count > 0 ? turrets[0] : null;
        public Vector3 acceleration; // world, for camera and thruster effects
        public float lastImpact; public event System.Action<float, Vector3> Impact; public event System.Action<CruiseState, CruiseState> CruiseChanged;
        readonly List<BoxCollider> boxes = new List<BoxCollider>(); readonly Collider[] hits = new Collider[24];
        LitProps props; public IReadOnlyList<BoxCollider> Boxes => boxes;
        public const int ShipLayer = 8;

        public Vector3 Velocity { get => state.velocity; set => state.velocity = value; }
        public float Speed => cruise == CruiseState.Active ? cruiseSpeed : math.length(state.velocity);
        public double3 WorldPosition => WorldSpace.ToWorld(transform.position);

        public void Build(ShipDefinition d, GameAssets a)
        {
            def = d; tuning = d.flight.values; hull = ModelLibrary.Model(d.hullModel);
            props = new LitProps(d.hullModel);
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

        GameObject Interior(string model, Vector3 pos, float yaw, float scale, Transform parent = null) => props.Spawn(model, pos, Quaternion.Euler(0, yaw, 0), scale, parent ? parent : transform, parent);

        float cabinLight = 1;
        /// <summary>Brightness of the baked cabin lamps, 0..1.</summary>
        public float CabinLight
        {
            get => cabinLight;
            set { if (Mathf.Approximately(cabinLight, value)) return; cabinLight = value; hullMaterial.SetFloat("_LampScale", value); props.Lamp = value; }
        }

        // ------------------------------------------------------------------ cargo in the hold
        readonly List<GameObject> stacked = new List<GameObject>(); string stackKey = "";
        /// <summary>Shows cargo in the hold: containers in proportion to the units carried, in the order given.</summary>
        public void ShowCargo(IEnumerable<(string model, int units)> cargo)
        {
            if (def.cargoSlots.Length == 0) return; float perSlot = Capacity / (float)def.cargoSlots.Length; var want = new List<string>();
            foreach (var (m, n) in cargo) for (int i = 0; i < Mathf.CeilToInt(n / perSlot) && want.Count < def.cargoSlots.Length; i++) want.Add(m);
            string key = string.Join(",", want); if (key == stackKey) return; stackKey = key; foreach (var g in stacked) Destroy(g); stacked.Clear();
            // Slots fill from the floor up: the list alternates sides, first layer first.
            for (int i = 0; i < want.Count; i++) stacked.Add(Interior(want[i], def.cargoSlots[i], 0, 1));
        }
        /// <summary>Units of cargo the ship can carry with what is fitted now.</summary>
        public int Capacity => def.cargoCapacity + hardware.CargoUnits;
        public int StackedCargo => stacked.Count;
        /// <summary>Kilograms of cargo aboard. A full hold makes the ship slower to turn and to speed up.</summary>
        public float CargoMass { get => cargoMass; set { if (Mathf.Approximately(cargoMass, value)) return; cargoMass = value; Refresh(); } } float cargoMass;

        void OnDestroy() => props.Dispose();

        void Refresh()
        {
            if (hardware == null) return;
            performance = hardware.Performance(def, tuning, cargoMass);
            var now = hardware.mounts.FindAll(m => m.module?.def.role == ModuleRole.Turret).ConvertAll(m => m.module);
            if (turrets.Count == now.Count && !turrets.Exists(t => t.module != now[turrets.IndexOf(t)])) return; /* cargo changes come through here too, while the turrets are at work */ turrets.RemoveAll(t => !now.Contains(t.module)); foreach (var m in now) if (!turrets.Exists(t => t.module == m)) turrets.Add(new TurretController(m)); turrets.Sort((a, b) => now.IndexOf(a.module).CompareTo(now.IndexOf(b.module)));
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
        public float cruiseLimit = 40000, cruiseHaul = 1; public bool cruiseMustDrop;

        void TickCruise(float dt)
        {
            if (cruiseMustDrop || input.brake) { SetCruise(CruiseState.Off); return; }
            float target = Mathf.Min(tuning.cruiseSpeed * performance.cruise * cruiseHaul * Mathf.Max(0.05f, throttle), cruiseLimit);
            // Exponential climb: every second multiplies the speed, so departure is dramatic and arrival controllable.
            cruiseSpeed = target > cruiseSpeed ? Mathf.Min(target, cruiseSpeed + (cruiseSpeed * 1.1f + 60) * dt) : Mathf.Lerp(cruiseSpeed, target, 1 - Mathf.Exp(-3.5f * dt));
            var i = input; i.boost = false; i.pitch *= 0.4f; i.yaw *= 0.4f; i.roll *= 0.6f; i.strafeX = i.strafeY = 0;
            var s = state; s.velocity = 0; FlightModel.Step(ref s, i, tuning, performance, dt); state.rotation = s.rotation; state.angularVelocity = s.angularVelocity;
            state.velocity = math.mul(state.rotation, new float3(0, 0, cruiseSpeed));
            transform.SetPositionAndRotation(transform.position + transform.forward * cruiseSpeed * dt, state.rotation);
        }
    }
}
