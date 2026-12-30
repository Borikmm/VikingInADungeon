using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class EnemyAlmanac
{
    // Re-read the current catalogue when opening a page or replaying an encounter.
    private static (EnemyType type, int floor, string name, string title,
        string behavior, string tip)[] Entries => new[]
    {
        (EnemyType.warrior, 1, DataBook.Text("EnemyAlmanac.01", "Воин"), DataBook.Text("EnemyAlmanac.02", "Скелет-воин"),
            DataBook.Text("EnemyAlmanac.03", "Идёт к тебе по одной клетке.\nБьёт мечом, если ты рядом."),
            DataBook.Text("EnemyAlmanac.04", "Дай ему подойти и ударь первым.")),
        (EnemyType.tank, 4, DataBook.Text("EnemyAlmanac.05", "Танк"), DataBook.Text("EnemyAlmanac.06", "Скелет-танк"),
            DataBook.Text("EnemyAlmanac.07", "У него много здоровья. Идёт на одну\nклетку и атакует вблизи."),
            DataBook.Text("EnemyAlmanac.08", "Ослабь его издалека, пока он идёт.")),
        (EnemyType.archer, 5, DataBook.Text("EnemyAlmanac.09", "Лучник"), DataBook.Text("EnemyAlmanac.10", "Скелет-лучник"),
            DataBook.Text("EnemyAlmanac.11", "Стреляет на 1–3 клетки по вертикали\nи диагоналям, даже через ямы."),
            DataBook.Text("EnemyAlmanac.12", "Сойди с линии выстрела.")),
        (EnemyType.killer, 7, DataBook.Text("EnemyAlmanac.13", "Убийца"), DataBook.Text("EnemyAlmanac.14", "Скелет-убийца"),
            DataBook.Text("EnemyAlmanac.15", "За ход проходит до двух клеток.\nБьёт сильно, но лишь вблизи."),
            DataBook.Text("EnemyAlmanac.16", "После его рывка успей ударить первым!")),
        (EnemyType.brute, 8, DataBook.Text("EnemyAlmanac.17", "Громила"), DataBook.Text("EnemyAlmanac.18", "Скелет-громила"),
            DataBook.Text("EnemyAlmanac.19", "Рядом с тобой заносит дубину.\nСледующим ходом бьёт вдвое сильнее."),
            DataBook.Text("EnemyAlmanac.20", "Отойди, и он опустит дубину.")),
        (EnemyType.mag, 10, DataBook.Text("EnemyAlmanac.21", "Маг"), DataBook.Text("EnemyAlmanac.22", "Скелет-маг"),
            DataBook.Text("EnemyAlmanac.23", "Бьёт соседей, а через клетку —\nпо вертикали и горизонтали."),
            DataBook.Text("EnemyAlmanac.24", "Держись вне оранжевых клеток.")),
        (EnemyType.Boss, 20, DataBook.Text("EnemyAlmanac.25", "Страж"), DataBook.Text("EnemyAlmanac.26", "Страж подземелья"),
            DataBook.Text("EnemyAlmanac.27", "Преследует тебя, затем таранит щитом.\nВ ярости бьёт по площади и метает топор."),
            DataBook.Text("EnemyAlmanac.28", "Выходи из красной зоны до удара!")),
        (EnemyType.Boss, 50, DataBook.Text("almanac.frost", "Ярл"), DataBook.Text("DungeonBoss.01", "Ледяной ярл"),
            DataBook.Text("SpecialEnemies.06", "Разгоняется для тарана. Удар о глыбу\nразбивает броню и ранит Ярла."),
            DataBook.Text("SpecialEnemies.07", "Встань перед глыбой и уйди с пути тарана.")),
        (EnemyType.Boss, 100, DataBook.Text("almanac.fire", "Владыка"), DataBook.Text("DungeonBoss.02", "Владыка пламени"),
            DataBook.Text("SpecialEnemies.08", "Прыгает на прицел и поджигает трещины.\nПод конец разделяется надвое."),
            DataBook.Text("SpecialEnemies.09", "Замани его на тлеющий след и отойди."))
    };

    private static bool Known(EnemyType type, int floor)
    {
        var profile = BootStrap.GameInfoManager;
        if (type != EnemyType.Boss) return profile.HasEncountered(type);
        var record = profile.Pack.Journey;
        if (record.HighestBoss >= floor || record.BestFloor >= floor || record.Passage?.Floor >= floor) return true;
        return floor switch
        {
            50 => profile.HasSpecial("frost"),
            100 => profile.HasSpecial("fire"),
            _ => profile.HasEncountered(EnemyType.Boss)
        };
    }

    private static readonly Color Mint = new Color32(115, 255, 202, 255);
    private static readonly Color Locked = new Color32(97, 112, 121, 255);

    public static void Show(Transform buttons)
    {
        // Remove the previous set of controls from pointer and keyboard navigation.
        buttons.gameObject.SetActive(false);
        var page = SagaMenu.Place(SagaMenu.Create(buttons.parent, "Almanac"));
        SagaMenu.Art(page, SagaArt.Background(false), true);
        Label(page, "Heading", DataBook.Text("EnemyAlmanac.29", "Альманах врагов"), 69, SagaMenu.Gold, .261f, .838f, .542f, .981f);
        var back = SagaMenu.Place(SagaMenu.Create(page, "Back"), .07f, .848f, .253f, .964f);
        SagaMenu.Action(back, DataBook.Text("EnemyAlmanac.30", "Назад"), 1);
        back.GetComponent<Button>().onClick.AddListener(() =>
        {
            page.gameObject.SetActive(false);
            Object.Destroy(page.gameObject);
            buttons.gameObject.SetActive(true);
        });

        RectTransform details = null;
        var entries = Entries;
        var tiles = new Image[entries.Length];
        int knownCount = 0;
        int selected = 0;
        for (int i = 0; i < entries.Length; i++)
        {
            int index = i;
            var entry = entries[i];
            bool known = Known(entry.type, entry.floor);
            if (known)
            {
                selected = i;
                knownCount++;
            }
            float x = .08f + .113f * (i % 3);
            float y = .828f - .262f * (i / 3);
            string key = entry.floor switch { 50 => "frost", 100 => "fire", _ => entry.type.ToString() };
            var tile = SagaMenu.Place(SagaMenu.Create(page, "Entry-" + key), x, y - .248f, x + .108f, y);
            tiles[i] = SagaMenu.Art(tile, SagaArt.Card(false), true);
            tiles[i].color = known ? Color.white : Locked;
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = tiles[i];
            button.onClick.AddListener(() =>
            {
                BootStrap.MusicManager.PlaySound("Button");
                Select(index);
            });
            if (known)
            {
                Portrait(SagaMenu.Place(SagaMenu.Create(tile, "Portrait"), .184f, .283f, .816f, .89f), entry.type, entry.floor);
            }
            else
            {
                SagaMenu.Padlock(SagaMenu.Place(SagaMenu.Create(tile, "Locked"), .31f, .35f, .69f, .77f));
            }

            Label(tile, "Name", known ? entry.name : DataBook.Format("EnemyAlmanac.31", $"Этаж {entry.floor}"), 39,
                known ? SagaMenu.Cream : new Color32(193, 205, 215, 255), .095f, .06f, .905f, .321f);
        }
        var count = Label(page, "Count", DataBook.Format("EnemyAlmanac.32", $"Встречено {knownCount}/{entries.Length}"), 48, SagaMenu.Cream,
            .739f, .846f, .954f, .966f);

        Select(selected);
        var toggle = HubUi.Plate(page, "SpecialEntries", 6, 0, 0, 304, 92);
        SagaMenu.Place(toggle, .551f, .853f, .731f, .958f);
        var caption = Label(toggle, "Caption", DataBook.Text("EnemyAlmanac.38", "Особые"), 43, SagaMenu.Cream,
            .25f, .13f, .91f, .87f);
        var gem = SagaMenu.Art(SagaMenu.Place(SagaMenu.Create(toggle, "Stone"), .079f, .211f, .261f, .789f), Allies.Gem);
        gem.preserveAspect = true;
        RectTransform special = null;
        HubUi.Bind(toggle, () =>
        {
            bool open = !special || !special.gameObject.activeSelf;
            if (!special)
            {
                special = SpecialEnemies.Show(page);
            }
            caption.text = open ? DataBook.Text("EnemyAlmanac.39", "Обычные") : DataBook.Text("EnemyAlmanac.38", "Особые");
            gem.sprite = open ? SagaArt.Actor(2) : Allies.Gem;
            toggle.GetComponent<Image>().sprite = SagaArt.Plate(open ? 7 : 6);
            special.gameObject.SetActive(open);
            foreach (var tile in tiles)
            {
                tile.gameObject.SetActive(!open);
            }
            details.gameObject.SetActive(!open);
            count.gameObject.SetActive(!open);
        });

        void Select(int index)
        {
            if (details)
            {
                if (selected == index)
                {
                    return;
                }
                tiles[selected].sprite = SagaArt.Card(false);
                tiles[selected].color = Known(entries[selected].type, entries[selected].floor)
                    ? Color.white : Locked;
                details.gameObject.SetActive(false);
                Object.Destroy(details.gameObject);
            }

            selected = index;
            tiles[index].sprite = SagaArt.Card(true);
            tiles[index].color = Color.white;
            details = SagaMenu.Place(SagaMenu.Create(page, "Details"), .432f, .056f, .9f, .828f);
            SagaMenu.Art(details, SagaArt.Card(true));
            Describe(details, index);
            details.localScale = Vector3.one * .955f;
            details.DOScale(1, .19f).SetEase(Ease.OutCubic).SetLink(details.gameObject);
        }
    }

    private static void Describe(RectTransform card, int index)
    {
        var entry = Entries[index];
        if (!Known(entry.type, entry.floor))
        {
            SagaMenu.Padlock(SagaMenu.Place(SagaMenu.Create(card, "Locked"), .387f, .52f, .613f, .766f));
            Label(card, "Title", DataBook.Text("EnemyAlmanac.33", "Незнакомый враг"), 66, SagaMenu.Gold, .12f, .377f, .88f, .5f);
            Label(card, "Hint", DataBook.Format("EnemyAlmanac.34", $"Спустись на {entry.floor}-й этаж.\nПосле встречи с врагом здесь\nпоявятся его приёмы."), 49,
                SagaMenu.Cream, .106f, .122f, .894f, .365f);
            return;
        }

        Label(card, "Title", entry.title, 64, SagaMenu.Gold, .276f, .783f, .724f, .915f);
        if (entry.type == EnemyType.Boss)
        {
            Portrait(SagaMenu.Place(SagaMenu.Create(card, "Portrait"), .294f, .486f, .706f, .786f), entry.type, entry.floor);
            int health = entry.floor switch
            {
                50 => DataBook.Int("frost.hp", 135),
                100 => DataBook.Int("fire.hp", 360),
                _ => DataBook.Int("boss.hp", 55)
            };
            Label(card, "Phases", DataBook.Format("EnemyAlmanac.35", $"{health} здоровья   •   Три фазы"), 53, SagaMenu.Gold, .077f, .34f, .923f, .492f);
        }
        else
        {
            for (int rank = 1; rank <= 3; rank++)
            {
                var (hp, damage) = EnemyRanks.Stats(entry.type, rank);
                var plate = EnemyStatPlate.Create(card, rank, hp, damage);
                float left = .085f + (rank - 1) * .283f;
                var figure = SagaMenu.Place(SagaMenu.Create(card, rank == 1 ? "Portrait" : "Rank" + rank),
                    left, .496f, left + .264f, .777f);
                SagaMenu.Art(figure, SagaArt.Ranked(entry.type, rank)).preserveAspect = true;
                SagaMenu.Place(plate, left, .394f, left + .264f, .479f);
            }
            Label(card, "Legend", DataBook.Text("EnemyAlmanac.36", "Сердце — здоровье, меч — урон"), 35, SagaMenu.Gold,
                .062f, .32f, .938f, .394f);
        }
        bool divider = entry.tip.Trim() is "—" or "–" or "-";
        var description = Label(card, "Behavior", entry.behavior, 46, SagaMenu.Cream, .062f,
            divider ? .133f : .202f, .938f, .327f);
        description.textWrappingMode = TextWrappingModes.Normal;
        Label(card, "Tip", entry.tip, divider ? 26 : 43, Mint, .06f, divider ? .061f : .075f,
            .94f, divider ? .132f : .195f);
    }

    internal static (string title, string behavior, string tip) ReadEntry(EnemyType type)
    {
        var entry = System.Array.Find(Entries, row => row.type == type);
        return (entry.title, entry.behavior, entry.tip);
    }

    internal static Sprite Illustration(EnemyType type) => SagaArt.Ranked(type, 1);

    private static void Portrait(RectTransform area, EnemyType type, int floor)
    {
        SagaMenu.Art(area, type == EnemyType.Boss ? BossMotion.Portrait(floor) : Illustration(type)).preserveAspect = true;
    }

    internal static TMP_Text Label(Transform parent, string name, string value, float size, Color tint,
        float left, float bottom, float right, float top)
    {
        var area = SagaMenu.Place(SagaMenu.Create(parent, name), left, bottom, right, top);
        var label = SagaMenu.Label(area, value, size, tint);
        label.alignment = TextAlignmentOptions.Midline;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }
}
