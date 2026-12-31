using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum GearKind
{
    Skin, Axe, Bomb = 3, Immunity, Power, Armor, Slot
}

public sealed class GearItem
{
    public readonly string Id;
    public readonly string Name;
    public readonly string Description;
    public readonly GearKind Kind;
    public readonly int Tier;
    public readonly int Bonus;
    public readonly int Life;
    private readonly int _price;

    public int Price => Kind == GearKind.Slot ? Expedition.SlotPrice : _price;
    public int Gems { get; }
    public bool IsGear => Kind is GearKind.Axe or GearKind.Skin;

    internal GearItem(string id, string name, string description, GearKind kind, int price, int bonus = 0,
        int tier = 0, int life = 0)
    {
        Id = id;
        Name = name;
        Description = description;
        Kind = kind;
        Tier = tier;
        _price = DataBook.Int("shop." + id + ".price", price);
        Gems = IsGear ? Math.Max(0, DataBook.Int("shop." + id + ".gems", 0)) : 0;
        Bonus = DataBook.Int("shop." + id + ".bonus", bonus);
        Life = DataBook.Int("shop." + id + ".life", life);
    }
}

[Serializable]
public struct RunIncome
{
    // Hundredths carried across loot sources, checkpoints and floors of this run.
    public int Fraction;
    public int Enemies;
    public int Rare;
    public int Lamp;
    public int Heart;
    // Retain the old aggregate only when loading a run saved before itemisation.
    public int Other;
    public int Treasures;
    public List<QuestIncome> Quests;

    [Serializable]
    public struct QuestIncome
    {
        public string Id;
        public int Amount;
    }

    internal int CreditQuest(ExpeditionPack pack, string id, int amount)
    {
        if (amount <= 0 || string.IsNullOrEmpty(id) || Quests?.Exists(row => row.Id == id) == true) return 0;
        int earned = pack.Credit(amount);
        if (earned > 0) (Quests ??= new()).Add(new QuestIncome { Id = id, Amount = earned });
        return earned;
    }

    public int QuestGold
    {
        get
        {
            int sum = 0;
            if (Quests != null) foreach (var row in Quests) sum += row.Amount;
            return sum;
        }
    }

    public int Record;
    public int Gems;
    public int TotalGold(int runes) => (int)Math.Min(int.MaxValue,
        (long)Enemies + Rare + Lamp + Heart + Other + Treasures + QuestGold + Record + runes);
}

[Serializable]
public sealed class ExpeditionPack
{
    public CampaignRecord Journey = new();
    public SagaStats Stats = new();
    public int Gold;
    public int Buildings;
    public string HubName;
    public bool Beer;
    public List<string> PurchaseReceipts = new();
    public int Slots = 1;
    public string Skin;
    public string Axe;
    public List<string> Stock = new();
    public List<string> Bag = new();
    public List<string> Wear = new();

    internal void Restore()
    {
        Stats ??= new SagaStats();
        Stats.Restore();
        Journey ??= new CampaignRecord();
        bool hadBalanceSnapshot = Journey.SeparateHubAccess && Journey.StartingGold >= 0;
        Journey.Restore();
        // An older save can prove the class and path of its one unfinished run.
        if (Journey.Passage != null && Stats.Vikings == 0 && Stats.Archers == 0)
        {
            Stats.Begin(Journey.Passage.Archer);
            if (Journey.Passage.Path != HeroPath.None) Stats.Choose(Journey.Passage.Path);
        }
        Gold = Math.Max(0, Gold);
        // YG-17 saved the original balance as part of a boss checkpoint. Earlier
        // versions lacked it, and an arena start does not count as a continuation.
        if (hadBalanceSnapshot && Journey.Passage?.Floor is 21 or 51)
        {
            Journey.Income.Other = Math.Max(0, Gold - Journey.StartingGold);
        }
        Journey.StartingGold = -1;
        PurchaseReceipts ??= new List<string>();
        Buildings &= 15;
        Slots = Math.Clamp(Slots, 1, 3);
        Stock ??= new List<string>();
        Stock.RemoveAll(id => Expedition.Item(id) == null);
        if (!Stock.Contains(Skin) || Expedition.Item(Skin)?.Kind != GearKind.Skin) Skin = null;
        if (!Stock.Contains(Axe) || Expedition.Item(Axe)?.Kind != GearKind.Axe) Axe = null;
        Wear ??= new List<string>();
        Wear.RemoveAll(id => !Stock.Contains(id));
        var packed = Bag;
        Bag = new List<string>();
        if (packed == null)
        {
            return;
        }
        foreach (var id in packed)
        {
            var item = Expedition.Item(id);
            if (item != null && !item.IsGear && item.Kind != GearKind.Slot)
            {
                TryEquip(item);
            }
        }
    }

