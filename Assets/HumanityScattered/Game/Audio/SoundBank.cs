using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Audio;

namespace HumanityScattered.Audio
{
    /// <summary>Mixer groups. The numeric value is the index in <see cref="SoundBank.groups"/>.</summary>
    public enum Bus { Hull, Inside, Outside, Interface, Rooms, World, Voice, Music }

    /// <summary>What a room does to sound. Blended when the listener moves on.</summary>
    [Serializable]
    public struct AcousticSpace
    {
        [Tooltip("Seconds until an echo has died away")] public float decay; [Tooltip("Strength of the echo in dB; -60 is none")] public float wet; [Tooltip("0: soft walls swallow the treble, 1: bare metal")] [Range(0, 1)] public float bright;
        public AcousticSpace(float decay, float wet, float bright) { this.decay = decay; this.wet = wet; this.bright = bright; }
        public static AcousticSpace Lerp(AcousticSpace a, AcousticSpace b, float k) => new AcousticSpace(Mathf.Lerp(a.decay, b.decay, k), Mathf.Lerp(a.wet, b.wet, k), Mathf.Lerp(a.bright, b.bright, k));
    }

    public enum MusicContext { Title, Space, Cruise, Port, Fold }
    /// <summary>What music plays when. An empty sound is deliberate silence.</summary>
    [Serializable] public struct MusicCue { public MusicContext context; public string sound; [Range(0, 1)] public float volume; [Tooltip("Seconds of cross-fade when this cue takes over")] public float fade; }

    /// <summary>One line of the sound list: a set of interchangeable clips and how they are played.</summary>
    [Serializable]
    public sealed class SoundDefinition
    {
        public string id; public Bus bus; public bool loop, spatial; public float gain = 1, near = 1, far = 50, vary, every;
        [Tooltip("Generated clips. They are not in the public repository: their licence allows them only inside the game")] public AudioClip[] clips = new AudioClip[0]; [Tooltip("Synthesised clips, used where the generated ones are missing")] public AudioClip[] standIns = new AudioClip[0];
        public bool Generated => clips.Length > 0 && Array.TrueForAll(clips, c => c); public AudioClip[] Usable => Generated ? clips : Array.TrueForAll(standIns, c => c) ? standIns : new AudioClip[0];
    }

    /// <summary>
    /// Every sound of the game by name. Written by the project setup from Tools/audio/sounds.txt, which is the place to
    /// change volumes, distances and variations.
    /// </summary>
    public sealed class SoundBank : ScriptableObject
    {
        public AudioMixer mixer; [Tooltip("In the order of the Bus enum")] public AudioMixerGroup[] groups = new AudioMixerGroup[0]; public MusicCue[] music = new MusicCue[0]; public SoundDefinition[] sounds = new SoundDefinition[0];

        public struct Line { public SoundDefinition sound; public string[] fallback; public string prompt; public int takes; }

        /// <summary>Reads the sound list. Throws with the offending line, so a typing error never becomes a silent sound.</summary>
        public static List<Line> Parse(string text)
        {
            var all = new List<Line>(); var seen = new HashSet<string>(); float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            foreach (var raw in text.Split('\n'))
            {
                var l = raw.Trim(); if (l.Length == 0 || l[0] == '#') continue; var f = l.Split('|'); for (int i = 0; i < f.Length; i++) f[i] = f[i].Trim();
                try
                {
                    if (f.Length != 13) throw new FormatException("13 fields expected"); if (!seen.Add(f[0])) throw new FormatException("listed twice"); if (f[5] != "3d" && f[5] != "2d") throw new FormatException("space must be 2d or 3d");
                    var s = new SoundDefinition { id = f[0], loop = f[3] == "loop", bus = (Bus)Enum.Parse(typeof(Bus), f[4], true), spatial = f[5] == "3d", gain = Mathf.Pow(10, N(f[6]) / 20), near = N(f[7]), far = N(f[8]), vary = N(f[9]) / 100, every = N(f[10]) }; if (s.far <= s.near) throw new FormatException("far must be beyond near");
                    all.Add(new Line { sound = s, takes = int.Parse(f[1]), fallback = f[11] == "none" ? new string[0] : f[11].Split(','), prompt = f[12] });
                }
                catch (Exception e) { throw new FormatException($"Sound list: {e.Message} in: {l}"); }
            }
            return all;
        }
    }
}
