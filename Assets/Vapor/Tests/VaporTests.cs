using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VaporStore.Core;
using NUnit.Framework;

public class VaporTests
{
    /// A sensible person: clicks a lot at first and buys what pays off.
    static (double minutes, double longestWait) Play(VaporState s)
    {
        const double dt = .1; double t = 0, last = 0, wait = 0, clicks = 0;
        while (!s.Full && t < 4 * 3600)
        {
            t += dt; s.Tick(dt); VaporPlan.Act(s);
            for (clicks += dt * (t < 600 ? 5 : 1); clicks >= 1; clicks--) s.Write();
            if (s.TryBuy(VaporPlan.Next(s))) { wait = Math.Max(wait, t - last); last = t; }
        }
        return (t / 60, Math.Max(wait, t - last));
    }

    [Test] public void AWholeStoreTakesAboutAnHourWithoutLongWaits()
    {
        var s = new VaporState(new VaporSave { Luck = 77777 }); var (minutes, wait) = Play(s);
        Assert.IsTrue(s.Full); Assert.AreEqual(4294967295, s.Published);
        Assert.That(minutes, Is.InRange(60, 90));
        Assert.Less(wait, 260); // luck moves it between 220 and 250
        for (int i = 0; i <= (int)VaporUpgrade.Reviews; i++) if (VaporUpgradeDef.All[i].Tiers != null) Assert.GreaterOrEqual(s.Data.Levels[i], VaporUpgradeDef.All[i].MaxLevel - 1, VaporUpgradeDef.All[i].Name);
        var (again, _) = OverflowAndPlay(s);
        Assert.Less(again, minutes);
    }

    static (double, double) OverflowAndPlay(VaporState s) { Assert.IsTrue(s.Overflow()); return Play(s); }

    /// Luck whose next prompt is good or bad.
    static uint LuckFor(bool good) => LuckFor(good ? VaporSlots.Times.Length - 1 : -1);
    static uint LuckFor(int prize) { for (uint i = 1; ; i++) { uint luck = i; if (VaporSlots.Draw(ref luck, VaporSlots.Good(0)).Prize == prize) return i; } }

    [Test] public void AGoodPromptIsAGameAndWaitsForPublish()
    {
        var s = new VaporState(new VaporSave { Luck = LuckFor(true) }); Assert.AreEqual(10, s.Money); Assert.AreEqual(0, s.Purse); Assert.IsFalse(s.TryBuy(VaporUpgrade.Agents));
        s.Tick(100); Assert.AreEqual(0, s.Drafts); Assert.IsFalse(s.StartSpin()); Assert.IsTrue(s.Stopped);
        Assert.IsTrue(s.BuyPack()); Assert.AreEqual(0, s.Money); Assert.AreEqual(10, s.Purse); Assert.AreEqual(1, s.Bet);
        s.Tick(100); Assert.AreEqual(0, s.Drafts); // nobody pulled the lever
        Assert.IsTrue(s.StartSpin()); Assert.IsFalse(s.StartSpin()); Assert.AreEqual(9, s.Purse);
        s.Tick(1.9); Assert.AreEqual(0, s.Drafts); s.Tick(.2); Assert.AreEqual(1, s.Drafts); Assert.AreEqual(9, s.Purse); Assert.IsFalse(s.Broken);
        s.Tick(100); Assert.AreEqual(1, s.Drafts); Assert.AreEqual(0, s.Money);
        Assert.AreEqual(1, s.Publish()); Assert.AreEqual(0, s.Drafts); Assert.AreEqual(1, s.Published); Assert.AreEqual(5, s.Money); Assert.AreEqual(0, s.Publish());
    }

    static VaporState Bad() { var s = new VaporState(new VaporSave { Luck = LuckFor(false), Purse = 100 }); Assert.IsTrue(s.StartSpin()); s.Tick(3); return s; }

    [Test] public void ABadPromptMakesNothing()
    {
        var s = Bad(); Assert.IsTrue(s.Broken); Assert.AreEqual(0, s.Drafts); s.Tick(100); Assert.AreEqual(0, s.Drafts);
        for (int i = 0; i < 40; i++) s.Write(); Assert.AreEqual(1, s.Drafts); Assert.IsFalse(s.Broken);
        s = Bad(); Assert.IsTrue(s.StartSpin()); Assert.IsFalse(s.Broken);
    }

