using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Data
{
    [CreateAssetMenu(menuName = "Humanity Scattered/Module component")]
    public sealed class ComponentDefinition : ScriptableObject
    {
        public string id, displayName, slot, model; [TextArea] public string description;
        public float mass, power, heat;
        [Header("Weapon")] public WeaponKind weapon; public Vector3[] muzzles;
        public float shotsPerSecond, projectileSpeed, range; public Color tracer;
        [Header("Combat")] [Tooltip("Damage of one round, or of one second of beam")] public float damage; [Tooltip("Largest random error in degrees")] public float spread = 0.12f; [Tooltip("Taken from the weapon capacitor per round, or per second of beam")] public float energy;
        [Tooltip("How well it works against shields and against bare hull")] public float shieldFactor = 1; public float hullFactor = 1; [Tooltip("Size of the tracer and of the hit")] public float calibre = 1; public string sound = "";
        [Header("Mining")] [Tooltip("Units cut from a rock per minute; 0: not a mining tool")] public float mining; [Tooltip("Share of the cut material that reaches the hold"), Range(0, 1)] public float efficiency = 1;
    }
}
