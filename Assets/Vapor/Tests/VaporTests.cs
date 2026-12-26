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
            for (clicks += dt * (t < 600 ? 5 : 1); clicks >= 1; clicks--) s.Hurry();
            if (s.TryBuy(VaporPlan.Next(s))) { wait = Math.Max(wait, t - last); last = t; }
        }
        return (t / 60, Math.Max(wait, t - last));
    }

    [Test] public void AWholeStoreTakesAboutAnHourWithoutLongWaits()
    {
        var s = new VaporState(); var (minutes, wait) = Play(s);
        Assert.IsTrue(s.Full); Assert.AreEqual(4294967295, s.Published);
        Assert.That(minutes, Is.InRange(30, 60));
        Assert.Less(wait, 200);
        for (int i = 0; i < 6; i++) if (VaporUpgradeDef.All[i].Tiers != null) Assert.GreaterOrEqual(s.Data.Levels[i], VaporUpgradeDef.All[i].MaxLevel - 1, VaporUpgradeDef.All[i].Name);
        var (again, _) = OverflowAndPlay(s);
        Assert.Less(again, minutes);
    }

    static (double, double) OverflowAndPlay(VaporState s) { Assert.IsTrue(s.Overflow()); return Play(s); }

    [Test] public void EveryGameIsASpinAndWaitsForPublish()
    {
        var s = new VaporState(); Assert.AreEqual(10, s.Money); Assert.AreEqual(0, s.Purse); Assert.IsFalse(s.TryBuy(VaporUpgrade.Agents));
        s.Tick(100); Assert.AreEqual(0, s.Drafts); Assert.IsFalse(s.StartSpin()); Assert.IsTrue(s.Stopped);
        Assert.IsTrue(s.BuyPack()); Assert.AreEqual(0, s.Money); Assert.AreEqual(10, s.Purse); Assert.AreEqual(2, s.Bet);
        s.Tick(100); Assert.AreEqual(0, s.Drafts); // nobody pulled the lever
        Assert.IsTrue(s.StartSpin()); Assert.IsFalse(s.StartSpin()); Assert.AreEqual(8, s.Purse);
        s.Tick(14.9); Assert.AreEqual(0, s.Drafts); s.Tick(.2); Assert.AreEqual(1, s.Drafts); Assert.AreEqual(8 + s.SpinWin, s.Purse);
        s.Tick(100); Assert.AreEqual(1, s.Drafts); Assert.AreEqual(0, s.Money);
        Assert.AreEqual(1, s.Publish()); Assert.AreEqual(0, s.Drafts); Assert.AreEqual(1, s.Published); Assert.AreEqual(5, s.Money); Assert.AreEqual(0, s.Publish());
        // Clicks help, but the reels need their time
        s.StartSpin(); for (int i = 0; i < 30; i++) s.Hurry(); Assert.AreEqual(0, s.Drafts); s.Tick(1.5); Assert.AreEqual(1, s.Drafts); Assert.AreEqual(0, s.Hurry());
    }

    static VaporState Rich(VaporSave d) { d.Purse = 1e12; return new VaporState(d); }

    [Test] public void AgentsPullTheLeverUntilTheTokensAreGone()
    {
        var s = Rich(new VaporSave { Hired = 1 }); s.Tick(100); Assert.That(s.Drafts, Is.InRange(9, 10));
        // Many games in one spin, and none of them is lost
        s = Rich(new VaporSave { Hired = 298 }); s.Tick(200); Assert.That(s.Drafts, Is.InRange(1970, 2000)); Assert.That(s.Data.Spins, Is.InRange(98, 101));
        var many = Rich(new VaporSave { Hired = 298 }); for (int i = 0; i < 20000; i++) many.Tick(.01); Assert.That(many.Drafts, Is.InRange(1970, 2000));
        s = new VaporState(new VaporSave { Hired = 1, Money = 0 }); s.Tick(100); Assert.AreEqual(0, s.Drafts); Assert.IsTrue(s.Stopped);
        // Later the shop helps itself
        s = new VaporState(new VaporSave { Hired = 1, Money = 1000, Published = 50 }); s.Tick(100); Assert.Greater(s.Drafts, 8); Assert.Less(s.Money, 1000);
        s = new VaporState(new VaporSave { Hired = 1, Money = 1000, Published = 50, TopUp = false }); s.Tick(100); Assert.AreEqual(0, s.Drafts); Assert.AreEqual(1000, s.Money);
    }

    [Test] public void NobodyIsEverStuck()
    {
        var s = new VaporState(new VaporSave { Money = 0 }); Assert.IsTrue(s.Stopped); Assert.IsFalse(s.BuyPack()); Assert.IsTrue(s.Try()); Assert.AreEqual(10, s.Purse); Assert.IsFalse(s.Try());
        for (uint luck = 1; luck <= 200; luck++)
        {
            s = new VaporState(new VaporSave { Luck = luck });
            for (int i = 0; i < 200; i++) { VaporPlan.Act(s); for (int k = 0; k < 20; k++) s.Hurry(); s.Tick(2); }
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
        var s = Rich(new VaporSave { Hired = 28 }); s.Data.Levels[(int)VaporUpgrade.Approval] = 1; // one game per second
        for (int i = 0; i < 9; i++) s.Tick(1);
        Assert.AreEqual(0, s.Published); s.Tick(1.01); Assert.That(s.Published, Is.InRange(8, 10)); long before = s.Published;
        s.Data.Levels[(int)VaporUpgrade.Approval] = 4; s.Tick(2); Assert.Greater(s.Published, before); Assert.AreEqual(0, s.Drafts);
    }

    [Test] public void PlayersWaitAWhileButNotForever()
    {
        var s = Rich(new VaporSave { Hired = 1000 }); s.Tick(15); Assert.IsTrue(s.PlayersWait); s.Publish(); double soon = s.Money;
        s = Rich(new VaporSave { Hired = 1000 }); s.Tick(100); s.Publish(); Assert.AreEqual(soon, s.Money, 1e-6);
    }

    [Test] public void NothingFitsBehindTheLastIdAndOneMoreGameEmptiesTheStore()
    {
        var s = Rich(new VaporSave { Published = VaporState.LastId - 1, Money = 1e9, Hired = 1e6 });
        s.Tick(100); Assert.AreEqual(1, s.Drafts); Assert.AreEqual(1, s.Data.Spins); Assert.AreEqual(0, s.Hurry()); Assert.AreEqual(1, s.Publish());
        Assert.IsTrue(s.Full); Assert.AreEqual(0, s.Hurry()); Assert.AreEqual(0, s.Publish()); Assert.AreEqual(0, s.Tick(100)); Assert.AreEqual(VaporState.LastId, s.Published);
        Assert.IsFalse(s.CanBuy(VaporUpgrade.Agents));
        Assert.IsTrue(s.Overflow());
        Assert.AreEqual(0, s.Published); Assert.AreEqual(VaporState.StartMoney, s.Money); Assert.AreEqual(0, s.Purse); Assert.AreEqual(3, s.LinesPerAgent);
        Assert.IsFalse(s.Overflow());
    }

    [Test] public void GamesWithoutPlayersEarnNothing()
    {
        var s = Rich(new VaporSave { Hired = 10000, Money = 0 });
        s.Tick(10); s.Publish(); double money = s.Money; long games = s.Published;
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
        CollectionAssert.AreEqual(s.Data.Levels, back.Levels); Assert.AreEqual(2, back.Overflows); Assert.AreEqual(63, back.Seen);
    }

    [Test] public void BugsMakeGamesCheaperUntilSomebodyFixesThem()
    {
        var s = new VaporState(new VaporSave { Published = 1000, Hired = 1 }); double price = s.Price;
        s.Tick(100); Assert.AreEqual(35, s.Data.Bugs, .01); Assert.AreEqual(price * .79, s.Price, .01);
        while (s.Fix()) { }
        Assert.AreEqual(price, s.Price, 1e-9);
        s.Data.Levels[(int)VaporUpgrade.Testers] = 5; s.Tick(500); Assert.AreEqual(0, s.Data.Bugs);
        s.Data.Levels[(int)VaporUpgrade.Testers] = 0; s.Tick(5000); Assert.AreEqual(100, s.Data.Bugs); Assert.Greater(s.Price, 0);
    }

    [Test] public void ATrendPaysForAMinuteAndCostsTwoSecondsOfWork()
    {
        var s = Rich(new VaporSave { Published = 30, Hired = 28 }); double price = s.Price;
        Assert.IsTrue(s.Follow()); Assert.IsFalse(s.Follow()); Assert.AreEqual(price * 3, s.Price, 1e-9);
        s.Tick(2); Assert.AreEqual(0, s.Drafts);
        s.Tick(1.5); Assert.AreEqual(1, s.Drafts);
        s.Tick(57.5); Assert.IsFalse(s.Data.Following); Assert.AreEqual(price, s.Price, 1e-9);
        s.Data.Levels[(int)VaporUpgrade.Trends] = 4; s.Tick(.1); Assert.IsTrue(s.Data.Following);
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
        Assert.AreEqual(2.25, s.LinesPerAgent); Assert.IsTrue(s.BuyPerk(VaporPerk.Practice)); Assert.IsFalse(s.BuyPerk(VaporPerk.Practice));
    }

    [Test] public void TheGooseSurvivesEverything()
    {
        var s = new VaporState(new VaporSave { Published = 1000000, Goose = 7 }); Assert.IsTrue(s.Rewrite()); Assert.AreEqual(7, s.Data.Goose);
        s.Data.Published = VaporState.LastId; Assert.IsTrue(s.Overflow()); Assert.AreEqual(7, s.Data.Goose);
        Assert.AreEqual(7, UnityEngine.JsonUtility.FromJson<VaporSave>(UnityEngine.JsonUtility.ToJson(s.Data)).Goose);
        for (int i = 0; i < 200; i++) { Assert.IsNotEmpty(VaporGoose.Report(i)); Assert.IsNotEmpty(VaporGoose.Mood(i)); if (i > 0) Assert.AreNotEqual(VaporGoose.Report(i - 1), VaporGoose.Report(i)); }
    }

    [Test] public void TheSlotMachineReturnsElevenTenths()
    {
        Assert.AreEqual(11 * VaporSlots.Of / 10, VaporSlots.Pays.Zip(VaporSlots.Chances, (p, c) => p * c).Sum());
        uint luck = 12345; const int n = 2000000; double back = 0; var hits = new int[VaporSlots.Pays.Length];
        for (int i = 0; i < n; i++)
        {
            var s = VaporSlots.Draw(ref luck, 1); back += s.Win; bool three = s.A == s.B && s.B == s.C;
            if (three != s.Prize >= 0 || three && s.A != s.Prize) Assert.Fail("the reels lie"); if (s.Prize >= 0) hits[s.Prize]++;
        }
        Assert.AreEqual(1.1, back / n, .012); // four standard errors
        for (int i = 0; i < hits.Length; i++) { double want = (double)n * VaporSlots.Chances[i] / VaporSlots.Of; Assert.AreEqual(want, hits[i], 4 * Math.Sqrt(want)); }
    }

    [Test] public void ASpinGoesOnAfterALoad()
    {
        var s = new VaporState(new VaporSave { Luck = 1, Purse = 1e6 });
        do { s.Tick(1); Assert.IsTrue(s.StartSpin()); if (s.SpinWin == 0) s.Tick(20); } while (s.SpinWin == 0);
        double purse = s.Purse, win = s.SpinWin; s.Tick(5); Assert.AreEqual(purse, s.Purse);
        s = new VaporState(UnityEngine.JsonUtility.FromJson<VaporSave>(UnityEngine.JsonUtility.ToJson(s.Data))); Assert.IsTrue(s.Reeling); s.Tick(20); Assert.IsFalse(s.Reeling); Assert.AreEqual(purse + win, s.Purse);
        double all = s.Money + s.Purse; Assert.IsTrue(s.BuyPack()); Assert.AreEqual(all, s.Money + s.Purse);
        s.Data.Purse = 1e12; while (s.BuyTitle()) { } Assert.AreEqual(VaporSlots.MostTitle, s.Data.PromptTitle);
        s.Data.Published = VaporState.RewriteFrom; Assert.IsTrue(s.Rewrite()); Assert.AreEqual(0, s.Purse); Assert.AreEqual(VaporState.StartMoney, s.Money);
    }

    [Test] public void OldStoresStillOpen()
    {
        var s = new VaporState(UnityEngine.JsonUtility.FromJson<VaporSave>("{\"Published\":5000,\"Money\":70.0,\"Hired\":4.0,\"Levels\":[4,1,0,1,1,0],\"Seen\":31}"));
        Assert.AreEqual(VaporUpgradeDef.All.Length, s.Data.Levels.Length); Assert.AreEqual(4, s.Data.Perks.Length); Assert.AreEqual(4, s.Level(VaporUpgrade.Agents)); s.Tick(5); s.Publish(); Assert.Greater(s.Published, 5000);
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
