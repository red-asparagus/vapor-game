using System;

namespace VaporStore.Core
{
    public enum VaporUpgrade { Agents, Model, Managers, Templates, Players, Reviews, Testers, Trends, Approval }
    /// Bought with experience; they stay after a rewrite.
    public enum VaporPerk { Practice, Linter, TrendSense, Fans }

    /// Everything that is kept between visits.
    [Serializable]
    public sealed class VaporSave
    {
        public long Published;
        public double Money, Lines, Hired, Attention, PlayedByHumans, PlayedByBots, Seconds;
        public int[] Levels = new int[9];
        public long Drafts; // finished, but nobody clicked Publish yet
        public double ApprovalWait;
        public double Bugs, TrendAge, Pause, SaleLeft, SaleWait;
        public int TrendNoun = 1, TrendGenre = 15, Experience, Rewrites;
        public uint Trends;
        public bool Following;
        public int[] Perks = new int[4];
        public int Overflows, Seen; // Seen: one bit for every upgrade that was shown
        public int Goose; // reports about the goose so far; a rewrite does not remove it

        /// Stores from older versions of the game know fewer upgrades.
        public VaporSave Repair()
        {
            Array.Resize(ref Levels, 9); Array.Resize(ref Perks, 4);
            TrendNoun = Math.Max(0, Math.Min((int)VaporDesign.Nouns - 1, TrendNoun)); TrendGenre = Math.Max(0, Math.Min((int)VaporDesign.Genres - 1, TrendGenre)); return this;
        }
    }

    /// One thing to buy. Tiers have names; the others are simply counted.
    public sealed class VaporUpgradeDef
    {
        public readonly string Name, Effect;
        public readonly double FirstCost, CostGrowth;
        public readonly string[] Tiers;
        VaporUpgradeDef(string name, string effect, double first, double growth, string[] tiers = null) { Name = name; Effect = effect; FirstCost = first; CostGrowth = growth; Tiers = tiers; }

        public int MaxLevel => Tiers == null ? int.MaxValue : Tiers.Length - 1;

        /// In the order of the enum.
        public static readonly VaporUpgradeDef[] All =
        {
            new VaporUpgradeDef("Coding agent", "writes code all day, asks no questions", 15, 1.225),
            new VaporUpgradeDef("Faster model", "agents write twice as fast", 150, 6.3, new[]
                { "Autocomplete", "Intern 1", "Intern 2 Turbo", "Junior Pro", "Senior Mini", "Senior Max", "Genius 5 Final", "Genius 5 Final v2", "The Last Model" }),
            new VaporUpgradeDef("Manager agent", "hires free agents every 10 seconds", 3000, 5),
            new VaporUpgradeDef("Reuse", "half as much code per game", 400, 9.8, new[]
                { "Written from scratch", "Copy and paste", "New colours", "New title", "One new letter in the title", "Same game, new price", "Same game, new ID", "Only an ID" }),
            new VaporUpgradeDef("Players", "3 times more games get played", 600, 8.1, new[]
                { "Humans", "Humans with free weekends", "Players who click anything", "Agents that play", "Agents that play and like it", "A data centre of fans", "Simulated teenagers", "Games that play games" }),
            new VaporUpgradeDef("Reviews", "games sell for twice the price", 1000, 9.4, new[]
                { "No reviews", "A review by your mother", "Reviews by agents", "Mostly positive agents", "Very positive agents", "Agents that cry at the ending", "Game of the second" }),
            new VaporUpgradeDef("Test agent", "fixes bugs that other agents wrote", 2500, 6, new[]
                { "Players are the testers", "Works on my machine", "Tests that always pass", "Tests that test the tests", "Bugs renamed to features", "Nobody can prove a bug" }),
            new VaporUpgradeDef("Trend agent", "switches to new trends for you", 5000, 6, new[]
                { "You read the news", "Reads last week's news", "Reads the headlines", "Reads only the numbers", "Invents the trends" }),
            new VaporUpgradeDef("Auto-approve", "publishes without asking you", 120, 6, new[]
                { "Asks every time", "Allow once", "Allow for this session", "Allow always", "Stopped asking" }),
        };
    }

