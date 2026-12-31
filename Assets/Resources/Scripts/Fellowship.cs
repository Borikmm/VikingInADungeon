using System;
using UnityEngine;

public static class Fellowship
{
    public const int MaxLevel = 5;
    private static ExpeditionPack Pack => BootStrap.GameInfoManager.Pack;
    private static CampaignRecord Team => Pack.Journey;
    public static int Selected => Team.Selected;
    public static int Stones => Team.Gems;
    public static bool HasBone => Team.Bone;
    public static bool RogerActive => Selected == 2;
    public static int ReadyFloor
    {
        get => Selected >= 0 ? Team.Ready[Selected] : 0;
        set
        {
            if (Selected >= 0)
            {
                Team.Ready[Selected] = value;
                Expedition.Save();
            }
        }
    }

    public static int Level(int id) => id is >= 0 and < 3 ? Team.Levels[id] : 0;
    public static bool Recruited(int id) => Level(id) > 0;
    public static Sprite Portrait(int id) => Allies.Portrait(id);
    public static string Name(int id) => id switch
    {
        0 => DataBook.Text("Fellowship.01", "Бьёрн"),
        1 => DataBook.Text("Fellowship.02", "Лучник"),
        _ => DataBook.Text("Fellowship.03", "Роджер")
    };

    private static int Stat(int id, string field, int fallback, int ahead) =>
        DataBook.Int("ally." + id + "." + Mathf.Clamp(Level(id) + ahead, 1, MaxLevel) + "." + field, fallback);

    internal static int ArrowLimit => DataBook.Int("rescue.archerArrows", 3);
    internal static int ArrowRange => DataBook.Int("rescue.archerRange", 3);
    internal static int KnifeDamage(int shot) => (shot + 1) / 2;
    internal static int RogerHealth => Team.Roger;
    internal static int RogerAttack => Team.RogerPower;
    public static int Health(int id) => HpAt(id, 0) + (id == 2 ? RogerHealth : 0);
    public static int Power(int id) => AttackAt(id, 0) + (id == 2 ? RogerAttack : 0);
    public static int Defense(int id) => BlockAt(id, 0);
    public static int Cooldown(int id) => DelayAt(id, 0);
    internal static int HpAt(int id, int ahead) =>
        Stat(id, "hp", (id == 0 ? 9 : id == 1 ? 5 : 1) + (Level(id) + ahead - 1) * (id == 2 ? 1 : 3), ahead);
    internal static int AttackAt(int id, int ahead) =>
        Stat(id, "damage", (id == 0 ? 4 : id == 1 ? 3 : 1) + (Level(id) + ahead - 1) * (id == 2 ? 1 : 2), ahead);
    internal static int BlockAt(int id, int ahead) =>
        id == 0 ? Stat(id, "armor", (Level(id) + ahead + 1) / 2, ahead) : 0;
    internal static int DelayAt(int id, int ahead) =>
        id == 2 ? 1 : Stat(id, "cooldown", 7 - Level(id) - ahead, ahead);
    internal static int Cost(int id) => Stat(id, "gold", Level(id) switch
    {
        1 => 285,
        2 => 550,
        3 => 1200,
        _ => 2500
    }, 1);
    internal static int Gems(int id) => Stat(id, "gems", Level(id) + 1, 1);

    public static void Recruit(int id)
    {
        if (id < 0 || id >= 3 || Recruited(id) || !Campaign.Unlocked || id == 2 && !HasBone)
        {
            return;
        }
        Team.Levels[id] = 1;
        if (id == 2)
        {
            Team.Bone = false;
        }
        Expedition.Save();
#if UNITY_EDITOR
        if (id == 1)
        {
            AchievementsManager.Instance.SyncArcher();
        }
#endif
    }

    public static void AddStones(int amount) => CreditStones(amount, false);

    internal static void CreditStones(int amount, bool loot)
    {
        int before = Stones;
        Team.Gems = (int)Math.Min(int.MaxValue, (long)Stones + Math.Max(0, amount));
        BootStrap.GameInfoManager.Pack.Stats.Gems += Stones - before;
        if (loot) Team.Income.Gems += Stones - before;
        Expedition.Save();
    }

    public static void Select(int id)
    {
        if (id == -1 || Recruited(id))
        {
            Team.Selected = id;
            Expedition.Save();
        }
    }

    public static bool Upgrade(int id)
    {
        if (!Recruited(id) || Level(id) >= MaxLevel || Pack.Gold < Cost(id) || Stones < Gems(id))
        {
            return false;
        }
        Pack.Gold -= Cost(id);
        Team.Gems -= Gems(id);
        Team.Levels[id]++;
        Expedition.Save();
        return true;
    }

    public static void TrainRoger()
    {
        if (RogerActive)
        {
            Team.RogerUpgrades++;
            Team.Roger += DataBook.Int("reward.rogerHealth", 1);
            Team.RogerPower += DataBook.Int("reward.rogerPower", 1);
            Expedition.Save();
        }
    }
}
