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
            20 => DataBook.Text("Voyage16.First", "После каждой зачистки на выбор даётся ещё одна карта."),
            50 => DataBook.Text("Voyage16.Frost", "За ледяными вратами ждёт Владыка пламени."),
            _ => DataBook.Text("Voyage16.Final", "Владыка пламени пал. Подземелье покорено!")
        };
        if (boss == Campaign.Last && Journey.Passage == null && Journey.LastRuneCount > 0)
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
            if (Journey.Passage?.Floor == Campaign.Last + 1)
            {
                HubUi.Action(page.transform, "ContinueEndless", 0, DataBook.Text("Legends.Next", "Дальше"),
                    640, 896, 590, 134, () => Accept(resume));
                HubUi.Action(page.transform, "FinishInHub", 4, DataBook.Text("ExpeditionBar.01", "В хаб"),
                    1280, 896, 590, 134, () =>
                    {
                        Campaign.FinishVictory();
                        page.Close();
                        MenuManager.ReturnToHub = true;
                        BootStrap.LoadScene(0);
                    });
                return;
            }
            HubUi.Action(page.transform, "FinishCampaign", 0, DataBook.Text("Voyage16.Menu", "В меню"),
                960, 896, 520, 134, () => Accept(null));
            return;
        }
        HubUi.Action(page.transform, "ContinueRun", 0, DataBook.Format("Voyage16.Continue", $"Дальше · этаж {Campaign.NextFloor}"),
            640, 896, 590, 134, () => Accept(resume));
        HubUi.Action(page.transform, "NewRun", 4, DataBook.Text("Voyage16.New", "Новая вылазка"),
            1280, 896, 590, 134, () => Accept(restart));
    }

    internal static void RestartResult(Transform canvas, int floor, RunIncome income, string outcome, Action depart)
    {
        // The selected hero starts only after the previous run's rewards have been counted.
        canvas.Find("Buttons").gameObject.SetActive(false);
        canvas.Find("BG/Title").gameObject.SetActive(false);
        var panel = SagaMenu.Place(SagaMenu.Create(canvas, "GameOverPanel"));
        panel.gameObject.AddComponent<CanvasGroup>();
        var overlay = SagaHud.Image(panel, "Overlay", null);
        SagaMenu.Place(overlay.transform);
        overlay.color = new Color32(2, 10, 14, 244);
        overlay.raycastTarget = true;
        SagaHud.Image(panel, "BG", null);
        SagaHud.Text(panel, "", 51).name = "Score";
        SagaHud.Text(panel, "", 59).name = "ResultTitle";
        SagaHud.Button(panel, "Button", "", 0, () => depart());
        SagaHud.Result(panel, () => BootStrap.LoadScene(0), () =>
        {
            MenuManager.ReturnToHub = true;
            BootStrap.LoadScene(0);
        });
        ExpeditionBar.Finish(panel, floor, income, outcome);
    }

    internal static void Resume(Transform canvas, Action begin, Action resume)
    {
        if (canvas.Find("SavedRun")) return;
        var page = Open(canvas, "SavedRun", DataBook.Text("Legends.Saved", "Вылазка продолжается"));
        var run = Journey.Passage;
        HubUi.Art(page.transform, "Hero", HubArt.Portrait(run.Path, run.Archer, Expedition.Skin?.Tier ?? 0),
            960, 391, 318, 318);
        if (Expedition.Axe != null || Expedition.Skin != null)
        {
            HubUi.Text(page.transform, "Hint", DataBook.Text("HubLesson.07", "При перезапуске вещи теряют 1 ед. прочности."),
                37, 960, 809, 1500, 80, HubUi.Pale);
        }
        void Pick(Action action)
        {
            page.Close();
            action();
        }
        HubUi.Action(page.transform, "ResumeRun", 0,
            DataBook.Format("Voyage16.Resume", $"Продолжить · этаж {Campaign.NextFloor}"),
            627, 658, 636, 124, () => Pick(resume));
        HubUi.Action(page.transform, "NewRun", 4, DataBook.Text("Voyage16.New", "Новая вылазка"),
            1293, 658, 636, 124, () => Pick(begin));
        HubUi.Action(page.transform, "RunBack", 4, DataBook.Text("Voyage16.Back", "Назад"),
            960, 944, 442, 110, page.Close);
    }
}
