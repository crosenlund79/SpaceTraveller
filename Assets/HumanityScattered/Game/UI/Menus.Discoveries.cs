using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>Journal page with the places the player has found and the logs copied there.</summary>
    public sealed partial class Menus
    {
        string placePick = ""; public string PlaceText { get; private set; } = "";
        static Color PlaceColour(DiscoveryKind k) => k switch { DiscoveryKind.Transmission => Tone.Info, DiscoveryKind.Cache => Tone.Accent, DiscoveryKind.Facility => TierColour(EquipmentTier.Anomaly), _ => Tone.Dim };

        void Places(RectTransform b)
        {
            var list = Discoveries.List(g.save, g.assets); PlaceText = ""; if (list.Count == 0) { Para(b, "Nothing yet.\n\nNot every place is on the chart. A survey [R] hears metal and signals from far away, and some signals are heard without one. Fly there, scan what you find, and read what it says. What you learn is written down here.", 4, -10, 900, 240, 22); return; }
            var sel = list.Find(p => p.site.id == placePick); if (!sel.site) sel = list[list.Count - 1]; float y = 0; foreach (var (site, system) in list)
            {
                var d = site; var t = Row(b, 0, y, 560, 58, site == sel.site, () => { placePick = d.id; journalFill(); }); Ui.Place(Ui.Box(t, PlaceColour(site.discovery)), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 58)); In(t, site.displayName, 18, 12, 380, 20, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading); In(t, Discoveries.Name(site.discovery) + "  /  " + system.displayName.ToUpperInvariant(), 18, -13, 440, 14, Tone.Dim); bool read = Discoveries.Read(g.save, site); In(t, read ? "READ" : string.IsNullOrEmpty(site.log) ? "" : "NOT READ", 420, 0, 126, 15, read ? Tone.Good : Tone.Accent, TextAnchor.MiddleRight, Ui.Face.Heading); y -= 63;
            }
            Cell(b, $"{list.Count} OF AN UNKNOWN NUMBER", 14, y - 8, 540, 16, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); var s = sel.site; var p = Ui.Place(Ui.Box(b, new Color(0.07f, 0.10f, 0.12f, 0.95f)), new Vector2(0, 1), new Vector2(580, 0), new Vector2(788, 634)).transform; Ui.Place(Ui.Box(p, PlaceColour(s.discovery)), new Vector2(0, 1), Vector2.zero, new Vector2(788, 3));
            Cell(p, s.displayName.ToUpperInvariant(), 24, -18, 740, 30, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold); Cell(p, Discoveries.Name(s.discovery) + "  /  " + sel.system.displayName.ToUpperInvariant(), 24, -52, 740, 16, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); Para(p, s.description, 24, -84, 740, 80, 18).color = Tone.Dim;
            bool has = Discoveries.Read(g.save, s); PlaceText = has ? s.log : ""; if (has) { Title(p, s.logTitle, 24, -168, 740); Para(p, s.log, 24, -198, 740, 330, 19); } else if (!string.IsNullOrEmpty(s.log)) Para(p, s.vessel ? "Something in there may still have a record. There is a boarding port." : "It is saying something. Scan it from close by [R].", 24, -170, 740, 80, 19).color = Tone.Accent;
            var c = Discoveries.Request(g.save, g.assets, s); if (c != null) Do(p, $"TAKE THE REQUEST: {c.reward:#,0} CREDITS, NO SENDER", 24, -560, 480, () => { var r = g.AcceptRequest(s); g.audioDirector.Play(r == ContractResult.Ok ? "ui.trade" : "ui.deny"); if (r == ContractResult.Ok) ShowJournal(true, 0); else g.hud.Message(Contracts.Explain(r).ToUpperInvariant()); });
            var w = g.world ? g.world.wrecks.Find(x => x.def == s && x.Known) : null; if (w) Do(p, "SET COURSE", 520, -560, 244, () => { g.SetTarget(w.target); g.audioDirector.Play("ui.ok"); });
        }
    }
}
