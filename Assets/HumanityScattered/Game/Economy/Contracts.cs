using System;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Economy
{
    public enum ContractKind { Freight, Mining, Bounty, Escort, Protection, Distress, /* a large ship */ Warship, /* work done inside other ships */ Retrieval, Intelligence, Sabotage, Recovery }
    public enum ContractState { Available, Accepted, Completed, Failed }
    public enum ContractResult { Ok, Taken, TooMany, NoSpace, Gone, WrongPlace, NotAccepted, NothingToDeliver, NoTrust }

    /// <summary>One job. Offers are computed; a contract is written down from the moment it is accepted.</summary>
    [Serializable]
    public sealed class Contract
    {
        public string id = "", origin, destination, commodity, note = ""; public ContractKind kind; public ContractState state; public int units, delivered, difficulty = 1; public long reward, penalty;
        /// <summary>Hours allowed, 0: no deadline. Deadline and the other times are on the game clock.</summary>
        public double hours, deadline, accepted, closed;
        /// <summary>Security work: whom it is about, how many opponents, and where, in metres from the star.</summary>
        public string foe = "", ward = ""; public int foes; /* large ships: which one, and what has to be done to her */ public string vessel = ""; public int objective; public Combat.Objective Goal => (Combat.Objective)objective; public double x, y, z; public bool Security => kind >= ContractKind.Bounty;
        /// <summary>Boarding: the equipment that is wanted, and whether the work inside has been done.</summary>
        public string item = ""; public int step; public bool Boarding => kind >= ContractKind.Retrieval;
        public double3 Place => new double3(x, y, z);
        public bool Open => state == ContractState.Accepted; public int Left => units - delivered; public double TimeLeft(double clock) => deadline <= 0 ? double.PositiveInfinity : deadline - clock;
    }

    /// <summary>
    /// The contract boards and everything that can happen to a contract. A board is a pure function of the port, the office
    /// and the clock: reloading never rerolls it, and an offer that was once accepted keeps its number and cannot come back.
    /// </summary>
    public static class Contracts
    {
        /// <summary>Hours a board stays the same, offers per board, and how many contracts a pilot may have open.</summary>
        public const double BoardHours = 8; public const int FreightOffers = 6, MiningOffers = 4, SecurityOffers = 12, MostOpen = 6, History = 60;
        static long Board(double clock) => (long)Math.Floor(clock / BoardHours);

        public static IEnumerable<Contract> Open(SaveData s) => s.contracts.Where(c => c.Open);
        public static Contract Find(SaveData s, string id) => string.IsNullOrEmpty(id) ? null : s.contracts.Find(c => c.id == id);
        public static Contract Tracked(SaveData s) { var c = Find(s, s.tracked); return c != null && c.Open ? c : null; }

        // ------------------------------------------------------------------ offers
        static uint Seed(string text) { uint h = 2166136261; foreach (char c in text) h = (h ^ c) * 16777619; return math.hash(new uint2(h, 77)) | 1; }

        /// <summary>What hangs on the board now, without what the player has already taken.</summary>
        public static List<Contract> Offers(SaveData s, GameAssets a, SettlementDefinition site, ContractKind kind)
        {
            if (kind >= ContractKind.Bounty) return SecurityBoard(s, a, site).Where(c => c.kind == kind).ToList();
            var list = new List<Contract>(); long board = Board(s.clock); int n = kind == ContractKind.Freight ? FreightOffers : MiningOffers; if (!site.Offers(kind == ContractKind.Freight ? ServiceKind.Freight : ServiceKind.Mining)) return list;
            for (int i = 0; i < n; i++) { var c = kind == ContractKind.Freight ? Freight(a, site, board, i) : Mining(a, site, board, i); if (c != null && Find(s, c.id) == null) list.Add(c); } return list;
        }

        static StarSystemDefinition SystemOf(GameAssets a, SettlementDefinition d) => Array.Find(a.systems, x => Array.IndexOf(x.sites, d) >= 0);
        static float Net(MarketEntry e) => e.production - e.consumption;

        static Contract Freight(GameAssets a, SettlementDefinition from, long board, int slot)
        {
            string id = $"F-{from.id}-{board}-{slot}"; var r = new Random(Seed(id)); var home = SystemOf(a, from); var ports = a.Sites.Where(d => d != from && d.Offers(ServiceKind.Freight)).ToArray(); if (ports.Length == 0) return null;
            var local = ports.Where(d => SystemOf(a, d) == home).ToArray(); var far = ports.Where(d => SystemOf(a, d) != home).ToArray(); bool abroad = far.Length > 0 && (local.Length == 0 || slot % 3 == 2 || slot % 3 == 1 && r.NextFloat() < 0.35f); var to = abroad ? Abroad(a, home, from, far, r.NextFloat()) : local[r.NextInt(local.Length)]; double ly = abroad ? home.LightYearsTo(SystemOf(a, to)) : 0;
            // Something this port has and the other one wants, if there is such a thing.
            var goods = from.market.Where(e => e.capacity >= 100 && (Net(e) > 0.05f || to.market.Any(t => t.commodity == e.commodity && Net(t) < -0.05f))).Select(e => e.commodity).ToArray(); if (goods.Length == 0) goods = from.market.Select(e => e.commodity).ToArray(); var good = goods[r.NextInt(goods.Length)];
            // The first slots always fit a starter ship; the last ones want a freighter.
            int size = slot < 3 ? 0 : slot < 5 ? 1 : 2, units = size == 0 ? r.NextInt(5, 13) : size == 1 ? r.NextInt(14, 31) : r.NextInt(34, 61); int hurry = r.NextInt(3); // 0 no deadline, 1 normal, 2 express
            // Between the stars, time and pay grow with the distance: there is always enough of both for the fold and a landing at each end.
            double hours = hurry == 0 ? 0 : Math.Round((abroad ? 15 + 0.82 * ly : 9) * (hurry == 1 ? 1 : 0.62), 1); double pay = (abroad ? 620 + 28.6 * ly : 520) + units * ((abroad ? 30 + 1.65 * ly : 25) + good.basePrice * (abroad ? 0.19 : 0.1)); pay *= (hurry == 2 ? 1.35 : hurry == 1 ? 1.1 : 1) * r.NextDouble(0.93, 1.08);
            long reward = (long)(pay / 10) * 10; return new Contract { id = id, kind = ContractKind.Freight, origin = from.id, destination = to.id, commodity = good.id, units = units, reward = reward, penalty = reward / 5, hours = hours, difficulty = math.clamp(1 + (abroad ? 1 : 0) + (hurry == 2 ? 1 : 0) + (size == 2 ? 1 : 0), 1, 4), note = hurry == 2 ? "Express" : abroad ? "Lane freight" : "Local freight" };
        }

        /// <summary>Which other system wants a freighter: ports that need what is made here, and near ones, more often than the rest.</summary>
        static SettlementDefinition Abroad(GameAssets a, StarSystemDefinition home, SettlementDefinition from, SettlementDefinition[] far, float luck)
        {
            double Weight(SettlementDefinition d) => (from.market.Any(e => Net(e) > 0.05f && d.market.Any(t => t.commodity == e.commodity && Net(t) < -0.05f)) ? 3 : 1) / (4 + home.LightYearsTo(SystemOf(a, d))); double sum = far.Sum(Weight), at = luck * sum; foreach (var d in far) { at -= Weight(d); if (at <= 0) return d; } return far[far.Length - 1];
        }

        static Contract Mining(GameAssets a, SettlementDefinition at, long board, int slot)
        {
            string id = $"M-{at.id}-{board}-{slot}"; var r = new Random(Seed(id)); // which mineral: common ones first, one rare order per board
            bool icy = SystemOf(a, at).belt.mixture.icy >= 4; string good = slot == 0 ? (icy ? "water" : "ore") : slot == 1 ? (r.NextBool() ? "nickel_iron" : "water") : slot == 2 ? "nickel_iron" : r.NextFloat() < 0.6f ? "rare_earths" : "platinoids"; var c = a.Commodity(good); if (!c) return null;
            int units = good == "platinoids" ? r.NextInt(2, 5) : good == "rare_earths" ? r.NextInt(3, 8) : slot == 2 ? r.NextInt(16, 31) : r.NextInt(6, 13); bool timed = r.NextFloat() < 0.4f; double pay = 260 + units * (24 + c.basePrice * 1.35); if (timed) pay *= 1.2;
            return new Contract { id = id, kind = ContractKind.Mining, origin = at.id, destination = at.id, commodity = good, units = units, reward = (long)(pay * r.NextDouble(0.95, 1.08) / 10) * 10, hours = timed ? 20 : 0, difficulty = slot == 3 ? 3 : slot == 2 ? 2 : 1, note = slot == 3 ? "Assay order" : "Supply order" };
        }

        // ------------------------------------------------------------------ security work
        static readonly string[] Names = { "Harl Vetch", "Odile Crane", "Bones Marwick", "Tam Skerry", "Lise Corvane", "Uncle Pell", "Dragan Moss", "The Widow Ansel", "Kit Farrow", "Joss Ravel", "Silent Ruiz", "Ma Tolliver" }, Wards = { "Patient Mile", "Golden Kettle", "Second Harvest", "Anna's Promise", "Fair Copper", "Long Morning", "Honest Margin", "Quiet Lantern" };

        /// <summary>Everything on the board of a mercenary office, without what was taken. Whether a pilot is trusted with it is decided at the desk.</summary>
        public static List<Contract> SecurityBoard(SaveData s, GameAssets a, SettlementDefinition site)
        {
            var list = new List<Contract>(); if (!site.Offers(ServiceKind.Mercenary)) return list; long board = Board(s.clock); for (int i = 0; i < SecurityOffers; i++) { var c = Security(a, site, board, i); if (c != null && Find(s, c.id) == null) list.Add(c); } return list;
        }

        static Contract Security(GameAssets a, SettlementDefinition at, long board, int slot)
        {
            var sys = SystemOf(a, at); var others = sys.sites.Where(d => d != at).ToArray(); var kind = slot switch { 0 => ContractKind.Bounty, 1 => ContractKind.Escort, 2 => ContractKind.Protection, 3 => ContractKind.Distress, 4 => ContractKind.Bounty, 5 => ContractKind.Escort, 8 => ContractKind.Recovery, 9 => ContractKind.Intelligence, 10 => ContractKind.Retrieval, 11 => ContractKind.Sabotage, _ => ContractKind.Warship };
            if (kind == ContractKind.Escort && others.Length == 0) kind = slot == 5 ? ContractKind.Bounty : ContractKind.Distress; if (kind == ContractKind.Protection && (!sys.HasBelt || at.placement != SitePlacement.StarOrbit)) kind = ContractKind.Distress; string id = $"S-{at.id}-{board}-{slot}"; var r = new Random(Seed(id)); if (kind >= ContractKind.Retrieval) return Quiet(a, at, id, sys.Place(at).position, kind, sys, ref r);
            if (kind == ContractKind.Warship) return Large(at, id, sys.Place(at).position, slot == 7, sys, ref r); int hard = slot == 0 ? 1 : slot == 1 ? 1 : slot == 2 ? r.NextInt(1, 3) : slot == 3 ? 2 : slot == 4 ? 3 : 3; int foes = kind == ContractKind.Bounty || kind == ContractKind.Distress /* the fight is on before help arrives */ ? hard : hard + 1; double3 home = sys.Place(at).position, place = home; string to = at.id, ward = Wards[r.NextInt(Wards.Length)]; string note;
            switch (kind)
            {
                case ContractKind.Bounty: place = Clear(sys, home, ref r, 90, 260); note = hard >= 3 ? "Wanted, with company" : "Wanted"; break;
                case ContractKind.Escort: to = others[r.NextInt(others.Length)].id; note = "Escort"; break;
                case ContractKind.Protection: { var d = r.NextFloat2Direction(); place = math.round(home + new double3(d.x * 9000, 400, d.y * 9000)); note = "Guard duty"; break; }
                default: place = Clear(sys, home, ref r, 70, 190); note = "Distress call"; break;
            }
            double pay = kind switch { ContractKind.Bounty => 700 + 650 * foes, ContractKind.Escort => 900 + 420 * foes, ContractKind.Protection => 800 + 480 * foes, _ => 950 + 430 * foes }; long reward = (long)(pay * r.NextDouble(0.93, 1.1) / 10) * 10;
            return new Contract { id = id, kind = kind, origin = at.id, destination = to, commodity = "", units = 1, foes = foes, foe = Names[r.NextInt(Names.Length)], ward = ward, x = place.x, y = place.y, z = place.z, reward = reward, penalty = reward / 10, hours = kind == ContractKind.Distress ? 14 : 0, difficulty = hard, note = note };
        }

        static readonly string[] Hulls = { "Vulture's Due", "Iron Tithe", "Long Grievance", "Third Mercy", "Black Assize", "Widowmaker's Son", "Cold Dividend", "The Reckoner" };
        /// <summary>Work against a large ship. The first kind asks for something precise, the second is for well known pilots.</summary>
        static Contract Large(SettlementDefinition at, string id, double3 home, bool top, StarSystemDefinition sys, ref Random r)
        {
            var place = Clear(sys, home, ref r, 110, 280); string vessel = top ? r.NextFloat() < 0.65f ? "palisade" : "harrow_refit" : r.NextFloat() < 0.7f ? "harrow" : "harrow_refit"; var goal = top ? r.NextFloat() < 0.5f ? Combat.Objective.Destroy : Combat.Objective.Weapons : r.NextInt(3) switch { 0 => Combat.Objective.Propulsion, 1 => Combat.Objective.Sensors, _ => Combat.Objective.Weapons }; int foes = 1 + (top ? 1 : 0);
            double pay = (vessel == "palisade" ? 9800 : vessel == "harrow" ? 5200 : 6100) * (goal switch { Combat.Objective.Sensors => 0.75, Combat.Objective.Propulsion => 0.9, Combat.Objective.Weapons => 1.15, _ => 1 }); long reward = (long)(pay * r.NextDouble(0.95, 1.1) / 10) * 10;
            return new Contract { id = id, kind = ContractKind.Warship, origin = at.id, destination = at.id, commodity = "", units = 1, foes = foes, foe = Hulls[r.NextInt(Hulls.Length)], ward = "", vessel = vessel, objective = (int)goal, x = place.x, y = place.y, z = place.z, reward = reward, penalty = reward / 10, difficulty = top ? 4 : 3, note = top ? "Warship, with company" : "Warship" };
        }

        /// <summary>Work for people who are not seen. The hulls are the ones that have boarding ports; what is wanted from them is equipment no shop has.</summary>
        static Contract Quiet(GameAssets a, SettlementDefinition at, string id, double3 home, ContractKind kind, StarSystemDefinition sys, ref Random r)
        {
            var place = Clear(sys, home, ref r, 90, 240); float hull = r.NextFloat(); string vessel = kind == ContractKind.Recovery ? "hauler" : kind == ContractKind.Intelligence ? "harrow" : kind == ContractKind.Retrieval ? hull < 0.5f ? "harrow" : hull < 0.8f ? "harrow_refit" : "palisade" : hull < 0.6f ? "harrow_refit" : "palisade";
            int hard = kind == ContractKind.Recovery ? 1 : kind == ContractKind.Intelligence ? 2 : 3, foes = kind == ContractKind.Recovery ? r.NextInt(2) : kind == ContractKind.Intelligence ? 1 : 2; string item = ""; if (kind == ContractKind.Recovery || kind == ContractKind.Retrieval) { var legacy = Boardings.Rare(a, EquipmentTier.Legacy); var proto = Boardings.Rare(a, EquipmentTier.Prototype); var pool = kind == ContractKind.Recovery && legacy.Length > 0 ? legacy : proto; if (pool.Length == 0) return null; item = pool[r.NextInt(pool.Length)].id; }
            double pay = kind switch { ContractKind.Recovery => 2400 + 700 * foes, ContractKind.Intelligence => 3900, ContractKind.Retrieval => 6200, _ => 5400 } * (vessel == "palisade" ? 1.35 : 1); long reward = (long)(pay * r.NextDouble(0.95, 1.1) / 10) * 10;
            return new Contract { id = id, kind = kind, origin = at.id, destination = at.id, commodity = "", units = 1, foes = foes, foe = kind == ContractKind.Recovery ? "" : Hulls[r.NextInt(Hulls.Length)], ward = kind == ContractKind.Recovery ? Wards[r.NextInt(Wards.Length)] : "", vessel = vessel, item = item, x = place.x, y = place.y, z = place.z, reward = reward, penalty = reward / 10, difficulty = hard, note = kind switch { ContractKind.Recovery => "Abandoned ship", ContractKind.Intelligence => "Intelligence", ContractKind.Retrieval => "Equipment retrieval", _ => "Sabotage" } };
        }

        /// <summary>Recovery work that nobody has put a name to. It pays better than it should, and giving it up costs nothing.</summary>
        public static Contract Unsigned(GameAssets a, SettlementDefinition at, string id) { var sys = SystemOf(a, at); var r = new Random(Seed(id)); var c = Quiet(a, at, id, sys.Place(at).position, ContractKind.Recovery, sys, ref r); if (c == null) return null; c.reward = (long)(c.reward * 0.15) * 10; c.penalty = 0; c.note = "No sender"; return c; }

        /// <summary>A place in open space, some kilometres from a port and well clear of the star and every planet.</summary>
        /* in planet radii. Farlight itself orbits at 1.57, so more than this would leave it without contracts */ const double PlanetClearance = 1.6;
        static double3 Clear(StarSystemDefinition sys, double3 from, ref Random r, float least, float most)
        {
            // Whole metres, so that a saved place comes back exactly. When no try is good enough, the least bad one is taken.
            double3 best = from; double roomiest = double.MinValue; for (int i = 0; i < 60; i++)
            {
                var d = r.NextFloat2Direction(); double3 p = math.round(from + new double3(d.x, r.NextFloat(-0.06f, 0.06f), d.y) * r.NextFloat(least, most) * 1000); double room = math.length(p) / (sys.star.radiusKm * 2500); foreach (var b in sys.planets) room = math.min(room, math.distance(p, sys.PositionOf(b)) / (b.radiusKm * PlanetClearance * 1000));
                foreach (var w in sys.Wrecks) room = math.min(room, math.distance(p, (w.body ? sys.PositionOf(w.body) : sys.OutpostPosition) + (double3)(float3)w.offsetKm * 1000) / 20000); if (room > 1) return p; if (room > roomiest) { roomiest = room; best = p; }
            }
            return best;
        }

        /// <summary>The work is done. Pays exactly once, wherever the pilot is.</summary>
        public static bool Complete(SaveData s, GameAssets a, Contract c, string why, double share = 1)
        {
            if (!c.Open || !c.Security || !s.contracts.Contains(c)) return false; c.delivered = c.units; if (share < 1) c.reward = (long)(c.reward * share / 10) * 10; Close(s, c, ContractState.Completed, why); s.boarded.RemoveAll(b => b.key == c.id); s.credits += c.reward; s.earned += c.reward; s.fromSecurity += c.reward; Standing.Add(s, a.SystemOf(c.origin).id, Standing.Reward(c.difficulty)); return true;
        }

        // ------------------------------------------------------------------ life of a contract
        public static ContractResult CanAccept(SaveData s, Contract c, int capacity)
        {
            if (Find(s, c.id) != null) return ContractResult.Taken; if (c.state != ContractState.Available || c.id.Split('-')[2] != Board(s.clock).ToString()) return ContractResult.Gone; if (Open(s).Count() >= MostOpen) return ContractResult.TooMany; if (c.Security && Standing.Of(s, s.system) < Standing.Needed(c.difficulty)) return ContractResult.NoTrust;
            return c.kind == ContractKind.Freight && s.CargoUnits + c.units > capacity ? ContractResult.NoSpace : ContractResult.Ok;
        }

        /// <summary>Signs an offer. Freight is loaded at once, under the contract's seal.</summary>
        public static ContractResult Accept(SaveData s, Contract c, int capacity)
        {
            var r = CanAccept(s, c, capacity); if (r != ContractResult.Ok) return r; c.state = ContractState.Accepted; c.accepted = s.clock; c.deadline = c.hours > 0 ? s.clock + c.hours : 0; s.contracts.Add(c);
            if (c.kind == ContractKind.Freight) s.cargo.Add(new CargoLot { id = c.commodity, units = c.units, contract = c.id }); if (Tracked(s) == null) s.tracked = c.id; return r;
        }

        /// <summary>How many units could be handed over at this port now.</summary>
        public static int Deliverable(SaveData s, Contract c, string site) => !c.Open || c.Security || c.destination != site ? 0 : c.kind == ContractKind.Freight ? s.cargo.Where(l => l.contract == c.id).Sum(l => l.units) : Math.Min(c.Left, s.Mined(c.commodity));

        /// <summary>Hands over what there is. Freight goes in one piece; mined goods may come in several trips. Pays once, when complete.</summary>
        public static ContractResult Deliver(SaveData s, Contract c, string site)
        {
            if (!c.Open) return ContractResult.NotAccepted; if (c.destination != site) return ContractResult.WrongPlace; int n = Deliverable(s, c, site); if (n <= 0) return ContractResult.NothingToDeliver;
            if (c.kind == ContractKind.Freight) s.cargo.RemoveAll(l => l.contract == c.id); else s.earned -= s.Take(c.commodity, n, true); c.delivered += n; if (c.Left > 0) return ContractResult.Ok;
            Close(s, c, ContractState.Completed, "Delivered"); s.credits += c.reward; s.earned += c.reward; if (c.kind == ContractKind.Freight) s.fromFreight += c.reward; else s.fromMining += c.reward; return ContractResult.Ok;
        }

        /// <summary>Gives a contract up, or lets it fail. Sealed goods go back to the shipper; goods already mined and delivered are paid at a low rate.</summary>
        public static void Fail(SaveData s, Contract c, string why, GameAssets a = null)
        {
            if (!c.Open) return; s.cargo.RemoveAll(l => l.contract == c.id); s.aboard.RemoveAll(i => i.contract == c.id); s.boarded.RemoveAll(b => b.key == c.id); if (c.kind == ContractKind.Mining && a && c.delivered > 0) s.credits += (long)(c.delivered * a.Commodity(c.commodity).basePrice * 0.6f);
            if (c.Security && a) Standing.Add(s, a.SystemOf(c.origin).id, Standing.Broken); long fee = Math.Min(s.credits, c.penalty); s.credits -= fee; s.earned -= fee; Close(s, c, ContractState.Failed, why);
        }

        static void Close(SaveData s, Contract c, ContractState to, string why)
        {
            c.state = to; c.closed = s.clock; c.note = why; if (s.tracked == c.id) s.tracked = Open(s).OrderBy(x => x.TimeLeft(s.clock)).FirstOrDefault()?.id ?? "";
            // Old entries may go, but never one whose number is still on a board: that would offer the job again.
            var done = s.contracts.Where(x => !x.Open).OrderBy(x => x.closed).ToList(); for (int i = 0; i < done.Count - History; i++) if (done[i].accepted < s.clock - BoardHours * 2) s.contracts.Remove(done[i]);
        }

        /// <summary>Lets deadlines pass. Returns the contracts that failed now.</summary>
        public static List<Contract> Expire(SaveData s, GameAssets a) { List<Contract> late = null; foreach (var c in s.contracts) if (c.Open && c.deadline > 0 && s.clock > c.deadline) (late = late ?? new List<Contract>()).Add(c); if (late != null) foreach (var c in late) Fail(s, c, "Deadline missed", a); return late; }

        /// <summary>After loading: sealed goods without a contract disappear, a freight contract without its goods has failed.</summary>
        public static void Repair(SaveData s)
        {
            var seen = new HashSet<string>(); s.contracts.RemoveAll(c => c == null || string.IsNullOrEmpty(c.id) || c.units <= 0 || c.state == ContractState.Available || !seen.Add(c.id)); s.cargo.RemoveAll(l => !l.Own && Find(s, l.contract)?.Open != true);
            foreach (var c in s.contracts.Where(c => c.Open && c.kind == ContractKind.Freight).ToArray()) { var lots = s.cargo.Where(l => l.contract == c.id).ToArray(); if (lots.Length == 1) lots[0].units = c.units; else Fail(s, c, "Cargo lost"); }
        }

        public static string Explain(ContractResult r) => r switch
        {
            ContractResult.Taken => "You have already taken this one", ContractResult.TooMany => $"{MostOpen} open contracts are the limit", ContractResult.NoSpace => "Not enough free space in the hold", ContractResult.Gone => "No longer on the board", ContractResult.WrongPlace => "Not to be delivered here",
            ContractResult.NoTrust => "They do not know you well enough for this one", ContractResult.NotAccepted => "This contract is closed", ContractResult.NothingToDeliver => "Nothing to hand over yet", _ => ""
        };
    }
}