    internal int Credit(int amount)
    {
        int added = Deposit(amount);
        Stats.Gold += added;
        return added;
    }

    // Purchased coins are wallet deposits, not dungeon earnings.
    internal int Deposit(int amount)
    {
        int before = Gold;
        Gold = (int)Math.Min(int.MaxValue, (long)Gold + Math.Max(0, amount));
        Journey.SeparateHubAccess = true;
        return Gold - before;
    }

    private long ScaledLoot(int gross) =>
        (long)Math.Max(0, gross) * DataBook.Int("gold.runPercent", 80) +
        Math.Clamp(Journey.Income.Fraction, 0, 99);

    internal int PreviewLoot(int gross) => (int)Math.Min(int.MaxValue - Gold, ScaledLoot(gross) / 100);

    internal int CreditLoot(int gross)
    {
        long scaled = ScaledLoot(gross);
        Journey.Income.Fraction = (int)(scaled % 100);
        return Credit((int)Math.Min(int.MaxValue, scaled / 100));
    }

    internal int CreditEnemy(int amount, bool rare, bool lamp)
    {
        int before = Gold;
        long multiplier = rare ? DataBook.Int("gold.rare", 2) : 1;
        int bounty = (int)Math.Clamp(amount * multiplier, 0, int.MaxValue);
        int basic = Math.Min(bounty, amount);
        Journey.Income.Enemies += CreditLoot(basic);
        Journey.Income.Rare += CreditLoot(bounty - basic);
        if (lamp)
        {
            Journey.Income.Lamp += CreditLoot(DataBook.Int("gold.lamp", 10));
        }
        return Gold - before;
    }

    private static int RuneGold(int gathered) => (int)Math.Clamp(
        (long)gathered * DataBook.Int("gold.rune", 3), 0, int.MaxValue);

    internal int RuneValue(int gathered) => PreviewLoot(RuneGold(gathered));

    internal void SettleRunes(int gathered)
    {
        Journey.LastRuneCount = Math.Max(0, gathered);
        Journey.LastRuneGold = CreditLoot(RuneGold(Journey.LastRuneCount));
        Journey.RunesGathered = 0;
    }

    public int Life(GearItem item)
    {
        // A balance update can lower the cap below the wear recorded by the old version.
        // Leave the last charge on owned gear. Resolve removes it when that charge is spent.
        return item.IsGear && Stock.Contains(item.Id) ? Math.Max(1, item.Life - Wear.Count(id => id == item.Id)) : 0;
    }

    public bool TryBuy(GearItem item, int cost)
    {
        if (cost < 0 || Gold < cost || Journey.Gems < item.Gems || (item.IsGear && Stock.Contains(item.Id)) ||
            (item.Kind == GearKind.Slot && Slots >= 3))
        {
            return false;
        }
        Gold -= cost;
        Journey.Gems -= item.Gems;
        Stats.Purchases++;
        if (item.Kind == GearKind.Slot)
        {
            Slots++;
        }
        else
        {
            Stock.Add(item.Id);
            TryEquip(item);
        }
        return true;
    }

