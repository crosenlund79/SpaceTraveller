using UnityEngine;

namespace HumanityScattered.Data
{
    /// <summary>
    /// A wreck or debris field: where it drifts, what is left of it and what can be recovered. Nothing in the code knows a
    /// particular wreck; a new one is a new asset in the system's list.
    /// </summary>
    [CreateAssetMenu(menuName = "Humanity Scattered/Salvage site")]
    public sealed class SalvageSiteDefinition : ScriptableObject
    {
        public string id, displayName, kind = "WRECK"; [TextArea] public string description;
        [Header("Place: relative to a body, or to the system's first settlement when empty")] public CelestialBodyDefinition body; public Vector3 offsetKm; public Vector3 euler;
        [Tooltip("Metres around the centre that belong to the site")] public float radius = 120;
        [Tooltip("A better scanner hears it from further away: this is multiplied with the scanner's signal reach")] public float signal = 1;
        public WreckPiece[] pieces = new WreckPiece[0]; public SalvageItem[] items = new SalvageItem[0];
        [Tooltip("Game hours until drifting debris has gathered here again")] public float restockHours = 72; public int seed;
    }
}