    [Test] public void WritingCodeAlwaysWorksAndIsFree()
    {
        // No money, no tokens, no agents: forty clicks are a game
        var s = new VaporState(new VaporSave { Money = 0 }); Assert.IsTrue(s.Stopped); Assert.IsTrue(s.CanWrite);
        for (int i = 0; i < 39; i++) Assert.AreEqual(0, s.Write()); s.Tick(100); Assert.AreEqual(0, s.Drafts); Assert.AreEqual(1, s.Write()); Assert.AreEqual(1, s.Drafts); Assert.AreEqual(0, s.Data.Lines, 1e-9);
        s.Publish(); Assert.AreEqual(5, s.Money); Assert.AreEqual(0, s.Data.Tokens);
        // While the reels turn, and a new prompt or a load does not lose the code
        s = new VaporState(new VaporSave { Luck = LuckFor(false), Purse = 100 }); for (int i = 0; i < 20; i++) s.Write(); Assert.IsTrue(s.StartSpin()); Assert.IsTrue(s.CanWrite); s.Tick(3); Assert.AreEqual(20, s.Data.Lines);
        s = new VaporState(UnityEngine.JsonUtility.FromJson<VaporSave>(UnityEngine.JsonUtility.ToJson(s.Data))); for (int i = 0; i < 20; i++) s.Write(); Assert.AreEqual(1, s.Drafts);
        // Agents without tokens do nothing, but you can
        s = new VaporState(new VaporSave { Hired = 100, Money = 0 }); Assert.IsTrue(s.Stopped); for (int i = 0; i < 40; i++) s.Write(); Assert.Greater(s.Drafts, 0);
        // Prompting is faster than writing, or nobody would buy tokens: seven clicks a second against the first model
        s = new VaporState(); Assert.Greater(s.GamesPerSecond, 7 * s.LinesPerClick / VaporState.LinesPerGame);
    }

    [Test] public void OnlyAutocompletionWritesMoreLinesPerClick()
    {
        var s = new VaporState(new VaporSave { Hired = 5000, Overflows = 2, Money = 1000 }); s.Data.Perks[(int)VaporPerk.Practice] = 3;
        for (int level = 0; level <= 3; level++)
        {
            Assert.AreEqual(1 + level, s.LinesPerClick); double before = s.Data.Lines; s.Write(); Assert.AreEqual(1 + level, s.Data.Lines - before);
            Assert.AreEqual(level < 3, s.TryBuy(VaporUpgrade.Completion));
        }
    }

    [Test] public void AGoodPromptMakesMoreGamesAndNeverTokens()
    {
        for (int prize = 0; prize < VaporSlots.Times.Length; prize++)
        {
            var s = new VaporState(new VaporSave { Luck = LuckFor(prize), Purse = 100 }); s.StartSpin(); double purse = s.Purse; s.Tick(2.1);
            Assert.AreEqual(VaporSlots.Times[prize], s.Drafts); Assert.AreEqual(purse, s.Purse);
        }
    }

    [Test] public void ABadPromptNeverLosesWhatAgentsWrote()
    {
        VaporState After(int prize) { var s = Rich(new VaporSave { Hired = 1200, Luck = LuckFor(prize) }); s.Tick(2.1); return s; }
        var bad = After(-1); long written = bad.Drafts; Assert.AreEqual(1200 * 4.5 / 40, written, 1); Assert.IsFalse(bad.Broken);
        Assert.AreEqual(written + 1200, After(4).Drafts); Assert.AreEqual(written + 3 * 1200, After(3).Drafts);
        // Your own code comes on top
        long games = 0; for (int i = 0; i < 40; i++) games += bad.Write(); Assert.Greater(games, 0); Assert.AreEqual(written + games, bad.Drafts);
    }

    [Test] public void EveryAgentOnAPromptCostsATokenAndCanWin()
    {
        foreach (int team in new[] { 1, 5, 10, 50, 0 })
        {
            var s = new VaporState(new VaporSave { Team = 1, Hired = 70, Purse = 1000, Luck = LuckFor(3) }); Assert.IsTrue(s.Choose(team)); int n = team == 0 ? 70 : team;
            Assert.AreEqual(n, s.Bet); Assert.IsFalse(s.Auto); Assert.IsTrue(s.CanPrompt); s.Tick(100); Assert.AreEqual(0, s.Data.Spins); // they wait for you
            Assert.IsTrue(s.StartSpin()); Assert.AreEqual(1000 - n, s.Purse); s.Choose(1); // too late for this prompt
            s.Tick(2.1); Assert.AreEqual(3 * n + Math.Floor(n * 4.5 / 40), s.Drafts); s.Tick(100); Assert.AreEqual(1, s.Data.Spins);
        }
    }

    [Test] public void ReuseCopiesEveryGame()
    {
        for (int level = 0; level <= VaporUpgradeDef.All[(int)VaporUpgrade.Templates].MaxLevel; level++)
        {
            int copies = 1 << level; VaporState With(int prize) { var x = new VaporState(new VaporSave { Purse = 100, Luck = LuckFor(prize) }); x.Data.Levels[(int)VaporUpgrade.Templates] = level; return x; }
            // The same work, but it comes out many times: by hand and from a prompt
            var s = With(4); for (int i = 0; i < 39; i++) Assert.AreEqual(0, s.Write()); Assert.AreEqual(copies, s.Write()); Assert.AreEqual(0, s.Data.Lines, 1e-9);
            s = With(4); s.StartSpin(); s.Tick(2.1); Assert.AreEqual(copies, s.Drafts);
            s = With(-1); s.StartSpin(); s.Tick(2.1); Assert.AreEqual(0, s.Drafts);
        }
    }

