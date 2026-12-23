using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Data
{
    [CreateAssetMenu(menuName = "Humanity Scattered/Ship")]
    public sealed class ShipDefinition : ScriptableObject
    {
        public string id, displayName, registry; public HullClass hullClass; public string hullModel;
        public float hullMass = 24000;
        public FlightTuning flight;
        public MountPoint[] mounts;
        public Bounds[] collision;
        [Header("Interior")]
        public Vector3 seatPosition, pilotEye, standUpPosition, wakePosition; public float wakeYaw;
        public Vector3 hatchPosition; public DoorPlacement[] doors; public PropPlacement[] props;
        [Tooltip("Height of the deck origin above the ground when resting on its skids")] public float landedHeight = 1.44f;

        public int FindMount(string mountId) => Array.FindIndex(mounts, m => m.id == mountId);
    }
}