    public bool TryEquip(GearItem item)
    {
        if (!Stock.Contains(item.Id))
        {
            return false;
        }
        if (item.Kind == GearKind.Skin)
        {
            Skin = Skin == item.Id ? null : item.Id;
        }
        else if (item.Kind == GearKind.Axe)
        {
            Axe = Axe == item.Id ? null : item.Id;
        }
        else if (Bag.Count < Slots && Stock.Count(id => id == item.Id) > Bag.Count(id => id == item.Id))
        {
            Bag.Add(item.Id);
        }
        else
        {
            return false;
        }
        return true;
    }

    public bool Take(int index, bool spend)
    {
        if (index < 0 || index >= Bag.Count)
        {
            return false;
        }
        if (spend)
        {
            Stats.Supplies++;
            Stock.Remove(Bag[index]);
        }
        Bag.RemoveAt(index);
        return true;
    }

    public void Finish(bool won)
    {
        if (!won)
        {
            // Abandoned supplies are lost without counting as items used in combat.
            foreach (var id in Bag)
            {
                Stock.Remove(id);
            }
            Bag.Clear();
        }
        Skin = Resolve(Skin);
        Axe = Resolve(Axe);
    }

    private string Resolve(string id)
    {
        var item = Expedition.Item(id);
        if (item == null)
        {
            return null;
        }
        if (Life(item) > 1)
        {
            Wear.Add(id);
            return id;
        }
        Stock.Remove(id);
        Wear.RemoveAll(value => value == id);
        return null;
    }
}

public static class Expedition
{
    private static ExpeditionPack Pack => BootStrap.GameInfoManager.Pack;
    private static GearItem[] _items;
    private static bool _archer;
    public static IReadOnlyList<GearItem> Catalog
    {
        get
        {
            bool archer = BootStrap.GameInfoManager?.PlayerClassNow == PlayerClasses.archer;
            if (_items == null || archer != _archer)
            {
                _archer = archer;
                _items = Create(archer);
            }
            return _items;
        }
    }

    public static GearItem Item(string id) => string.IsNullOrEmpty(id) ? null : Catalog.FirstOrDefault(g => g.Id == id);
    public static int HubThreshold => DataBook.Int("gold.hub", 500);
    public static int Gold => Pack.Gold;
    public static int Slots => Pack.Slots;
    public static int SlotPrice => ExpansionPrice(Slots + 1);
    public static int ExpansionPrice(int slotNumber) => slotNumber == 2 ? DataBook.Int("shop.bag2", 96) :
        slotNumber == 3 ? DataBook.Int("shop.bag3", 264) : 0;
    public static GearItem Skin => Item(BootStrap.GameInfoManager?.Pack?.Skin);
    public static GearItem Axe => Item(BootStrap.GameInfoManager?.Pack?.Axe);
    public static int AxePower => Axe?.Bonus ?? 0;
    public static int ExtraHealth => Skin?.Bonus ?? 0;
    public static IReadOnlyList<GearItem> Bag => Pack.Bag.Select(Item).ToArray();
    public static int Owned(GearItem item) => Pack.Stock.Count(id => id == item.Id);
    public static int Packed(GearItem item) => Pack.Bag.Count(id => id == item.Id);
    public static int Durability(GearItem item) => Pack.Life(item);
    public static bool Equipped(GearItem item) => Pack.Skin == item.Id || Pack.Axe == item.Id || Packed(item) > 0;
    public static bool Buy(GearItem item) => Save(Pack.TryBuy(item, item.Price));
    public static bool Equip(GearItem item) => Save(Pack.TryEquip(item));
    public static bool Unpack(int index) => Save(Pack.Take(index, false));
    public static bool Use(int index) => Save(Pack.Take(index, true));

    public static void Collect(int amount)
    {
        Pack.Journey.Income.Treasures += Pack.CreditLoot(amount);
        Save(true);
    }

    internal static void LastHeart(int floor)
    {
        Pack.Journey.Income.Heart += Pack.CreditLoot(floor);
        Save(true);
    }

