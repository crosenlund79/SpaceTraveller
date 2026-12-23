using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Models;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Space
{
    /// <summary>One settlement: a floating-origin anchor that assembles the exterior modules, the pad and the concourse.</summary>
    public sealed class Station : MonoBehaviour
    {
        public SettlementDefinition site; public double3 position; public Quaternion rotation; public StationModels.Assembly assembly; public Concourse hall;
        public Transform ring, gangway; public readonly List<Transform> beacons = new List<Transform>();
        public float gangwayExtend; // 0 retracted, 1 against the hatch
        /// <summary>Game hours of orbital motion (or planet rotation) this place has seen. Saved with the game.</summary>
        public double skyHours;
        /// <summary>Environment lab: degrees added to the site's place on a planet, as if the planet had turned.</summary>
        public float turned;
        StarSystemDefinition system; readonly List<(Transform t, StationModels.Track track, Vector3 forward)> turning = new List<(Transform, StationModels.Track, Vector3)>(); float nextTurn;
        const float GangwayIn = 8.1f, RockScale = 64;
        public static readonly Vector3 RockCenter = new Vector3(0, -108, 0);
        public bool OnSurface => site.placement == SitePlacement.Surface;
        /// <summary>True when the sky moves here: the place orbits a planet, or the planet turns.</summary>
        public bool Moves => site.placement == SitePlacement.PlanetOrbit && site.orbitHours > 0 || OnSurface && !site.body.synchronous && site.body.dayHours > 0;

        /// <summary>Every shared model a settlement needs before it can be built.</summary>
        public static IEnumerable<string> ModelIds(SettlementDefinition s)
        {
            var a = StationModels.Layout(s.layout); return a.parts.Select(p => p.model).Append("st_gangway").Concat(a.rock ? new[] { "st_anchor_rock" } : new string[0]).Append(ConcourseKit.ModelId(s.id)).Distinct();
        }

        public void Build(StarSystemDefinition sys, SettlementDefinition s, double hours, GameAssets assets)
        {
            system = sys; site = s; skyHours = hours; (position, rotation) = Pose(); assembly = StationModels.Layout(s.layout);
            if (assembly.parts.Exists(p => p.ring)) { ring = new GameObject("Habitat ring").transform; ring.SetParent(transform, false); ring.localPosition = new Vector3(0, StationModels.RingHeight, 0); ring.gameObject.AddComponent<Rigidbody>().isKinematic = true; }
            foreach (var p in assembly.parts) { var g = Place(p.model, p.ring ? ring : transform, p.position, p.euler, p.collide, null); if (p.track != StationModels.Track.None) turning.Add((g.transform, p.track, Quaternion.Euler(p.euler) * Vector3.forward)); }
            if (assembly.rock)
            {
                var m = new Material(ModelLibrary.LitMaterial(0.036f)) { name = "Captured asteroid" }; m.SetFloat("_VoxelLook", 0.25f); m.SetFloat("_PatternScale", 0.2f);
                Place("st_anchor_rock", transform, RockCenter, Vector3.zero, true, m).transform.localScale = Vector3.one * RockScale;
            }
            gangway = Place("st_gangway", transform, Vector3.zero, Vector3.zero, false, null).transform;
            foreach (var b in assembly.beacons) { var t = new GameObject("Beacon").transform; t.SetParent(transform, false); t.localPosition = b; beacons.Add(t); }
            hall = new GameObject("Concourse").AddComponent<Concourse>(); hall.transform.SetParent(transform, false); hall.transform.localPosition = StationModels.PadCenter + StationModels.HallOffset; hall.transform.localRotation = Quaternion.Euler(0, 90, 0); hall.Build(this, assets);
            Tick(0, 0.3f);
        }

        GameObject Place(string model, Transform parent, Vector3 pos, Vector3 euler, bool collide, Material mat)
        {
            var go = ModelLibrary.Spawn(model, parent, mat); go.transform.localPosition = pos; go.transform.localEulerAngles = euler;
            if (collide) foreach (var m in ModelLibrary.Model(model, ModelLibrary.CollisionLod(model)).chunks) go.AddComponent<MeshCollider>().sharedMesh = m;
            return go;
        }

        (double3, Quaternion) Pose() => system.Place(site, skyHours, turned);

        /// <summary>Lets the sky move on. Returns how far the settlement itself travelled, in metres.</summary>
        public double3 Advance(double hours) { if (!Moves && turned == 0) return 0; skyHours += hours; var old = position; (position, rotation) = Pose(); return position - old; }
        public double3 Turn(float degrees) { turned = degrees; var old = position; (position, rotation) = Pose(); return position - old; }

        /// <summary>Puts the station where the floating origin says it is. gangwayTo: x of the open tunnel end when extended.</summary>
        public void Tick(float dt, float gangwayTo)
        {
            transform.SetPositionAndRotation(WorldSpace.ToLocal(position), rotation);
            bool near = transform.position.sqrMagnitude < 60000f * 60000f; if (gameObject.activeSelf != near) gameObject.SetActive(near); if (!near) return;
            if (ring) ring.localRotation *= Quaternion.Euler(0, 2.5f * dt, 0);
            gangway.localPosition = StationModels.PadCenter + new Vector3(Mathf.Lerp(GangwayIn, Mathf.Max(2, gangwayTo), gangwayExtend), 1.44f, -0.55f);
            if (Time.time < nextTurn || turning.Count == 0) return; nextTurn = Time.time + 0.4f;
            Vector3 sun = transform.InverseTransformDirection((Vector3)(float3)math.normalize(-position));
            foreach (var (t, track, fwd) in turning) t.localRotation = track == StationModels.Track.Dish ? Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, sun, 0.9f).normalized) : Vector3.Cross(fwd, sun).sqrMagnitude > 1e-3f ? Quaternion.LookRotation(fwd, sun) : t.localRotation;
        }

        public Vector3 Point(Vector3 local) => transform.TransformPoint(local);
        public Vector3 Up => rotation * Vector3.up;

        // ---- poses for docking. Ships land facing -Z; the hatch, not the hull, lines up with the tunnel. ----
        static readonly Quaternion Facing = Quaternion.Euler(0, 180, 0);
        Pose At(Vector3 local) => new Pose(Point(local), rotation * Facing);
        static Vector3 PadPoint(ShipDefinition d) => StationModels.PadCenter + new Vector3(0, 0, d.hatchPosition.z - 0.55f);
        /// <summary>Where a ship's origin rests when docked.</summary>
        public Pose DockPose(ShipDefinition d) => At(PadPoint(d) + Vector3.up * d.landedHeight);
        public Pose HoverPose(ShipDefinition d) => At(PadPoint(d) + Vector3.up * 9);
        public Pose HoldPose => At(assembly.hold);

        /// <summary>Surface sites are approached through a gate high above the pad; stations directly.</summary>
        public const double GateHeight = 37000;
        public double3 Gate => OnSurface ? position + (double3)(float3)Up * GateHeight : position;
    }
}
