using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Data
{
    [CreateAssetMenu(menuName = "Humanity Scattered/Module")]
    public sealed class ModuleDefinition : ScriptableObject
    {
        public string id, displayName; public MountType type; public MountSize size; public ModuleRole role;
        [TextArea] public string description;
        [Header("Engineering")] public float mass; public float power; public float heat; public float signature;
        [Header("Function")] public float thrust;
        public ModulePart[] parts;
        public ComponentDefinition[] defaultComponents;
    }
}