    public sealed class VaporPerkDef
    {
        public readonly string Name, Effect;
        VaporPerkDef(string name, string effect) { Name = name; Effect = effect; }
        /// In the order of the enum.
        public static readonly VaporPerkDef[] All =
        {
            new VaporPerkDef("Muscle memory", "50% more code from everybody"), new VaporPerkDef("Strict linter", "20% fewer new bugs"),
            new VaporPerkDef("Trend sense", "a fresh trend pays 0.5x more"), new VaporPerkDef("Loyal fans", "50% more games get played"),
        };
    }

    /// The rules of Vapor: code becomes games, played games become money, money becomes more code.
    public sealed class VaporState
    {
        public const long LastId = uint.MaxValue; // 4,294,967,295. ID 0 belongs to the store itself.
        const double LinesFromScratch = 30, FirstPrice = 5, HumanAttention = 2, HireSeconds = 10, OverflowBonus = 3;
        public const long TrendsFrom = 25, BugsFrom = 100, SaleFrom = 1000, RewriteFrom = 1000000;
        public const double TrendSeconds = 60, SaleSeconds = 12, SaleWaitSeconds = 90, SwitchSeconds = 2, MostBugs = 100;
        const double BugsPerSecond = .35, FixesPerTester = .08, BugsPerFix = 5, BugDamage = .006, SalePlayers = 4;
        public const double SalePrice = .5;
        const int OverflowExperience = 12;
        /// You always have one agent of your own; it works as fast as two.
        const double Assistant = 2;
        /// Players wait this long for something new.
        public const double Patience = 15;
        static readonly double[] ApprovalSeconds = { double.PositiveInfinity, 10, 5, 2, 0 };
        static readonly double[] TrendReaction = { double.PositiveInfinity, 25, 12, 4, 0 };

        public readonly VaporSave Data;
        public VaporState(VaporSave data = null) => Data = (data ?? new VaporSave()).Repair();

        public int Level(VaporUpgrade u) => Data.Levels[(int)u];
        public long Published => Data.Published;
        public double Money => Data.Money;
        public bool Full => Data.Published >= LastId;

        public double Agents => Math.Floor(Data.Hired);
        /// Late in the game a purchase is a whole team.
        public double AgentsPerHire => Math.Max(1, Math.Floor(Agents * .1));
        /// What one manager hires every ten seconds.
        public double HiresPerManager => Math.Max(1, Agents * .002);
        /// What the store remembers from its earlier lives.
        double Skill => Math.Pow(OverflowBonus, Data.Overflows) * Math.Pow(1.5, Perk(VaporPerk.Practice));
        public double LinesPerAgent => Math.Pow(2, Level(VaporUpgrade.Model)) * Skill;
        public double LinesPerSecond => (Assistant + Agents) * LinesPerAgent;
        public double LinesPerGame => LinesFromScratch / Math.Pow(2, Level(VaporUpgrade.Templates));
        public double GamesPerSecond => LinesPerSecond / LinesPerGame;
        public double LinesPerClick => Math.Max(Skill, LinesPerSecond * .03);
        /// How many new games per second somebody has time for.
        public double GamesPlayedPerSecond => HumanAttention * Math.Pow(3, Level(VaporUpgrade.Players)) * Math.Pow(1.5, Perk(VaporPerk.Fans)) * (OnSale ? SalePlayers : 1);
        /// The price before bugs, trends and sales change it.
        public double ListPrice => FirstPrice * Math.Pow(2, Level(VaporUpgrade.Reviews));
        public double Price => ListPrice * BugFactor * (Data.Following ? Hype : 1) * (OnSale ? SalePrice : 1);

        public int Perk(VaporPerk p) => Data.Perks[(int)p];
        public bool HasTrends => Published >= TrendsFrom;
        public bool HasBugs => Published >= BugsFrom;
        public bool HasSales => Published >= SaleFrom;
        /// Every bug makes all games a little cheaper.
        public double BugFactor => 1 - BugDamage * Data.Bugs;
        public double BugGrowth => !HasBugs || Agents < 1 ? 0 : BugsPerSecond * Math.Pow(.8, Perk(VaporPerk.Linter)) - FixesPerTester * Level(VaporUpgrade.Testers);
        /// What the trend of the minute pays now; it gets old quickly.
        public double Hype => HasTrends ? 1 + (2 + .5 * Perk(VaporPerk.TrendSense)) * Math.Max(0, 1 - Data.TrendAge / TrendSeconds) : 1;
        public bool OnSale => Data.SaleLeft > 0;
        public bool CanFollow => !Full && HasTrends && !Data.Following;
        public bool CanSell => !Full && HasSales && !OnSale && Data.SaleWait <= 0;

