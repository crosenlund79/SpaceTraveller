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
    }
}
