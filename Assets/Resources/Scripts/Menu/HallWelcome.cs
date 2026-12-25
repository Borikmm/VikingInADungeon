using System;
using DG.Tweening;
using UnityEngine;

internal sealed class HallWelcome : MonoBehaviour
{
    private static CampaignRecord Journey => BootStrap.GameInfoManager.Pack.Journey;
    private GameObject _menu;
    private GameObject _title;

    private static HallWelcome Open(Transform canvas, string name, string title)
    {
        var root = SagaMenu.Create(canvas, name);
        SagaHud.Place(root, .5f, .5f, 1920, 1080);
        var page = root.gameObject.AddComponent<HallWelcome>();
        page._menu = canvas.Find("Buttons").gameObject;
        page._title = canvas.Find("BG/Title").gameObject;
        page._menu.SetActive(false);
        page._title.SetActive(false);
        page.OnRectTransformDimensionsChange();
        var shade = HubUi.Art(root, "Shade", null, 960, 540, 5760, 3240);
        shade.color = new Color32(2, 10, 14, 244);
        shade.raycastTarget = true;
        HubUi.Art(root, "Heading", SagaArt.Trim(1), 960, 139, 1496, 188, false);
        HubUi.Text(root, "Title", title, 69, 960, 139, 834, 122, SagaMenu.Gold, true);
        return page;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (transform.parent is RectTransform canvas && canvas.rect.width > 0 && canvas.rect.height > 0)
        {
            transform.localScale = Vector3.one * Mathf.Min(canvas.rect.width / 1920, canvas.rect.height / 1080);
        }
    }

    private void Close()
    {
        _menu.SetActive(true);
        _title.SetActive(true);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    internal static void Victory(Transform canvas, Action resume, Action restart)
    {
        int boss = Journey.LastBoss;
        string title = boss switch
        {
            20 => DataBook.Text("Voyage16.Guardian", "Страж повержен!"),
            50 => DataBook.Text("HallWelcome.02", "Ледяной ярл повержен!"),
            _ => DataBook.Text("HallWelcome.03", "Победа! Все 100 этажей пройдены")
        };
        var page = Open(canvas, "BossVictory", title);
        bool bone = boss == 50 && Journey.Bone;
        var badge = HubUi.Art(page.transform, "Trophy", bone ? HubArt.BossBone : HubArt.Trophy, 960, 409, 363, 311);
        badge.transform.DOLocalRotate(new Vector3(0, 0, 12), 1.3f).SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine).SetLink(page.gameObject);
        badge.transform.DOScale(1, .32f).From(.5f).SetEase(Ease.OutBack).SetLink(page.gameObject);
        string detail = boss switch
        {
            20 => DataBook.Text("Voyage16.First", "Можно начинать с 20-го этажа.\nТеперь после зачистки у тебя на одну карту больше."),
            50 => DataBook.Text("Voyage16.Frost", "Можно начинать с 50-го этажа."),
            _ => DataBook.Text("Voyage16.Final", "Владыка пламени пал. Подземелье покорено!")
        };
        if (boss == Campaign.Last && Journey.LastRuneCount > 0)
        {
            detail += "\n" + Campaign.RuneSummary;
        }
        if (bone)
        {
            detail += "\n" + DataBook.Text("Voyage16.Bone", "Кость босса у тебя! Покажи её Роджеру.");
        }
        HubUi.Text(page.transform, "Reward", detail, 48, 960, 670, 1450, 182, SagaMenu.Cream, wrap: true);

        void Accept(Action next)
        {
            Journey.LastBoss = 0;
            Expedition.Save();
            page.Close();
            next?.Invoke();
        }

        if (boss == Campaign.Last)
        {
            HubUi.Action(page.transform, "FinishCampaign", 0, DataBook.Text("Voyage16.Menu", "В меню"),
                960, 896, 520, 134, () => Accept(null));
            return;
        }
        HubUi.Action(page.transform, "ContinueRun", 0, DataBook.Format("Voyage16.Continue", $"Дальше · этаж {Campaign.NextFloor}"),
            640, 896, 590, 134, () => Accept(resume));
        HubUi.Action(page.transform, "NewRun", 4, DataBook.Text("Voyage16.New", "Новая вылазка"),
            1280, 896, 590, 134, () => Accept(restart));
    }

    internal static void Choose(Transform canvas, Action<int, HeroPath> begin, Action resume)
    {
        if (canvas.Find("ChooseFloor"))
        {
            return;
        }
        var page = Open(canvas, "ChooseFloor", DataBook.Text("Voyage16.Title", "С какого этажа начать?"));
        bool three = Journey.HighestBoss >= 50;
        page.Choice(1, three ? 419 : 694, begin);
        page.Choice(20, three ? 960 : 1226, begin);
        if (three)
        {
            page.Choice(50, 1501, begin);
        }
        HubUi.Text(page.transform, "Hint", DataBook.Text("Voyage16.Hint", "Перед боем с боссом выбери путь. Ты получишь стартовый набор усилений.\nВещи и припасы возьмёшь из рюкзака."),
            39, 960, 766, 1540, 120, SagaMenu.Cream, wrap: true);
        bool continuing = Journey.Passage != null;
        if (continuing)
        {
            HubUi.Action(page.transform, "ResumeRun", 0, DataBook.Format("Voyage16.Resume", $"Продолжить · этаж {Campaign.NextFloor}"),
                1220, 935, 625, 115, () =>
                {
                    page.Close();
                    resume();
                });
        }
        HubUi.Action(page.transform, "FloorBack", 4, DataBook.Text("Voyage16.Back", "Назад"),
            continuing ? 633 : 960, 935, 442, 115, page.Close);
    }

