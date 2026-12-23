using System;
using UnityEngine;

namespace HumanityScattered.Data
{
    public enum EnvironmentKind { Orbital, Hot, Frozen, Barren, Temperate }
    public enum WeatherKind { None, Embers, Snow, Dust, Rain }

    [Serializable]
    public struct TerrainLook
    {
        public Color low, high, accent, rockTint; [Range(0, 1)] public float lava, frost, craters; [Range(0, 2)] public float relief; [Range(0, 1)] public float smoothness; public float seed; public bool volcanoes;
    }

    [Serializable]
    public struct SkyLook
    {
        [Tooltip("0: no atmosphere, black sky. 1: stars are hidden by day.")] [Range(0, 1)] public float density;
        public Color horizon, zenith, sunset; [Tooltip("Haze over distance, per kilometre")] public float haze;
    }

    /// <summary>
    /// Everything that makes the surroundings of a settlement what they are. Reusable: any site can point to any profile,
    /// and the environment lab (F5) shows each of them on the same landing ground.
    /// </summary>
    [CreateAssetMenu(menuName = "Humanity Scattered/Environment profile")]
    public sealed class EnvironmentProfile : ScriptableObject
    {
        public string id, displayName; public EnvironmentKind kind; [Tooltip("Style of the construction kit, see KitStyle")] public string kitStyle;
        public TerrainLook terrain; public SkyLook sky; public WeatherKind weather; [Range(0, 1)] public float weatherAmount; public string ambience;
        [Header("Shown in the administration office and the documentation")]
        [TextArea] public string hazards, shielding;
        [TextArea, Tooltip("What is observed")] public string known; [TextArea, Tooltip("What the game assumes")] public string assumed; [TextArea, Tooltip("What is only a visual choice")] public string styled;
    }
}
