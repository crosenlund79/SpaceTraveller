using System.Collections.Generic;
using UnityEngine;

namespace HumanityScattered.Audio
{
    /// <summary>
    /// Speech, one line at a time: ready for the companion, silent until lines are recorded. A line is a sound of the bank
    /// named "voice." plus its id, on the voice bus. Everything else steps back while somebody speaks.
    /// </summary>
    public sealed class VoiceChannel
    {
        struct Line { public string id; public int priority; public float until; }
        readonly AudioDirector audio; readonly List<Line> queue = new List<Line>(); AudioDirector.Handle now; float ends; int speaking;
        public float Duck { get; private set; } public bool Speaking => GameClock.Now < ends; public int Waiting => queue.Count; public string LastAsked { get; private set; }

        public VoiceChannel(AudioDirector a) { audio = a; }

        /// <summary>Asks for a line. A more important one interrupts; an equal one waits its turn, but not longer than it stays relevant.</summary>
        public bool Say(string id, int priority = 0, float relevantFor = 6)
        {
            LastAsked = id; if (!audio.Has("voice." + id)) return false; if (Speaking && priority > speaking) { now.Stop(0.12f); ends = 0; queue.Clear(); }
            queue.Add(new Line { id = id, priority = priority, until = GameClock.Now + relevantFor }); return true;
        }

        /// <summary>Ends what is being said, for a line that cannot wait.</summary>
        public void Stop() { queue.Clear(); if (!Speaking) return; now.Stop(0.12f); ends = 0; }

        public void Tick(float dt)
        {
            Duck = Mathf.MoveTowards(Duck, Speaking ? 1 : 0, dt * (Speaking ? 6 : 1.6f)); queue.RemoveAll(l => GameClock.Now > l.until); if (Speaking || queue.Count == 0) return;
            int best = 0; for (int i = 1; i < queue.Count; i++) if (queue[i].priority > queue[best].priority) best = i; var line = queue[best]; queue.RemoveAt(best); now = audio.Play("voice." + line.id); speaking = line.priority; ends = GameClock.Now + audio.Seconds("voice." + line.id);
        }
    }

    /// <summary>
    /// Music by situation, with cross-fades. The cues are data in the sound bank. Only the drone of M001 exists; ports and
    /// folded space are left without music on purpose.
    /// </summary>
    public sealed class MusicDirector
    {
        readonly AudioDirector audio; readonly Dictionary<string, AudioDirector.Loop> loops = new Dictionary<string, AudioDirector.Loop>(); float held; MusicContext want;
        public MusicContext Context { get; private set; } = MusicContext.Title; public string Current { get; private set; } = "";

        public MusicDirector(AudioDirector a) { audio = a; foreach (var c in a.Bank.music) if (!string.IsNullOrEmpty(c.sound) && !loops.ContainsKey(c.sound)) loops[c.sound] = a.AddLoop(c.sound); }

        public static MusicContext Situation(bool started, bool inFold, bool ashore, bool cruising) => !started ? MusicContext.Title : inFold ? MusicContext.Fold : ashore ? MusicContext.Port : cruising ? MusicContext.Cruise : MusicContext.Space;

        public void Tick(Game g, float dt)
        {
            var c = Situation(g.Started, g.fold.State >= Ships.FoldState.Charging, g.Ashore, g.ship.cruise == Ships.CruiseState.Active); held = c == want ? held + dt : 0; want = c; if (held > 1.5f || c == MusicContext.Fold) Context = c; // a glance through the door does not change the music
            var cue = System.Array.Find(audio.Bank.music, m => m.context == Context); Current = cue.sound ?? ""; foreach (var l in loops) { float speed = 1 / Mathf.Max(0.5f, cue.fade); l.Value.rise = l.Value.fall = speed; l.Value.Set(l.Key == Current ? cue.volume : 0); }
        }
    }
}
