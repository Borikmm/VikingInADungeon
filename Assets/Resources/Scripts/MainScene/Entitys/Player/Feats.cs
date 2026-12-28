using System;
using System.Text.RegularExpressions;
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
        internal readonly int[] Power;
        internal readonly int[] Uses;

        internal Rule(string name, string effect, string description, RewardCategory category, Rarity rarity,
            int[] power, int[] uses)
        {
            Name = name;
            Effect = effect;
            Description = description;
            Category = category;
            Rarity = rarity;
            Power = power;
            Uses = uses;
        }
    }

    public static readonly Feat[] All = (Feat[])Enum.GetValues(typeof(Feat));
    private static readonly Rule[] Rules =
    {
        // Pierce
        new("Пробой", "Удар по невредимому",
            "Если у врага все сердца, твоё оружие нанесёт ему на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, new[] { 2, 2, 2 }, new[] { 1, 2, 3 }),
        // Breath
        new("Второе дыхание", "Броня после раны",
            "За потерю красного сердца ты получишь {3}.",
            RewardCategory.Protection, Rarity.Rare, new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Gather
        new("Дальний сбор", "Руна на соседней клетке",
            "После шага ты можешь забрать одну руну с соседней клетки на выбор.",
            RewardCategory.Agility, Rarity.Unusual, new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Finish
        new("Добивание", "Удар по раненому",
            "Раненому врагу твоё оружие нанесёт на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, new[] { 2, 2, 2 }, new[] { 1, 2, 3 }),
        // Cover
        new("Заслон", "Защита без брони",
            "После потери последнего синего сердца ты получишь на {0} урона меньше от следующего удара.",
            RewardCategory.Protection, Rarity.Rare, new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Retreat
        new("Отход", "Шаг после руны",
            "Когда ты подбираешь руну, у тебя есть ещё один шаг до хода врагов.",
            RewardCategory.Agility, Rarity.Epic, new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Intercept
        new("Перехват", "Удар на подходе",
            "Когда враг впервые подходит к тебе вплотную, он получает {0} урона.",
            RewardCategory.Damage, Rarity.Rare, new[] { 1, 1, 2, 3 }, new[] { 1, 2, 2, 3 }),
        // Split
        new("Раскол", "Сквозной удар",
            "Когда оружие убивает врага, лишний урон получает враг прямо за ним.\nМаксимум — {0} урона.",
            RewardCategory.Damage, Rarity.Rare, new[] { 2, 2, 3, 4 }, new[] { 1, 2, 2, 3 }),
        // Stock
        new("Запасливость", "Броня из ящика",
            "Разбив ящик, ты получишь {3}.",
            RewardCategory.Protection, Rarity.Unusual, new[] { 1, 2, 3 }, new[] { 1, 1, 1 }),
        // Charge
        new("Заряд", "Сила разбитой брони",
            "Потеря синего сердца усилит твою следующую атаку оружием на {0} урона.",
            RewardCategory.Damage, Rarity.Rare, new[] { 1, 2, 3, 4 }, new[] { 0, 0, 0, 0 }),
        // Roll
        new("Перекат", "За спину врагу",
            "«Шаг» позволяет перепрыгнуть через соседнего врага на свободную клетку за ним.",
            RewardCategory.Agility, Rarity.Rare, new[] { 1, 2 }, new[] { 0, 0 }),
        // Wall
        new("Удар о стену", "Враг у преграды",
            "Если прямо за врагом скала или ящик, твоё оружие нанесёт ему на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, new[] { 2, 3, 4, 5 }, new[] { 0, 0, 0, 0 }),
        // Chase
        new("Погоня", "Шаг после убийства",
            "Когда ты убиваешь врага оружием, можешь сделать ещё один шаг до хода врагов.",
            RewardCategory.Agility, Rarity.Epic, new[] { 1, 1, 1, 1 }, new[] { 1, 2, 3, 4 }),
        // Disarm
        new("Сбить прицел", "Сбитый прицел",
            "Если ты подойдёшь вплотную к лучнику или магу, он пропустит следующий выстрел.",
            RewardCategory.Protection, Rarity.Epic, new[] { 1, 1, 1 }, new[] { 1, 2, 3 }),
        // Thorns
        new("Шипы", "Удар щитом",
            "Враг получит {0} урона, если твой щит отразит его удар в ближнем бою.",
            RewardCategory.Damage, Rarity.Unusual, new[] { 1, 1, 2, 2 }, new[] { 2, 3, 3, 4 }),
        // Dent
        new("Вмятина", "Удар после блока",
            "Щит отбил удар врага. Следующая атака оружием по нему нанесёт на {0} урона больше.",
            RewardCategory.Damage, Rarity.Rare, new[] { 1, 2, 3 }, new[] { 0, 0, 0 }),
        // Skin
        new("Стальная кожа", "Броня за щит",
            "Подняв упавший щит, ты получишь {3}.",
            RewardCategory.Protection, Rarity.Rare, new[] { 1, 2, 2, 3 }, new[] { 1, 1, 2, 2 }),
        // Chime
        new("Звон стали", "Ответ сквозь броню",
            "Если враг разбил последнее синее сердце, ответный удар нанесёт на {0} урона больше.",
            RewardCategory.Protection, Rarity.Epic, new[] { 0, 0, 1, 1 }, new[] { 1, 2, 2, 3 }),
        // Crowd
        new("Теснота", "Защита в окружении",
            "Если рядом хотя бы два врага, ты получишь на {0} урона меньше после удвоения.",
            RewardCategory.Protection, Rarity.Epic, new[] { 1, 1, 1, 2 }, new[] { 1, 2, 3, 3 }),
        // Grit
        new("Задор", "Мощный взмах",
            "Потеря красного сердца усилит следующий взмах топора на {0} урона.",
            RewardCategory.Damage, Rarity.Rare, new[] { 1, 2, 3 }, new[] { 0, 0, 0 }),
        // Press
        new("Дожим", "Удар по двоим",
            "Если взмах топора убьёт одного из двух врагов, второй получит ещё {0} урона.",
            RewardCategory.Damage, Rarity.Rare, new[] { 1, 1, 2, 2 }, new[] { 2, 3, 3, 4 }),
        // Overflow
        new("Через край", "Броня за исцеление",
            "Лишнее лечение за убийство двух врагов одним взмахом даст тебе {3}.",
            RewardCategory.Protection, Rarity.Rare, new[] { 1, 1, 2, 2 }, new[] { 1, 2, 2, 3 }),
        // Pin
        new("Пригвоздить", "Враг теряет шаг",
            "Если враг переживёт бросок топора, он не сможет двигаться 1 ход, но сможет атаковать.",
            RewardCategory.Range, Rarity.Epic, new[] { 1, 2 }, new[] { 0, 0 }),
        // Rest
        new("Передышка", "Броня за ожидание",
            "Если рядом нет врагов, действие «Ждать» даст тебе {3}.",
            RewardCategory.Protection, Rarity.Epic, new[] { 1, 2, 3 }, new[] { 1, 1, 1 }),
        // Chips
        new("Щепки", "Осколки ящика",
            "Если брошенный топор разобьёт ящик, до двух врагов рядом с ним получат по {0} урона.",
            RewardCategory.Damage, Rarity.Rare, new[] { 1, 2, 3 }, new[] { 1, 1, 2 }),
        // Bounce
        new("Отскок", "Удар по соседу",
            "Когда топор попадает во врага или ящик, один случайный враг на соседней клетке получает {0} урона.",
            RewardCategory.Range, Rarity.Rare, new[] { 1, 2, 3 }, new[] { 2, 2, 3 }),
        // Push
        new("Толкнуть", "Толчок в упор",
            "Ты можешь оттолкнуть соседнего врага на {2}. В бездне он погибнет.\nУрон — {0}.",
            RewardCategory.Agility, Rarity.Unusual, new[] { 0, 1, 1, -1 }, new[] { 1, 1, 2, 2 }),
        // Barrel
        new("Бочка", "Удар по бочке",
            "От удара соседняя бочка покатится по прямой. Первый враг на пути получит {0} урона.",
            RewardCategory.Damage, Rarity.Common, new[] { 2, 3, 3, 4 }, new[] { 1, 1, 2, 2 }),
        // ReturnHit
        new("Обратный бросок", "Удар при возврате",
            "При выборе «Ждать» топор на обратном пути нанесёт {0} урона ближайшему к тебе врагу.",
            RewardCategory.Range, Rarity.Rare, new[] { 1 }, new[] { 1 }),
        // Hook
        new("Крюк", "Руна на топоре",
            "При выборе «Ждать» топор подхватит руну на своей или соседней клетке и вернётся.",
            RewardCategory.Range, Rarity.Rare, new[] { 1 }, new[] { 1 }),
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

    // Исключение действует при выдаче наград, уже изученный ранг сохраняется.
    internal static bool ExcludedFor(Feat feat, HeroPath path) =>
        feat == Feat.Split && path == HeroPath.Thrower;

    public static string Id(Feat feat) => "feat." + feat;
    public static string Name(Feat feat) => DataBook.Text(Id(feat) + ".name", Rules[(int)feat].Name);
    public static int Max(Feat feat) => Rules[(int)feat].Uses.Length;
    public static Sprite Icon(Feat feat) => TalentArt.Get(feat);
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
        string pattern = rule.Description;
        if (rank > 1 && feat == Feat.Pin)
        {
            pattern = "Если враг переживёт бросок, он и его сосед на 1 ход потеряют шаг, но смогут атаковать.";
        }
        if (rank > 1 && feat == Feat.Roll)
        {
            pattern = "«Шаг» позволяет перепрыгнуть через одного или двух врагов в ряд на свободную клетку за ними.";
        }
        if (feat == Feat.Chime && power == 0)
        {
            pattern = "Если враг разобьёт последнее синее сердце, ты ударишь в ответ даже без раны.";
        }
        pattern = DataBook.Text(Id(feat) + ".info" + rank, pattern);
        string strength = power == -1 ? DataBook.Text("feat.half", "половина твоего здоровья, минимум 1") : power.ToString();
        string text = pattern.Replace("{0}", strength).Replace("{1}", uses.ToString());
        if (text.Contains("{2}"))
        {
            string distance = rank >= 3 ? DataBook.Text("feat.pushTwo", "1–2 клетки")
                : DataBook.Text("feat.pushOne", "1 клетку");
            text = text.Replace("{2}", distance);
        }
        if (text.Contains("{3}"))
        {
            text = text.Replace("{3}", WardText(power));
        }
        string duration = uses == 0 ? DataBook.Text("feat.permanent", "Без ограничений")
            : IsFew(uses) ? DataBook.Format("feat.limitFew", $"{uses} раза за этаж")
            : DataBook.Format("feat.limit", $"{uses} раз за этаж");
        return new UpgradeInfo(Id(feat), Name(feat), rule.Category, () => Icon(feat),
            DataBook.Text(Id(feat) + ".effect", rule.Effect), TalentText.Emphasize(text), duration);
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

internal static class TalentText
{
    // Format only after inserting the values from the workbook. Keep a value and its unit on the same line.
    private static readonly Regex Amount = new(
        @"[+−]?\d+(?:–\d+)?(?:-й ход| (?:ед\. (?:здоровья|урона)|синее сердце|синих сердца|синих сердец|" +
        @"красных сердец|сердцем|урона|ход|шага?|стрел|клетк[уи]|кл\.|к урону|к броне|к первой атаке))?");

    internal static string Emphasize(string text) =>
        Amount.Replace(text, "<color=#FFDF65><b><size=106%><nobr>$&</nobr></size></b></color>");
}
