using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class SpecialEnemies
{
    private readonly struct Entry
    {
        internal readonly string Key;
        internal readonly string Name;
        internal readonly int Floor;
        internal readonly EnemyType RareType;
        internal readonly bool Rare;
        internal bool Seen => BootStrap.GameInfoManager.HasSpecial(Key);

        internal Entry(string key, string name, int floor)
        {
            Key = key;
            Name = name;
            Floor = floor;
            RareType = default;
            Rare = false;
        }

        internal Entry(EnemyType type, string name)
        {
            Key = "rare." + type;
            Name = name;
            Floor = DataBook.Int("rare.first", 21);
            RareType = type;
            Rare = true;
        }

        internal Sprite Picture => Key switch
        {
            "hound" => Allies.Portrait(3),
            "roger" => Allies.Portrait(2),
            "frost" => SagaArt.Slice("Lords", 50, new Rect(0, 0, 878, 887), 1774, 887),
            "fire" => SagaArt.Slice("Lords", 100, new Rect(878, 0, 896, 887), 1774, 887),
            _ => EnemyAlmanac.Illustration(RareType)
        };

        internal string Stats()
        {
            if (Rare)
            {
                return DataBook.Format("SpecialEnemies.01", $"Редкий враг   •   +{DataBook.Int("rare.health", 2)} к здоровью");
            }
            if (Key == "roger")
            {
                return Fellowship.Recruited(2) ? DataBook.Text("SpecialEnemies.02", "Теперь он твой помощник") :
                    DataBook.Text("SpecialEnemies.03", "Воин второго ранга");
            }
            var hp = Key switch
            {
                "hound" => DataBook.Int("hound.hp", 50),
                "frost" => DataBook.Int("frost.hp", 86),
                _ => DataBook.Int("fire.hp", 155)
            };
            var power = Key switch
            {
                "hound" => ChainHound.Impact,
                "frost" => DataBook.Int("frost.damage", 2),
                _ => DataBook.Int("fire.damage", 3)
            };
            return DataBook.Format("SpecialEnemies.04", $"Здоровье {hp}   •   Урон {power}");
        }

        internal (string action, string tip) Explain()
        {
            if (Rare)
            {
                var info = PartyHud.Special(RareType);
                return (info.Action, info.Tip);
            }
            switch (Key)
            {
                case "hound":
                    var hound = PartyHud.Report(1);
                    return (hound.Action + "\n" + hound.Effect, hound.Tip);
                case "roger":
                    return (DataBook.Text("SpecialEnemies.05", "Скелет в шляпе нападает,\nесли у тебя нет кости босса."),
                        DataBook.Text("PartyHud.19", "Кость иногда падает с босса на 50-м этаже."));
                case "frost":
                    return (DataBook.Text("SpecialEnemies.06", "Прикрывается щитами. С ними\nходит через раз. Потом метает топор."),
                        DataBook.Text("SpecialEnemies.07", "Сбей щиты, пока ярл стоит на месте."));
                default:
                    return (DataBook.Text("SpecialEnemies.08", "Преследует тебя каждый ход,\nдаже когда поднимает щиты."),
                        DataBook.Text("SpecialEnemies.09", "Прибереги двойной ход для броска топора."));
            }
        }
    }

    internal static RectTransform Show(RectTransform page)
    {
        int first = DataBook.Int("rescue.first", 25);
        var entries = new Entry[]
        {
            new("hound", DataBook.Text("PartyHud.11", "Цепной пёс"), first),
            new("roger", Fellowship.Name(2), first),
            new("frost", DataBook.Text("DungeonBoss.01", "Ледяной ярл"), 50),
            new("fire", DataBook.Text("DungeonBoss.02", "Владыка пламени"), 100),
            new(EnemyType.warrior, DataBook.Text("EnemyAlmanac.01", "Воин")),
            new(EnemyType.tank, DataBook.Text("EnemyAlmanac.05", "Танк")),
            new(EnemyType.archer, DataBook.Text("EnemyAlmanac.09", "Лучник")),
            new(EnemyType.killer, DataBook.Text("EnemyAlmanac.13", "Убийца")),
            new(EnemyType.brute, DataBook.Text("EnemyAlmanac.17", "Громила")),
            new(EnemyType.mag, DataBook.Text("EnemyAlmanac.21", "Маг"))
        };
        var book = SagaMenu.Place(SagaMenu.Create(page, "Special"));
        var tiles = new Image[entries.Length];
        int known = 0;
        int selected = 0;
        RectTransform details = null;
        for (int i = 0; i < entries.Length; i++)
        {
            int index = i;
            var entry = entries[index];
            if (entry.Seen)
            {
                if (known == 0) selected = index;
                known++;
            }
            float x = .102f + .159f * (i % 2);
            float y = .828f - .158f * (i / 2);
            var tile = SagaMenu.Place(SagaMenu.Create(book, "Entry-" + entry.Key), x, y - .151f, x + .15f, y);
            tiles[index] = SagaMenu.Art(tile, SagaArt.Card(false), true);
            tiles[index].color = Ink(entry);
            HubUi.Bind(tile, () => Select(index));
            Picture(tile, entry, false);
            var name = entry.Seen ? entry.Name : DataBook.Format("EnemyAlmanac.31", $"Этаж {entry.Floor}");
            EnemyAlmanac.Label(tile, "Name", name, 34, SagaMenu.Cream, .1f, .079f, .9f, .337f);
        }
        EnemyAlmanac.Label(book, "Count", DataBook.Format("EnemyAlmanac.32", $"Встречено {known}/{entries.Length}"),
            48, SagaMenu.Cream, .739f, .846f, .954f, .966f);
        Select(selected);
        return book;

        void Select(int index)
        {
            if (details)
            {
                if (selected == index)
                {
                    return;
                }
                tiles[selected].sprite = SagaArt.Card(false);
                tiles[selected].color = Ink(entries[selected]);
                details.gameObject.SetActive(false);
                Object.Destroy(details.gameObject);
            }
            selected = index;
            tiles[index].sprite = SagaArt.Card(true);
            tiles[index].color = Color.white;
            details = SagaMenu.Place(SagaMenu.Create(book, "Details"), .432f, .056f, .9f, .828f);
            SagaMenu.Art(details, SagaArt.Card(true));
            Describe(details, entries[index]);
            details.localScale = Vector3.one * .955f;
            details.DOScale(1, .19f).SetEase(Ease.OutCubic).SetLink(details.gameObject);
        }
    }

    private static Color Ink(Entry entry) => entry.Seen ? Color.white : new Color32(97, 112, 121, 255);

    private static void Picture(RectTransform parent, Entry entry, bool full)
    {
        var area = full ? SagaMenu.Place(SagaMenu.Create(parent, "Art"), .29f, .48f, .71f, .78f) :
            SagaMenu.Place(SagaMenu.Create(parent, "Art"), .21f, .323f, .79f, .875f);
        if (!entry.Seen)
        {
            var question = EnemyAlmanac.Label(area, "Unknown", "?", full ? 167 : 87, HubUi.Frost, 0, 0, 1, 1);
            question.font = SagaHud.Readable;
            question.fontStyle = FontStyles.Bold;
            return;
        }
        var view = SagaMenu.Art(area, entry.Picture);
        view.preserveAspect = true;
        if (entry.Rare)
        {
            view.color = new Color32(71, 188, 255, 255);
            SagaMenu.Art(SagaMenu.Place(SagaMenu.Create(area, "Gem"), .044f, .5f, .332f, .956f), Allies.Gem)
                .preserveAspect = true;
        }
    }

    private static void Describe(RectTransform card, Entry entry)
    {
        Picture(card, entry, true);
        if (!entry.Seen)
        {
            EnemyAlmanac.Label(card, "Title", DataBook.Text("EnemyAlmanac.33", "Незнакомый враг"), 62,
                SagaMenu.Gold, .102f, .37f, .898f, .49f);
            EnemyAlmanac.Label(card, "Hint", DataBook.Format("SpecialEnemies.10", $"Ищи с {entry.Floor}-го этажа.\nВстреть врага, чтобы узнать\nего особый приём."), 50,
                SagaMenu.Cream, .1f, .118f, .9f, .357f);
            return;
        }
        EnemyAlmanac.Label(card, "Title", entry.Name, 64, SagaMenu.Gold, .281f, .783f, .719f, .916f);
        EnemyAlmanac.Label(card, "Stats", entry.Stats(), 45, HubUi.Frost, .084f, .367f, .916f, .477f);
        var (action, tip) = entry.Explain();
        EnemyAlmanac.Label(card, "Behavior", action, 44, SagaMenu.Cream, .072f, .21f, .928f, .366f);
        EnemyAlmanac.Label(card, "Tip", tip, 41, HubUi.Mint, .086f, .087f, .914f, .196f);
    }
}
