using System;
using System.Collections.Generic;
using HumanityScattered.Data;
using Unity.Mathematics;

namespace HumanityScattered.Economy
{
    public enum TradeResult { Ok, NoStock, NoCredits, NoSpace, NoCargo, MarketFull, NotTraded, Invalid }

    /// <summary>
    /// One settlement's market. Stock moves with production, consumption and background traders; the price follows from
    /// stock alone, plus a small swing that is a pure function of the clock, so reloading never rerolls an offer.
    /// Every unit has its own price, which is what makes large orders cost more and buy-then-sell always lose money.
    /// </summary>
    public sealed class Market
    {
        /// <summary>Hours per simulation step. Fixed, so the result does not depend on how often the market is looked at.</summary>
        public const double Step = 0.25;
        public const double Elasticity = 0.62, Lowest = 0.45, Highest = 2.4, Swing = 0.07;
        public readonly SettlementDefinition site; public readonly MarketState state;

        public Market(SettlementDefinition s, MarketState m, double clock)
        {
            site = s; state = m;
            if (m.ids.Count == 0) m.clock = Math.Floor(clock / Step) * Step;
            foreach (var e in s.market) if (!m.ids.Contains(e.commodity.id)) { m.ids.Add(e.commodity.id); m.stock.Add(e.Balance); }
        }

        public int Find(string id) => Array.FindIndex(site.market, e => e.commodity.id == id);
        public double Stock(int i) => state.stock[state.ids.IndexOf(site.market[i].commodity.id)];
        void SetStock(int i, double v) => state.stock[state.ids.IndexOf(site.market[i].commodity.id)] = math.clamp(v, 0, site.market[i].capacity);

        public void Advance(double clock)
        {
            while (state.clock + Step <= clock)
            {
                state.clock += Step;
                for (int i = 0; i < site.market.Length; i++)
                {
                    var e = site.market[i]; double s = Stock(i), busy = 1 + 0.35 * Wave(i + 100, state.clock / 5);
                    // Production stops at a full store, consumption at an empty one; other traders close part of the gap.
                    SetStock(i, s + ((e.production - e.consumption) * busy + (e.target - s) * e.traffic) * Step);
                }
            }
        }

        /// <summary>Smooth noise in -1..1, the same for the same seed and time.</summary>
        double Wave(int channel, double t)
        {
            int k = (int)Math.Floor(t); double f = t - k; f = f * f * (3 - 2 * f);
            double V(int n) => new Unity.Mathematics.Random(math.hash(new int3(site.marketSeed + 17, channel, n)) | 1).NextDouble(-1, 1);
            return math.lerp(V(k), V(k + 1), f);
        }

        /// <summary>Middle price of one unit while the store holds this much.</summary>
        public double Mid(int i, double stock)
        {
            var e = site.market[i]; double level = Math.Pow(e.target / Math.Max(stock, e.target * 0.05), Elasticity);
            return e.commodity.basePrice * math.clamp(level, Lowest, Highest) * (1 + Swing * Wave(i, state.clock / 3));
        }

        public int Ask(int i) => UnitAsk(i, Stock(i)); public int Bid(int i) => UnitBid(i, Stock(i));
        int UnitAsk(int i, double stock) => Math.Max(2, (int)Math.Ceiling(Mid(i, stock - 0.5) * (1 + site.spread * 0.5)));
        int UnitBid(int i, double stock) => Math.Max(1, (int)Math.Floor(Mid(i, stock + 0.5) * (1 - site.spread * 0.5)));

        /// <summary>What buying this many units costs, unit by unit.</summary>
        public long CostToBuy(int i, int units) { long sum = 0; double s = Stock(i); for (int n = 0; n < units; n++) sum += UnitAsk(i, s - n); return sum; }
        public long PaidForSelling(int i, int units) { long sum = 0; double s = Stock(i); for (int n = 0; n < units; n++) sum += UnitBid(i, s + n); return sum; }

        public TradeResult CanBuy(SaveData p, int capacity, int i, int units)
        {
            if (units <= 0) return TradeResult.Invalid; if (i < 0) return TradeResult.NotTraded;
            if (units > (int)Stock(i)) return TradeResult.NoStock; if (p.CargoUnits + units > capacity) return TradeResult.NoSpace; return CostToBuy(i, units) > p.credits ? TradeResult.NoCredits : TradeResult.Ok;
        }

