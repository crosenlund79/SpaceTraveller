using UnityEngine;

namespace HumanityScattered
{
    /// <summary>
    /// Time for everything that also runs while the game is paused: fades, messages, voices. Normally that is Unity's
    /// unscaled time. An automated playtest can ask for simulated time instead: every frame is then the same fixed step,
    /// however long it took to compute, and frames follow each other as fast as the computer manages. Time.timeScale
    /// stays 1 and no step is ever longer than at 30 frames a second, so flight, collisions and crews behave as they
    /// always do. While something loads in the background, frames keep to real time: loading must not take
    /// longer for the game than it would for a player.
    /// </summary>
    public static class GameClock
    {
        /// <summary>Seconds of game per frame, or 0 when the game runs in real time.</summary>
        public static float Step { get; private set; } /// <summary>How many times real time at most. 0: as fast as possible.</summary>
        public static float Speed { get; private set; } public static bool Simulated => Step > 0;
        static double passed; static int counted; static int loading, pace;

        public static float Now => Simulated ? (float)(passed + (Time.frameCount - counted) * (double)Step) : Time.unscaledTime;
        public static float Delta => Simulated ? Step : Time.unscaledDeltaTime;

        /// <summary>For automated playtests only. drawEvery: draw one frame in so many.</summary>
        public static void Simulate(float step, float speed, int drawEvery)
        {
            passed = Now; counted = Time.frameCount; Step = Mathf.Clamp(step, 1 / 240f, 0.05f); Speed = Mathf.Max(0, speed); Time.captureDeltaTime = Step; UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = Mathf.Max(1, drawEvery); loading = 0; pace = -2;
        }
        /// <summary>Between these two calls something is loaded by other threads.</summary>
        public static void LoadBegins() => loading++;
        public static void LoadEnds() => loading = Mathf.Max(0, loading - 1);
        /// <summary>Once per frame. held: the game itself is waiting, for example for another star system.</summary>
        public static void Pace(bool held)
        {
            if (!Simulated) return; int want = held || loading > 0 ? Mathf.RoundToInt(1 / Step) : Speed > 0 ? Mathf.Max(1, Mathf.RoundToInt(Speed / Step)) : -1; if (want != pace) { pace = want; Application.targetFrameRate = want; }
        }
    }
}
