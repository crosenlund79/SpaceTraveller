using System;
using System.Collections.Generic;
using System.Linq;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Audio
{
    /// <summary>How much a line matters. The order is the order in which one ends another.</summary>
    public enum Urgency { Remark, Info, Important, Warning }

    /// <summary>One thing the companion can say. The id never changes: recordings and saved games know the line by it.</summary>
    public sealed class DialogueLine { public string id, text, performance; public DialogueEvent of; }

    /// <summary>Something that happens in the game, and the different ways to put it.</summary>
    public sealed class DialogueEvent { public string id, category; public Urgency urgency; public float cooldown; public readonly List<DialogueLine> lines = new List<DialogueLine>(); }

    /// <summary>All lines of the companion, read from Data/Dialogue/companion.txt. The format is explained at the top of that file.</summary>
    public sealed class DialogueCatalogue
    {
        public readonly List<DialogueEvent> events = new List<DialogueEvent>(); readonly Dictionary<string, DialogueEvent> byId = new Dictionary<string, DialogueEvent>();
        public DialogueEvent Find(string id) => byId.TryGetValue(id, out var e) ? e : null; public IEnumerable<DialogueLine> Lines => events.SelectMany(e => e.lines);

        public static DialogueCatalogue Parse(string text)
        {
            var c = new DialogueCatalogue(); DialogueEvent e = null; int n = 0; foreach (var raw in text.Split('\n'))
            {
                n++; string l = raw.Trim(); if (l == "" || l[0] == '#') continue; Exception Bad(string why) => new FormatException($"Dialogue, line {n}: {why}: {l}"); var f = l.TrimStart('@').Split('|').Select(x => x.Trim()).ToArray();
                if (l[0] == '@')
                {
                    if (f.Length != 4 || !Enum.TryParse(f[2], true, out Urgency u) || !float.TryParse(f[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float cool) || cool < 0) throw Bad("an event is '@ id | category | urgency | seconds'"); e = new DialogueEvent { id = f[0], category = f[1], urgency = u, cooldown = cool }; if (f[0] == "" || c.byId.ContainsKey(f[0])) throw Bad("this event exists already"); c.byId[f[0]] = e; c.events.Add(e); continue;
                }
                if (e == null || f.Length != 3 || !int.TryParse(f[0], out int k) || k < 1 || f[1] == "" || f[2] == "") throw Bad("a line is 'number | text | performance'"); string id = e.id + "." + k; if (e.lines.Exists(x => x.id == id)) throw Bad("this number is taken"); e.lines.Add(new DialogueLine { id = id, text = f[1], performance = f[2], of = e });
            }
            foreach (var x in c.events) if (x.lines.Count == 0) throw new FormatException("Dialogue: nothing to say for " + x.id); return c;
        }
    }

    /// <summary>
    /// Decides what the companion says and when it holds its tongue. Warnings end everything else, remarks wait for a quiet
    /// moment, nothing is repeated while there is something else to say. It only knows ids and seconds, so it can be tested.
    /// </summary>
    public sealed class DialogueDirector
    {
        /// <summary>By COMPANION TALKS, from "only if needed" to "often": seconds of silence before a remark, before the next comment, and how much longer or shorter an event rests.</summary>
        static readonly float[] RemarkGap = { float.PositiveInfinity, 300, 130, 55 }, InfoGap = { float.PositiveInfinity, 25, 8, 3 }, Rest = { 1, 2, 1, 0.5f };
        /// <summary>After something serious nobody wants a joke.</summary>
        public const float Sober = 25;
        /// <summary>Seconds a line may wait for the one before it. Later it would be about something that is over.</summary>
        const float WaitImportant = 6, WaitInfo = 2.5f;

        readonly DialogueCatalogue catalogue; readonly List<string> heard; readonly Func<DialogueLine, float> length; readonly Dictionary<string, float> last = new Dictionary<string, float>(); Random random;
        DialogueEvent waiting; float waitsUntil, ends = -999, lastSerious = -999;
        /// <summary>The line being said now, or the one said last.</summary>
        public DialogueLine Current { get; private set; } public float Ends => ends; public bool Speaking(float now) => now < ends; public int Spoken { get; private set; }

        /// <param name="heard">ids of lines spoken before, newest last; kept in the saved game</param>
        /// <param name="length">seconds a line takes: of its recording, or of reading it</param>
        public DialogueDirector(DialogueCatalogue catalogue, List<string> heard, Func<DialogueLine, float> length, uint seed = 1) { this.catalogue = catalogue; this.heard = heard; this.length = length; random = new Random(seed | 1); }

        /// <summary>Something has happened. Returns the line to say now, or null: nothing to say, not now, or a moment later.</summary>
        /// <param name="chatter">0 only if needed .. 3 often</param> <param name="calm">nothing going on that a remark would disturb</param>
        public DialogueLine Happened(string id, float now, int chatter, bool calm)
        {
            var e = catalogue.Find(id); if (e == null) return null; chatter = Math.Max(0, Math.Min(3, chatter)); if (last.TryGetValue(id, out float t) && now - t < e.cooldown * (e.urgency < Urgency.Important ? Rest[chatter] : 1)) return null; bool busy = Speaking(now);
            switch (e.urgency)
            {
                case Urgency.Remark: return busy || !calm || waiting != null || now - ends < RemarkGap[chatter] || now - lastSerious < Sober ? null : Start(e, now);
                case Urgency.Info: if (chatter == 0) return null; if (busy) { Wait(e, now + WaitInfo); return null; } return now - ends < InfoGap[chatter] && Current != null ? null : Start(e, now);
                default: if (busy && Current.of.urgency >= e.urgency) { Wait(e, now + WaitImportant); return null; } return Start(e, now);
            }
        }

        void Wait(DialogueEvent e, float until) { if (waiting != null && waiting.urgency > e.urgency) return; waiting = e; waitsUntil = until; }
        /// <summary>Call every frame: a line that had to wait, once the way is free and it is still true.</summary>
        public DialogueLine Tick(float now) { if (waiting == null || Speaking(now)) return null; var e = waiting; waiting = null; return now > waitsUntil ? null : Start(e, now); }
        public void Hush() { waiting = null; ends = -999; }

        DialogueLine Start(DialogueEvent e, float now)
        {
            if (waiting != null && waiting.urgency <= e.urgency) waiting = null; var line = Pick(e); Current = line; ends = now + length(line); last[e.id] = now; if (e.urgency >= Urgency.Important) lastSerious = ends; heard.Remove(line.id); heard.Add(line.id); Spoken++; return line;
        }

        /// <summary>One the player has never heard, or else the one heard longest ago.</summary>
        DialogueLine Pick(DialogueEvent e) { var fresh = e.lines.Where(l => !heard.Contains(l.id)).ToList(); return fresh.Count > 0 ? fresh[random.NextInt(fresh.Count)] : e.lines.OrderBy(l => heard.IndexOf(l.id)).First(); }

        /// <summary>Seconds to read a line in peace.</summary>
        public static float Reading(string text) => 1.4f + text.Length * 0.058f;
    }
}