    [Test] public void AWinIsAgentsTimesPrizeTimesBonus([Values(0, 2)] int reuse, [Values(0, 1)] int memory, [Values(0, 3)] int words)
    {
        var s = new VaporState(new VaporSave { Team = 10, Hired = 10, Purse = 100, Luck = LuckFor(2) }); s.Data.Levels[(int)VaporUpgrade.Templates] = reuse; s.Data.Levels[(int)VaporUpgrade.Wins] = words; s.Data.Perks[(int)VaporPerk.Practice] = memory;
        Assert.IsTrue(s.StartSpin()); double bonus = Math.Pow(2, reuse) * Math.Pow(1.5, memory); int prize = 5 * (1 + words);
        Assert.AreEqual(prize, s.SpinTimes); Assert.AreEqual(bonus, s.GamesPerAgent, 1e-9); Assert.AreEqual(memory > 0, s.HasSkill); Assert.AreEqual(10 * prize * bonus, s.SpinGames, 1e-6);
        double written = Math.Floor(10 * s.LinesPerAgent * 3 / VaporState.LinesPerGame + 1e-9) * s.Copies; s.Tick(2.1); Assert.AreEqual(s.SpinGames + written, s.Drafts);
    }

    [Test] public void TeamsAreNeverLargerThanYouCanPay()
    {
        var s = new VaporState(new VaporSave { Team = 1, Hired = 7, Purse = 3, Money = 100 }); Assert.IsFalse(s.Choose(10)); Assert.IsTrue(s.Choose(5)); Assert.AreEqual(3, s.Bet); Assert.IsTrue(s.StartSpin()); Assert.AreEqual(0, s.Purse); s.Tick(3); Assert.IsTrue(s.Stopped);
        Assert.IsTrue(s.BuyPack()); Assert.AreEqual(25, s.Purse); Assert.AreEqual(5, s.Bet);
        double[] Teams(double agents) { var x = new VaporState(new VaporSave { Hired = agents }); return Enumerable.Range(0, VaporState.Teams).Select(x.TeamAt).ToArray(); }
        CollectionAssert.AreEqual(new double[] { 1, 5, 10, 50, 100, 500 }, Teams(0)); CollectionAssert.AreEqual(new double[] { 1, 5, 10, 50, 100, 500 }, Teams(100)); CollectionAssert.AreEqual(new double[] { 50, 100, 500, 1000, 5000, 10000 }, Teams(7000));
        Assert.IsFalse(new VaporState().Choose(1)); Assert.AreEqual(1, new VaporState().Bet);
    }

    [Test] public void AgentsMakeCodingFasterAndTheModelMakesPromptsBetter()
    {
        VaporState With(int agents, int model) { var s = Rich(new VaporSave { Hired = agents, Luck = 5 }); s.Data.Levels[(int)VaporUpgrade.Model] = model; return s; }
        Assert.AreEqual(With(5, 0).LinesPerSecond, With(5, 9).LinesPerSecond); Assert.Greater(With(6, 0).LinesPerSecond, With(5, 0).LinesPerSecond); Assert.AreEqual(With(5, 0).Good, With(50, 0).Good);
        int most = VaporUpgradeDef.All[(int)VaporUpgrade.Model].MaxLevel; Assert.AreEqual(9, most); for (int i = 0; i < most; i++) Assert.Greater(VaporSlots.Good(i + 1), VaporSlots.Good(i));
        foreach (int model in new[] { 0, 5, 9 }) { var s = With(20, model); double want = s.GamesPerSecond * 20000; s.Tick(20000); Assert.AreEqual(want, s.Drafts, want * .05); }
    }

    [Test] public void EveryTierStartsWithNone() { foreach (var d in VaporUpgradeDef.All) if (d.Tiers != null) Assert.AreEqual("None", d.Tiers[0]); }

    static VaporState Rich(VaporSave d) { d.Purse = 1e12; d.Team = 0; d.AutoSpin = true; return new VaporState(d); }

    [Test] public void AgentsPullTheLeverUntilTheTokensAreGone()
    {
        var s = Rich(new VaporSave { Hired = 1, Luck = 9 }); s.Tick(100); Assert.That(s.Data.Spins, Is.InRange(33, 35)); Assert.GreaterOrEqual(s.Drafts, 10);
        // Many games in one spin, and small steps make as many as a big one
        s = Rich(new VaporSave { Hired = 298, Luck = 9 }); s.Tick(200); Assert.That(s.Data.Spins, Is.InRange(66, 68)); Assert.Greater(s.Drafts, 1000);
        var many = Rich(new VaporSave { Hired = 298, Luck = 9 }); for (int i = 0; i < 20000; i++) many.Tick(.01); Assert.AreEqual(s.Drafts, many.Drafts, 1600); // one prompt more or less
        s = new VaporState(new VaporSave { Hired = 1, AutoSpin = true, Money = 0 }); s.Tick(100); Assert.AreEqual(0, s.Drafts); Assert.IsTrue(s.Stopped);
        // Later the shop helps itself
        s = new VaporState(new VaporSave { Hired = 1, AutoSpin = true, Money = 1000, Published = 50, Luck = 9 }); s.Tick(100); Assert.Greater(s.Drafts, 8); Assert.Less(s.Money, 1000);
        s = new VaporState(new VaporSave { Hired = 1, AutoSpin = true, Money = 1000, Published = 50, TopUp = false }); s.Tick(100); Assert.AreEqual(0, s.Drafts); Assert.AreEqual(1000, s.Money);
    }

