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
        [Header("Mining")] [Tooltip("Units cut from a rock per minute; 0: not a mining tool")] public float mining; [Tooltip("Share of the cut material that reaches the hold"), Range(0, 1)] public float efficiency = 1;
    }
}