        public bool Fix() { if (Full || Data.Bugs <= 0) return false; Data.Bugs = Math.Max(0, Data.Bugs - BugsPerFix); return true; }
        /// Everybody drops the old idea. That costs two seconds of work.
        public bool Follow() { if (!CanFollow) return false; Data.Following = true; Data.Pause = SwitchSeconds; return true; }
        /// Half the price, four times the players. Useless when everything is played anyway.
        public bool StartSale() { if (!CanSell) return false; Data.SaleLeft = SaleSeconds; Data.SaleWait = SaleWaitSeconds; return true; }

        void Market(double seconds)
        {
            Data.Bugs = Math.Max(0, Math.Min(MostBugs, Data.Bugs + BugGrowth * seconds));
            if (Data.SaleLeft > 0) Data.SaleLeft = Math.Max(0, Data.SaleLeft - seconds); else Data.SaleWait = Math.Max(0, Data.SaleWait - seconds);
            if (!HasTrends) return;
            Data.TrendAge += seconds;
            if (Data.TrendAge >= TrendSeconds)
            {
                Data.TrendAge %= TrendSeconds; Data.Following = false; Data.Trends++;
                uint h = VaporGame.Mix(Data.Trends * 7919u + 13u); Data.TrendNoun = (int)(h % VaporDesign.Nouns); Data.TrendGenre = (int)(h / VaporDesign.Nouns % VaporDesign.Genres);
            }
            if (Data.TrendAge >= TrendReaction[Level(VaporUpgrade.Trends)]) Follow();
        }

        /// Experience for throwing everything away: 1 for a million games, 2 for ten million, 8 for a billion.
        public int RewriteGain => Published < RewriteFrom ? 0 : (int)Math.Floor(Math.Pow(Math.Log10(Published) - 5, 1.5) + 1e-9);
        public bool Rewrite()
        {
            int gain = RewriteGain; if (gain == 0 || Full) return false;
            Data.Experience += gain; Data.Rewrites++; Empty(); return true;
        }
        public int PerkCost(VaporPerk p) => Perk(p) + 1;
        public bool BuyPerk(VaporPerk p)
        {
            if (Data.Experience < PerkCost(p)) return false;
            Data.Experience -= PerkCost(p); Data.Perks[(int)p]++; return true;
        }

        void Empty()
        {
            Data.Published = 0; Data.Money = Data.Lines = Data.Hired = Data.Attention = Data.PlayedByHumans = Data.PlayedByBots = 0;
            Data.Drafts = 0; Data.ApprovalWait = 0; Data.Bugs = Data.TrendAge = Data.Pause = Data.SaleLeft = Data.SaleWait = 0; Data.Following = false;
            Array.Clear(Data.Levels, 0, Data.Levels.Length);
        }
        public double MoneyPerSecond => Full ? 0 : Math.Min(GamesPerSecond, GamesPlayedPerSecond) * Price;
        /// More games come out than anybody can play.
        public bool TooFewPlayers => GamesPerSecond > GamesPlayedPerSecond;
        public double Progress => Full ? 0 : Math.Min(1, Data.Lines / LinesPerGame);

        public double Cost(VaporUpgrade u)
        {
            var d = VaporUpgradeDef.All[(int)u];
            return Level(u) >= d.MaxLevel ? double.PositiveInfinity : Math.Ceiling(d.FirstCost * Math.Pow(d.CostGrowth, Level(u)));
        }
        public bool CanBuy(VaporUpgrade u) => !Full && Data.Money >= Cost(u);
        public bool TryBuy(VaporUpgrade u)
        {
            if (!CanBuy(u)) return false;
            Data.Money -= Cost(u); Data.Levels[(int)u]++;
            if (u == VaporUpgrade.Agents) Data.Hired += AgentsPerHire;
            return true;
        }

        public long Drafts => Data.Drafts;
        /// Nothing new for so long that players begin to leave.
        public bool PlayersWait => Drafts > 0 && Data.Attention >= MostAttention * .99;
        double MostAttention => Math.Max(3, GamesPlayedPerSecond * Patience);

        /// The player tells the agent to work faster. Returns the number of finished games.
        public long Hurry() { if (Full) return 0; Data.Lines += LinesPerClick; return Make(); }