    [Test] public void NobodyIsEverStuck()
    {
        var s = new VaporState(new VaporSave { Money = 0 }); Assert.IsTrue(s.Stopped); Assert.IsFalse(s.BuyPack()); Assert.IsTrue(s.Try()); Assert.AreEqual(5, s.Purse); Assert.IsFalse(s.Try());
        for (uint luck = 1; luck <= 200; luck++)
        {
            s = new VaporState(new VaporSave { Luck = luck });
            for (int i = 0; i < 200; i++) { VaporPlan.Act(s); for (int k = 0; k < 20; k++) s.Write(); s.Tick(2); for (int k = 0; k < 20; k++) s.Write(); }
            Assert.Greater(s.Published + s.Drafts, 190);
        }
    }

    [Test] public void OneGameCanBePublishedBeforeOlderOnes()
    {
        var s = new VaporState(new VaporSave { Drafts = 5, Money = 0 }); s.Tick(20);
        long[] Store() => Enumerable.Range(1, (int)s.Published).Select(i => s.IdOf(i)).ToArray();
        Assert.IsTrue(s.Publish(4)); Assert.IsFalse(s.Publish(4)); Assert.IsFalse(s.Publish(6)); Assert.IsFalse(s.Publish(0));
        Assert.AreEqual(1, s.Published); Assert.AreEqual(4, s.Drafts); Assert.AreEqual(5, s.Money); Assert.IsTrue(s.Has(4)); Assert.IsFalse(s.Has(1)); CollectionAssert.AreEqual(new[] { 4L }, Store());
        Assert.IsTrue(s.Publish(2)); Assert.IsTrue(s.Publish(1)); CollectionAssert.AreEqual(new[] { 1L, 2, 4 }, Store()); Assert.AreEqual(2, s.Unbroken);
        s = new VaporState(UnityEngine.JsonUtility.FromJson<VaporSave>(UnityEngine.JsonUtility.ToJson(s.Data)).Repair()); Assert.IsTrue(s.Has(4)); Assert.IsFalse(s.Has(3)); Assert.AreEqual(3, s.PlaceOf(4));
        Assert.IsTrue(s.Publish(3)); Assert.AreEqual(4, s.Unbroken); Assert.IsEmpty(s.Data.Early);
        s.Data.Drafts = 3; s.Tick(30); Assert.IsTrue(s.Publish(7)); long wait = s.Drafts; Assert.AreEqual(wait, s.Publish()); Assert.IsEmpty(s.Data.Early); Assert.AreEqual(7, s.Published); Assert.AreEqual(0, s.Drafts); Assert.AreEqual(35, s.Money);
    }

    [Test] public void AutoApproveStopsAsking()
    {
        var s = Rich(new VaporSave { Hired = 28, Luck = 9 }); s.Data.Levels[(int)VaporUpgrade.Approval] = 1;
        for (int i = 0; i < 9; i++) s.Tick(1);
        Assert.AreEqual(0, s.Published); s.Tick(1.01); Assert.Greater(s.Published, 0); long before = s.Published;
        s.Data.Levels[(int)VaporUpgrade.Approval] = 4; s.Tick(30); Assert.Greater(s.Published, before); Assert.AreEqual(0, s.Drafts);
    }

    [Test] public void PlayersWaitAWhileButNotForever()
    {
        var s = Rich(new VaporSave { Hired = 1000, Luck = 9 }); s.Tick(15); Assert.IsTrue(s.PlayersWait); s.Publish(); double soon = s.Money;
        s = Rich(new VaporSave { Hired = 1000, Luck = 9 }); s.Tick(100); s.Publish(); Assert.AreEqual(soon, s.Money, 1e-6);
    }

    [Test] public void NothingFitsBehindTheLastIdAndOneMoreGameEmptiesTheStore()
    {
        var s = Rich(new VaporSave { Published = VaporState.LastId - 1, Money = 1e9, Hired = 1e6, Luck = LuckFor(true) });
        s.Tick(100); Assert.AreEqual(1, s.Drafts); Assert.AreEqual(1, s.Data.Spins); Assert.AreEqual(0, s.Write()); Assert.AreEqual(1, s.Publish());
        Assert.IsTrue(s.Full); Assert.AreEqual(0, s.Write()); Assert.AreEqual(0, s.Publish()); Assert.AreEqual(0, s.Tick(100)); Assert.AreEqual(VaporState.LastId, s.Published);
        Assert.IsFalse(s.CanBuy(VaporUpgrade.Agents));
        Assert.IsTrue(s.Overflow());
        Assert.AreEqual(0, s.Published); Assert.AreEqual(VaporState.StartMoney, s.Money); Assert.AreEqual(0, s.Purse); Assert.AreEqual(3 * new VaporState().LinesPerAgent, s.LinesPerAgent);
        Assert.IsFalse(s.Overflow());
    }

