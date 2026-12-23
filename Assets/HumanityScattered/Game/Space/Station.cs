using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Models;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Space
{
    /// <summary>The mining outpost: a floating-origin anchor that assembles the module layout.</summary>
    public sealed class Station : MonoBehaviour
    {
        public SiteDefinition site; public double3 position; public Quaternion rotation;
        public Transform ring, gangway; public readonly List<Transform> beacons = new List<Transform>();
        public float gangwayExtend; // 0 retracted, 1 against the hatch
        const float GangwayOut = 2.32f, GangwayIn = 8.45f;
        const float RockScale = 64;
        public static readonly Vector3 RockCenter = new Vector3(0, -108, 0);

        public static readonly string[] ModelIds = { "st_core", "st_pad", "st_truss", "st_silo", "st_refinery", "st_ring", "st_spoke", "st_radiator", "st_rig", "st_container", "st_mast", "st_gangway", "st_anchor_rock" };

        public void Build(SiteDefinition s, double3 pos, Quaternion rot, GameAssets assets, Material rockMaterial)
        {
            site = s; position = pos; rotation = rot;
            ring = new GameObject("Habitat ring").transform; ring.SetParent(transform, false); ring.localPosition = new Vector3(0, StationModels.RingHeight, 0);
            ring.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            foreach (var p in StationModels.Layout()) Place(p.model, p.ring ? ring : transform, p.position, p.euler, p.collide, null);
            // Legs from the core down to the captured rock, and booms carrying the drill rigs.
            Place("st_truss", transform, new Vector3(0, -34, 0), new Vector3(90, 0, 0), true, null); Place("st_truss", transform, new Vector3(0, -50, 0), new Vector3(90, 0, 0), true, null);
            Place("st_truss", transform, new Vector3(0, -40, 0), new Vector3(0, 52, 0), true, null); Place("st_truss", transform, new Vector3(0, -40, 0), new Vector3(0, -68, 0), true, null); Place("st_truss", transform, new Vector3(0, -40, 0), new Vector3(0, 173, 0), true, null);
            var rock = Place("st_anchor_rock", transform, RockCenter, Vector3.zero, true, rockMaterial); rock.transform.localScale = Vector3.one * RockScale;
            gangway = Place("st_gangway", transform, Vector3.zero, Vector3.zero, false, null).transform;
            foreach (var b in new[] { new Vector3(0, 63.6f, 0), new Vector3(-6, 11.4f, -31), new Vector3(-47, 1.4f, 7.5f), new Vector3(-47, 1.4f, -7.5f), new Vector3(13, 0.9f, 73), new Vector3(-13, 0.9f, 73) })
            { var t = new GameObject("Beacon").transform; t.SetParent(transform, false); t.localPosition = b; beacons.Add(t); }
            Tick(0);
        }

        GameObject Place(string model, Transform parent, Vector3 pos, Vector3 euler, bool collide, Material mat)
        {
            var go = ModelLibrary.Spawn(model, parent, mat); go.transform.localPosition = pos; go.transform.localEulerAngles = euler;
            if (collide)
                foreach (var m in ModelLibrary.Model(model, ModelLibrary.CollisionLod(model)).chunks) go.AddComponent<MeshCollider>().sharedMesh = m;
            return go;
        }

        public void Tick(float dt)
        {
            transform.SetPositionAndRotation(WorldSpace.ToLocal(position), rotation);
            bool near = transform.position.sqrMagnitude < 60000f * 60000f;
            if (gameObject.activeSelf != near) gameObject.SetActive(near);
            ring.localRotation *= Quaternion.Euler(0, 2.5f * dt, 0);
            float x = Mathf.Lerp(GangwayIn, GangwayOut, gangwayExtend);
            // The ship's hatch is 0.55 m forward of its origin; docked ships face -Z, so that is -0.55 here.
            gangway.localPosition = StationModels.PadCenter + new Vector3(x, 1.44f, -0.55f);
        }

        public Vector3 Point(Vector3 local) => transform.TransformPoint(local);

        /// <summary>Where a ship's origin rests when docked.</summary>
        public Pose DockPose(float landedHeight) => new Pose(Point(StationModels.PadCenter + Vector3.up * landedHeight), rotation * Quaternion.Euler(0, 180, 0));
        public Pose HoverPose => new Pose(Point(StationModels.PadCenter + Vector3.up * 9), rotation * Quaternion.Euler(0, 180, 0));
        public Pose HoldPose => new Pose(Point(StationModels.HoldPoint), rotation * Quaternion.Euler(0, 180, 0));
    }
}
