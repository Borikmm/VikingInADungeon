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
            20 => DataBook.Text("Voyage16.First", "Можно начинать с 20-го этажа.\nПосле поражения тебя ждут лавки в хабе."),
            50 => DataBook.Text("Voyage16.Frost", "Можно начинать с 50-го этажа."),
            _ => DataBook.Text("Voyage16.Final", "Владыка пламени пал. Подземелье покорено!")
        };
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

    internal static void Choose(Transform canvas, Action<int> begin, Action resume)
    {
        if (canvas.Find("ChooseFloor"))
        {
            return;
        }
        var page = Open(canvas, "ChooseFloor", DataBook.Text("Voyage16.Title", "С какого этажа начать?"));
        bool three = Journey.Start50 != null;
        page.Choice(1, null, three ? 419 : 694, begin);
        page.Choice(20, Journey.Start20, three ? 960 : 1226, begin);
        if (three)
        {
            page.Choice(50, Journey.Start50, 1501, begin);
        }
        HubUi.Text(page.transform, "Hint", DataBook.Text("Voyage16.Hint", "У босса ты начнёшь с умениями, с которыми его победил.\nВещи и припасы возьмёшь из рюкзака."),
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

    private void Choice(int floor, Descent build, int x, Action<int> begin)
    {
        var rect = HubUi.Plate(transform, "StartAt" + floor, floor == 1 ? 0 : 4, x, 461, 528, 414);
        var portrait = build == null ? HubArt.Stall(3) : HubArt.Portrait(build.Path, build.Archer, Expedition.Skin?.Tier ?? 0);
        HubUi.Art(rect, "Hero", portrait, 264, 133, 216, 182);
        HubUi.Text(rect, "Floor", DataBook.Format("Voyage16.Floor", $"Этаж {floor}"), 61,
            264, 265, 374, 84, SagaMenu.Gold, true);
        string detail = build == null
            ? DataBook.Text("Voyage16.FirstStep", "С начала")
            : PathGuide.PathName(build.Path, build.Archer);
        HubUi.Text(rect, "Path", detail, 38, 264, 330, 376, 61, HubUi.Pale);
        HubUi.Bind(rect, () =>
        {
            Close();
            begin(floor);
        });
    }
}