    [Test] public void GamesWithoutPlayersEarnNothing()
    {
        var s = Rich(new VaporSave { Hired = 10000, Money = 0, Luck = 9 });
        s.Tick(30); s.Publish(); double money = s.Money; long games = s.Published;
        Assert.IsTrue(s.TooFewPlayers);
        Assert.Less(money, games * s.Price * .1);
        Assert.AreEqual(money, (s.Data.PlayedByHumans + s.Data.PlayedByBots) * 5, .01);
    }

    [Test] public void EveryIdHasItsOwnPlace()
    {
        for (int x = 0; x < 200; x++) for (int y = 0; y < 200; y++) Assert.AreEqual((x, y), VaporPlace.Of(VaporPlace.IdAt(x, y)));
        Assert.AreEqual(200 * 200, Enumerable.Range(0, 200).SelectMany(x => Enumerable.Range(0, 200).Select(y => VaporPlace.IdAt(x, y))).Where(id => id < 200 * 200).Distinct().Count());
        var r = new Random(5);
        for (int i = 0; i < 20000; i++) { int x = r.Next(VaporPlace.Side), y = r.Next(VaporPlace.Side); Assert.AreEqual((x, y), VaporPlace.Of(VaporPlace.IdAt(x, y))); }
        Assert.AreEqual(uint.MaxValue, VaporPlace.IdAt(0, VaporPlace.Side - 1));
    }

    [Test] public void ASavedStoreComesBackTheSame()
    {
        var s = new VaporState(new VaporSave { Published = 4000000001, Money = 123456789.5, Hired = 77, Overflows = 2, Seen = 63 });
        s.TryBuy(VaporUpgrade.Players); s.Tick(3);
        var back = UnityEngine.JsonUtility.FromJson<VaporSave>(UnityEngine.JsonUtility.ToJson(s.Data));
        Assert.AreEqual(s.Published, back.Published); Assert.AreEqual(s.Money, back.Money, 1e-3); Assert.AreEqual(s.Data.Hired, back.Hired, 1e-9);
        CollectionAssert.AreEqual(s.Data.Levels, back.Levels); Assert.AreEqual(2, back.Overflows); Assert.AreEqual(s.Data.Seen, back.Seen);
    }

    [Test] public void BugsMakeGamesCheaperUntilSomebodyFixesThem()
    {
        var s = new VaporState(new VaporSave { Published = 1000, Hired = 1 }); double price = s.Price;
        s.Tick(100); Assert.AreEqual(35, s.Data.Bugs, .01); Assert.AreEqual(price * .79, s.Price, .01);
        while (s.Fix()) { }
        Assert.AreEqual(price, s.Price, 1e-9);
        s.Data.Levels[(int)VaporUpgrade.Testers] = 6; s.Tick(500); Assert.AreEqual(0, s.Data.Bugs);
        s.Data.Levels[(int)VaporUpgrade.Testers] = 0; s.Tick(5000); Assert.AreEqual(100, s.Data.Bugs); Assert.Greater(s.Price, 0);
    }

    [Test] public void ATrendPaysForAMinuteAndCostsTwoSecondsOfWork()
    {
        var s = Rich(new VaporSave { Published = 30, Hired = 28, Luck = LuckFor(true) }); double price = s.Price;
        Assert.IsTrue(s.Follow()); Assert.IsFalse(s.Follow()); Assert.AreEqual(price * 3, s.Price, 1e-9);
        s.Tick(2); Assert.AreEqual(0, s.Drafts);
        s.Tick(2.1); Assert.Greater(s.Drafts, 0);
        s.Tick(56.9); Assert.IsFalse(s.Data.Following); Assert.AreEqual(price, s.Price, 1e-9);
        s.Data.Levels[(int)VaporUpgrade.Trends] = 5; s.Tick(.1); Assert.IsTrue(s.Data.Following);
        Assert.IsFalse(new VaporState().Follow());
    }

    [Test] public void ASaleBringsPlayersAndThenHasToWait()
    {
        var s = new VaporState(new VaporSave { Published = 2000 }); double players = s.GamesPlayedPerSecond, price = s.Price;
        Assert.IsTrue(s.StartSale()); Assert.AreEqual(players * 4, s.GamesPlayedPerSecond); Assert.AreEqual(price / 2, s.Price);
        s.Tick(12); Assert.IsFalse(s.OnSale); Assert.IsFalse(s.StartSale());
        s.Tick(90); Assert.IsTrue(s.StartSale());
    }

