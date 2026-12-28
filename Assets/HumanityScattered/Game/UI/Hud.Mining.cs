using System.Linq;
using HumanityScattered.Economy;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>The extraction meter: what is coming out of the rock, when the next unit is ready, what is left in the rock and in the hold.</summary>
    public sealed partial class Hud
    {
        sealed class Vein { public RectTransform root, fill; public Text name, time, count; public Image bar; }
        const int VeinRows = 5; const float MeterWide = 330;
        RectTransform meter, depositFill, holdFill; Text meterTitle, depositText, holdText, plusOne; Image holdBar; readonly Vein[] veins = new Vein[VeinRows]; float unitSeen = -99; public bool MeterShown => meter && meter.gameObject.activeSelf && flight.gameObject.activeSelf;
        /// <summary>What the meter says, for tests and pictures.</summary>
        public string MeterText => MeterShown ? meterTitle.text + " | " + string.Join(" | ", veins.Where(v => v.root.gameObject.activeSelf).Select(v => v.name.text + " " + v.time.text + " " + v.count.text)) + " | " + depositText.text + " | " + holdText.text : "";

        RectTransform Gauge(Transform p, float x, float y, float w, float h, Color c, out Image bar) { Ui.Place(Ui.Box(p, Tone.Line.A(0.45f)), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, h)); bar = Ui.Place(Ui.Box(p, c), new Vector2(0, 1), new Vector2(x, y), new Vector2(0, h)); return (RectTransform)bar.transform; }
        static void Fill(RectTransform r, float share, float wide) => r.sizeDelta = new Vector2(wide * Mathf.Clamp01(share), r.sizeDelta.y);

        void InitMining()
        {
            var c = new Vector2(.5f, .5f); meter = Ui.Place(Ui.Node("Extraction", flight), c, new Vector2(330, 250), new Vector2(MeterWide + 32, 262), new Vector2(0, 1)); Ui.Fill(Ui.Box(meter, new Color(0.02f, 0.03f, 0.04f, 0.62f))); Ui.Place(Ui.Box(meter, Tone.Accent), new Vector2(0, 1), Vector2.zero, new Vector2(3, 262));
            meterTitle = Ui.Place(Ui.Label(meter, "", 17, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(16, -8), new Vector2(MeterWide, 22));
            for (int i = 0; i < VeinRows; i++)
            {
                var v = veins[i] = new Vein { root = Ui.Place(Ui.Node("Vein", meter), new Vector2(0, 1), new Vector2(16, -36 - 29 * i), new Vector2(MeterWide, 28)) }; v.name = Ui.Place(Ui.Label(v.root, "", 17, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), Vector2.zero, new Vector2(170, 20)); v.time = Ui.Place(Ui.Label(v.root, "", 15, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Mono), new Vector2(0, 1), new Vector2(170, 0), new Vector2(90, 20)); v.count = Ui.Place(Ui.Label(v.root, "", 17, Tone.Good, TextAnchor.MiddleRight, Ui.Face.Mono), new Vector2(0, 1), new Vector2(MeterWide - 66, 0), new Vector2(66, 20)); v.fill = Gauge(v.root, 0, -20, MeterWide, 5, Tone.Info, out v.bar);
            }
            depositText = Ui.Place(Ui.Label(meter, "", 15, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(16, -184), new Vector2(MeterWide, 20)); depositFill = Gauge(meter, 16, -204, MeterWide, 5, Tone.Accent, out _); holdText = Ui.Place(Ui.Label(meter, "", 15, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(16, -218), new Vector2(MeterWide, 20)); holdFill = Gauge(meter, 16, -238, MeterWide, 5, Tone.Info, out holdBar);
            plusOne = Ui.Place(Ui.Label(flight, "", 27, Tone.Good, TextAnchor.MiddleCenter, Ui.Face.Bold), c, Vector2.zero, new Vector2(500, 34)); Ui.Shadow(plusOne); meter.gameObject.SetActive(false); plusOne.enabled = false;
        }

        /// <summary>Everything about the rock under the laser, and the ring around the reticle that closes when the next unit is ready.</summary>
        void TickMeter(Vector2 nose, bool open)
        {
            var t = g.tools; bool on = open && t.Cutting != 0 && t.tool == Tool.Mining; if (meter.gameObject.activeSelf != on) meter.gameObject.SetActive(on); float since = Time.time - t.LastUnitAt; bool pop = open && t.LastUnit >= 0 && since < 1.1f; plusOne.enabled = pop;
            if (pop)
            {
                var good = g.assets.Commodity(Minerals.Ids[t.LastUnit]); plusOne.text = "+1  " + good.displayName.ToUpperInvariant(); plusOne.color = Bright(good.color).A(Mathf.Clamp01((1.1f - since) * 2.5f)); plusOne.transform.localScale = Vector3.one * (1 + 0.35f * Mathf.Clamp01(1 - since * 5)); Set(plusOne, nose + new Vector2(0, 84 + since * 46)); lines.Circle(nose, 62 + since * 70, 3 * (1 - since / 1.1f), Bright(good.color).A(0.8f * (1 - since / 1.1f)), 48);
            }
            if (!on) return; int at = g.field.Find(t.Cutting); if (at < 0) return; var rock = g.field[at]; var c = g.field.Content(rock); float left = Mathf.Max(0, c.units - g.field.Taken(rock.id)); bool full = g.save.CargoUnits >= g.ship.Capacity; int next = t.NextUnit;
            meterTitle.text = full ? "HOLD FULL" : t.Working ? t.OnSeam ? "EXTRACTING, ON THE SEAM" : "EXTRACTING" : left < 0.05f ? "DEPOSIT SPENT" : "LASER OFF"; meterTitle.color = full ? Tone.Bad : t.Working ? t.OnSeam ? Tone.Good : Tone.Accent : Tone.Dim; int row = 0;
            for (int i = 0; i < Minerals.Ids.Length && row < VeinRows; i++)
            {
                if (c.shares[i] <= 0.004f && t.FromRock[i] == 0) continue; var v = veins[row++]; var good = g.assets.Commodity(Minerals.Ids[i]); if (!v.root.gameObject.activeSelf) v.root.gameObject.SetActive(true); Color col = Bright(good.color); v.name.text = good.displayName.ToUpperInvariant(); v.name.color = i == next ? Tone.Text : Tone.Dim; float s = t.SecondsTo(i); v.time.text = float.IsInfinity(s) ? "" : s < 100 ? s.ToString("0.0") + " S" : ""; v.time.color = i == next ? Tone.Accent : Tone.Dim; v.count.text = t.FromRock[i] > 0 ? "+" + t.FromRock[i] : ""; v.bar.color = i == next ? col : col.A(0.55f); Fill(v.fill, t.Loose(i), MeterWide);
            }
            for (int i = row; i < VeinRows; i++) if (veins[i].root.gameObject.activeSelf) veins[i].root.gameObject.SetActive(false);
            depositText.text = $"LEFT IN THE ROCK   {left:0} OF {c.units:0}"; Fill(depositFill, left / Mathf.Max(0.01f, c.units), MeterWide); holdText.text = $"HOLD   {g.save.CargoUnits} OF {g.ship.Capacity}"; holdText.color = full ? Tone.Bad : Tone.Dim; holdBar.color = full ? Tone.Bad : Tone.Info; Fill(holdFill, g.save.CargoUnits / (float)Mathf.Max(1, g.ship.Capacity), MeterWide);
            if (next >= 0) { var col = Bright(g.assets.Commodity(Minerals.Ids[next]).color); lines.Circle(nose, 62, 1.2f, Tone.Dim.A(0.5f), 40); lines.Circle(nose, 62, 4, col, 40, 90 - 360 * Mathf.Clamp01(t.Loose(next)), 90); }
        }
        /// <summary>The colours of the goods are made for containers; on a dark display they need more light.</summary>
        static Color Bright(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); return Color.HSVToRGB(h, Mathf.Min(s, 0.75f), Mathf.Max(v, 0.85f)); }
    }
}