        public TradeResult CanSell(SaveData p, int i, int units)
        {
            if (units <= 0) return TradeResult.Invalid; if (i < 0) return TradeResult.NotTraded;
            if (units > p.Units(site.market[i].commodity.id)) return TradeResult.NoCargo; return Stock(i) + units > site.market[i].capacity ? TradeResult.MarketFull : TradeResult.Ok;
        }

        public TradeResult Buy(SaveData p, int capacity, int i, int units)
        {
            var r = CanBuy(p, capacity, i, units); if (r != TradeResult.Ok) return r;
            long cost = CostToBuy(i, units); p.credits -= cost; p.Add(site.market[i].commodity.id, units, cost); SetStock(i, Stock(i) - units); p.trades++; return r;
        }

        public TradeResult Sell(SaveData p, int i, int units)
        {
            var r = CanSell(p, i, units); if (r != TradeResult.Ok) return r;
            long pay = PaidForSelling(i, units); string id = site.market[i].commodity.id; int mined = p.Mined(id), found = p.Lot(id).salvaged; long cost = p.Take(id, units); mined -= p.Mined(id); found -= p.Lot(id)?.salvaged ?? 0;
            p.credits += pay; p.earned += pay - cost; p.fromMining += pay * mined / units; p.fromSalvage += pay * found / units; p.fromTrade += pay * (units - mined - found) / units - cost; SetStock(i, Stock(i) + units); p.trades++; return r;
        }

        /// <summary>Other people bring or fetch goods: the stock changes, within what the store can hold. Nobody is paid here.</summary>
        public void Haul(string commodity, int units) { int i = Find(commodity); if (i >= 0) SetStock(i, Math.Max(0, Math.Min(site.market[i].capacity, Stock(i) + units))); }

        int Most(int limit, Func<int, bool> ok) { int lo = 0, hi = Math.Max(0, limit); while (lo < hi) { int m = (lo + hi + 1) / 2; if (ok(m)) lo = m; else hi = m - 1; } return lo; }
        public int MostToBuy(SaveData p, int capacity, int i) => Most(Math.Min((int)Stock(i), capacity - p.CargoUnits), n => CanBuy(p, capacity, i, n) == TradeResult.Ok);
        public int MostToSell(SaveData p, int i) => Most(p.Units(site.market[i].commodity.id), n => CanSell(p, i, n) == TradeResult.Ok);

        public static string Explain(TradeResult r) => r switch
        {
            TradeResult.NoStock => "Not enough in stock here", TradeResult.NoCredits => "Not enough credits", TradeResult.NoSpace => "Not enough space in the hold", TradeResult.NoCargo => "You are not carrying that much",
            TradeResult.MarketFull => "Their store is full", TradeResult.NotTraded => "Not traded here", TradeResult.Invalid => "Nothing to trade", _ => ""
        };
    }

    /// <summary>All markets of the game, kept on one clock.</summary>
    public sealed class Markets
    {
        /// <summary>Hours between the ships of the great lines, the most one of them carries, and the price gap, as a share of the base price, below which nobody sends one.</summary>
        public const double LaneHours = 6; public const int LaneUnits = 6; const double LaneGap = 0.55, LanePerLightYear = 0.03;
        readonly SaveData save; readonly StarSystemDefinition[] systems; readonly Dictionary<string, Market> all = new Dictionary<string, Market>();
        /// <summary>With the star systems, goods also travel between them while nobody looks: a few numbers every six hours, no ships.</summary>
        public Markets(SaveData s, IEnumerable<SettlementDefinition> sites, StarSystemDefinition[] lanes = null)
        {
            save = s; systems = lanes;
            foreach (var d in sites) { var m = s.markets.Find(x => x.site == d.id); if (m == null) s.markets.Add(m = new MarketState { site = d.id }); all[d.id] = new Market(d, m, s.clock); }
        }
        public Market At(string site) => all.TryGetValue(site, out var m) ? m : null;
        public void Advance()
        {
            if (systems != null && all.Count > 0)
            {
                // At fixed hours, so that the result does not depend on how often somebody looks.
                if (save.lanes <= 0 || save.lanes > save.clock) save.lanes = Math.Floor(save.clock / LaneHours) * LaneHours;
                while (save.lanes + LaneHours <= save.clock) { save.lanes += LaneHours; foreach (var m in all.Values) m.Advance(save.lanes); Lanes(); }
            }
            foreach (var m in all.Values) m.Advance(save.clock);
        }

