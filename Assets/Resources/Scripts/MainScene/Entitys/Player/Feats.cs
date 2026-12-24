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
        new("Пробой", "По врагу с полным здоровьем",
            "Оружие наносит на {0} урона больше, если у цели все сердца.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Weapon(1), new[] { 2, 2, 2 }, new[] { 1, 2, 3 }),
        // Breath
        new("Второе дыхание", "Броня после раны",
            "Потеряй красное сердце и получи синюю броню ×{0}.",
            RewardCategory.Protection, Rarity.Rare, () => SagaArt.Item(8), new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Gather
        new("Дальний сбор", "Руна с соседней клетки",
            "Сделай шаг рядом с руной, чтобы забрать её. При двух находках выбери одну.",
            RewardCategory.Agility, Rarity.Unusual, () => HubArt.Bag, new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Finish
        new("Добивание", "По раненой цели",
            "Оружие наносит на {0} урона больше, если враг уже ранен.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Symbol(6), new[] { 2, 2, 2 }, new[] { 1, 2, 3 }),
        // Cover
        new("Заслон", "После потери брони",
            "Когда разобьют последнее синее сердце, следующий удар по тебе слабее на {0}.",
            RewardCategory.Protection, Rarity.Rare, () => SagaArt.Symbol(5), new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Retreat
        new("Отход", "Шаг после руны",
            "Подбери руну и сделай ещё один шаг до хода врагов.",
            RewardCategory.Agility, Rarity.Epic, () => SagaArt.Symbol(0), new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Intercept
        new("Перехват", "Враг подошёл вплотную",
            "Каждый из первых {1} врагов, подошедших к тебе, теряет {0} здоровья.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Symbol(4), new[] { 1, 1, 2, 3 }, new[] { 1, 2, 2, 3 }),
        // Split
        new("Раскол", "Урон по следующему",
            "Добей врага оружием. До {0} ед. лишнего урона перейдёт тому, кто стоит прямо за ним.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Weapon(3), new[] { 2, 2, 3, 4 }, new[] { 1, 2, 2, 3 }),
        // Stock
        new("Запасливость", "Броня из ящика",
            "Разбей ящик, чтобы получить синие сердца ×{0}.",
            RewardCategory.Protection, Rarity.Unusual, () => SagaArt.Landscape(0), new[] { 1, 2, 3 }, new[] { 1, 1, 1 }),
        // Charge
        new("Заряд", "Броня усиливает оружие",
            "Синее сердце приняло удар? Следующая атака оружием сильнее на {0}.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Rune(1), new[] { 1, 2, 3, 4 }, new[] { 0, 0, 0, 0 }),
        // Roll
        new("Перекат", "Сквозь строй",
            "Выбери «Шаг» и клетку за врагом. Можно перескочить одного врага.",
            RewardCategory.Agility, Rarity.Rare, () => SagaArt.Symbol(0), new[] { 1, 2 }, new[] { 0, 0 }),
        // Wall
        new("Удар о стену", "Прижми врага к преграде",
            "Скала или ящик прямо за целью? Оружие наносит на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Landscape(3), new[] { 2, 3, 4, 5 }, new[] { 0, 0, 0, 0 }),
        // Chase
        new("Погоня", "Шаг после победы",
            "Победи врага оружием и сделай шаг до ответа остальных.",
            RewardCategory.Agility, Rarity.Epic, () => SagaArt.Symbol(6), new[] { 1, 1, 1, 1 }, new[] { 1, 2, 3, 4 }),
        // Disarm
        new("Сбить прицел", "Сорви выстрел",
            "Закончи шаг рядом с магом или лучником. Он пропустит следующий выстрел.",
            RewardCategory.Protection, Rarity.Epic, () => SagaArt.Symbol(7), new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Thorns
        new("Шипы", "Блок ранит врага",
            "Отбей удар вблизи. Щит нанесёт обидчику {0} урона.",
            RewardCategory.Damage, Rarity.Unusual, () => SagaArt.Item(5), new[] { 1, 1, 2, 2 }, new[] { 2, 3, 3, 4 }),
        // Dent
        new("Вмятина", "Удар после блока",
            "После блока следующая атака оружием по этому врагу сильнее на {0}.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Weapon(0), new[] { 1, 2, 3 }, new[] { 0, 0, 0 }),
        // Skin
        new("Стальная кожа", "Броня за подбор щита",
            "Поднял щит? Получи синие сердца ×{0}.",
            RewardCategory.Protection, Rarity.Rare, () => HubArt.Rune(2), new[] { 1, 2, 2, 3 }, new[] { 1, 1, 2, 2 }),
        // Chime
        new("Звон стали", "Ответ без раны",
            "Разбили последнее синее сердце? Ответь ударом даже без раны. Бонус к ответу +{0}.",
            RewardCategory.Protection, Rarity.Epic, () => SagaArt.Symbol(5), new[] { 0, 0, 1, 1 }, new[] { 1, 2, 2, 3 }),
        // Crowd
        new("Теснота", "Меньше урона в окружении",
            "Рядом хотя бы двое врагов? После удвоения удар по тебе слабее на {0}.",
            RewardCategory.Protection, Rarity.Epic, () => SagaArt.VikingPortrait(HeroPath.Berserker), new[] { 1, 1, 1, 2 }, new[] { 1, 2, 3, 3 }),
        // Grit
        new("Задор", "Ярость от ранения",
            "Потеряй любое число красных сердец. Следующий взмах топора сильнее на {0}.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Symbol(1), new[] { 1, 2, 3 }, new[] { 0, 0, 0 }),
        // Press
        new("Дожим", "Добей второго",
            "Если взмах повалил одного из двоих, второй получает ещё {0} урона.",
            RewardCategory.Damage, Rarity.Rare, () => HubArt.Weapon(4), new[] { 1, 1, 2, 2 }, new[] { 2, 3, 3, 4 }),
        // Overflow
        new("Через край", "Лишнее лечение в броню",
            "Двойная победа лечит сверх максимума? Получи синие сердца ×{0}.",
            RewardCategory.Protection, Rarity.Rare, () => HubArt.Rune(2), new[] { 1, 1, 2, 2 }, new[] { 1, 2, 2, 3 }),
        // Pin
        new("Пригвоздить", "Останови врага броском",
            "Если цель переживёт бросок, она сможет атаковать, но не шагать один ход.",
            RewardCategory.Range, Rarity.Epic, () => SagaArt.Item(3), new[] { 1, 2 }, new[] { 0, 0 }),
        // Rest
        new("Передышка", "Броня в тишине",
            "Нажми «Ждать», пока рядом нет врагов. Получи синие сердца ×{0}.",
            RewardCategory.Protection, Rarity.Epic, () => SagaArt.Symbol(3), new[] { 1, 2, 3 }, new[] { 1, 1, 1 }),
        // Chips
        new("Щепки", "Разбей ящик броском",
            "Щепки нанесут по {0} урона двум врагам рядом с ящиком.",
            RewardCategory.Damage, Rarity.Rare, () => SagaArt.Landscape(0), new[] { 1, 2, 3 }, new[] { 1, 1, 2 }),
        // Bounce
        new("Отскок", "За целью броска",
            "Брось топор во врага или ящик. Враг прямо за целью получит {0} урона.",
            RewardCategory.Range, Rarity.Rare, () => SagaArt.Symbol(2), new[] { 1, 2, 3 }, new[] { 2, 2, 3 }),
        // Push
        new("Толкнуть", "Оттолкни соседа",
            "Нажми «Толкнуть» слева. Отбрось соседнего врага на {2} кл. Урон {0}.",
            RewardCategory.Agility, Rarity.Unusual, () => FieldArt.Push, new[] { 0, 1, 1, -1 }, new[] { 1, 1, 2, 2 }),
        // Barrel
        new("Бочка", "Прокати бочку",
            "Запусти бочку по прямой до трёх клеток. Первый враг получит {0} урона.",
            RewardCategory.Damage, Rarity.Common, () => FieldArt.Barrel, new[] { 2, 3, 3, 4 }, new[] { 1, 1, 2, 2 }),
        // ReturnHit
        new("Обратный бросок", "Удар на обратном пути",
            "Верни топор ожиданием. Он нанесёт {0} урона ближайшему врагу на пути.",
            RewardCategory.Range, Rarity.Rare, () => HubArt.Weapon(5), new[] { 1 }, new[] { 1 }),
        // Hook
        new("Крюк", "Верни топор с руной",
            "Нажми «Ждать». Топор принесёт одну руну со своей клетки или соседней.",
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
            pattern = DataBook.Text("feat.pinPlus", "Цель выжила? Она и один сосед могут атаковать, но не шагать один ход.");
        }
        if (rank > 1 && feat == Feat.Roll)
        {
            pattern = DataBook.Text("feat.rollPlus", "В режиме шага прыгай через одного или двух врагов подряд по прямой.");
        }
        string strength = power == -1 ? DataBook.Text("feat.half", "половина твоих красных сердец") : power.ToString();
        string text = pattern.Replace("{0}", strength).Replace("{1}", uses.ToString()).Replace("{2}", rank >= 3 ? "2" : "1");
        string duration = uses == 0 ? DataBook.Text("feat.permanent", "Без ограничений")
            : DataBook.Format("feat.limit", $"За этаж ×{uses}");
        return new UpgradeInfo(Id(feat), Name(feat), rule.Category, rule.Icon,
            DataBook.Text(Id(feat) + ".effect", rule.Effect), text, duration);
    }
}
