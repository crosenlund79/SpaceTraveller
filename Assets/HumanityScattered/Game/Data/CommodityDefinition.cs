using UnityEngine;

namespace HumanityScattered.Data
{
    /// <summary>Something that can be traded. One unit takes one place in any hold.</summary>
    [CreateAssetMenu(menuName = "Humanity Scattered/Commodity")]
    public sealed class CommodityDefinition : ScriptableObject
    {
        public string id, displayName, unit; public float basePrice; [Tooltip("Kilograms per unit; a full hold makes the ship heavier")] public float mass = 250;
        [TextArea] public string description; [Tooltip("Voxel model shown in the hold")] public string model; public Color color = Color.white;
    }
}
