using System;
using UnityEngine;

namespace HumanityScattered.Data
{
    /// <summary>The canonical map: Sol and ten nearby systems. Only systems with a definition can be visited so far.</summary>
    [CreateAssetMenu(menuName = "Humanity Scattered/Star catalogue")]
    public sealed class StarCatalogue : ScriptableObject
    {
        [Serializable] public struct Entry { public string displayName; public AstronomicalData astronomy; [TextArea] public string planets; public StarSystemDefinition system; }
        public Entry[] entries;
    }
}
