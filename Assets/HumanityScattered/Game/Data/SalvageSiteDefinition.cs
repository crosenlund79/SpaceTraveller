using UnityEngine;

namespace HumanityScattered.Data
{
    /// <summary>None: an ordinary wreck. The others are discoveries, see Economy/Discoveries.cs.</summary>
    public enum DiscoveryKind { None, Transmission, Cache, Facility, Derelict }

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
        [Tooltip("Game hours until drifting debris has gathered here again. 0: never")] public float restockHours = 72; public int seed;
        [Header("Discoveries")] public DiscoveryKind discovery; [Tooltip("No scanner hears it; only another place names it")] public bool hidden;
        [Tooltip("A hull with a boarding port and rooms behind it")] public ShipDefinition vessel; [Tooltip("What lies in its cradle. Empty: nothing")] public ModuleDefinition prize;
        [Tooltip("What a scan of a transmission, or the records inside, say")] public string logTitle; [TextArea(4, 12)] public string log; [Tooltip("The place the log names")] public SalvageSiteDefinition leadsTo; [Tooltip("The port where a request without a sender is to be delivered. Empty: it asks for nothing")] public SettlementDefinition request;
    }
}
