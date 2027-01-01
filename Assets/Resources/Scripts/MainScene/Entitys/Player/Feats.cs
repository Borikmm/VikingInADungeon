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
        new("Дальний сбор", "Подбор рун на расстоянии",
            "После шага выбери одну руну в радиусе {0} кл.",
            RewardCategory.Agility, Rarity.Unusual, new[] { 1, 2, 2 }, new[] { 1, 2, 3 }),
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
            RewardCategory.Agility, Rarity.Rare, new[] { 1, 1, 2 }, new[] { 1, 2, 3 }),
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
            "За последнее синее сердце ударь в ответ с бонусом +{0} к базовому урону. «Отпор» усиливает только ответ за рану.",
            RewardCategory.Protection, Rarity.Epic, new[] { 0, 1, 3, 3 }, new[] { 1, 2, 3, 3 }),
        // Crowd
        new("Теснота", "Защита в окружении",
            "Если рядом хотя бы два врага, ты получишь на {0} урона меньше после удвоения.",
            RewardCategory.Protection, Rarity.Epic, new[] { 1, 1, 1, 2 }, new[] { 1, 2, 3, 3 }),
        // Grit
        new("Задор", "Мощный взмах",
            "За каждое потерянное красное сердце прибавь +{0} к следующему взмаху топора, максимум +{1}. Бросок не тратит бонус.",
            RewardCategory.Damage, Rarity.Rare, new[] { 1, 1, 1 }, new[] { 0, 0, 0 }),
        // Press
        new("Дожим", "Удар по двоим",
            "Если взмах топора убьёт одного из двух врагов, второй получит ещё {0} урона.",
            RewardCategory.Damage, Rarity.Rare, new[] { 1, 2, 3, 0 }, new[] { 0, 0, 0, 0 }),
        // Overflow
        new("Через край", "Броня за исцеление",
            "Лишнее лечение за убийство двух врагов одним взмахом даст тебе {3}.",
            RewardCategory.Protection, Rarity.Rare, new[] { 1, 1, 2 }, new[] { 1, 2, 2 }),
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
            "Ты можешь оттолкнуть соседнего врага на {2}. В бездне он погибнет.\nУрон — {0}. Не тратит ход.",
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
        // Giant
        new("Кровь великана", "Здоровье за убийства",
            "За каждые {1} убийств текущее и максимальное здоровье вырастут на {0}. Предел прибавки — {2}.",
            RewardCategory.Protection, Rarity.Rare, new[] { 1, 1, 1 }, new[] { 0, 0, 0 }),
        // Hunger
        new("Голод секиры", "Сила за убийства",
            "За каждые {1} убийств урон оружия вырастет на {0}. Предел прибавки — {2}.",
            RewardCategory.Damage, Rarity.Rare, new[] { 1, 1 }, new[] { 0, 0 }),
        // Lure
        new("Приманка", "Щиты на земле",
            "После каждого блока падает щит. Лежащие щиты перехватывают стрелы.",
            RewardCategory.Protection, Rarity.Rare, new[] { 0, 0 }, new[] { 0, 0 }),
        // Call
        new("Зов щита", "Возврат щита",
            "Когда ты убиваешь врага, упавший щит возвращается в руку.",
            RewardCategory.Protection, Rarity.Rare, new[] { 0, 0, 1 }, new[] { 1, 2, 2 }),
        new("Обман смерти", "Спасение от гибели",
            "Вместо гибели у вас останется {0} красное сердце. До начала вашего хода вы неуязвимы.",
            RewardCategory.Protection, Rarity.Legendary, new[] { 1, 33, 50 }, new[] { 0, 0, 0 }),
        new("Гнев Тора", "Удар молнии",
            "Выберите врага на любом расстоянии, и молния нанесёт ему {0} урона. Не тратит ход. На боссов этот приём не действует.",
            RewardCategory.Damage, Rarity.Legendary, new[] { 25 }, new[] { 1 }),
        // HuntSeal
        new("Печать охоты", "Удар по отмеченному врагу",
            "Печать отмечает врага, у которого в начале боя больше всего здоровья. Когда вы убиваете другого врага оружием, отмеченный получает {0} урона.",
            RewardCategory.Damage, Rarity.Epic, new[] { 2 }, new[] { 3 }),
        // ThunderRing
        new("Громовой круг", "Молнии за движение",
            "Шагните на три разные клетки. Молнии нанесут по {0} урона двум ближайшим врагам. Атаки сохраняют шаги. После разряда круг начинается заново.",
            RewardCategory.Damage, Rarity.Epic, new[] { 2 }, new[] { 2 }),
        // SmokeTrail
        new("Дымный след", "Защита при отступлении",
            "После шага на прошлой клетке до конца ответа врагов остаётся дым. Первая стрела лучника или выстрел мага через него наносит на {0} урона меньше. Затем дым исчезает.",
            RewardCategory.Protection, Rarity.Rare, new[] { 1 }, new[] { 3 }),
        // ReturnBanner
        new("Знамя возвращения", "Лечение у знамени",
            "После трёх ваших убийств загорается знамя на стартовой клетке. Вернитесь к нему до конца боя, чтобы восстановить {0} ед. здоровья.",
            RewardCategory.Health, Rarity.Legendary, new[] { 3 }, new[] { 1 }),
        // FlameLegacy
        new("Наследие пламени", "Огненные ловушки",
            "Первые два врага, убитые вашим оружием, оставляют тлеющие трещины. Вступивший на трещину враг и его соседи получают по {0} урона. Союзники в безопасности. Взрыв не создаёт ловушек.",
            RewardCategory.Damage, Rarity.Legendary, new[] { 3 }, new[] { 2 }),
    };

    internal static int Group(Feat feat) => feat switch
    {
        Feat.Pierce or Feat.Gather or Feat.Breath => 1,
        Feat.Finish or Feat.Cover or Feat.Retreat => 2,
        Feat.ReturnHit or Feat.Hook => 3,
        Feat.Lure or Feat.Call => 4,
        _ => 0
    };

    public static HeroPath Path(Feat feat) => feat switch
    {
        Feat.Thorns or Feat.Dent or Feat.Skin or Feat.Chime or Feat.Lure or Feat.Call => HeroPath.Guardian,
        Feat.Crowd or Feat.Grit or Feat.Press or Feat.Overflow or Feat.Giant or Feat.Hunger => HeroPath.Berserker,
        Feat.Pin or Feat.Rest or Feat.Chips or Feat.Bounce or Feat.ReturnHit or Feat.Hook => HeroPath.Thrower,
        _ => HeroPath.None
    };

    // Исключение действует при выдаче наград, уже изученный ранг сохраняется.
    internal static bool ExcludedFor(Feat feat, HeroPath path) =>
        feat == Feat.Split && path == HeroPath.Thrower;

    public static string Id(Feat feat) => "feat." + feat;
    public static string Name(Feat feat) => DataBook.Text(Id(feat) + ".name", Rules[(int)feat].Name);
    public static int Max(Feat feat) => Rules[(int)feat].Uses.Length;
    // У Наследия одна строка в книге. Она задаёт коэффициент, а не последний ранг.
    public static bool Unbounded(Feat feat) => (uint)((int)feat - (int)Feat.HuntSeal) <= 4;
    internal static int Limit(Feat feat) => Unbounded(feat) ? int.MaxValue : Max(feat);
    internal static string RankText(int rank) => rank switch
    {
        1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V",
        6 => "VI", 7 => "VII", 8 => "VIII", 9 => "IX", 10 => "X", _ => rank.ToString()
    };

    internal static string LegacyRank(int rank) => "<color=#FFD459>∞</color> " + RankText(rank);
    public static Sprite Icon(Feat feat) => TalentArt.Get(feat);
    public static int Uses(Feat feat, int rank)
    {
        if (Unbounded(feat)) rank = 1;
        return Math.Clamp(DataBook.Int(Id(feat) + ".uses" + rank, Rules[(int)feat].Uses[rank - 1]),
            Unbounded(feat) ? 1 : 0, 100);
    }

    public static int Power(Feat feat, int rank)
    {
        if (Unbounded(feat))
        {
            long factor = Math.Clamp(DataBook.Int(Id(feat) + ".power1", Rules[(int)feat].Power[0]), 1, 999);
            return (int)Math.Min(int.MaxValue, factor * Math.Max(rank, 0));
        }
        int min = feat switch
        {
            Feat.Push => -1,
            Feat.Giant or Feat.Hunger or Feat.Roll or Feat.Gather or Feat.CheatDeath or Feat.Thor => 1,
            _ => 0
        };
        int max = feat switch { Feat.Call => 4, Feat.Roll => 2, Feat.CheatDeath => 100, _ => 999 };
        return Math.Clamp(DataBook.Int(Id(feat) + ".power" + rank, Rules[(int)feat].Power[rank - 1]), min, max);
    }

    internal static int Step(Feat feat, int rank) => Math.Clamp(DataBook.Int(Id(feat) + ".step" + rank,
        feat == Feat.Giant ? 12 - 2 * rank : 30 - 6 * rank), 1, 999);

    internal static int Cap(Feat feat, int rank) => Math.Clamp(DataBook.Int(Id(feat) + ".cap" + rank,
        feat == Feat.Grit ? rank == 3 ? 10 : 2 + 2 * rank : feat == Feat.Giant ? 2 * rank : 1 + rank), 1, 999);

    internal static bool Lure(int rank, string property) => rank > 0 &&
        DataBook.Int("feat.Lure." + property + rank, property == "arrows" || rank == 2 ? 1 : 0) > 0;

    public static Rarity RarityOf(Feat feat, int rank)
    {
        if (Unbounded(feat)) rank = 1;
        var rarity = feat is Feat.Roll or Feat.Giant or Feat.Hunger or Feat.Lure or Feat.Call
            ? (Rarity)((int)Rarity.Rare + rank - 1) : Rules[(int)feat].Rarity;
        if (feat == Feat.Chime && rank == 4) rarity = Rarity.Legendary;
        return (Rarity)Math.Clamp(DataBook.Int(Id(feat) + ".rarity" + rank, (int)rarity + 1) - 1, 0, 4);
    }

    internal static UpgradeInfo Info(Feat feat, int rank)
    {
        var rule = Rules[(int)feat];
        rank = Math.Clamp(rank, 1, Limit(feat));
        int power = Power(feat, rank);
        int uses = Uses(feat, rank);
        string pattern = (feat, rank) switch
        {
            (Feat.Chime, 4) => "Потеряв синее сердце, ударь в ответ с бонусом +{0} к базе. Один ответ за удар, даже если броня уцелела.",
            (Feat.CheatDeath, > 1) => "Вместо гибели у вас останется {0}% от максимума красных сердец. До начала вашего хода вы неуязвимы.",
            (Feat.Wall, >= 3) => "Если рядом с врагом есть скала или ящик, твоё оружие нанесёт ему на {0} урона больше.",
            (Feat.Gather, 3) => rule.Description + " Разбей все ящики в этом радиусе и сразу забери их руны.",
            (Feat.Press, 3) => "Если взмах топора убьёт одного из двух врагов, второй получит ещё {0} урона и пропустит ход.",
            (Feat.Press, 4) => "Если взмах топора убьёт одного из двух врагов, второй получит двойной урон от взмаха.",
            _ => rule.Description
        };
        if (rank > 1 && feat == Feat.Pin)
        {
            pattern = "Если враг переживёт бросок, он и его сосед на 1 ход потеряют шаг, но смогут атаковать.";
        }
        if (rank > 1 && feat == Feat.Roll)
        {
            pattern = (power > 1 ? "Можно перепрыгнуть через одного или двух врагов подряд." :
                "Можно перепрыгнуть через одного врага.") +
                " После приземления все соседние лучники и маги пропустят один ход.";
        }
        if (feat == Feat.Lure && rank == 2)
        {
            pattern = "После каждого блока падает щит. Он преграждает путь врагам и перехватывает стрелы и магию.";
        }
        if (feat == Feat.Call && rank == 3)
        {
            pattern += " Щит выдержит ещё {0} удар.";
        }
        if (feat == Feat.Chime && power == 0)
        {
            pattern = "Если враг разобьёт последнее синее сердце, ты ударишь в ответ даже без раны.";
        }
        pattern = DataBook.Text(Id(feat) + ".info" + (Unbounded(feat) ? 1 : rank), pattern);
        string strength = power == -1 ? DataBook.Text("feat.half", "половина твоего здоровья, минимум 1") : power.ToString();
        string text = pattern.Replace("{0}", strength).Replace("{1}", (feat == Feat.Grit ? Cap(feat, rank) : uses).ToString());
        if (feat == Feat.Giant || feat == Feat.Hunger)
        {
            text = pattern.Replace("{0}", strength).Replace("{1}", Step(feat, rank).ToString())
                .Replace("{2}", Cap(feat, rank).ToString());
        }
        else if (text.Contains("{2}"))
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
        if (feat == Feat.CheatDeath)
        {
            int cd = Temple.Cooldown(rank);
            duration = DataBook.IsSingular(cd) ? DataBook.Format("Temple.CooldownOne", $"Перезарядка — {cd} этаж")
                : IsFew(cd) ? DataBook.Format("Temple.CooldownFew", $"Перезарядка — {cd} этажа")
                : DataBook.Format("Temple.Cooldown", $"Перезарядка — {cd} этажей");
        }
        if (feat == Feat.Thor)
        {
            duration = DataBook.Format("Temple.ThorLimit", $"За вылазку — {Temple.Thunder(Temple.Level)}, за этаж — {uses}");
        }
        if (feat == Feat.FlameLegacy)
        {
            duration = DataBook.Format("Deep.Duration", $"До {uses} ловушек на {DeepRules.Crack} хода за этаж");
        }
        return new UpgradeInfo(Id(feat), Name(feat), rule.Category, () => Icon(feat),
            DataBook.Text(Id(feat) + ".effect", rule.Effect), GameTextStyle.Derive(pattern, TalentText.Emphasize(text)), duration);
    }

    private static bool IsFew(int number) => DataBook.IsFew(number);

    private static string WardText(int amount)
    {
        if (DataBook.IsSingular(amount))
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
        @"красных сердец|сердцем|урона|ход|шага?|стрел|клетк[уи]|кл\.|к урону|к броне|к первой атаке|" +
        @"(?:damage|armor|health|turns?|tiles?|floors?|arrows?|(?:red |blue )?hearts?|kills?)\b))?");

    internal static string Emphasize(string text) =>
        GameTextStyle.Derive(text, Amount.Replace(text, "<color=#FFDF65><b><size=106%><nobr>$&</nobr></size></b></color>"));
}
