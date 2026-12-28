using UnityEngine;

namespace HumanityScattered.Economy
{
    /// <summary>
    /// When the next unit comes out of a rock. The laser works on all minerals at once; each one fills its own container
    /// and is stowed when that is full. Rules only: the display and the sounds follow from this.
    /// </summary>
    public static class Extraction
    {
        /// <summary>Seconds until this container is full, or infinity when nothing flows into it.</summary>
        public static float Seconds(float loose, float perSecond) => perSecond > 1e-5f ? Mathf.Max(0, 1 - loose) / perSecond : float.PositiveInfinity;
        /// <summary>The mineral that is ready first, or -1 when nothing is being cut.</summary>
        public static int Next(float[] loose, float[] perSecond, out float seconds) { int best = -1; seconds = float.PositiveInfinity; for (int i = 0; i < loose.Length; i++) { float s = Seconds(loose[i], perSecond[i]); if (s < seconds) { seconds = s; best = i; } } return best; }
        /// <summary>Rarer things ring higher, so the ear knows what came aboard.</summary>
        public static float Pitch(int mineral) => 0.84f + 0.13f * mineral;
    }
}
