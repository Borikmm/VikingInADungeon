using System;
using UnityEngine;

public static class Feats
{
    private sealed class Rule
    {
        internal readonly string Name;
        internal readonly string Effect;
        internal readonly string Description;
        internal readonly RewardCategory Category;
        internal readonly Rarity Rarity;
        internal readonly Func<Sprite> Icon;
        internal readonly int[] Power;
        internal readonly int[] Uses;

        internal Rule(string name, string effect, string description, RewardCategory category, Rarity rarity,
            Func<Sprite> icon, int[] power, int[] uses)
        {
            Name = name;
            Effect = effect;
            Description = description;
            Category = category;
            Rarity = rarity;
            Icon = icon;
            Power = power;
            Uses = uses;
        }
    }

    public static readonly Feat[] All = (Feat[])Enum.GetValues(typeof(Feat));
    private static readonly Rule[] Rules =
    {
        // Pierce
        new("Пробой", "Первый удар по врагу",
            "Если у врага все сердца, оружие нанесёт ему на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Weapon(1), new[] { 2, 2, 2 }, new[] { 1, 2, 3 }),
        // Breath
        new("Второе дыхание", "Броня после раны",
            "Если удар отнял красное сердце, ты получишь {3}.",
            RewardCategory.Protection, Rarity.Rare, () => SagaArt.Item(8), new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Gather
        new("Дальний сбор", "Руна рядом",
            "Шагни рядом с руной, чтобы забрать её. Если их две, выбери одну.",
            RewardCategory.Agility, Rarity.Unusual, () => HubArt.Bag, new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Finish
        new("Добивание", "Удар по раненому",
            "Если враг уже ранен, оружие нанесёт ему на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Symbol(6), new[] { 2, 2, 2 }, new[] { 1, 2, 3 }),
        // Cover
        new("Заслон", "Когда броня разбита",
            "Потеряешь последнее синее сердце — следующий удар нанесёт на {0} урона меньше.",
            RewardCategory.Protection, Rarity.Rare, () => SagaArt.Symbol(5), new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Retreat
        new("Отход", "Шаг после руны",
            "Подбери руну и сделай ещё один шаг, пока враги не ответили.",
            RewardCategory.Agility, Rarity.Epic, () => SagaArt.Symbol(0), new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Intercept
        new("Перехват", "Удар на подходе",
            "Враг получает {0} урона, когда впервые подходит к тебе вплотную.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Symbol(4), new[] { 1, 1, 2, 3 }, new[] { 1, 2, 2, 3 }),
        // Split
        new("Раскол", "Сквозной удар",
            "Добей врага оружием. Лишний урон перейдёт тому, кто прямо за ним. Предел — {0}.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Weapon(3), new[] { 2, 2, 3, 4 }, new[] { 1, 2, 2, 3 }),
        // Stock
        new("Запасливость", "Броня из ящика",
            "Разбей ящик, чтобы получить {3}.",
            RewardCategory.Protection, Rarity.Unusual, () => SagaArt.Landscape(0), new[] { 1, 2, 3 }, new[] { 1, 1, 1 }),
        // Charge
        new("Заряд", "Сила брони",
            "Потеряешь синее сердце — следующая атака оружием нанесёт на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Rune(1), new[] { 1, 2, 3, 4 }, new[] { 0, 0, 0, 0 }),
        // Roll
        new("Перекат", "За спину врагу",
            "Нажми «Шаг» и выбери пустую клетку сразу за соседним врагом.",
            RewardCategory.Agility, Rarity.Rare, () => SagaArt.Symbol(0), new[] { 1, 2 }, new[] { 0, 0 }),
        // Wall
        new("Удар о стену", "Враг у преграды",
            "Если прямо за врагом скала или ящик, оружие нанесёт на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Landscape(3), new[] { 2, 3, 4, 5 }, new[] { 0, 0, 0, 0 }),
        // Chase
        new("Погоня", "Шаг после победы",
            "Добей врага оружием и сделай ещё один шаг до ответа остальных.",
            RewardCategory.Agility, Rarity.Epic, () => SagaArt.Symbol(6), new[] { 1, 1, 1, 1 }, new[] { 1, 2, 3, 4 }),
        // Disarm
        new("Сбить прицел", "Сорви выстрел",
            "Шагни вплотную к лучнику или магу. Он пропустит следующий выстрел.",
            RewardCategory.Protection, Rarity.Epic, () => SagaArt.Symbol(7), new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Thorns
        new("Шипы", "Удар щитом",
            "Когда щит блокирует удар вблизи, нападающий получает {0} урона.",
            RewardCategory.Damage, Rarity.Unusual, () => SagaArt.Item(5), new[] { 1, 1, 2, 2 }, new[] { 2, 3, 3, 4 }),
        // Dent
        new("Вмятина", "Удар после блока",
            "Щит отбил удар врага? Следующая атака оружием по нему нанесёт на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Weapon(0), new[] { 1, 2, 3 }, new[] { 0, 0, 0 }),
        // Skin
        new("Стальная кожа", "Броня за щит",
            "Подбери упавший щит, чтобы получить {3}.",
            RewardCategory.Protection, Rarity.Rare, () => HubArt.Rune(2), new[] { 1, 2, 2, 3 }, new[] { 1, 1, 2, 2 }),
        // Chime
        new("Звон стали", "Ответ сквозь броню",
            "Враг разбил последнее синее сердце? Твой ответный удар нанесёт на {0} урона больше.",
            RewardCategory.Protection, Rarity.Epic, () => SagaArt.Symbol(5), new[] { 0, 0, 1, 1 }, new[] { 1, 2, 2, 3 }),
        // Crowd
        new("Теснота", "Защита в окружении",
            "Если рядом хотя бы два врага, ты получишь на {0} урона меньше после удвоения.",
            RewardCategory.Protection, Rarity.Epic, () => SagaArt.VikingPortrait(HeroPath.Berserker), new[] { 1, 1, 1, 2 }, new[] { 1, 2, 3, 3 }),
        // Grit
        new("Задор", "Мощный взмах",
            "Если тебя ранят, следующий взмах топора нанесёт на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Symbol(1), new[] { 1, 2, 3 }, new[] { 0, 0, 0 }),
        // Press
        new("Дожим", "Добей второго",
            "Если взмах топора сразит одного из двух врагов, второй получит ещё {0} урона.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Weapon(4), new[] { 1, 1, 2, 2 }, new[] { 2, 3, 3, 4 }),
        // Overflow
        new("Через край", "Лечение даёт броню",
            "Если двойная победа исцелит сверх максимума, ты получишь {3}.",
            RewardCategory.Protection, Rarity.Rare, () => HubArt.Rune(2), new[] { 1, 1, 2, 2 }, new[] { 1, 2, 2, 3 }),
        // Pin
        new("Пригвоздить", "Враг теряет шаг",
            "Враг пережил бросок топора? На один ход он лишится шага, но сможет атаковать.",
            RewardCategory.Range, Rarity.Epic, () => SagaArt.Item(3), new[] { 1, 2 }, new[] { 0, 0 }),
        // Rest
        new("Передышка", "Броня за ожидание",
            "Нажми «Ждать», когда рядом нет врагов, и получи {3}.",
            RewardCategory.Protection, Rarity.Epic, () => SagaArt.Symbol(3), new[] { 1, 2, 3 }, new[] { 1, 1, 1 }),
        // Chips
        new("Щепки", "Щепки из ящика",
            "Разбей ящик броском топора. До двух врагов рядом получат по {0} урона.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Landscape(0), new[] { 1, 2, 3 }, new[] { 1, 1, 2 }),
        // Bounce
        new("Отскок", "За целью броска",
            "Брось топор во врага или ящик. Враг прямо за целью получит {0} урона.",
            RewardCategory.Range, Rarity.Rare, () => SagaArt.Symbol(2), new[] { 1, 2, 3 }, new[] { 2, 2, 3 }),
        // Push
        new("Толкнуть", "Враг отлетит назад",
            "Толкни соседнего врага. Дальность — {2} кл. Урон — {0}.",
            RewardCategory.Agility, Rarity.Unusual, () => FieldArt.Push, new[] { 0, 1, 1, -1 }, new[] { 1, 1, 2, 2 }),
        // Barrel
        new("Бочка", "Ударь по бочке",
            "Ударь соседнюю бочку. Она покатится по прямой и нанесёт {0} урона первому врагу.",
            RewardCategory.Damage, Rarity.Common, () => FieldArt.Barrel, new[] { 2, 3, 3, 4 }, new[] { 1, 1, 2, 2 }),
        // ReturnHit
        new("Обратный бросок", "Удар при возврате",
            "Нажми «Ждать». На обратном пути топор нанесёт {0} урона ближайшему к тебе врагу.",
            RewardCategory.Range, Rarity.Rare, () => HubArt.Weapon(5), new[] { 1 }, new[] { 1 }),
        // Hook
        new("Крюк", "Руна на топоре",
            "Нажми «Ждать». Топор захватит руну со своей клетки или с соседней.",
            RewardCategory.Range, Rarity.Rare, () => HubArt.Weapon(2), new[] { 1 }, new[] { 1 }),
    };

    internal static int Group(Feat feat) => feat switch
    {
        Feat.Pierce or Feat.Gather or Feat.Breath => 1,
        Feat.Finish or Feat.Cover or Feat.Retreat => 2,
        Feat.ReturnHit or Feat.Hook => 3,
        _ => 0
    };

    public static HeroPath Path(Feat feat) => feat switch
    {
        Feat.Thorns or Feat.Dent or Feat.Skin or Feat.Chime => HeroPath.Guardian,
        Feat.Crowd or Feat.Grit or Feat.Press or Feat.Overflow => HeroPath.Berserker,
        Feat.Pin or Feat.Rest or Feat.Chips or Feat.Bounce or Feat.ReturnHit or Feat.Hook => HeroPath.Thrower,
        _ => HeroPath.None
    };

    public static string Id(Feat feat) => "feat." + feat;
    public static string Name(Feat feat) => DataBook.Text(Id(feat) + ".name", Rules[(int)feat].Name);
    public static int Max(Feat feat) => Rules[(int)feat].Uses.Length;
    public static Sprite Icon(Feat feat) => Rules[(int)feat].Icon();
    public static int Uses(Feat feat, int rank) => Math.Clamp(DataBook.Int(Id(feat) + ".uses" + rank,
        Rules[(int)feat].Uses[rank - 1]), 0, 100);

    public static int Power(Feat feat, int rank) => Math.Clamp(DataBook.Int(Id(feat) + ".power" + rank,
        Rules[(int)feat].Power[rank - 1]), feat == Feat.Push ? -1 : 0, 999);

    public static Rarity RarityOf(Feat feat, int rank)
    {
        var rarity = feat == Feat.Roll && rank == 2 ? Rarity.Epic : Rules[(int)feat].Rarity;
        return (Rarity)Math.Clamp(DataBook.Int(Id(feat) + ".rarity" + rank, (int)rarity + 1) - 1, 0, 4);
    }

    internal static UpgradeInfo Info(Feat feat, int rank)
    {
        var rule = Rules[(int)feat];
        rank = Math.Clamp(rank, 1, Max(feat));
        int power = Power(feat, rank);
        int uses = Uses(feat, rank);
        string pattern = DataBook.Text(Id(feat) + ".info", rule.Description);
        if (rank > 1 && feat == Feat.Pin)
        {
            pattern = DataBook.Text("feat.pinPlus", "Враг пережил бросок? Он и один сосед на ход лишатся шага, но смогут атаковать.");
        }
        if (rank > 1 && feat == Feat.Roll)
        {
            pattern = DataBook.Text("feat.rollPlus", "Нажми «Шаг» и прыгни за одного или двух врагов, стоящих подряд по прямой.");
        }
        if (feat == Feat.Chime && power == 0)
        {
            pattern = DataBook.Text("feat.chimeBase", "Враг разбил последнее синее сердце? Ты ударишь в ответ, даже если не ранен.");
        }
        string strength = power == -1 ? DataBook.Text("feat.half", "половина твоего здоровья") : power.ToString();
        string text = pattern.Replace("{0}", strength).Replace("{1}", uses.ToString()).Replace("{2}", rank >= 3 ? "2" : "1");
        if (text.Contains("{3}"))
        {
            text = text.Replace("{3}", WardText(power));
        }
        string duration = uses == 0 ? DataBook.Text("feat.permanent", "Без ограничений")
            : IsFew(uses) ? DataBook.Format("feat.limitFew", $"{uses} раза за этаж")
            : DataBook.Format("feat.limit", $"{uses} раз за этаж");
        return new UpgradeInfo(Id(feat), Name(feat), rule.Category, rule.Icon,
            DataBook.Text(Id(feat) + ".effect", rule.Effect), text, duration);
    }

    private static bool IsFew(int number) => number % 10 is >= 2 and <= 4 && number % 100 is not (>= 12 and <= 14);

    private static string WardText(int amount)
    {
        if (amount % 10 == 1 && amount % 100 != 11)
        {
            return DataBook.Format("feat.wardOne", $"{amount} синее сердце");
        }
        return IsFew(amount) ? DataBook.Format("feat.wardFew", $"{amount} синих сердца")
            : DataBook.Format("feat.wardMany", $"{amount} синих сердец");
    }
}
