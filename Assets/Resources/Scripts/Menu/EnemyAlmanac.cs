using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class EnemyAlmanac
{
    private static readonly (EnemyType type, int floor, string name, string title,
        string behavior, string tip)[] Entries =
    {
        (EnemyType.warrior, 1, DataBook.Text("EnemyAlmanac.01", "Воин"), DataBook.Text("EnemyAlmanac.02", "Скелет-воин"),
            DataBook.Text("EnemyAlmanac.03", "Идёт к тебе по одной клетке.\nБьёт мечом, если ты рядом."),
            DataBook.Text("EnemyAlmanac.04", "Дай ему подойти и ударь первым.")),
        (EnemyType.tank, 4, DataBook.Text("EnemyAlmanac.05", "Танк"), DataBook.Text("EnemyAlmanac.06", "Скелет-танк"),
            DataBook.Text("EnemyAlmanac.07", "У него много здоровья. Идёт на одну\nклетку и атакует вблизи."),
            DataBook.Text("EnemyAlmanac.08", "Ослабь его издалека, пока он идёт.")),
        (EnemyType.archer, 5, DataBook.Text("EnemyAlmanac.09", "Лучник"), DataBook.Text("EnemyAlmanac.10", "Скелет-лучник"),
            DataBook.Text("EnemyAlmanac.11", "Стреляет по диагонали на 1–3 клетки\nдаже через ямы. Вблизи отступает."),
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
        (EnemyType.Boss, 20, DataBook.Text("EnemyAlmanac.25", "Босс"), DataBook.Text("EnemyAlmanac.26", "Страж подземелья"),
            DataBook.Text("EnemyAlmanac.27", "Сначала бьёт вблизи. Затем закрывается\nщитами, а под конец бросает топор."),
            DataBook.Text("EnemyAlmanac.28", "Выходи из красной зоны до удара!"))
    };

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
        var tiles = new Image[Entries.Length];
        int knownCount = 0;
        int selected = 0;
        for (int i = 0; i < Entries.Length; i++)
        {
            int index = i;
            var entry = Entries[i];
            bool known = BootStrap.GameInfoManager.HasEncountered(entry.type);
            if (known)
            {
                selected = i;
                knownCount++;
            }
            float x = .102f + .159f * (i % 2);
            float y = .828f - .198f * (i / 2);
            if (entry.type == EnemyType.Boss) x += .0795f;
            var tile = SagaMenu.Place(SagaMenu.Create(page, "Entry-" + entry.type), x, y - .188f, x + .15f, y);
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
                Portrait(SagaMenu.Place(SagaMenu.Create(tile, "Portrait"), .184f, .283f, .816f, .89f), entry.type);
            }
            else
            {
                Padlock(SagaMenu.Place(SagaMenu.Create(tile, "Locked"), .31f, .35f, .69f, .77f));
            }

            Label(tile, "Name", known ? entry.name : DataBook.Format("EnemyAlmanac.31", $"Этаж {entry.floor}"), 39,
                known ? SagaMenu.Cream : new Color32(193, 205, 215, 255), .095f, .06f, .905f, .321f);
        }
        var count = Label(page, "Count", DataBook.Format("EnemyAlmanac.32", $"Встречено {knownCount}/{Entries.Length}"), 48, SagaMenu.Cream,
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
                tiles[selected].color = BootStrap.GameInfoManager.HasEncountered(Entries[selected].type)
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
        if (!BootStrap.GameInfoManager.HasEncountered(entry.type))
        {
            Padlock(SagaMenu.Place(SagaMenu.Create(card, "Locked"), .387f, .52f, .613f, .766f));
            Label(card, "Title", DataBook.Text("EnemyAlmanac.33", "Незнакомый враг"), 66, SagaMenu.Gold, .12f, .377f, .88f, .5f);
            Label(card, "Hint", DataBook.Format("EnemyAlmanac.34", $"Спустись на {entry.floor}-й этаж.\nПосле встречи с врагом здесь\nпоявятся его приёмы."), 49,
                SagaMenu.Cream, .106f, .122f, .894f, .365f);
            return;
        }

        Label(card, "Title", entry.title, 64, SagaMenu.Gold, .276f, .783f, .724f, .915f);
        Portrait(SagaMenu.Place(SagaMenu.Create(card, "Portrait"), .294f, .486f, .706f, .786f), entry.type);
        if (entry.type == EnemyType.Boss)
        {
            int health = DataBook.Int("boss.hp", 40);
            Label(card, "Phases", DataBook.Format("EnemyAlmanac.35", $"{health} здоровья   •   Три фазы"), 53, SagaMenu.Gold, .077f, .34f, .923f, .492f);
        }
        else
        {
            for (int rank = 1; rank <= 3; rank++)
            {
                var (hp, damage) = EnemyRanks.Stats(entry.type, rank);
                var plate = EnemyStatPlate.Create(card, rank, hp, damage);
                float left = .085f + (rank - 1) * .283f;
                SagaMenu.Place(plate, left, .394f, left + .264f, .479f);
            }
            Label(card, "Legend", DataBook.Text("EnemyAlmanac.36", "Сердце — здоровье, меч — урон"), 35, SagaMenu.Gold,
                .062f, .32f, .938f, .394f);
        }
        Label(card, "Behavior", entry.behavior, 46, SagaMenu.Cream, .062f, .202f, .938f, .333f);
        Label(card, "Tip", entry.tip, 43, Mint, .06f, .075f, .94f, .195f);
    }

    internal static (string title, string behavior, string tip) ReadEntry(EnemyType type)
    {
        var entry = System.Array.Find(Entries, row => row.type == type);
        return (entry.title, entry.behavior, entry.tip);
    }

    internal static Sprite Illustration(EnemyType type) => type switch
    {
            EnemyType.tank => SagaArt.Tank,
            EnemyType.brute => SagaArt.Brute,
            EnemyType.archer => SagaArt.Actor(3),
            EnemyType.mag => SagaArt.Actor(4),
            EnemyType.killer => SagaArt.Assassin,
            EnemyType.Boss => SagaArt.Actor(5),
            _ => SagaArt.Actor(2)
    };

    private static void Portrait(RectTransform area, EnemyType type)
    {
        SagaMenu.Art(area, Illustration(type)).preserveAspect = true;
    }

    private static void Padlock(Transform area)
    {
        // The padlock atlas stores the shackle and the body on separate rows.
        var sheet = Resources.Load<Texture2D>("Saga/Lock");
        var steel = SagaMenu.Place(SagaMenu.Create(area, "Shackle"), .169f, .38f, .831f, 1f)
            .gameObject.AddComponent<RawImage>();
        steel.raycastTarget = false;
        steel.texture = sheet;
        steel.uvRect = new Rect(.20f, .53f, .59f, .47f);
        var gold = SagaMenu.Place(SagaMenu.Create(area, "Gold"), 0, 0, 1, .531f)
            .gameObject.AddComponent<RawImage>();
        gold.raycastTarget = false;
        gold.texture = sheet;
        gold.uvRect = new Rect(.06f, 0, .88f, .46f);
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