        readonly List<(Market m, int i, StarSystemDefinition sys, double price)> sellers = new List<(Market, int, StarSystemDefinition, double)>();
        /// <summary>One ship per commodity goes where it is worth most, if the way pays. Shortages stay shortages: six units do not fill a store.</summary>
        void Lanes()
        {
            var goods = new HashSet<string>(); foreach (var y in systems) foreach (var d in y.sites) foreach (var e in d.market) if (all.ContainsKey(d.id) && goods.Add(e.commodity.id))
                    {
                        string id = e.commodity.id; sellers.Clear(); foreach (var z in systems) foreach (var s in z.sites) if (all.TryGetValue(s.id, out var m)) { int i = m.Find(id); if (i >= 0) sellers.Add((m, i, z, m.Mid(i, m.Stock(i)) / e.commodity.basePrice)); }
                        double best = 0; int a = -1, b = -1; for (int x = 0; x < sellers.Count; x++) for (int w = 0; w < sellers.Count; w++)
                            {
                                if (sellers[x].sys == sellers[w].sys || sellers[x].m.Stock(sellers[x].i) < sellers[x].m.site.market[sellers[x].i].target * 0.6) continue;
                                double gain = sellers[w].price - sellers[x].price - LaneGap; if (gain <= best) continue; gain -= LanePerLightYear * sellers[x].sys.LightYearsTo(sellers[w].sys); if (gain > best) { best = gain; a = x; b = w; }
                            }
                        if (a < 0) continue; int units = Math.Min(LaneUnits, (int)(sellers[a].m.site.market[sellers[a].i].target * 0.05) + 1); sellers[a].m.Haul(id, -units); sellers[b].m.Haul(id, units);
                    }
        }
    }

    /// <summary>Where a good is worth taking and where it comes from, for the boards in the administration offices.</summary>
    public static class TradeNews
    {
        public struct Quote { public SettlementDefinition site; public StarSystemDefinition system; public double lightYears; public int price; }
        /// <summary>The best places for one good, seen from one port. selling: who pays most; otherwise who asks least. Only ports that really use, or really make, it are named.</summary>
        public static List<Quote> Best(StarSystemDefinition[] systems, Markets markets, SettlementDefinition from, string commodity, bool selling, int most = 3)
        {
            var home = Array.Find(systems, s => Array.IndexOf(s.sites, from) >= 0); var all = new List<Quote>();
            foreach (var y in systems) foreach (var d in y.sites) { if (d == from) continue; var m = markets.At(d.id); int i = m == null ? -1 : m.Find(commodity); if (i < 0) continue; float net = d.market[i].production - d.market[i].consumption; if (selling ? net > -0.05f : net < 0.05f) continue; all.Add(new Quote { site = d, system = y, lightYears = y == home ? 0 : home.LightYearsTo(y), price = selling ? m.Bid(i) : m.Ask(i) }); }
            all.Sort((a, b) => a.price == b.price ? string.CompareOrdinal(a.site.id, b.site.id) : selling ? b.price.CompareTo(a.price) : a.price.CompareTo(b.price)); if (all.Count > most) all.RemoveRange(most, all.Count - most); return all;
        }
    }

    public enum OwnershipResult { Ok, AlreadyOwned, NotOwned, AlreadyActive, CargoDoesNotFit, NoCredits }

    /// <summary>Who owns which ship. Cargo always belongs to the active ship and moves with it, or the switch is refused.</summary>
    public static class Ownership
    {
        public static OwnershipResult Acquire(SaveData s, string id, int price)
        {
            if (s.Ship(id) != null) return OwnershipResult.AlreadyOwned; if (price < 0 || s.credits < price) return OwnershipResult.NoCredits;
            s.credits -= price; s.ships.Add(new OwnedShip { id = id }); return OwnershipResult.Ok;
        }

        public static OwnershipResult CanSwitch(SaveData s, string id, int capacity)
            => s.Ship(id) == null ? OwnershipResult.NotOwned : s.activeShip == id ? OwnershipResult.AlreadyActive : s.CargoUnits > capacity ? OwnershipResult.CargoDoesNotFit : OwnershipResult.Ok;

        public static OwnershipResult Switch(SaveData s, string id, int capacity) { var r = CanSwitch(s, id, capacity); if (r == OwnershipResult.Ok) s.activeShip = id; return r; }
    }
}