    private void Choice(int floor, int x, Action<int, HeroPath> begin)
    {
        var rect = HubUi.Plate(transform, "StartAt" + floor, floor == 1 ? 0 : 4, x, 461, 528, 414);
        var portrait = floor == 1 ? HubArt.Stall(3) : floor == 20 ? SagaArt.Actor(5) : HubArt.Trophy;
        HubUi.Art(rect, "Hero", portrait, 264, 133, 216, 182);
        HubUi.Text(rect, "Floor", DataBook.Format("Voyage16.Floor", $"Этаж {floor}"), 61,
            264, 265, 374, 84, SagaMenu.Gold, true);
        string detail = floor == 1
            ? DataBook.Text("Voyage16.FirstStep", "С начала")
            : DataBook.Text("Voyage16.Pick", "Выбери путь");
        HubUi.Text(rect, "Path", detail, 38, 264, 330, 376, 61, HubUi.Pale);
        HubUi.Bind(rect, () =>
        {
            if (floor == 1)
            {
                Close();
                begin(1, HeroPath.None);
                return;
            }
            Arena(floor, begin);
        });
    }

    private void Arena(int floor, Action<int, HeroPath> begin)
    {
        gameObject.SetActive(false);
        var page = Open(transform.parent, "ArenaPaths",
            DataBook.Format("Voyage16.ArenaTitle", $"Этаж {floor} · Выбери путь"));
        bool archers = Journey.Levels[1] > 0;
        var paths = archers
            ? new[] { HeroPath.Guardian, HeroPath.Berserker, HeroPath.Thrower, HeroPath.Sniper, HeroPath.Scout }
            : new[] { HeroPath.Guardian, HeroPath.Berserker, HeroPath.Thrower };
        float step = archers ? 349 : 487;
        for (int i = 0; i < paths.Length; i++)
        {
            var path = paths[i];
            var kit = Descent.Arena(floor, path);
            float x = 960 + (i - paths.Length / 2) * step;
            float w = step - 10;
            var rect = HubUi.Plate(page.transform, "Arena" + path, kit.Archer ? 0 : 4, x, 424, w, 369);
            HubUi.Art(rect, "Hero", HubArt.Portrait(path, kit.Archer, Expedition.Skin?.Tier ?? 0),
                w / 2, 118, 154, 154);
            HubUi.Text(rect, "Class", PathGuide.PathName(path, kit.Archer), 48,
                w / 2, 222, w - 61, 58, SagaMenu.Gold, true);
            HubUi.Text(rect, "HeroName", kit.Archer ? DataBook.Text("Voyage16.Bow", "Лучник")
                : DataBook.Text("Voyage16.Heroes", "Викинг"), 34, w / 2, 278, w - 62, 46, HubUi.Pale);
            HubUi.Bind(rect, () =>
            {
                page.Close();
                Destroy(gameObject);
                begin(floor, path);
            });
        }
        var starter = Descent.Arena(floor, HeroPath.Guardian);
        var bow = Descent.Arena(floor, HeroPath.Sniper);
        void Stats(Descent kit, float x)
        {
            string stats = DataBook.Format("Voyage16.Kit", $"+{kit.Health} здоровья   ·   +{kit.Damage} урона   ·   +{kit.Armor} брони");
            HubUi.Text(page.transform, kit.Archer ? "BowStats" : "HeroStats", stats, 36, x, 643, 704, 56,
                kit.Archer ? HubUi.Mint : HubUi.Pale);
        }
        Stats(starter, archers ? 610 : 960);
        if (archers)
        {
            Stats(bow, 1484);
        }
        HubUi.Text(page.transform, "Ranks", DataBook.Format("Voyage16.KitRanks",
            $"Оба таланта пути · ур. {starter.Attack}     Двойной ход · ур. {starter.Speed}"),
            34, 960, 708, 1480, 53, SagaMenu.Gold);
        HubUi.Text(page.transform, "Rage", DataBook.Format("Voyage16.Rage",
            $"Берсерк получает ещё по {Descent.BerserkerKit} к здоровью и броне"),
            32, 960, 764, 1490, 51, HubUi.Ember);
        HubUi.Text(page.transform, "Hint", DataBook.Text("Voyage16.ArenaHint",
            "Нажми на путь, чтобы начать бой с боссом. Снаряжение и припасы останутся с тобой."),
            33, 960, 846, 1620, 72, SagaMenu.Cream, wrap: true);
        HubUi.Action(page.transform, "ArenaBack", 4, DataBook.Text("Voyage16.Back", "Назад"),
            960, 962, 455, 106, () =>
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
                gameObject.SetActive(true);
            });
    }
}
