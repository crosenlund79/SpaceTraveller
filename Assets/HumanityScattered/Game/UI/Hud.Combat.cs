using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>
    /// Fighting instruments. Colour says who somebody is: red hostile, green on our side, pale nobody's business. The picked
    /// ship has brackets, its shield and hull, and a ring to shoot at; the own ship's three bars sit left of the nose.
    /// </summary>
    public sealed partial class Hud
    {
        RectTransform fight; Text shieldText, hullText, capText, lockName, lockInfo; readonly List<Text> ships = new List<Text>(); const int ShipMarks = 12; readonly List<(Vector3 from, float until, bool hull)> hurts = new List<(Vector3, float, bool)>(); int shipsUsed; Text partName, partList; readonly System.Text.StringBuilder partText = new System.Text.StringBuilder(); /// <summary>The tactical readout as it stands on the screen.</summary>
        public string PartsText => partList.enabled ? partList.text : "";
        public static Color StanceColour(Stance s) => s == Stance.Hostile ? Tone.Bad : s == Stance.Friendly ? Tone.Good : Tone.Text;
        public int ShipsShown => shipsUsed; /// <summary>Text of the panel about the picked ship.</summary>
        public string LockText => lockInfo.enabled ? lockName.text + " " + lockInfo.text : "";

        void InitCombat()
        {
            var c = new Vector2(.5f, .5f); Text L(float y) => Ui.Place(Ui.Label(flight, "", 15, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading), c, new Vector2(-306, y), new Vector2(160, 18), new Vector2(1, .5f)); shieldText = L(-98); hullText = L(-118); capText = L(-138);
            lockName = Ui.Place(Ui.Label(flight, "", 21, Tone.Bad, TextAnchor.MiddleLeft, Ui.Face.Heading), c, new Vector2(196, -84), new Vector2(360, 26), new Vector2(0, .5f)); lockInfo = Ui.Place(Ui.Label(flight, "", 16, Tone.Dim, TextAnchor.UpperLeft, Ui.Face.Heading), c, new Vector2(196, -122), new Vector2(360, 44), new Vector2(0, 1));
            partName = Ui.Place(Ui.Label(flight, "", 15, Tone.Accent, TextAnchor.MiddleCenter, Ui.Face.Heading), c, Vector2.zero, new Vector2(320, 20)); partList = Ui.Place(Ui.Label(flight, "", 15, Tone.Dim, TextAnchor.UpperRight, Ui.Face.Body), Vector2.one, new Vector2(-40, -186), new Vector2(380, 340)); /* below the tools: in the middle it would lie on the cockpit screens */ Ui.Shadow(partName); Ui.Shadow(partList);
            for (int i = 0; i < ShipMarks; i++) ships.Add(Ui.Place(Ui.Label(flight, "", 15, Tone.Text, TextAnchor.UpperCenter, Ui.Face.Heading), c, Vector2.zero, new Vector2(240, 38), new Vector2(.5f, 1))); foreach (var t in ships.Concat(new[] { shieldText, hullText, capText, lockName, lockInfo })) Ui.Shadow(t);
        }

        /// <summary>The own ship was hit from somewhere: an arc on that side of the nose.</summary>
        public void Hurt(Vector3 from, HitResult r) { hurts.Add((from, Time.time + 0.8f, r != HitResult.Shield)); if (hurts.Count > 12) hurts.RemoveAt(0); }

        void Bar(Vector2 at, float width, float share, Color c, float h = 6) { lines.Line(at, at + Vector2.right * width, h, Tone.Line.A(0.55f)); if (share > 0.004f) lines.Line(at, at + Vector2.right * width * Mathf.Clamp01(share), h, c); }

        void TickCombat(Vector2 nose, bool away)
        {
            var me = g.fighter.Body; bool open = !g.Docked && !g.fold.Busy && !g.docking.InTransit; shieldText.enabled = hullText.enabled = capText.enabled = open && !away; var held = g.ship.WorldPosition;
            if (open && !away)
            {
                shieldText.text = me.shieldMax > 0 ? "SHIELD" : "NO SHIELD"; hullText.text = "HULL"; capText.text = "CAPACITOR"; float x = -296; Color hull = me.HullShare < 0.35f ? Tone.Bad : me.HullShare < 0.7f ? Tone.Accent : Tone.Good; Bar(new Vector2(x, -98), 100, me.ShieldShare, Tone.Info); Bar(new Vector2(x, -118), 100, me.HullShare, hull); Bar(new Vector2(x, -138), 100, me.EnergyShare, me.EnergyShare < 0.2f ? Tone.Bad : Tone.Accent); hullText.color = me.HullShare < 0.35f ? Tone.Bad : Tone.Dim;
            }
            shipsUsed = 0; var locked = g.Locked; float reach = (float)Game.LockReach; if (open) foreach (var v in g.traffic.all)
            {
                if (!v.Alive || v.Inside || v.cruise > 3000) continue; double d = math.distance(v.position, held); if (d > reach) continue; Vector3 at = v.ship ? v.ship.transform.position : g.rig.transform.position + ((Vector3)(float3)(v.position - WorldSpace.ToWorld(g.rig.transform.position))); var stance = g.StanceOf(v); var c = StanceColour(stance); bool on = v == locked; if (!Project(at, out var q)) { if (on) Off(nose, at, c); continue; }
                var half = root.rect.size * .5f - new Vector2(60, 60); if (Mathf.Abs(q.x) > half.x || Mathf.Abs(q.y) > half.y) { if (on) Off(nose, at, c); continue; } float r = Radius(at, v.Radius); if (on) { Brackets(q, r + 8, c.A(0.95f)); if (v.ship) { Bar(q + new Vector2(-30, r + 20), 60, v.body.ShieldShare, Tone.Info, 3.5f); Bar(q + new Vector2(-30, r + 14), 60, v.body.HullShare, c, 3.5f); } } else lines.Circle(q, stance == Stance.Hostile ? 9 : 6, stance == Stance.Hostile ? 2 : 1.4f, c.A(0.8f), 4);
                if (shipsUsed < ShipMarks && (on || stance != Stance.Neutral || (q - nose).magnitude < 460)) { var t = ships[shipsUsed++]; t.enabled = true; Set(t, q + Vector2.down * ((on ? r + 8 : 9) + 6)); t.text = $"{v.name.ToUpperInvariant()}\n{Format.Distance(d)}"; t.color = c.A(on ? 1 : 0.8f); }
            }
            for (int i = shipsUsed; i < ShipMarks; i++) ships[i].enabled = false;
            bool panel = open && !away && locked != null; lockName.enabled = lockInfo.enabled = panel; if (panel)
            {
                var c = StanceColour(g.StanceOf(locked)); lockName.text = locked.name.ToUpperInvariant(); lockName.color = c; double d = math.distance(locked.position, held); Bar(new Vector2(197, -102), 180, locked.body.ShieldShare, Tone.Info, 5); Bar(new Vector2(197, -111), 180, locked.body.HullShare, c, 5); float closing = -math.dot((float3)math.normalizesafe(locked.position - held), locked.velocity - g.fighter.Speed); lockInfo.text = $"{locked.def.displayName.ToUpperInvariant()}, {g.StanceOf(locked).ToString().ToUpperInvariant()}\n{Format.Distance(d)}  {(closing >= 0 ? "CLOSING" : "OPENING")} {Mathf.Abs(closing):0} M/S  {locked.Doing.ToUpperInvariant()}";
            }
            Parts(open, panel);
            // Where to shoot. Inside the ring the guns follow by themselves; it turns green when a round fired now would arrive.
            if (open && g.LeadValid && locked != null && Project(g.LeadPoint, out var lead)) { bool good = g.ship.turrets.Any(t => t.Weapon && t.Weapon.damage > 0 && Vector3.Angle(t.Barrel.forward, g.LeadPoint - t.Barrel.position) < 1.2f); var c = good ? Tone.Good : Tone.Accent; lines.Circle(lead, 13, 2, c, 24); lines.Circle(lead, 2.5f, 2.5f, c, 8); if (Project(WorldSpace.ToLocal(locked.position), out var body)) lines.Line(body, lead, 1, c.A(0.35f)); }
            for (int i = hurts.Count - 1; i >= 0; i--) { var h = hurts[i]; float left = (h.until - Time.time) / 0.8f; if (left <= 0) { hurts.RemoveAt(i); continue; } Vector3 l = g.ship.transform.InverseTransformPoint(h.from); float a = Mathf.Atan2(l.y, l.x) * Mathf.Rad2Deg; if (open) lines.Circle(nose, 172, 7, (h.hull ? Tone.Bad : Tone.Info).A(left * 0.85f), 16, a - 22, a + 22); }
        }

        /// <summary>Everything the scanner has found on a large ship: marks on the hull and a list beside the panel.</summary>
        void Parts(bool open, bool panel)
        {
            var v = g.Locked; bool on = open && v?.systems != null && v.ship; partList.enabled = on && panel; partName.enabled = false; if (!on) return; partText.Clear(); int hidden = 0; foreach (var s in v.systems.all)
            {
                if (s.detail == 0) { hidden++; continue; } bool picked = s == g.Picked; var c = !s.Working ? Tone.Dim : picked ? Tone.Accent : s.kind == SystemKind.Turret ? Tone.Bad : Tone.Info; string name = Tactical.Name(v.def, s); partText.Append(picked ? "<color=#F2A33A>" : s.Working ? "<color=#D6E4E6>" : "<color=#5F7178>").Append(picked ? "> " : "   ").Append(char.ToUpperInvariant(name[0])).Append(name, 1, name.Length - 1).Append(s.Working ? s.detail > 1 ? $"  {s.Condition * 100:0}%" : "" : "  out").Append("</color>\n");
                if (!Project(v.ship.transform.TransformPoint(s.Centre), out var q)) continue; bool masked = !Tactical.Visible(v.def, s, g.FromHere(v)); if (!s.Working) { lines.Line(q + new Vector2(-5, -5), q + new Vector2(5, 5), 1.6f, c.A(0.6f)); lines.Line(q + new Vector2(-5, 5), q + new Vector2(5, -5), 1.6f, c.A(0.6f)); continue; }
                lines.Circle(q, picked ? 16 : 6, picked ? 2.4f : 1.6f, c.A(masked ? 0.28f : 0.95f), picked ? 6 : 4); if (!picked) continue; Bar(q + new Vector2(-24, 24), 48, s.Condition, c, 4); partName.enabled = true; Set(partName, q + new Vector2(0, 38)); partName.text = name.ToUpperInvariant() + (masked ? "  /  BEHIND THE HULL" : ""); partName.color = masked ? Tone.Bad : c;
            }
            if (hidden > 0) partText.Append("<color=#7FD6D8>   ").Append(hidden == v.systems.all.Count ? "Unknown hardware. [R] scans her" : "More not found yet").Append("</color>"); else partText.Append("<color=#7FD6D8>   [U] picks a system</color>"); partList.text = partText.ToString();
        }

        void Off(Vector2 nose, Vector3 at, Color c) { Vector3 l = g.rig.transform.InverseTransformPoint(at); var d = new Vector2(l.x, l.y); if (d.sqrMagnitude < 1e-4f) d = Vector2.up; d.Normalize(); Vector2 p = nose + d * 330, side = new Vector2(-d.y, d.x) * 9; lines.Line(p, p - d * 18 + side, 2.4f, c); lines.Line(p, p - d * 18 - side, 2.4f, c); }
    }
}
