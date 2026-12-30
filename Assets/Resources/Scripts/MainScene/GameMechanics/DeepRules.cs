using System;
using UnityEngine;
using Random = UnityEngine.Random;

public enum DeepTrial { None, Bearer, Rain, Hunt }

internal static class DeepRules
{
    internal static readonly Feat[] Legacy =
        { Feat.HuntSeal, Feat.ThunderRing, Feat.SmokeTrail, Feat.ReturnBanner, Feat.FlameLegacy };

    private static int Rule(string key, int fallback, int cap = 99) =>
        Math.Clamp(DataBook.Int("deep." + key, fallback), 1, cap);

    internal static int Shield => Rule("shield", 25, 100);
    internal static int RainEvery => Rule("rainEvery", 3);
    internal static int RainCells => Rule("rainCells", 3);
    internal static int HuntEvery => Rule("huntEvery", 2);
    internal static int Runes => Rule("runes", 3);
    internal static int Targets => Rule("targets", 2);
    internal static int Kills => Rule("kills", 3);
    internal static int Crack => Rule("crack", 3);

    internal static int Guard(int damage) =>
        damage > 0 ? (int)((damage * (100L - Shield) + 99) / 100) : damage;

    internal static DeepTrial Trial(int floor)
    {
        int interval = Rule("trialEvery", 10);
        if (floor <= Campaign.Last || (floor - Campaign.Last) % interval != 0) return DeepTrial.None;
        return (DeepTrial)(1 + ((floor - Campaign.Last) / interval - 1) % 3);
    }

    internal static Sprite Icon(DeepTrial trial) => TalentArt.Legacy(4 + (int)trial);

    internal static bool Guaranteed(int floor) =>
        floor > Campaign.Last && (floor - Campaign.Last) % Rule("offerEvery", 5) == 0;

    // Формируем очередь до сохранения состояния генератора раздачи.
    // При загрузке карточек повторный переброс не выполняется.
    internal static void Prepare(RunSkills skills, int floor, bool reroll = false)
    {
        if (!Guaranteed(floor)) return;
        var order = skills.LegacyOrder;
        int next = skills.LegacyIndex;
        if (order == null || order.Length != Legacy.Length || next < 0 || next >= Legacy.Length ||
            Array.Exists(Legacy, feat => Array.IndexOf(order, feat) < 0))
        {
            order = skills.LegacyOrder = (Feat[])Legacy.Clone();
            next = skills.LegacyIndex = 0;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
        }
        if (reroll && next + 1 < order.Length)
        {
            int j = Random.Range(next + 1, order.Length);
            (order[next], order[j]) = (order[j], order[next]);
        }
    }

    internal static void Advance(RunSkills skills, int floor)
    {
        if (!Guaranteed(floor) || skills.LegacyOrder == null) return;
        if (++skills.LegacyIndex < Legacy.Length) return;
        skills.LegacyIndex = 0;
        skills.LegacyOrder = null;
    }
}
