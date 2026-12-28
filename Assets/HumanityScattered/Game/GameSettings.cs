using System.IO;
using UnityEngine;

namespace HumanityScattered
{
    public enum Quality { Low, Medium, High }

    /// <summary>Player preferences, stored as JSON beside the save data.</summary>
    [System.Serializable]
    public sealed class GameSettings
    {
        public Quality quality = Quality.High; public int msaa = 4, shadows = 1; public bool bloom = true, vsync = true, invert; public float renderScale = 1, fov = 68, sensitivity = 1, centring = 0.55f, shake = 1, master = 1, effects = 0.9f, ambience = 0.9f, voice = 1, music = 0.5f;
        /// <summary>The companion, since M008: written lines, and how often it speaks without need (0 never .. 3 often).</summary>
        public bool subtitles = true; public int chatter = 2;
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "settings.json");

        public static GameSettings Load()
        {
            try { if (File.Exists(Path)) return JsonUtility.FromJson<GameSettings>(File.ReadAllText(Path)) ?? new GameSettings(); }
            catch (System.Exception e) { Debug.LogWarning("Settings could not be read, using defaults: " + e.Message); }
            return ForThisMachine();
        }

        /// <summary>What a player gets on first start: Medium on graphics cards with little memory, otherwise High.</summary>
        public static GameSettings ForThisMachine() { var s = new GameSettings(); if (SystemInfo.graphicsMemorySize < 3000) s.SetPreset(Quality.Medium); return s; }

        public void Save() { try { File.WriteAllText(Path, JsonUtility.ToJson(this, true)); } catch (System.Exception e) { Debug.LogWarning("Settings not saved: " + e.Message); } }

        public void SetPreset(Quality q)
        {
            quality = q; msaa = q == Quality.Low ? 1 : q == Quality.Medium ? 2 : 4; shadows = q == Quality.High ? 2 : 1; bloom = q != Quality.Low; renderScale = q == Quality.Low ? 0.75f : 1;
        }
    }
}
