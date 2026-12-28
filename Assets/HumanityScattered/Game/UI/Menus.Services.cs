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
                    string label = flying ? "YOU FLY THIS SHIP" : own ? "CHANGE TO THIS SHIP" : $"BUY FOR {d.price:#,0}"; var btn = Ui.Place(Ui.Button(t, label, () => { var r = g.save.Ship(ship.id) == null ? g.Acquire(ship.id) : g.SwitchShip(ship.id); brokerNote = r == OwnershipResult.Ok ? $"{ship.displayName} is yours. Change to her whenever you are docked at a broker." : Say(r, ship); g.audioDirector.Play(r == OwnershipResult.Ok ? "ui.trade" : "ui.deny"); if (service) { Fill(); RefreshNow(); } }, 20), new Vector2(0, 0), new Vector2(12, 14), new Vector2(242, 48)); btn.interactable = !flying && (own || g.save.credits >= d.price); if (flying) btn.GetComponentInChildren<Text>().color = Tone.Good; else if (!btn.interactable) btn.GetComponentInChildren<Text>().color = Tone.Dim; x += 275;
                }
                Ui.Place(Ui.Label(b, brokerNote != "" ? brokerNote : "You keep every ship you buy. Cargo and stored equipment move with you; what is fitted to a ship stays on her.", 19, brokerNote != "" ? Tone.Accent : Tone.Dim), new Vector2(0, 1), new Vector2(4, -582), new Vector2(1360, 28));
            }
            Fill();
        }

        string Say(OwnershipResult r, ShipDefinition d) => r switch { OwnershipResult.CargoDoesNotFit => $"Your {g.save.CargoUnits} units do not fit in the {d.displayName}: she holds {Equipment.Capacity(g.save, d, g.assets)}. Sell some first.", OwnershipResult.AlreadyOwned => "You already own this ship.", OwnershipResult.NoCredits => "Not enough credits.", OwnershipResult.AlreadyActive => "You are flying this ship.", _ => "Not possible right now." };

        // ------------------------------------------------------------------ administration
        void Administration(RectTransform b)
        {
            var s = g.station; var e = s.site.environment; string H(string x) => $"<color=#F2A03D>{x}</color>\n"; Text T(float x, float w) => Wrap(Ui.Place(Ui.Label(b, "", 18, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(x, 0), new Vector2(w, 610))); var a = T(4, 640); var c = T(700, 660);
            string Trades(SettlementDefinition d) { string L(System.Func<MarketEntry, bool> f) => string.Join(", ", d.market.Where(f).Select(q => q.commodity.displayName.ToLowerInvariant())); return $"<color=#D6E4E6>{d.displayName}</color>  makes {L(q => q.production - q.consumption > 0.05f)}; needs {L(q => q.production - q.consumption < -0.05f)}"; }
            string routes = string.Join("\n", g.assets.Sites.Select(d => Trades(d) + (g.system.sites.Contains(d) ? "" : $"  <color=#869AA0>({g.assets.systems.First(q => q.sites.Contains(d)).displayName}, by fold)</color>")));
            refresh = () => a.text = H("THIS PLACE") + s.site.administration + "\n\n" + H("OUTSIDE NOW") + $"{Concourse.Clock(g.save.clock)}. {g.LightLine(s)}.\n{e.hazards}\n{e.shielding}\n\n" + H("WHO TRADES WHAT") + routes;
            c.text = H("OBSERVED") + (s.site.body ? $"{s.site.body.displayName}: a year of {s.site.body.astronomy.periodDays:0.00} days, {s.site.body.astronomy.semiMajorAxisAU:0.0000} AU from its star, at least {s.site.body.astronomy.minMassEarth:0.00} Earth masses. {s.site.body.unknown}" : $"{g.system.star.displayName}: {g.system.star.astronomy.spectralType}, {g.system.star.astronomy.temperatureK:0} K, {g.system.star.astronomy.distanceLightYears:0.00} light-years from the Sun.") + "\n\n" + H("NOT KNOWN, ASSUMED FOR THIS GAME") + (s.site.body ? s.site.body.assumption + "\n" : "") + e.assumed + "\n\n" + H("ONLY A MATTER OF LOOKS") + e.styled;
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
        GameObject stars; RectTransform detail; StarCatalogue.Entry star; Text starName, starReal, starGame; Button plot; Text plotText, tabText; readonly List<(RectTransform r, StarCatalogue.Entry e, Text label)> starItems = new List<(RectTransform, StarCatalogue.Entry, Text)>(); LineGraphic starChart;
        public bool StarsOpen => stars && stars.activeSelf;

        void BuildStars()
        {
            var tab = Ui.Place(Ui.Button(map.transform, "STAR MAP", () => ShowStars(!StarsOpen)), Vector2.one, new Vector2(-70, -46), new Vector2(300, 52)); tabText = tab.GetComponentInChildren<Text>(); stars = Ui.Fill(Ui.Node("Star map", map.transform)).gameObject; stars.transform.SetSiblingIndex(tab.transform.GetSiblingIndex()); Ui.Fill(Ui.Box(stars.transform, new Color(0.010f, 0.017f, 0.022f, 1))).raycastTarget = true; var t = stars.transform; starItems.Clear();
            Ui.Place(Ui.Label(t, "THE NEAR STARS", 52, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(70, -46), new Vector2(800, 60)); Ui.Place(Ui.Label(t, "REAL POSITIONS, SEEN FROM ABOVE THE CELESTIAL NORTH POLE. ONE RING IS FIVE LIGHT-YEARS", 20, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(72, -104), new Vector2(1000, 26));
            var area = Ui.Place(Ui.Node("Chart", t), new Vector2(0, .5f), new Vector2(620, -40), new Vector2(880, 880), new Vector2(.5f, .5f)); starChart = area.gameObject.AddComponent<LineGraphic>(); starChart.raycastTarget = false; const float k = 26; for (int i = 1; i <= 3; i++) starChart.Circle(Vector2.zero, i * 5 * k, 1.2f, Tone.Line.A(0.55f), 96, 0, 360, i == 3);
            foreach (var e in g.assets.catalogue.entries)
            {
                var item = e; var p = StarSystemDefinition.Galactic(e.astronomy); var at = new Vector2((float)p.x, (float)p.z) * k; bool open = e.system, here = e.system == g.system; float h = (float)p.y * k * 0.35f; starChart.Line(at, at + new Vector2(0, h), 1, Tone.Line.A(0.6f)); starChart.Circle(at, 3, 1, Tone.Line, 12); at.y += h;
                var b = Ui.Place(Ui.Icon(area, Ui.Dot, here ? Tone.Good : open ? Tone.Accent : e.astronomy.temperatureK > 5000 ? new Color(1, 0.93f, 0.75f) : new Color(0.85f, 0.42f, 0.28f), e.displayName), new Vector2(.5f, .5f), at, Vector2.one * (open ? 26 : 18)); b.raycastTarget = true; var bt = b.gameObject.AddComponent<Button>(); bt.navigation = new Navigation { mode = Navigation.Mode.None }; bt.onClick.AddListener(() => SelectStar(item));
                bool left = at.x > 0; var l = Ui.Place(Ui.Label(b.transform, e.displayName, 18, open ? Tone.Text : Tone.Dim, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, Ui.Face.Heading), new Vector2(left ? 1 : 0, .5f), new Vector2(left ? 8 : -8, 0), new Vector2(200, 22), new Vector2(left ? 0 : 1, .5f)); starItems.Add(((RectTransform)b.transform, e, l)); if (here) starChart.Circle(at, 24, 2, Tone.Good, 32);
            }
            detail = (RectTransform)Ui.Place(Ui.Panel(t, "Details"), new Vector2(1, .5f), new Vector2(-70, -20), new Vector2(620, 740)).transform; starName = Ui.Place(Ui.Label(detail, "", 40, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(30, -24), new Vector2(560, 48)); starReal = Wrap(Ui.Place(Ui.Label(detail, "", 20, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(30, -92), new Vector2(560, 330))); starGame = Wrap(Ui.Place(Ui.Label(detail, "", 20, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(30, -430), new Vector2(560, 200)));
            plot = Ui.Place(Ui.Button(detail, "", () => Plot(star.system)), Vector2.zero, new Vector2(30, 30), new Vector2(330, 52)); plotText = plot.GetComponentInChildren<Text>(); Ui.Place(Ui.Button(detail, "CLOSE  [M]", () => g.ToggleMap()), new Vector2(1, 0), new Vector2(-30, 30), new Vector2(210, 52)); stars.SetActive(false);
        }

        public void ShowStars(bool on) { stars.SetActive(on); tabText.text = on ? "THIS SYSTEM" : "STAR MAP"; if (on) SelectStar(g.assets.catalogue.entries.First(e => e.system && (g.course ? e.system == g.course : e.system != g.system))); else if (selected == null) Select(g.target ?? g.targets[0]); }

        void SelectStar(StarCatalogue.Entry e)
        {
            star = e; starName.text = e.displayName.ToUpperInvariant(); var a = e.astronomy; string H(string s) => $"<color=#F2A03D>{s}</color>\n"; double from = StarSystemDefinition.LightYearsBetween(a, g.system.star.astronomy); bool here = e.system == g.system;
            starReal.text = H("REAL ASTRONOMY") + $"Type  {a.spectralType}\nDistance  {a.distanceLightYears:0.00} light-years from the Sun\nMass  {a.massSun:0.00} Suns    Radius  {a.radiusSun:0.00} Suns\nTemperature  {a.temperatureK:0} K\nPlanets  {e.planets}\n<color=#869AA0>{a.source}</color>";
            starGame.text = H("IN THIS GAME") + (here ? "You are here." : $"{from:0.0} light-years from here.\n" + (e.system ? $"{e.system.description}\n\nThe fold takes about {Game.FoldHours(g.system, e.system):0} hours of ship's time. Your companion plots and flies it." : "Known to every navigator, but no fold route is open to it in this version.")); plot.interactable = e.system && !here; plotText.text = here ? "YOU ARE HERE" : !e.system ? "NO ROUTE" : g.course == e.system ? "COURSE SET" : "SET FOLD COURSE"; foreach (var (_, x, l) in starItems) l.color = x.displayName == e.displayName ? Tone.Accent : x.system ? Tone.Text : Tone.Dim;
        }

        public void Plot(StarSystemDefinition to) { g.course = to; g.audioDirector.Play("ui.ok"); var why = g.FoldBlock(); g.Companion(why == null ? "course_set" : "course_blocked", why == null ? $"COURSE FOR {to.star.displayName.ToUpperInvariant()} SET. PRESS K WHEN READY" : $"COURSE FOR {to.star.displayName.ToUpperInvariant()} SET. BEFORE WE FOLD: {why}", 7); if (MapOpen) g.ToggleMap(); }

        // ------------------------------------------------------------------ environment lab
        GameObject lab; Text labInfo; Slider labAngle; RectTransform labProfiles; public bool LabOpen => lab && lab.activeSelf;
        void BuildLab()
        {
            lab = Root("Environment lab"); var p = Ui.Place(Ui.Panel(lab.transform, "Panel", "ENVIRONMENT LAB"), new Vector2(0, .5f), new Vector2(40, 0), new Vector2(430, 640)); var t = p.transform; Wrap(Ui.Place(Ui.Label(t, "Development tool. It moves the clock and the sky, and can show the landing site under another environment. Departing restores the real place.", 16, Tone.Dim, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(24, -58), new Vector2(382, 70)));
            float x = 24; foreach (int h in new[] { 1, 3, 8 }) { int n = h; Ui.Place(Ui.Button(t, $"+{h} H", () => { if (!g.fold.Busy) for (int i = 0; i < 8; i++) g.Pass(n / 8.0); }, 19), new Vector2(0, 1), new Vector2(x, -142), new Vector2(122, 44)); x += 130; }
            Ui.Place(Ui.Label(t, "STAR POSITION (SURFACE SITES, WHEN LANDED)", 15, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(24, -206), new Vector2(382, 22)); labAngle = Ui.Place(Ui.Slider(t, -180, 180, 0, a => { if (g.LabSite) g.TurnSky(g.LabSite, a); }), new Vector2(0, 1), new Vector2(24, -232), new Vector2(382, 30)); Ui.Place(Ui.Label(t, "ENVIRONMENT", 15, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(24, -276), new Vector2(382, 22)); float y = -302;
            foreach (var e in g.assets.environments.Where(q => q.kind != EnvironmentKind.Orbital)) { var env = e; Ui.Place(Ui.Button(t, e.displayName.ToUpperInvariant(), () => { if (g.LabSite) g.world.surface.Apply(env); }, 19), new Vector2(0, 1), new Vector2(24, y), new Vector2(382, 40)); y -= 46; }
            Ui.Place(Ui.Button(t, "RESTORE THE REAL PLACE", ResetLab, 19), new Vector2(0, 1), new Vector2(24, y - 8), new Vector2(382, 40)); labInfo = Wrap(Ui.Place(Ui.Label(t, "", 17, Tone.Info, TextAnchor.LowerLeft), Vector2.zero, new Vector2(24, 18), new Vector2(382, 60)));
        }
        public void ToggleLab() { if (g.fold.InTunnel) return; lab.SetActive(!lab.activeSelf); }
        public void ResetLab() { if (labAngle) labAngle.SetValueWithoutNotify(0); g.ResetLab(); }
        void TickLab() { if (LabOpen) labInfo.text = $"{Concourse.Clock(g.save.clock)}\n{(g.station ? g.LightLine(g.station) : "")}"; }
    }
}