    [Test] public void ARewriteKeepsOnlyExperienceAndPerks()
    {
        var s = new VaporState(new VaporSave { Published = 999999, Money = 5, Hired = 9 });
        Assert.IsFalse(s.Rewrite()); s.Data.Published = 1000000000; Assert.AreEqual(8, s.RewriteGain);
        Assert.IsTrue(s.Rewrite()); Assert.AreEqual(0, s.Published); Assert.AreEqual(0, s.Agents); Assert.AreEqual(8, s.Data.Experience);
        Assert.IsTrue(s.BuyPerk(VaporPerk.Practice)); Assert.IsTrue(s.BuyPerk(VaporPerk.Practice)); Assert.AreEqual(5, s.Data.Experience);
        Assert.AreEqual(2.25 * new VaporState().LinesPerAgent, s.LinesPerAgent); Assert.IsTrue(s.BuyPerk(VaporPerk.Practice)); Assert.IsFalse(s.BuyPerk(VaporPerk.Practice));
    }

    [Test] public void TheGooseSurvivesEverything()
    {
        var s = new VaporState(new VaporSave { Published = 1000000, Goose = 7 }); Assert.IsTrue(s.Rewrite()); Assert.AreEqual(7, s.Data.Goose);
        s.Data.Published = VaporState.LastId; Assert.IsTrue(s.Overflow()); Assert.AreEqual(7, s.Data.Goose);
        Assert.AreEqual(7, UnityEngine.JsonUtility.FromJson<VaporSave>(UnityEngine.JsonUtility.ToJson(s.Data)).Goose);
        for (int i = 0; i < 200; i++) { Assert.IsNotEmpty(VaporGoose.Report(i)); Assert.IsNotEmpty(VaporGoose.Mood(i)); if (i > 0) Assert.AreNotEqual(VaporGoose.Report(i - 1), VaporGoose.Report(i)); }
    }

    [Test] public void TheReelsShowWhatTheOddsPromise([Values(0, 4, 9)] int model)
    {
        int good = VaporSlots.Good(model); int[] chances = Enumerable.Range(0, VaporSlots.Times.Length).Select(i => VaporSlots.Chance(i, good)).ToArray();
        Assert.AreEqual(good, chances.Sum()); Assert.AreEqual(VaporSlots.Of - good, VaporSlots.Chance(-1, good)); if (model > 0) Assert.Greater(VaporSlots.Average(good), VaporSlots.Average(VaporSlots.Good(model - 1)));
        uint luck = 12345; const int n = 2000000; var hits = new int[chances.Length];
        for (int i = 0; i < n; i++)
        {
            var s = VaporSlots.Draw(ref luck, good); bool three = s.A == s.B && s.B == s.C;
            if (three != s.Prize >= 0 || three && s.A != s.Prize) Assert.Fail("the reels lie"); if (s.Prize >= 0) hits[s.Prize]++;
        }
        for (int i = 0; i < hits.Length; i++) { double want = (double)n * chances[i] / VaporSlots.Of; Assert.AreEqual(want, hits[i], 4 * Math.Sqrt(want)); }
    }

    [Test] public void ASpinGoesOnAfterALoad()
    {
        var s = new VaporState(new VaporSave { Luck = LuckFor(3), Purse = 100, Money = 50 }); Assert.IsTrue(s.StartSpin()); double purse = s.Purse; s.Tick(.5); Assert.AreEqual(0, s.Drafts);
        s = new VaporState(UnityEngine.JsonUtility.FromJson<VaporSave>(UnityEngine.JsonUtility.ToJson(s.Data))); Assert.IsTrue(s.Reeling); s.Tick(20); Assert.IsFalse(s.Reeling); Assert.AreEqual(3, s.Drafts); Assert.AreEqual(purse, s.Purse);
        double all = s.Money + s.Purse; Assert.IsTrue(s.BuyPack()); Assert.AreEqual(all, s.Money + s.Purse);
        s.Data.Purse = 1e12; while (s.BuyTitle()) { } Assert.AreEqual(VaporSlots.MostTitle, s.Data.PromptTitle);
        s.Data.Published = VaporState.RewriteFrom; Assert.IsTrue(s.Rewrite()); Assert.AreEqual(0, s.Purse); Assert.AreEqual(VaporState.StartMoney, s.Money);
    }

    [Test] public void OldStoresStillOpen()
    {
        var s = new VaporState(UnityEngine.JsonUtility.FromJson<VaporSave>("{\"Published\":5000,\"Money\":70.0,\"Hired\":4.0,\"Levels\":[4,1,0,1,1,0],\"Seen\":31}"));
        Assert.AreEqual(VaporUpgradeDef.All.Length, s.Data.Levels.Length); Assert.AreEqual(4, s.Data.Perks.Length); Assert.AreEqual(4, s.Level(VaporUpgrade.Agents)); Assert.IsTrue(s.Auto); Assert.AreEqual(4, s.Wanted); s.Tick(60); s.Publish(); Assert.Greater(s.Published, 5000);
    }

