using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Combat;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>What opens at a counter: market, ship broker, administration, and honest answers from everyone else.</summary>
    public sealed partial class Menus
    {
        GameObject service; Concourse.Desk desk; Text svcMoney, svcReason, svcQuantity, svcAbout; int row, quantity = 1; float nextRefresh; System.Action refresh; Button buyButton, sellButton; Text buyText, sellText; string traded = "";
        public bool ServiceOpen => service; public ServiceKind OpenServiceKind => service ? desk.bay.service : ServiceKind.None;
        static readonly Color On = new Color(0.42f, 0.27f, 0.09f, 1);

        public void OpenService(Concourse.Desk d)
        {
            CloseService(); desk = d; traded = ""; service = Root("Service"); Ui.Fill(Ui.Box(service.transform, new Color(0.01f, 0.015f, 0.02f, 0.35f))).raycastTarget = true;
            var p = Ui.Place(Ui.Panel(service.transform, "Counter", Concourse.Title(d.bay.service)), new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(1420, 860)); var t = p.transform; var site = g.station.site;
            Ui.Place(Ui.Label(t, site.displayName.ToUpperInvariant() + "  /  " + d.bay.clerk.ToUpperInvariant(), 19, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(26, -52), new Vector2(700, 24)); svcMoney = Ui.Place(Ui.Label(t, "", 24, Tone.Accent, TextAnchor.UpperRight, Ui.Face.Heading), Vector2.one, new Vector2(-26, -18), new Vector2(640, 64));
            Ui.Place(Ui.Label(t, "\u201c" + d.bay.greeting + "\u201d", 21, Tone.Text), new Vector2(0, 1), new Vector2(26, -88), new Vector2(1360, 30)); Ui.Place(Ui.Box(t, Tone.Line), new Vector2(0, 1), new Vector2(26, -128), new Vector2(1368, 1.5f));
            Ui.Place(Ui.Button(t, "OTHER SERVICES  [Q]", () => { CloseService(); ShowWheel(true); }), new Vector2(1, 0), new Vector2(-256, 24), new Vector2(260, 50)); Ui.Place(Ui.Button(t, "LEAVE  [F]", CloseService), new Vector2(1, 0), new Vector2(-26, 24), new Vector2(220, 50)); var body = Ui.Place(Ui.Node("Body", t), new Vector2(0, 1), new Vector2(26, -144), new Vector2(1368, 620));
            switch (d.bay.service) { case ServiceKind.Commodities: Trade(body, t); break; case ServiceKind.ShipBroker: Broker(body); break; case ServiceKind.Administration: Administration(body); break; case ServiceKind.Engineer: Workshop(body, m => true); Repairs(body); break; case ServiceKind.Mercenary: Office(body, ContractKind.Bounty); break; case ServiceKind.Mining: Office(body, ContractKind.Mining); break; case ServiceKind.Freight: Office(body, ContractKind.Freight); break; default: Closed(body, d.bay.service); break; }
            nextRefresh = 0; TickService();
        }

        public void CloseService() { if (service) { Destroy(service); service = null; } refresh = null; boardFill = null; if (!reopening) officePage = 0; }

        void TickService()
        {
            if (!service || GameClock.Now < nextRefresh) return; nextRefresh = GameClock.Now + 0.25f; svcMoney.text = $"{g.save.credits:#,0} CREDITS\nHOLD {g.save.CargoUnits} / {g.ship.Capacity}"; refresh?.Invoke();
        }
        void RefreshNow() { nextRefresh = 0; TickService(); }
        static Text Cell(Transform t, string s, float x, float y, float w, int size, Color c, TextAnchor a, Ui.Face f = Ui.Face.Mono) => Ui.Place(Ui.Label(t, s, size, c, a, f), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, 26));

        // ------------------------------------------------------------------ commodities
        void Trade(RectTransform b, Transform panel)
        {
            var site = g.station.site; var m = g.markets.At(site.id); var goods = site.market; row = Mathf.Clamp(row, 0, goods.Length - 1); quantity = 1; float y = 0, tall = goods.Length > 8 ? 36 : 44;
            void Head(string s, float x, float w, TextAnchor a) => Cell(b, s, x, 0, w, 16, Tone.Dim, a, Ui.Face.Heading); Head("GOODS", 14, 260, TextAnchor.MiddleLeft); Head("HERE", 290, 180, TextAnchor.MiddleLeft); Head("IN STOCK", 470, 150, TextAnchor.MiddleRight); Head("YOU PAY", 650, 130, TextAnchor.MiddleRight); Head("YOU GET", 800, 130, TextAnchor.MiddleRight); Head("ABOARD", 960, 120, TextAnchor.MiddleRight); Head("COST YOU, EACH", 1100, 200, TextAnchor.MiddleRight); y -= 32;
            var cells = new List<(Image back, Text stock, Text ask, Text bid, Text own, Text paid)>();
            for (int i = 0; i < goods.Length; i++)
            {
                int k = i; var e = goods[i]; var back = Ui.Place(Ui.Button(b, "", () => { row = k; quantity = 1; traded = ""; RefreshNow(); }), new Vector2(0, 1), new Vector2(0, y), new Vector2(1368, tall - 4)); var t = back.transform; Ui.Place(Ui.Box(t, e.commodity.color), new Vector2(0, .5f), Vector2.zero, new Vector2(6, tall - 4));
                Text In(string s, float x, float w, Color c, TextAnchor a, Ui.Face f = Ui.Face.Mono) => Ui.Place(Ui.Label(t, s, 20, c, a, f), new Vector2(0, .5f), new Vector2(x, 0), new Vector2(w, 26)); In(e.commodity.displayName, 18, 270, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading); float net = e.production - e.consumption; In(net > 0.05f ? "made here" : net < -0.05f ? "needed here" : "passing through", 290, 180, net > 0.05f ? Tone.Good : net < -0.05f ? Tone.Accent : Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Body);
                cells.Add((back.GetComponent<Image>(), In("", 470, 150, Tone.Text, TextAnchor.MiddleRight), In("", 650, 130, Tone.Text, TextAnchor.MiddleRight), In("", 800, 130, Tone.Text, TextAnchor.MiddleRight), In("", 960, 120, Tone.Text, TextAnchor.MiddleRight), In("", 1100, 200, Tone.Dim, TextAnchor.MiddleRight))); y -= tall;
            }
            var foreign = Cell(b, "", 14, y - 4, 1340, 17, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Body); float base0 = -424; svcAbout = Wrap(Ui.Place(Ui.Label(b, "", 18, Tone.Dim, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(14, base0), new Vector2(620, 130)));
            Cell(b, "QUANTITY", 690, base0, 120, 16, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); float x0 = 690; void Step(string s, System.Func<int> to, float w = 62) { Ui.Place(Ui.Button(b, s, () => { quantity = Mathf.Max(1, to()); traded = ""; RefreshNow(); }, 19), new Vector2(0, 1), new Vector2(x0, base0 - 30), new Vector2(w, 46)); x0 += w + 6; }
            Step("-10", () => quantity - 10); Step("-1", () => quantity - 1); svcQuantity = Ui.Place(Ui.Label(b, "1", 30, Tone.Text, TextAnchor.MiddleCenter, Ui.Face.Bold), new Vector2(0, 1), new Vector2(x0, base0 - 30), new Vector2(96, 46)); x0 += 102; Step("+1", () => quantity + 1); Step("+10", () => quantity == 1 ? 10 : quantity + 10); Step("MOST TO BUY", () => m.MostToBuy(g.save, g.ship.Capacity, row), 136); Step("ALL ABOARD", () => m.MostToSell(g.save, row), 136);
            buyButton = Ui.Place(Ui.Button(b, "", () => Buy()), new Vector2(0, 1), new Vector2(690, base0 - 90), new Vector2(333, 58)); sellButton = Ui.Place(Ui.Button(b, "", () => Sell()), new Vector2(0, 1), new Vector2(1035, base0 - 90), new Vector2(333, 58)); buyText = buyButton.GetComponentInChildren<Text>(); sellText = sellButton.GetComponentInChildren<Text>(); svcReason = Ui.Place(Ui.Label(b, "", 19, Tone.Dim), new Vector2(0, 1), new Vector2(690, base0 - 156), new Vector2(680, 26));
            refresh = () =>
            {
                for (int i = 0; i < goods.Length; i++) { var c = cells[i]; var lot = g.save.Lot(goods[i].commodity.id); c.back.color = i == row ? On : Tone.Button; c.stock.text = $"{(int)m.Stock(i)} / {goods[i].capacity:0}"; c.ask.text = m.Ask(i).ToString("#,0"); c.bid.text = m.Bid(i).ToString("#,0"); c.own.text = lot == null ? "-" : lot.units.ToString(); c.paid.text = lot == null ? "" : (lot.paid / (double)lot.units).ToString("#,0"); if (lot != null) c.bid.color = m.Bid(i) * (double)lot.units > lot.paid ? Tone.Good : Tone.Bad; else c.bid.color = Tone.Text; }
                var other = g.save.cargo.Where(l => l.Own && m.Find(l.id) < 0).Select(l => $"{l.units} {g.assets.Commodity(l.id).displayName}").ToArray(); int sealed0 = g.save.cargo.Where(l => !l.Own).Sum(l => l.units); foreign.text = (other.Length > 0 ? "Also aboard, not traded here: " + string.Join(", ", other) + ".  " : "") + (sealed0 > 0 ? $"{sealed0} units under contract seal, not for sale." : ""); var com = goods[row].commodity; svcAbout.text = $"<color=#D6E4E6>{com.displayName}</color>, {com.unit}\n{com.description}\nPrices follow the store: every unit you buy or sell moves them.";
                svcQuantity.text = quantity.ToString(); var rb = m.CanBuy(g.save, g.ship.Capacity, row, quantity); var rs = m.CanSell(g.save, row, quantity); buyText.text = $"BUY {quantity} FOR {m.CostToBuy(row, quantity):#,0}"; sellText.text = $"SELL {quantity} FOR {m.PaidForSelling(row, quantity):#,0}"; buyButton.interactable = rb == TradeResult.Ok; sellButton.interactable = rs == TradeResult.Ok; buyText.color = buyButton.interactable ? Tone.Text : Tone.Dim; sellText.color = sellButton.interactable ? Tone.Text : Tone.Dim;
                svcReason.text = traded != "" ? traded : string.Join("     ", new[] { rb == TradeResult.Ok ? "" : "Buying: " + Market.Explain(rb), rs == TradeResult.Ok || rs == TradeResult.NoCargo ? "" : "Selling: " + Market.Explain(rs) }.Where(q => q != "")); svcReason.color = traded != "" ? Tone.Good : Tone.Accent;
            };
        }

        public void SelectGood(string id, int units) { row = g.markets.At(g.station.site.id).Find(id); quantity = units; traded = ""; RefreshNow(); }
        public TradeResult Buy() => Deal(true);
        public TradeResult Sell() => Deal(false);
        TradeResult Deal(bool buy)
        {
            var m = g.markets.At(g.station.site.id); long before = g.save.credits; var r = buy ? m.Buy(g.save, g.ship.Capacity, row, quantity) : m.Sell(g.save, row, quantity); if (r != TradeResult.Ok) { g.audioDirector.Play("ui.deny"); traded = ""; RefreshNow(); svcReason.text = Market.Explain(r); return r; }
            traded = $"{(buy ? "Bought" : "Sold")} {quantity} for {System.Math.Abs(g.save.credits - before):#,0} credits."; g.audioDirector.Play("ui.trade"); g.audioDirector.CargoMoved(); quantity = 1; g.AfterTrade(); RefreshNow(); return r;
        }

        // ------------------------------------------------------------------ ships
        string brokerNote = "";
        void Broker(RectTransform b)
        {
            brokerNote = ""; void Fill()
            {
                Clear(b); float x = 0;
                foreach (var d in g.assets.ships)
                {
                    const float W = 266; var ship = d; bool own = g.save.Ship(d.id) != null, flying = g.save.activeShip == d.id; var c = Ui.Place(Ui.Box(b, new Color(0.07f, 0.10f, 0.12f, 0.95f)), new Vector2(0, 1), new Vector2(x, 0), new Vector2(W, 566)); var t = c.transform; Ui.Place(Ui.Box(t, flying ? Tone.Good : own ? Tone.Info : Tone.Accent), new Vector2(0, 1), Vector2.zero, new Vector2(W, 3));
                    Ui.Place(Ui.Label(t, d.displayName.ToUpperInvariant(), 32, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(14, -16), new Vector2(244, 44)); Ui.Place(Ui.Label(t, $"{d.purpose.ToUpperInvariant()}  /  {d.registry}", 15, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(15, -62), new Vector2(246, 24)); Wrap(Ui.Place(Ui.Label(t, d.description, 16, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(14, -90), new Vector2(240, 136)));
                    float y = -232; var f = d.flight.values; int hold = own ? Equipment.Capacity(g.save, d, g.assets) : d.cargoCapacity; void Spec(string n, string v, float share) { Cell(t, n, 14, y, 116, 14, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); Ui.Place(Ui.Box(t, Tone.Line.A(0.5f)), new Vector2(0, 1), new Vector2(118, y - 9), new Vector2(46, 8)); Ui.Place(Ui.Box(t, Tone.Info), new Vector2(0, 1), new Vector2(118, y - 9), new Vector2(46 * Mathf.Clamp01(share), 8)); Cell(t, v, 166, y, 88, 14, Tone.Text, TextAnchor.MiddleRight); y -= 24f; }
                    int guns = d.mounts.Count(m => m.type == MountType.Weapon), utility = d.mounts.Count(m => m.type == MountType.Utility); Spec("HOLD", hold + " units", hold / 88f); Spec("TOP SPEED", $"{f.maxSpeed:0} m/s", f.maxSpeed / 180); Spec("TURNING", $"{f.pitchRate:0} deg/s", f.pitchRate / 90); Spec("HULL", $"{d.hullPoints:0}", d.hullPoints / 900); Spec("SIDEWAYS", $"{f.strafeSpeed:0} m/s", f.strafeSpeed / 50); Spec("CRUISE", $"{f.cruiseSpeed / 1000:0} km/s", f.cruiseSpeed / 45000); Spec("MINING", $"{d.miningBonus * 100:0}%", d.miningBonus / 1.5f); Spec("TOOL MOUNTS", $"{guns} {d.mounts.First(m => m.type == MountType.Weapon).size.ToString().ToLowerInvariant()}", guns / 2f); Spec("UTILITY MOUNTS", utility.ToString(), utility / 3f); int defence = d.mounts.Count(m => m.type == MountType.Defensive); Spec("SHOWS", $"{Signature.Of(d, Fitted(d), default).Total:0}", Signature.Of(d, Fitted(d), default).Total / 90); Spec("DEFENCE MOUNTS", $"{defence} {d.mounts.First(m => m.type == MountType.Defensive).size.ToString().ToLowerInvariant()}", defence / 2f);
                    string label = flying ? "YOU FLY THIS SHIP" : own ? "CHANGE TO THIS SHIP" : $"BUY FOR {g.ShipPrice(d):#,0}"; var btn = Ui.Place(Ui.Button(t, label, () => { var r = g.save.Ship(ship.id) == null ? g.Acquire(ship.id) : g.SwitchShip(ship.id); brokerNote = r == OwnershipResult.Ok ? $"{ship.displayName} is yours. Change to her whenever you are docked at a broker." : Say(r, ship); g.audioDirector.Play(r == OwnershipResult.Ok ? "ui.trade" : "ui.deny"); if (service) { Fill(); RefreshNow(); } }, 20), new Vector2(0, 0), new Vector2(12, 14), new Vector2(242, 48)); btn.interactable = !flying && (own || g.save.credits >= g.ShipPrice(d)); if (flying) btn.GetComponentInChildren<Text>().color = Tone.Good; else if (!btn.interactable) btn.GetComponentInChildren<Text>().color = Tone.Dim; x += 275;
                }
                Ui.Place(Ui.Label(b, brokerNote != "" ? brokerNote : g.station.site.shipPrices < 0.99f ? $"Yard prices: {(1 - g.station.site.shipPrices) * 100:0}% below what brokers ask elsewhere. You keep every ship you buy." : "You keep every ship you buy. Cargo and stored equipment move with you; what is fitted to a ship stays on her.", 19, brokerNote != "" ? Tone.Accent : Tone.Dim), new Vector2(0, 1), new Vector2(4, -582), new Vector2(1360, 28));
            }
            Fill();
        }

        string Say(OwnershipResult r, ShipDefinition d) => r switch { OwnershipResult.CargoDoesNotFit => $"Your {g.save.CargoUnits} units do not fit in the {d.displayName}: she holds {Equipment.Capacity(g.save, d, g.assets)}. Sell some first.", OwnershipResult.AlreadyOwned => "You already own this ship.", OwnershipResult.NoCredits => "Not enough credits.", OwnershipResult.AlreadyActive => "You are flying this ship.", _ => "Not possible right now." };

        // ------------------------------------------------------------------ administration
        void Administration(RectTransform b)
        {
            var s = g.station; var e = s.site.environment; string H(string x) => $"<color=#F2A03D>{x}</color>\n"; Text T(float x, float w) => Wrap(Ui.Place(Ui.Label(b, "", 18, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(x, 0), new Vector2(w, 610))); var a = T(4, 640); var c = T(700, 660);
            // With eighteen ports a full list would fill the wall. The board names the best customers and the best sources instead.
            string Lines(bool selling) => string.Join("\n", s.site.market.Where(q => selling ? q.production - q.consumption > 0.05f : q.consumption - q.production > 0.05f).OrderByDescending(q => Mathf.Abs(q.production - q.consumption) * q.commodity.basePrice).Take(4).Select(q => { var best = TradeNews.Best(g.assets.systems, g.markets, s.site, q.commodity.id, selling, 2); return $"<color=#D6E4E6>{q.commodity.displayName}</color>  " + (best.Count == 0 ? "nobody" : string.Join(", ", best.Select(w => $"{w.site.displayName} {w.price}{(w.lightYears > 0 ? $" <color=#7FD6D8>{w.lightYears:0} ly</color>" : "")}"))); }));
            a.fontSize = 17; refresh = () => a.text = H("THIS PLACE") + s.site.administration + "\n\n" + H("OUTSIDE NOW") + $"{Concourse.Clock(g.save.clock)}. {g.LightLine(s)}.\n{e.hazards}\n\n" + H("WHO PAYS MOST FOR WHAT WE MAKE") + Lines(true) + "\n\n" + H("WHO SELLS WHAT WE NEED") + Lines(false);
            c.text = H("OBSERVED") + (s.site.body ? $"{s.site.body.displayName}: a year of {s.site.body.astronomy.periodDays:0.00} days, {s.site.body.astronomy.semiMajorAxisAU:0.0000} AU from its star, {s.site.body.MassText}. {s.site.body.unknown}" : $"{g.system.star.displayName}: {g.system.star.astronomy.spectralType}, {g.system.star.astronomy.temperatureK:0} K, {g.system.star.astronomy.distanceLightYears:0.00} light-years from the Sun.") + "\n\n" + H("NOT KNOWN, ASSUMED FOR THIS GAME") + (s.site.body ? s.site.body.assumption + "\n" : "") + e.assumed + "\n\n" + H("ONLY A MATTER OF LOOKS") + e.styled;
        }

        // ------------------------------------------------------------------ repairs
        /// <summary>The engineer mends the hull, as far as the money goes. The offer stands in the foot of the panel.</summary>
        void Repairs(RectTransform b)
        {
            var back = Ui.Place(Ui.Button(b.parent, "", () => { long paid = g.RepairHull(); shopNote = paid > 0 ? $"Hull mended for {paid:#,0} credits." : "Nothing to pay with."; if (paid == 0) g.audioDirector.Play("ui.deny"); RefreshNow(); }, 19), Vector2.zero, new Vector2(26, 24), new Vector2(560, 50)); var label = back.GetComponentInChildren<Text>();
            refresh = () => { float share = g.fighter.Body.HullShare; bool whole = share > 0.999f; long cost = g.RepairCost; back.interactable = !whole && g.save.credits > 0; label.text = whole ? "HULL IS SOUND" : g.save.credits >= cost ? $"MEND THE HULL ({share * 100:0}%) FOR {cost:#,0}" : $"MEND WHAT {g.save.credits:#,0} CREDITS PAY FOR (OF {cost:#,0})"; label.color = whole ? Tone.Good : back.interactable ? Tone.Text : Tone.Dim; };
        }

        // ------------------------------------------------------------------ everyone else
        void Closed(RectTransform b, ServiceKind k)
        {
            string what = "Nothing is on offer.";
            Wrap(Ui.Place(Ui.Label(b, "<color=#F2A03D>THIS OFFICE IS STAFFED, BUT NOT OPEN FOR BUSINESS YET</color>\n\n" + what + "\n\nThis service comes in a later version of the prototype. Nothing here can be accepted, paid or lost.", 24, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(4, -20), new Vector2(1100, 400)));
        }

        // ------------------------------------------------------------------ star map
        GameObject stars; RectTransform detail, starList; StarCatalogue.Entry star; Text starName, starReal, starGame; Button plot; Text plotText, tabText, starGap; LineGraphic starChart, starMarks; const float StarScale = 24;
        sealed class StarItem { public StarCatalogue.Entry entry; public Text label; public Vector2 at; public Image row; public Text rowName; }
        readonly List<StarItem> starItems = new List<StarItem>();
        public bool StarsOpen => stars && stars.activeSelf;

        void BuildStars()
        {
            var tab = Ui.Place(Ui.Button(map.transform, "STAR MAP", () => ShowStars(!StarsOpen)), Vector2.one, new Vector2(-70, -46), new Vector2(300, 52)); tabText = tab.GetComponentInChildren<Text>(); stars = Ui.Fill(Ui.Node("Star map", map.transform)).gameObject; stars.transform.SetSiblingIndex(tab.transform.GetSiblingIndex()); Ui.Fill(Ui.Box(stars.transform, new Color(0.010f, 0.017f, 0.022f, 1))).raycastTarget = true; var t = stars.transform; starItems.Clear();
            Ui.Place(Ui.Label(t, "THE NEAR STARS", 52, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(70, -46), new Vector2(800, 60)); Ui.Place(Ui.Label(t, "REAL POSITIONS, SEEN FROM ABOVE THE CELESTIAL NORTH POLE. ONE RING IS FIVE LIGHT-YEARS FROM THE SUN", 20, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(72, -104), new Vector2(1100, 26));
            var area = Ui.Place(Ui.Node("Chart", t), new Vector2(0, .5f), new Vector2(838, -50), new Vector2(760, 820), new Vector2(.5f, .5f)); starChart = area.gameObject.AddComponent<LineGraphic>(); starChart.raycastTarget = false; for (int i = 1; i <= 3; i++) starChart.Circle(Vector2.zero, i * 5 * StarScale, 1.2f, Tone.Line.A(0.55f), 96, 0, 360, i == 3);
            var over = Ui.Fill(Ui.Node("Course", area)); starMarks = over.gameObject.AddComponent<LineGraphic>(); starMarks.raycastTarget = false; starGap = Ui.Place(Ui.Label(area, "", 19, Tone.Accent, TextAnchor.MiddleCenter, Ui.Face.Mono), new Vector2(.5f, .5f), Vector2.zero, new Vector2(120, 26), new Vector2(.5f, .5f));
            starList = Ui.Place(Ui.Node("List", t), new Vector2(0, .5f), new Vector2(70, -50), new Vector2(360, 780), new Vector2(0, .5f)); Ui.Place(Ui.Label(starList, "BY DISTANCE FROM HERE", 17, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), Vector2.zero, new Vector2(360, 24));
            float y = -30; var taken = new List<Rect>();
            foreach (var e in g.assets.catalogue.entries) { var p = Flat(e); taken.Add(new Rect(p.x - 13, p.y - 13, 26, 26)); }
            foreach (var e in g.assets.catalogue.entries.OrderBy(q => q.system == g.system ? -1 : LightYears(q)))
            {
                var item = new StarItem { entry = e }; bool here = e.system == g.system; var foot = StarSystemDefinition.Galactic(e.astronomy); var ground = new Vector2((float)foot.x, (float)foot.z) * StarScale; item.at = Flat(e); starChart.Line(ground, item.at, 1, Tone.Line.A(0.6f)); starChart.Circle(ground, 3, 1, Tone.Line, 12);
                var dot = Ui.Place(Ui.Icon(area, Ui.Dot, e.astronomy.Tint, e.displayName), new Vector2(.5f, .5f), item.at, Vector2.one * (e.astronomy.temperatureK > 5000 ? 30 : 24)); dot.raycastTarget = true; var press = dot.gameObject.AddComponent<Button>(); press.navigation = new Navigation { mode = Navigation.Mode.None }; press.onClick.AddListener(() => SelectStar(item.entry));
                // The name goes where no other name and no other star is.
                item.label = Ui.Label(area, e.displayName, 18, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading); float w = item.label.preferredWidth + 4; var place = default(Rect); foreach (var (side, drop) in new[] { (1, 0), (-1, 0), (1, 14), (-1, 14), (1, -14), (-1, -14), (1, 28), (-1, 28), (1, -28), (-1, -28) }) { place = new Rect(side > 0 ? item.at.x + 18 : item.at.x - 18 - w, item.at.y + drop - 11, w, 22); if (!taken.Exists(r => r.Overlaps(place)) && Mathf.Abs(place.center.x) + w / 2 < 390) break; } taken.Add(place); Ui.Place(item.label, new Vector2(.5f, .5f), place.min, place.size, Vector2.zero);
                var row = Ui.Button(starList, "", () => SelectStar(item.entry)); Ui.Place(row, new Vector2(0, 1), new Vector2(0, y), new Vector2(360, 62)); item.row = row.GetComponent<Image>(); var c = row.transform; Ui.Place(Ui.Box(c, here ? Tone.Good : e.astronomy.Tint), new Vector2(0, .5f), Vector2.zero, new Vector2(5, 62)); item.rowName = Ui.Place(Ui.Label(c, e.displayName, 21, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(18, -7), new Vector2(230, 26));
                Ui.Place(Ui.Label(c, e.system.purpose, 14, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(18, -34), new Vector2(250, 20)); Ui.Place(Ui.Label(c, here ? "HERE" : $"{LightYears(e):0.0} LY", 18, here ? Tone.Good : Tone.Text, TextAnchor.MiddleRight, Ui.Face.Mono), new Vector2(1, 1), new Vector2(-14, -8), new Vector2(100, 24)); int jobs = e.system.sites.Sum(s => g.WorkAt(s.id)); if (jobs > 0) Ui.Place(Ui.Label(c, jobs == 1 ? "1 JOB" : jobs + " JOBS", 14, Tone.Accent, TextAnchor.MiddleRight, Ui.Face.Heading), new Vector2(1, 1), new Vector2(-14, -34), new Vector2(100, 20));
                y -= 68; starItems.Add(item);
            }
            detail = (RectTransform)Ui.Place(Ui.Panel(t, "Details"), new Vector2(1, .5f), new Vector2(-60, -30), new Vector2(600, 860)).transform; starName = Ui.Place(Ui.Label(detail, "", 40, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(28, -20), new Vector2(544, 48)); starReal = Wrap(Ui.Place(Ui.Label(detail, "", 17, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(28, -76), new Vector2(544, 190))); starGame = Wrap(Ui.Place(Ui.Label(detail, "", 17, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(28, -266), new Vector2(544, 580)));
            plot = Ui.Place(Ui.Button(detail, "", () => Plot(star.system)), Vector2.zero, new Vector2(28, 26), new Vector2(330, 52)); plotText = plot.GetComponentInChildren<Text>(); Ui.Place(Ui.Button(detail, "CLOSE  [M]", () => g.ToggleMap()), new Vector2(1, 0), new Vector2(-28, 26), new Vector2(200, 52)); stars.SetActive(false);
        }

        /// <summary>Place of a star on the chart: seen from the north, and lifted by how far north it lies.</summary>
        static Vector2 Flat(StarCatalogue.Entry e) { var p = StarSystemDefinition.Galactic(e.astronomy); return new Vector2((float)p.x, (float)p.z + (float)p.y * 0.35f) * StarScale; }
        /// <summary>From the system the ship is in to another star of the map.</summary>
        double LightYears(StarCatalogue.Entry e) => g.system.LightYearsTo(e.system);

        public void ShowStars(bool on) { stars.SetActive(on); tabText.text = on ? "THIS SYSTEM" : "STAR MAP"; if (on) SelectStar(starItems.First(i => g.course ? i.entry.system == g.course : i.entry.system != g.system).entry); else if (selected == null) Select(g.target ?? g.targets[0]); }

        /// <summary>Arrow keys walk through the list, Enter sets the course.</summary>
        void StarKeys()
        {
            if (g.automation != null) return; int step = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) ? 1 : Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ? -1 : 0; if (step != 0) { int at = starItems.FindIndex(i => i.entry.system == star.system); SelectStar(starItems[(at + step + starItems.Count) % starItems.Count].entry); g.audioDirector.Play("ui.ok"); }
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && plot.interactable) Plot(star.system);
        }
        public void PickStar(string system) => SelectStar(starItems.First(i => i.entry.system.id == system).entry);

        void SelectStar(StarCatalogue.Entry e)
        {
            star = e; starName.text = e.displayName.ToUpperInvariant(); var a = e.astronomy; var y = e.system; string H(string s) => $"<color=#F2A03D>{s}</color>\n"; bool here = y == g.system; string Names(SettlementDefinition d, bool makes) => string.Join(", ", d.market.Where(q => makes ? q.production - q.consumption > 0.05f : q.consumption - q.production > 0.05f).OrderByDescending(q => Mathf.Abs(q.production - q.consumption) * q.commodity.basePrice).Take(3).Select(q => q.commodity.displayName.ToLowerInvariant()));
            starReal.text = H("REAL ASTRONOMY") + $"{a.spectralType}, {a.temperatureK:0} K, {a.massSun:0.00} solar masses, {a.radiusSun:0.00} solar radii. {(a.distanceLightYears > 0 ? $"{a.distanceLightYears:0.00} light-years from the Sun." : "The Sun.")}\nPlanets: {e.planets}\n<color=#869AA0>{a.source}</color>";
            starGame.rectTransform.anchoredPosition = new Vector2(28, -76 - Mathf.Max(110, starReal.preferredHeight + 24)); var block = here ? null : g.FoldBlock(); int jobs = y.sites.Sum(s => g.WorkAt(s.id));
            starGame.text = H("IN THIS GAME") + y.description + "\n\n" + H(y.sites.Length == 1 ? "ONE PORT" : y.sites.Length + " PORTS") + string.Join("\n", y.sites.Select(s => $"<color=#D6E4E6>{s.displayName}</color>  <color=#869AA0>{s.kind.ToLowerInvariant()}{(s.placement == SitePlacement.Surface ? ", on the ground" : "")}</color>\n{(Names(s, true) is var made && made.Length > 0 ? "sells " + made : "makes nothing, deals in everything")}; wants {Names(s, false)}")) + "\n\n" + H("WHAT TO EXPECT") + $"{y.danger}\nPeople: {y.people}." + (jobs > 0 ? $"\n<color=#F2A03D>{jobs} of your contracts {(jobs == 1 ? "is" : "are")} due here.</color>" : "") + "\n\n" + (here ? "<color=#6FE0A0>You are here.</color>" : $"<color=#6FE0A0>{LightYears(e):0.0} light-years from {g.system.displayName}. The fold takes about {Game.FoldHours(g.system, y):0} hours of ship's time.</color>" + (block == null ? "" : $"\n<color=#869AA0>Before we can fold: {block.ToLowerInvariant()}.</color>"));
            plot.interactable = !here; plotText.text = here ? "YOU ARE HERE" : g.course == y ? "COURSE SET" : "SET FOLD COURSE"; foreach (var i in starItems) { bool on = i.entry.system == y; i.label.color = on ? Tone.Accent : i.entry.system == g.system ? Tone.Good : Tone.Text; i.rowName.color = i.label.color; i.row.color = on ? On : new Color(0.07f, 0.10f, 0.12f, 0.95f); }
            // Green ring: here. Amber ring and line: what is selected. Blue dashes: the course that is set, if it is another one.
            starMarks.Clear(); Vector2 At(StarSystemDefinition s) => starItems.First(i => i.entry.system == s).at; var me = At(g.system); var to = At(y); starMarks.Circle(me, 22, 2.5f, Tone.Good, 40); if (g.course && g.course != g.system && g.course != y) Dashes(me, At(g.course), Tone.Info.A(0.7f)); starGap.text = ""; if (!here) { var d = (to - me).normalized; starMarks.Circle(to, 22, 2.5f, Tone.Accent, 40); if ((to - me).magnitude > 46) starMarks.Line(me + d * 23, to - d * 23, 1.6f, Tone.Accent.A(0.8f)); starGap.text = $"{LightYears(e):0.0} LY"; var side = new Vector2(-d.y, d.x) * (d.x > 0 ? 16 : -16); starGap.rectTransform.anchoredPosition = (me + to) / 2 + side; } starMarks.SetVerticesDirty();
            void Dashes(Vector2 p, Vector2 q, Color c) { float l = (q - p).magnitude; var d = (q - p) / l; for (float s = 24; s < l - 24; s += 14) starMarks.Line(p + d * s, p + d * Mathf.Min(s + 8, l - 24), 2, c); }
        }

        public void Plot(StarSystemDefinition to) { g.course = to; g.audioDirector.Play("ui.ok"); var why = g.FoldBlock(); g.Companion(why == null ? "course_set" : "course_blocked", why == null ? $"COURSE FOR {to.star.displayName.ToUpperInvariant()} SET. PRESS K WHEN READY" : $"COURSE FOR {to.star.displayName.ToUpperInvariant()} SET. BEFORE WE FOLD: {why}", 7); if (MapOpen) g.ToggleMap(); }

        // ------------------------------------------------------------------ environment lab
        GameObject lab; Text labInfo; Slider labAngle; RectTransform labProfiles; public bool LabOpen => lab && lab.activeSelf;
        void BuildLab()
        {
            lab = Root("Environment lab"); var p = Ui.Place(Ui.Panel(lab.transform, "Panel", "ENVIRONMENT LAB"), new Vector2(0, .5f), new Vector2(40, 0), new Vector2(430, 640)); var t = p.transform; Wrap(Ui.Place(Ui.Label(t, "Development tool. It moves the clock and the sky, and can show the landing site under another environment. Departing restores the real place.", 16, Tone.Dim, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(24, -58), new Vector2(382, 70)));
            float x = 24; foreach (int h in new[] { 1, 3, 8 }) { int n = h; Ui.Place(Ui.Button(t, $"+{h} H", () => { if (!g.fold.Busy) for (int i = 0; i < 8; i++) g.Pass(n / 8.0); }, 19), new Vector2(0, 1), new Vector2(x, -142), new Vector2(122, 44)); x += 130; }
            Ui.Place(Ui.Label(t, "STAR POSITION (SURFACE SITES, WHEN LANDED)", 15, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(24, -206), new Vector2(382, 22)); labAngle = Ui.Place(Ui.Slider(t, -180, 180, 0, a => { if (g.LabSite) g.TurnSky(g.LabSite, a); }), new Vector2(0, 1), new Vector2(24, -232), new Vector2(382, 30)); Ui.Place(Ui.Label(t, "ENVIRONMENT", 15, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(24, -276), new Vector2(382, 22)); float y = -302;
            int nth = 0; foreach (var e in g.assets.environments.Where(q => q.kind != EnvironmentKind.Orbital)) { var env = e; Ui.Place(Ui.Button(t, e.displayName.ToUpperInvariant(), () => { if (g.LabSite) g.world.surface.Apply(env); }, 17), new Vector2(0, 1), new Vector2(24 + nth % 2 * 195, y), new Vector2(187, 40)); if (nth++ % 2 == 1) y -= 46; } if (nth % 2 == 1) y -= 46;
            Ui.Place(Ui.Button(t, "RESTORE THE REAL PLACE", ResetLab, 19), new Vector2(0, 1), new Vector2(24, y - 8), new Vector2(382, 40)); labInfo = Wrap(Ui.Place(Ui.Label(t, "", 17, Tone.Info, TextAnchor.LowerLeft), Vector2.zero, new Vector2(24, 18), new Vector2(382, 60)));
        }
        public void ToggleLab() { if (g.fold.InTunnel) return; lab.SetActive(!lab.activeSelf); }
        public void ResetLab() { if (labAngle) labAngle.SetValueWithoutNotify(0); g.ResetLab(); }
        void TickLab() { if (LabOpen) labInfo.text = $"{Concourse.Clock(g.save.clock)}\n{(g.station ? g.LightLine(g.station) : "")}"; }
    }
}
