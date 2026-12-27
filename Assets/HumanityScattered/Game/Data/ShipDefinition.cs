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
        [Header("Combat")] [Tooltip("Hull integrity before armour")] public float hullPoints = 400;
        [Header("Large ships")] [Tooltip("Hull put together from sections; hullModel stays empty")] public PropPlacement[] sections = new PropPlacement[0]; public bool Capital => hullClass == HullClass.Frigate || hullClass == HullClass.Cruiser || hullClass == HullClass.Capital;
        [Header("Interior")]
        public Vector3 seatPosition, pilotEye, standUpPosition, wakePosition; public float wakeYaw;
        public Vector3 hatchPosition; public DoorPlacement[] doors; public PropPlacement[] props;
        public Vector3 lightSwitch, bunk;
        [Tooltip("Height of the deck origin above the ground when resting on its skids")] public float landedHeight = 1.44f;
        [Tooltip("Moves the shared instrument panel into this ship's cockpit")] public Vector3 dashOffset;
        [Header("Zones along the hull, for sound: from z, to z")] public Vector2 cockpitZone, cabinZone, cargoZone, reactorZone;
        [Header("Trade")] public int cargoCapacity = 16; [TextArea] public string description; [Tooltip("Credits at a ship broker")] public int price;
        [Tooltip("What the hull adds to mining: steadier mounts and an ore crusher. 1: nothing")] public float miningBonus = 1; [TextArea] public string purpose;
        [Tooltip("Share of its signature that leaves the hull. 0 or 1: an ordinary hull")] public float stealth = 1; [Tooltip("Layout of the rooms behind the boarding ports, see InteriorKit. Empty: nobody can board")] public string interior = "";
        [Tooltip("Where cargo is shown in the hold; empty: not shown")] public Vector3[] cargoSlots = new Vector3[0];
        [Header("Outside")] public float chaseDistance = 25; public JetPoint[] jets = new JetPoint[0]; public LampPoint[] lamps = new LampPoint[0];
        [Header("Sound")] public HumanityScattered.Audio.ShipSoundDefinition sound;
        public Vector3 engineLight, muzzleLight, headLight; public string markings;

        public int FindMount(string mountId) => Array.FindIndex(mounts, m => m.id == mountId);
    }
}