    [Test] public void EveryUpgradeKeepsItsLevelInAnOlderStore()
    {
        // The list and the enum have the same order
        foreach (var (u, name) in new[] { (VaporUpgrade.Completion, "Autocompletion agent"), (VaporUpgrade.Agents, "Coding agent"), (VaporUpgrade.Model, "Better model"), (VaporUpgrade.Managers, "Manager agent"), (VaporUpgrade.Templates, "Reuse"), (VaporUpgrade.Wins, "Magic words"), (VaporUpgrade.Players, "Players"), (VaporUpgrade.Reviews, "Reviews"), (VaporUpgrade.Testers, "Test agent"), (VaporUpgrade.Trends, "Trend agent"), (VaporUpgrade.Approval, "Auto-approve") }) Assert.AreEqual(name, VaporUpgradeDef.All[(int)u].Name);
        VaporSave Load(string json) => UnityEngine.JsonUtility.FromJson<VaporSave>(json).Repair();
        var ten = Load("{\"Levels\":[1,2,3,4,5,6,3,2,1,6],\"Seen\":529}"); CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 6, 5, 6, 3, 2, 1 }, ten.Levels); Assert.AreEqual((1 | 16 | 32) << 1, ten.Seen);
        var nine = Load("{\"Levels\":[1,2,3,4,5,6,3,2,1],\"Seen\":511}"); CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 0, 5, 6, 3, 2, 1 }, nine.Levels); Assert.AreEqual((1023 - 16) << 1, nine.Seen);
        var ordered = Load("{\"Levels\":[1,2,3,4,6,5,6,3,2,1],\"Seen\":49,\"Order\":1}"); CollectionAssert.AreEqual(ten.Levels, ordered.Levels); Assert.AreEqual(ten.Seen, ordered.Seen);
        var again = Load(UnityEngine.JsonUtility.ToJson(ten)); CollectionAssert.AreEqual(ten.Levels, again.Levels); Assert.AreEqual(ten.Seen, again.Seen); // only once
    }

    [Test] public void GamesKeepTheirNames()
    {
        Assert.AreEqual("Clicker Clicker", new VaporGame(1).Title);
        Assert.AreEqual(new VaporGame(123456789).Title, new VaporGame(123456789).Title);
        Assert.Greater(Enumerable.Range(2, 2000).Select(i => new VaporGame((uint)i).Title).Distinct().Count(), 1900);
    }

    [Test] public void EveryDesignIsUniqueAndUsedSixteenTimes()
    {
        // All 268,435,456 designs: one bit for each
        var seen = new ulong[VaporDesign.Count / 64]; bool twice = false;
        for (uint n = 0; n < VaporDesign.Count; n++)
        {
            uint s = VaporDesign.Shuffle(n); ulong bit = 1ul << (int)(s & 63);
            twice |= (seen[s >> 6] & bit) != 0; seen[s >> 6] |= bit;
        }
        Assert.IsFalse(twice);
        Assert.GreaterOrEqual((long)VaporDesign.Nouns * VaporDesign.Genres * VaporDesign.Patterns * VaporDesign.Frames * VaporDesign.Same, VaporDesign.Count);
        foreach (uint block in new[] { 0u, 1u, 12345u, 0xFFFFFFu })
        {
            var all = Enumerable.Range(0, 256).Select(i => new VaporDesign(block * 256 + (uint)i)).ToArray();
            Assert.AreEqual(256, all.Select(d => (d.Number, d.Variation)).Distinct().Count());
            Assert.AreEqual(16, all.GroupBy(d => d.Number).Count());
            Assert.AreEqual(16, all.Select(d => (d.Noun, d.Genre, d.Pattern, d.Frame, d.Copy)).Distinct().Count());
        }
    }

    [Test] public void EveryPictureIsUsedAndHasItsOwnWord()
    {
        Assert.AreEqual(64, Enumerable.Range(0, 64).Select(VaporGame.Noun).Distinct().Count()); Assert.AreEqual(64, Enumerable.Range(0, 64).Select(VaporGame.Genre).Distinct().Count());
        var first = Enumerable.Range(2, 20000).Select(i => new VaporDesign((uint)i)).ToArray();
        // An even mix: no picture is more than twice as common as it should be
        void Even(int kinds, Func<VaporDesign, int> of) { var g = first.GroupBy(of).ToArray(); Assert.AreEqual(kinds, g.Length); Assert.Less(g.Max(x => x.Count()), 2 * first.Length / kinds); }
        Even(64, d => d.Noun); Even(64, d => d.Genre); Even(8, d => d.Pattern); Even(3, d => d.Frame);
        Assert.Greater(Enumerable.Range(2, 25).Select(i => new VaporDesign((uint)i).Noun).Distinct().Count(), 12);
        foreach (int i in new[] { 2, 77, 5000 }) { var d = new VaporDesign((uint)i); StringAssert.Contains(VaporGame.Noun(d.Noun) + " " + VaporGame.Genre(d.Genre), new VaporGame((uint)i).Title); }
        var old = new VaporSave { TrendNoun = 19, TrendGenre = 500 }.Repair(); Assert.AreEqual(19, old.TrendNoun); Assert.AreEqual(63, old.TrendGenre);
    }

    [TearDown] public void BackToEnglish() => VaporWords.Ukrainian = false;

    const string Quoted = "\"((?:[^\"\\\\]|\\\\.)*)\"";

    /// Every text that the code asks for, and every text in the tables that it picks from.
    static IEnumerable<string> EnglishTexts()
    {
        var root = Path.Combine(UnityEngine.Application.dataPath, "Vapor"); int tables = 0;
        foreach (var file in new[] { "Core", "Game" }.SelectMany(d => Directory.GetFiles(Path.Combine(root, d), "*.cs")).Where(f => !f.EndsWith("VaporUkrainian.cs")))
        {
            string code = File.ReadAllText(file);
            foreach (Match m in Regex.Matches(code, @"\b(?:T|F|I|Heading)\(" + Quoted)) yield return Regex.Unescape(m.Groups[1].Value);
            foreach (Match m in Regex.Matches(code, @"\b[TF]\([^""();]*\? " + Quoted + " : " + Quoted)) { yield return Regex.Unescape(m.Groups[1].Value); yield return Regex.Unescape(m.Groups[2].Value); }
            foreach (Match m in Regex.Matches(code, @"\bCount\([^""]*" + Quoted + ", " + Quoted)) yield return Regex.Unescape(m.Groups[2].Value);
            foreach (Match table in Regex.Matches(code, @"\b(?:ViewNames|Languages|Pitches|Steps|Yes|Prompts|Silent|Lists|Reasons|Results|Titles|Praise|Almost|Doubts|Buttons|TagWords|Reviews|All|Story|Thoughts)\s*=\s*\{(.*?)\};", RegexOptions.Singleline))
            {
                tables++; foreach (Match m in Regex.Matches(table.Groups[1].Value, Quoted)) yield return Regex.Unescape(m.Groups[1].Value);
            }
        }
        Assert.AreEqual(22, tables); // a table with a new name has to be added above
        foreach (var d in VaporUpgradeDef.All) { yield return d.Name; yield return d.Effect; foreach (var t in d.Tiers ?? new string[0]) yield return t; }
        foreach (var d in VaporPerkDef.All) { yield return d.Name; yield return d.Effect; }
    }

    [Test] public void EveryTextIsTranslated()
    {
        var texts = EnglishTexts().Distinct().ToArray(); Assert.Greater(texts.Length, 350);
        CollectionAssert.IsEmpty(texts.Where(t => t != "Vapor" && !VaporUkrainian.Words.ContainsKey(t)));
        CollectionAssert.IsEmpty(VaporUkrainian.Words.Keys.Except(texts), "translations that nobody uses");
    }

    [Test] public void TranslationsKeepValuesAndColours()
    {
        string Marks(string s) => string.Join(" ", Regex.Matches(s, @"\{\d\}|</?(?:color|size|b)[^>]*>").Select(m => m.Value).Distinct().OrderBy(x => x, StringComparer.Ordinal));
        foreach (var w in VaporUkrainian.Words)
        {
            Assert.IsNotEmpty(w.Value.Trim(), w.Key); Assert.AreEqual(Marks(w.Key), Marks(w.Value), w.Key);
            Assert.AreEqual(w.Key.Count(c => c == '\n'), w.Value.Count(c => c == '\n'), w.Key);
        }
        VaporWords.Ukrainian = true;
        for (uint i = 0; i < 3000; i++) Assert.LessOrEqual(new VaporGame(i).Tags.Count(c => c == ','), 1); // the store page splits them there
    }

    [Test] public void UkrainianWordsFitTheirNumbers()
    {
        VaporWords.Ukrainian = true;
        foreach (var (n, word) in new[] { (0, "рядків"), (1, "рядок"), (2, "рядки"), (4, "рядки"), (5, "рядків"), (11, "рядків"), (12, "рядків"), (21, "рядок"), (22, "рядки"), (111, "рядків"), (1.5, "рядка"), (99.96, "рядків"), (121.3, "рядок"), (2000000, "рядків") })
            Assert.AreEqual(word, VaporWords.Count(n, "line", "lines"), n.ToString());
        foreach (var w in VaporUkrainian.Words.Values.Where(w => w.Contains('|'))) Assert.AreEqual(4, w.Split('|').Length);
        Assert.AreEqual("1\u00A0234,5", 1234.5.ToString("N1", VaporWords.Numbers));
        VaporWords.Ukrainian = false; Assert.AreEqual("line", VaporWords.Count(1, "line", "lines")); Assert.AreEqual("lines", VaporWords.Count(21, "line", "lines"));
        Assert.AreEqual("1,234.5", 1234.5.ToString("N1", VaporWords.Numbers));
    }

    [Test] public void GamesHaveTheSameTitleInBothLanguages()
    {
        foreach (uint id in new[] { 0u, 1u, 2u, 77u, 123456789u, uint.MaxValue })
        {
            VaporWords.Ukrainian = false; var en = new VaporGame(id); VaporWords.Ukrainian = true; var uk = new VaporGame(id);
            Assert.AreEqual(en.Title, uk.Title); Assert.AreEqual(en.NeverPlayed, uk.NeverPlayed); Assert.AreEqual(en.NeverPlayed, en.Hours == "never played"); Assert.AreNotEqual(en.Review, uk.Review); Assert.AreNotEqual(en.Tags, uk.Tags);
        }
    }
}
