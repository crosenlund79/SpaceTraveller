using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Audio;
using HumanityScattered.Combat;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered
{
    /// <summary>
    /// The companion's voice. The game reports what happens; the director decides whether something is said about it. All
    /// lines are in Data/Dialogue/companion.txt, nothing is made up at run time and nothing needs a connection.
    /// </summary>
    public sealed partial class Game
    {
        [System.NonSerialized] public DialogueCatalogue lines; [System.NonSerialized] public DialogueDirector director; float nextThought, foesGone, scolded; bool fighting, wasOutside;

        void InitCompanion()
        {
            lines = DialogueCatalogue.Parse(assets.dialogue.text); foreach (var c in assets.voiceLines) if (c) audioDirector.Register(new SoundDefinition { id = "voice." + c.name, bus = Bus.Voice, standIns = new[] { c } });
            director = new DialogueDirector(lines, save.heard, l => audioDirector.Has("voice." + l.id) ? audioDirector.Seconds("voice." + l.id) + 0.3f : DialogueDirector.Reading(l.text), (uint)save.heard.Count * 7919 + (uint)(save.clock * 100) + 1);
        }

        /// <summary>The companion comments on something, if it has something to say and this is the moment for it.</summary>
        public DialogueLine Speak(string happened) { if (director == null || !Started) return null; var l = director.Happened(happened, GameClock.Now, settings.chatter, Calm); if (l != null) Utter(l); return l; }

        /// <summary>The companion reports something: the facts as a message, and in its own words if it has any for this.</summary>
        public void Companion(string line, string text, float seconds = 4.5f, int priority = 0) { var l = Speak(line); hud.Message((l != null && settings.subtitles ? "" : "COMPANION: ") + text, seconds); }

        /// <summary>What is said on arrival: something about the place the first time, and after that that we are through.</summary>
        public static string Welcome(string system, List<string> heard)
        {
            string e = system switch { "sol" => "there_sol", "alphacen" => "there_proxima", "barnard" => "there_barnard", "lalande" => "there_lalande", "gliese887" => "there_foundry", "gliese1061" => "there_garden", "yzceti" => "there_flares", "teegarden" => "there_remote", "wolf1061" => "there_claims", "gliese687" => "there_farlight", "gliese876" => "there_clouds", _ => "fold_arrived" }; return heard.Contains(e + ".1") ? "fold_arrived" : e;
        }

        void Utter(DialogueLine l) { audioDirector.voice.Stop(); audioDirector.voice.Say(l.id, (int)l.of.urgency); hud.Subtitle(l.text, director.Ends, l.of.urgency); }

        /// <summary>Nothing going on that a remark would disturb.</summary>
        public bool Calm => Started && !Paused && !busy && !Down && !fighting && !menus.NeedsCursor && !Ashore && !boarding.Busy && hud.FadeLevel < 0.1f && !docking.InTransit && (fold.State == FoldState.Idle || fold.InTunnel) && hiding.State == Alertness.Undetected && fighter.Body.HullShare > 0.35f && !tools.Working;

        void TickCompanion()
        {
            float now = GameClock.Now; if (!worldReady && !fold.InTunnel) return; var l = director.Tick(now); if (l != null) Utter(l); if (now < nextThought) return; nextThought = now + 1;
            bool foes = !Down && traffic.near.Any(v => v.Alive && v.foe == fighter); if (foes) { foesGone = now; if (!fighting) { fighting = true; Speak("combat_start"); } } else if (fighting && now - foesGone > 6) { fighting = false; if (!Down) Speak("combat_over"); }
            bool outside = Ashore; if (wasOutside && !outside && !seated && Docked) Speak("back_aboard"); wasOutside = outside; if (ship.cruise == CruiseState.Active && field.InBelt(ship.WorldPosition) > 0.3f && field.viewScale > 0.3f) Speak("cruise_rocks");
            if (Calm) Speak(Thought());
        }

        /// <summary>What crosses its mind here and now. Most of the time nothing: the director keeps remarks rare.</summary>
        string Thought()
        {
            float r = UnityEngine.Random.value; if (fold.InTunnel) return "idle_fold"; if (r < 0.10f && HasAnomaly) return "anomaly_idle"; if (r < 0.14f && fighter.Body.HullShare < 0.8f) return "idle_damaged"; if (r < 0.17f && save.credits < 400) return "idle_poor"; if (r < 0.17f && save.credits > 100000) return "idle_rich";
            return !seated && r > 0.4f ? "idle_aboard" : Docked ? "idle_dock" : ship.cruise == CruiseState.Active ? "idle_cruise" : field.InBelt(ship.WorldPosition) > 0.35f ? "idle_belt" : "idle_space";
        }

        /// <summary>A hazard, with the reason on the display and, now and then, a word about it.</summary>
        void Hazard(string line, string why) { hud.Message(why, 2); if (GameClock.Now < scolded) return; scolded = GameClock.Now + 4; Speak(line); }
    }
}