    internal static bool Save(bool changed = true)
    {
        if (changed && !RunCheckpoint.DeferSave())
        {
            WritePack();
        }
        return changed;
    }

    internal static void WritePack() =>
        BootStrap.GameInfoManager.ChangeProperty("pack", JsonUtility.ToJson(Pack));

    internal static void Reload()
    {
        _items = null;
    }

    private static GearItem[] Create(bool archer)
    {
        int damage = DataBook.Int("potion.power", 3);
        int radius = DataBook.Int("bomb.radius", 1);
        return new[]
        {
            new GearItem("skin1", DataBook.Text("Expedition.01", "Дружинник"), DataBook.Text("Expedition.02", "Кожаный доспех дружинника."), GearKind.Skin, 66, 1, 1, 2),
            new GearItem("skin2", DataBook.Text("Expedition.03", "Ярл севера"), DataBook.Text("Expedition.04", "Стальные латы и плащ ярла."), GearKind.Skin, 204, 3, 2, 3),
            new GearItem("skin3", DataBook.Text("Expedition.23", "Ледяной волк"), DataBook.Text("Expedition.24", "Стальные пластины из ледяных шахт."), GearKind.Skin, 468, 5, 3, 4),
            new GearItem("skin4", DataBook.Text("Expedition.25", "Дракон"), DataBook.Text("Expedition.26", "Чешуя дракона поверх кольчуги."), GearKind.Skin, 864, 7, 4, 5),
            new GearItem("skin5", DataBook.Text("Expedition.27", "Асгард"), DataBook.Text("Expedition.28", "Доспехи хранителя звёздных врат."), GearKind.Skin, 1440, 10, 5, 8),
            new GearItem("axe1", archer ? DataBook.Text("Expedition.05", "Ледяной лук") : DataBook.Text("Expedition.06", "Ледоруб"), DataBook.Text("Expedition.07", "Оружие из синей стали."), GearKind.Axe, 120, 1, 1, 2),
            new GearItem("axe2", archer ? DataBook.Text("Expedition.08", "Лук грома") : DataBook.Text("Expedition.09", "Громобой"), DataBook.Text("Expedition.10", "Оружие с рунами грома."), GearKind.Axe, 342, 2, 2, 3),
            new GearItem("axe3", DataBook.Text("Expedition.29", "Клык зимы"), DataBook.Text("Expedition.30", "На стали искрится иней."), GearKind.Axe, 564, 3, 3, 4),
            new GearItem("axe4", DataBook.Text("Expedition.31", "Жар горы"), DataBook.Text("Expedition.32", "Гномы ковали его в сердце вулкана."), GearKind.Axe, 1008, 4, 4, 5),
            new GearItem("axe5", DataBook.Text("Expedition.33", "Звездопад"), DataBook.Text("Expedition.34", "Золотые руны сияют даже в темноте."), GearKind.Axe, 1560, 5, 5, 8),
            new GearItem("bomb", DataBook.Text("Expedition.13", "Бомба"), DataBook.Format("Expedition.14", $"Взрывается вокруг врага. Радиус — {radius}."), GearKind.Bomb, 34, 3),
            new GearItem("immunity", DataBook.Text("Expedition.15", "Бессмертие"), DataBook.Text("Expedition.16", "Не получаешь урон."), GearKind.Immunity, 58, 3),
            new GearItem("power", DataBook.Text("Expedition.17", "Сила"), DataBook.Format("Expedition.18", $"Усиливает атаки на {damage} хода."), GearKind.Power, 28, 2),
            new GearItem("armor", DataBook.Text("Expedition.19", "Броня"), DataBook.Text("Expedition.20", "Даёт синие сердца до конца этажа."), GearKind.Armor, 24, 3),
            new GearItem("slot", DataBook.Text("Expedition.21", "Новый слот"), DataBook.Text("Expedition.22", "Бери на один предмет больше. Навсегда."), GearKind.Slot, 0)
        };
    }
}
