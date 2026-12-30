using System;
using UnityEngine;

namespace HumanityScattered.Data
{
    /// <summary>A station or base: where it is, what surrounds it, what the kit builds, who works there and what it trades.</summary>
    [CreateAssetMenu(menuName = "Humanity Scattered/Settlement")]
    public sealed class SettlementDefinition : ScriptableObject
    {
        public string id, displayName, shortName, kind, padName = "PAD 01"; [TextArea] public string description, administration;
        [Header("Place")] public SitePlacement placement; public CelestialBodyDefinition body;
        [Tooltip("Distance from the star, or from the planet's centre")] public double orbitKm; public float phaseDeg; public double heightKm; public Vector3 forward = Vector3.forward; public float heading;
        [Tooltip("Surface sites: angle from the point under the star. 90 is the terminator.")] public float fromSubstellarDeg;
        [Tooltip("Game hours for one orbit around the planet; 0: the sky stands still")] public float orbitHours;
        [Header("Look")] public EnvironmentProfile environment; [Tooltip("Exterior assembly, see StationModels")] public string layout; [Tooltip("Overrides the profile's kit style")] public string kitStyle; public Color tint = Color.white;
        [Header("Concourse: bays from the dock inwards")] public BayDefinition[] left, right;
        [Header("Sound")] public HumanityScattered.Audio.SoundscapeDefinition sound;
        [Header("Trade")] public MarketEntry[] market; [Range(0, 0.3f)] public float spread = 0.08f; public int marketSeed;
        [Tooltip("What the engineer and the mining office here have on the shelf")] public ModuleDefinition[] equipment = new ModuleDefinition[0];
        [Range(0.5f, 1.5f), Tooltip("What the ship broker asks, as a share of the list price. Yards are cheaper")] public float shipPrices = 1;
        public int ShipPrice(ShipDefinition d) => shipPrices <= 0 ? d.price : (int)Math.Round(d.price * shipPrices / 100) * 100;

        public string KitStyle => string.IsNullOrEmpty(kitStyle) ? environment.kitStyle : kitStyle;
        public bool Offers(ServiceKind s) => Array.Exists(left, b => b.service == s) || Array.Exists(right, b => b.service == s);
    }
}
