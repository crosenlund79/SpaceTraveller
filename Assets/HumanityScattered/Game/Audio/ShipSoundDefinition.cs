using UnityEngine;

namespace HumanityScattered.Audio
{
    /// <summary>How a ship sounds. Two ships with different assets differ in every flight state without any code.</summary>
    [CreateAssetMenu(menuName = "Humanity Scattered/Ship sound")]
    public sealed class ShipSoundDefinition : ScriptableObject
    {
        [Header("Engine layers, sounds of the bank")] public string idle; public string thrust, strain, boost, ignite;
        [Header("Engine behaviour")] [Tooltip("Pitch at rest and at full power")] public Vector2 pitch = new Vector2(0.88f, 1.16f); [Tooltip("Share of full power gained per second")] public float spoolUp = 1.6f; [Tooltip("Share of full power lost per second")] public float spoolDown = 0.9f;
        [Header("Other systems")] public string jet; public string puff, reactor, creak, clamp; [Tooltip("Pitch of doors, clamps and landing gear: lower is heavier")] public float body = 1;
        [Header("Structure")] [Range(0, 1)] public float vibration = 0.5f; [Tooltip("Seconds between creaks when nothing happens")] public Vector2 creakEvery = new Vector2(45, 110);
        [Header("Rooms")] public AcousticSpace cockpit; public AcousticSpace cabin, hold, engineering;
    }
}
