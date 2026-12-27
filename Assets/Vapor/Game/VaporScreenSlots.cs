using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;
using static VaporStore.Core.VaporWords;

namespace VaporStore
{
    /// The view about the slot machine: what a prompt makes, a strategy that does not help, and what it has cost so far.
    public sealed partial class VaporScreen
    {
        const float Margin = 18, Inner = SideWide - 2 * Margin;
        Text slotStats; Image[] prizeRows; Text[] chances, prizes; Card title;

        void MakeOdds(Transform t, Texture icons)
        {
            Fit(Words(t, 16, TextAnchor.UpperLeft, Words1, TopLeft, Margin, -4, Inner, 92), 12).text = T("Every agent on a prompt costs 1 token. A good prompt makes games for each of them, garbage makes none. What agents write is never lost. The reels never pay tokens. A better model has better odds, magic words bigger wins.");
            prizeRows = new Image[VaporSlots.Times.Length]; chances = new Text[prizeRows.Length + 1]; prizes = new Text[chances.Length];
            for (int i = 0; i <= prizeRows.Length; i++)
            {
                bool pays = i < prizeRows.Length; var row = Box(t, Side, TopLeft, 0, -104 - i * 44, SideWide, 42); if (pays) prizeRows[i] = row; var p = row.transform;
                for (int k = 0; k < 3; k++) Ui.Icon(p, icons, VaporReels.FaceIcons[pays ? i : new[] { 4, VaporSlots.Bug, VaporSlots.Bomb }[k]], new Vector2(0, .5f), new Vector2(Margin + k * 32, 0), 30);
                Fit(Words(p, 15, TextAnchor.MiddleLeft, pays ? VaporReels.PrizeColors[i] : Dim, TopLeft, 122, 0, 152, 42), 11).text = VaporSlots.Result(pays ? i : -1);
                prizes[i] = Words(p, 18, TextAnchor.MiddleRight, pays ? Color.white : Dim, TopRight, -80, 0, 50, 42, true);
                chances[i] = Words(p, 14, TextAnchor.MiddleRight, Dim, TopRight, -Margin, 0, 62, 42);
            }
            title = MakeCard(t, icons, 130, -388, Accents[5]);
            slotStats = Words(t, 17, TextAnchor.UpperLeft, Words1, TopLeft, Margin, -506, Inner, 260); slotStats.lineSpacing = 1.2f;
        }

        void Odds(VaporState s, VaporInput input, bool words)
        {
            var reels = chat.Reels; for (int i = 0; i < prizeRows.Length; i++) prizeRows[i].color = reels.Prize == i ? Color.Lerp(Side, VaporReels.PrizeColors[i], .15f + .3f * reels.Flash) : Side;
            bool best = double.IsInfinity(s.TitleCost), pay = !s.Full && s.Purse >= s.TitleCost; Paint(title, input, true, pay, best, Accents[5]);
            if (input.Pressed && Over(title.Back, input.Pointer))
            {
                if (s.BuyTitle()) { title.Punch = 1; words = true; vapor.Sounds.Buy(); Log($"<color=#89D185>$</color> whoami  <color=#858585># {VaporSlots.Title(s.Data.PromptTitle)}</color>"); } else vapor.Sounds.No();
            }
            if (!words) return;
            for (int i = 0; i < prizes.Length; i++) prizes[i].text = "x" + (i < prizeRows.Length ? VaporSlots.Times[i] * s.WinBonus : 0);
            for (int i = 0; i < chances.Length; i++) chances[i].text = (VaporSlots.Chance(i < prizeRows.Length ? i : -1, s.Good) * 100.0 / VaporSlots.Of).ToString("0.##", Us) + "%";
            int level = s.Data.PromptTitle; best = double.IsInfinity(s.TitleCost);
            title.Title.text = T("Your own strategy"); title.Tier.text = best ? VaporSlots.Title(level) : $"{VaporSlots.Title(level)}  >  <color=#FFFFFF>{VaporSlots.Title(level + 1)}</color>";
            title.Effect.text = T("does not change the odds"); title.Price.text = best ? T("Latest version") : T("Believe") + "  " + VaporReels.Tokens(s.TitleCost);
            var d = s.Data; int minutes = (int)(d.PromptSeconds / 60);
            slotStats.text = string.Join("\n", F("Prompts  {0}", $"<color=#C4A5FF>{Short(d.Spins)}</color>"),
                F("Time spent prompting  {0}", $"<color=#FFD866>{minutes}:{(int)d.PromptSeconds % 60:00}</color>"), T("The same by hand  <color=#89D185>20 minutes</color>"),
                F("Tokens spent  {0}", $"<color=#F48771>{Short(d.Tokens)}</color>"),
                F("The shop sold you  <color=#89D185>{0}</color>. It always wins.", VaporReels.Tokens(d.TokensSold)),
                F("Free trials  {0}", $"<color=#FFA94D>{Short(d.Trials)}</color>"));
        }
    }
}