        public long Tick(double seconds)
        {
            Data.Seconds += seconds;
            if (Full) return 0;
            Market(seconds);
            double work = Math.Max(0, seconds - Data.Pause); Data.Pause = Math.Max(0, Data.Pause - seconds);
            Data.Hired += Level(VaporUpgrade.Managers) * HiresPerManager * seconds / HireSeconds;
            Data.Lines += LinesPerSecond * work;
            Data.Attention = Math.Min(Data.Attention + GamesPlayedPerSecond * seconds, MostAttention);
            Make();
            Data.ApprovalWait += seconds;
            return Data.ApprovalWait >= ApprovalSeconds[Level(VaporUpgrade.Approval)] ? Publish() : 0;
        }

        /// Code becomes finished games, which then wait for a click.
        long Make()
        {
            double lines = LinesPerGame;
            if (Data.Lines < lines) return 0;
            long made = (long)Math.Min(Math.Floor(Data.Lines / lines), LastId - Data.Published - Data.Drafts);
            Data.Lines = Math.Max(0, Data.Lines - made * lines); Data.Drafts += made;
            if (Data.Published + Data.Drafts >= LastId) Data.Lines = 0;
            return made;
        }

        /// Everything that is finished goes to the store. Returns the number of new games.
        public long Publish()
        {
            long made = Data.Drafts; Data.ApprovalWait = 0; if (made == 0) return 0;
            Data.Drafts = 0; Data.Published += made;
            double played = Math.Min(made, Data.Attention); Data.Attention -= played;
            double humans = Math.Min(played, played * HumanAttention / GamesPlayedPerSecond);
            Data.PlayedByHumans += humans; Data.PlayedByBots += played - humans;
            Data.Money += played * Price;
            if (Full) Data.Lines = 0;
            return made;
        }

        /// One more game does not fit into 32 bits. The store starts again at 0, but the agents have learned something.
        public bool Overflow()
        {
            if (!Full) return false;
            Data.Overflows++; Data.Experience += OverflowExperience; Empty();
            return true;
        }
    }

    /// Plays Vapor like a sensible person, to check the pacing.
    public static class VaporPlan
    {
        /// Fixes bugs, follows trends and starts sales when that helps.
        public static void Act(VaporState s)
        {
            if (s.Drafts > 0) s.Publish();
            if (s.Data.Bugs >= 15) s.Fix();
            if (s.CanFollow && s.Hype > 1.5) s.Follow();
            if (s.CanSell && s.GamesPerSecond > s.GamesPlayedPerSecond * 3) s.StartSale();
        }

        /// The purchase that brings the most for the time it takes to save for it.
        public static VaporUpgrade Next(VaporState s)
        {
            var best = VaporUpgrade.Agents; double bestScore = -1, income = Math.Max(s.MoneyPerSecond, 1);
            for (int i = 0; i < VaporUpgradeDef.All.Length; i++)
            {
                var u = (VaporUpgrade)i; double cost = s.Cost(u); if (double.IsInfinity(cost)) continue;
                double gain;
                switch (u)
                {
                    case VaporUpgrade.Agents: gain = Math.Log(1 + s.AgentsPerHire / (s.Agents + 2)); break;
                    case VaporUpgrade.Model: gain = Math.Log(2); break;
                    case VaporUpgrade.Templates: gain = Math.Log(2); break;
                    case VaporUpgrade.Managers: gain = Math.Log(1 + 18 * s.HiresPerManager / Math.Max(s.Agents, 1)); break; // worth three minutes of hiring
                    case VaporUpgrade.Players: gain = s.GamesPerSecond > s.GamesPlayedPerSecond * .7 ? Math.Log(3) : 0; break;
                    case VaporUpgrade.Testers: gain = s.HasBugs ? .12 : 0; break;
                    case VaporUpgrade.Trends: gain = s.HasTrends ? .12 : 0; break;
                    case VaporUpgrade.Approval: gain = s.Level(u) == 0 ? .4 : .1; break;
                    default: gain = Math.Log(2); break;
                }
                if (s.TooFewPlayers && u != VaporUpgrade.Players && u != VaporUpgrade.Reviews && u != VaporUpgrade.Testers && u != VaporUpgrade.Trends && u != VaporUpgrade.Approval) gain *= .25;
                double score = gain / (Math.Max(0, cost - s.Money) / income + cost / income * .3 + 1);
                if (score > bestScore) { bestScore = score; best = u; }
            }
            return best;
        }
    }
}
