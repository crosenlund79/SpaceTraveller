using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Player;
using HumanityScattered.Space;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>The wheel of station services: point and click, or a number. What this port does not have is shown, but cannot be chosen.</summary>
    public sealed partial class Menus
    {
        GameObject wheel; Text wheelName, wheelInfo; Image[] wheelFields; Text[] wheelLabels; int aimed = -1; Vector3 mouseWas; static Sprite slice;
        public bool WheelOpen => wheel; const float WheelRadius = 330, WheelHub = 0.44f;
        static Sprite Slice => slice ? slice : slice = Ui.Band(512, WheelHub, 0.985f);

        /// <summary>Which field a direction from the middle belongs to; -1 inside the hub. Field 0 is at the top, the rest follow clockwise.</summary>
        public static int FieldAt(Vector2 from, float hub, int fields = 8) => from.magnitude < hub ? -1 : Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(from.x, from.y) * Mathf.Rad2Deg, 360) / 360 * fields) % fields;
        public static string WheelTitle(ServiceKind k) => k switch { ServiceKind.None => "RETURN TO SHIP", ServiceKind.Commodities => "TRADER", ServiceKind.Engineer => "ENGINEER", ServiceKind.Mining => "MINING", ServiceKind.Freight => "FREIGHT", _ => Concourse.Title(k) };
        static string WheelText(ServiceKind k) => k switch { ServiceKind.Commodities => "Buy and sell goods", ServiceKind.ShipBroker => "Ships for sale, and your own", ServiceKind.Engineer => "Equipment, repairs, your store", ServiceKind.Mining => "Mining contracts and charts", ServiceKind.Freight => "Freight contracts", ServiceKind.Mercenary => "Security contracts and standing", ServiceKind.Administration => "About this place", _ => "Straight back to the cockpit" };

        public void ShowWheel(bool on)
        {
            if (wheel) { Destroy(wheel); wheel = null; } if (!on) return; aimed = -1; mouseWas = Input.mousePosition; var site = g.station.site; wheel = Root("Station services"); Ui.Fill(Ui.Box(wheel.transform, new Color(0.01f, 0.015f, 0.02f, 0.45f))).raycastTarget = true; var c = new Vector2(.5f, .5f); int n = StationAccess.Wheel.Length; wheelFields = new Image[n]; wheelLabels = new Text[n];
            var shade = Ui.Place(Ui.Icon(wheel.transform, Ui.Disc, new Color(0.02f, 0.03f, 0.04f, 0.80f)), c, Vector2.zero, Vector2.one * (WheelRadius * 2 + 40)); shade.raycastTarget = false;
            for (int i = 0; i < n; i++)
            {
                var kind = StationAccess.Wheel[i]; bool open = StationAccess.Open(site, kind); var f = Ui.Place(Ui.Icon(wheel.transform, Slice, Tone.Button, "Field " + kind), c, Vector2.zero, Vector2.one * WheelRadius * 2); f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Radial360; f.fillOrigin = (int)Image.Origin360.Top; f.fillClockwise = true; f.fillAmount = 1f / n - 0.006f; f.transform.localRotation = Quaternion.Euler(0, 0, 180f / n - 360f / n * i - 1); wheelFields[i] = f;
                float a = i * Mathf.PI * 2 / n; Vector2 at = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * WheelRadius * 0.715f; var bay = open && kind != ServiceKind.None ? g.station.hall.desks.Find(d => d.bay.service == kind)?.bay : null;
                string title = WheelTitle(kind).Replace("TO SHIP", "TO\u00a0SHIP").Replace(" ", "\n"); float apart = title.Contains("\n") ? 42 : 34;
                Ui.Place(Ui.Label(wheel.transform, (i + 1).ToString(), 16, open ? Tone.Accent : Tone.Dim.A(0.5f), TextAnchor.MiddleCenter, Ui.Face.Mono), c, at + new Vector2(0, apart), new Vector2(60, 20)); wheelLabels[i] = Ui.Place(Ui.Label(wheel.transform, title, 21, open ? Tone.Text : Tone.Dim.A(0.5f), TextAnchor.MiddleCenter, Ui.Face.Heading), c, at, new Vector2(170, 52));
                Ui.Place(Ui.Label(wheel.transform, bay != null ? bay.Value.clerk : kind == ServiceKind.None ? "" : open ? "" : "not at this port", 14, Tone.Dim.A(open ? 1 : 0.6f), TextAnchor.MiddleCenter), c, at + new Vector2(0, -apart), new Vector2(170, 20));
            }
            Ui.Place(Ui.Label(wheel.transform, site.displayName.ToUpperInvariant(), 17, Tone.Dim, TextAnchor.MiddleCenter, Ui.Face.Heading), c, new Vector2(0, 74), new Vector2(270, 24)); wheelName = Ui.Place(Ui.Label(wheel.transform, "", 25, Tone.Text, TextAnchor.MiddleCenter, Ui.Face.Bold), c, new Vector2(0, 28), new Vector2(270, 32)); wheelInfo = Wrap(Ui.Place(Ui.Label(wheel.transform, "", 17, Tone.Info, TextAnchor.UpperCenter), c, new Vector2(0, -22), new Vector2(230, 60)));
            Ui.Place(Ui.Label(wheel.transform, $"{g.save.credits:#,0} CR   HOLD {g.save.CargoUnits}/{g.ship.Capacity}", 15, Tone.Accent, TextAnchor.MiddleCenter, Ui.Face.Heading), c, new Vector2(0, -84), new Vector2(270, 22)); Ui.Shadow(Ui.Place(Ui.Label(wheel.transform, "CLICK OR [1] TO [8]        [Q]  CLOSE        THE COUNTERS THEMSELVES ARE OPEN TOO", 17, Tone.Dim, TextAnchor.MiddleCenter, Ui.Face.Heading), c, new Vector2(0, -WheelRadius - 48), new Vector2(900, 24))); g.audioDirector.Play("ui.move"); PointAt(-1);
        }

        /// <summary>Puts the pointer of the wheel on a field; also used by the playtest.</summary>
        public void PointAt(int field)
        {
            aimed = field; for (int i = 0; i < wheelFields.Length; i++) { bool open = StationAccess.Open(g.station.site, StationAccess.Wheel[i]); wheelFields[i].color = i == field ? open ? On : new Color(0.20f, 0.10f, 0.08f, 1) : open ? Tone.Button : Tone.Button.A(0.45f); }
            if (field < 0) { wheelName.text = "SERVICES"; wheelInfo.text = "Choose where to go"; return; } var kind = StationAccess.Wheel[field]; wheelName.text = WheelTitle(kind); wheelInfo.text = StationAccess.Open(g.station.site, kind) ? WheelText(kind) : "This port has no such counter"; wheelInfo.color = StationAccess.Open(g.station.site, kind) ? Tone.Info : Tone.Bad;
        }

        void TickWheel()
        {
            if (!wheel || g.automation != null) return; var m = Input.mousePosition; float k = 1080f / Mathf.Max(1, Screen.height); Vector2 from = (new Vector2(m.x, m.y) - new Vector2(Screen.width, Screen.height) / 2) * k; int now = from.magnitude > WheelRadius + 60 ? -1 : FieldAt(from, WheelRadius * WheelHub);
            if (m != mouseWas) { mouseWas = m; if (now != aimed) { PointAt(now); if (now >= 0) g.audioDirector.Play("ui.move", 0.5f); } } if (Input.GetMouseButtonDown(0) && now >= 0) g.PickService(now);
        }
    }
}
