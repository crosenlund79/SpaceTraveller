using System;
using UnityEngine;

namespace HumanityScattered.Audio
{
    /// <summary>A sound that happens now and then in a settlement.</summary>
    [Serializable]
    public struct SoundEvent
    {
        public string sound; [Tooltip("Seconds between two of them: shortest, longest")] public Vector2 every; [Tooltip("True: far away behind walls. False: somewhere in the hall")] public bool distant; [Range(0, 1.5f)] public float volume;
    }

    /// <summary>The acoustic identity of a settlement.</summary>
    [CreateAssetMenu(menuName = "Humanity Scattered/Soundscape")]
    public sealed class SoundscapeDefinition : ScriptableObject
    {
        [Tooltip("Continuous ambience of the hall")] public string bed; [Tooltip("Machine in every utility bay")] public string machine; public SoundEvent[] events = new SoundEvent[0]; public AcousticSpace hall;
        [Tooltip("The place seen from space")] public string exterior = "world.station"; public float exteriorPitch = 1; [Range(0, 1.5f)] public float exteriorVolume = 1;
    }
}
