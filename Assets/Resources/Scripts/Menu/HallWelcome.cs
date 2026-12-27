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
            20 => DataBook.Text("Voyage16.First", "Можно начинать с 21-го этажа.\nТеперь после зачистки у тебя на одну карту больше."),
            50 => DataBook.Text("Voyage16.Frost", "Можно начинать с 51-го этажа."),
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
        page.Choice(21, three ? 960 : 1226, begin);
        if (three)
        {
            page.Choice(51, 1501, begin);
        }
        bool continuing = Journey.Passage != null;
        string hint = DataBook.Text("Voyage16.Hint", "После босса ты сам выбираешь путь и награды.\nСнаряжение и припасы отправятся с тобой.");
        if (continuing && (Expedition.Axe != null || Expedition.Skin != null))
        {
            hint = DataBook.Text("HubLesson.07", "При перезапуске вещи теряют 1 ед. прочности.");
        }
        HubUi.Text(page.transform, "Hint", hint, 39, 960, 766, 1540, 120, SagaMenu.Cream, wrap: true);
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
        var portrait = floor == 1 ? HubArt.Stall(3) : floor == 21 ? SagaArt.Actor(5) : HubArt.Trophy;
        HubUi.Art(rect, "Hero", portrait, 264, 133, 216, 182);
        HubUi.Text(rect, "Floor", DataBook.Format("Voyage16.Floor", $"Этаж {floor}"), 61,
            264, 265, 374, 84, SagaMenu.Gold, true);
        string detail = floor == 1
            ? DataBook.Text("Voyage16.FirstStep", "С начала")
            : floor == 21 ? DataBook.Text("Voyage.Pick9", "Путь и 9 наград")
            : DataBook.Text("Voyage.Pick24", "Путь и 24 награды");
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
        int total = floor == 21 ? 10 : 25;
        HubUi.Text(page.transform, "Progress", DataBook.Format("Voyage.PathStep", $"Выбор 1 из {total}"),
            41, 960, 270, 940, 62, HubUi.Mint);
        float step = archers ? 359 : 506;
        for (int i = 0; i < paths.Length; i++)
        {
            var path = paths[i];
            bool archer = path is HeroPath.Sniper or HeroPath.Scout;
            var info = VikingRewardsManager.PathInfo(path);
            float x = 960 + (i - paths.Length / 2) * step;
            float w = step - 10;
            var rect = HubUi.Plate(page.transform, "Arena" + path, archer ? 0 : 4, x, 558, w, 500);
            HubUi.Art(rect, "Hero", HubArt.Portrait(path, archer, Expedition.Skin?.Tier ?? 0),
                w / 2, 111, 158, 158);
            HubUi.Text(rect, "Class", PathGuide.PathName(path, archer), 48,
                w / 2, 225, w - 52, 61, SagaMenu.Gold, true);
            HubUi.Text(rect, "HeroName", archer ? DataBook.Text("Voyage16.Bow", "Лучник")
                : DataBook.Text("Voyage16.Heroes", "Викинг"), 34, w / 2, 282, w - 62, 46, HubUi.Pale);
            HubUi.Text(rect, "Effect", info.Effect, 32, w / 2, 345, w - 64, 69, HubUi.Mint, wrap: true);
            string trait = path switch
            {
                HeroPath.Berserker => DataBook.Text("Voyage.Rage", "Входящий урон удвоен"),
                HeroPath.Guardian => DataBook.Text("Voyage.Shield", "Щит и ответный удар"),
                HeroPath.Thrower => DataBook.Text("Voyage.Throw", "Бросок на три клетки"),
                HeroPath.Sniper => DataBook.Text("Voyage.Aim", "Прицел при ожидании"),
                _ => DataBook.Format("Voyage.Steps", $"За {RunBuild.ScoutSteps} шага в бою")
            };
            HubUi.Text(rect, "Trait", trait, 29, w / 2, 427, w - 65, 77,
                path == HeroPath.Berserker ? HubUi.Ember : HubUi.Pale, wrap: true);
            HubUi.Bind(rect, () =>
            {
                page.Close();
                Destroy(gameObject);
                begin(floor, path);
            });
        }
        int count = TalentOffers.Count(true, Temple.Level);
        HubUi.Text(page.transform, "Hint", DataBook.Format("Voyage.Prepare",
            $"Дальше ты выбираешь по одной карте из {count}. Разовые усиления доступны в последнем выборе."),
            32, 960, 860, 1750, 70, SagaMenu.Cream, wrap: true);
        HubUi.Action(page.transform, "ArenaBack", 4, DataBook.Text("Voyage16.Back", "Назад"),
            960, 962, 455, 106, () =>
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
                gameObject.SetActive(true);
            });
    }
}
