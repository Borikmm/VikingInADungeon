using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Одна и та же страница открывается из боя и из главного меню после перезапуска.
// Показ сводки не начисляет золото и не закрывает вылазку.
internal sealed class DeepVictory : MonoBehaviour
{
    private static CampaignRecord Journey => BootStrap.GameInfoManager.Pack.Journey;
    private RectTransform _layout;

    private void OnRectTransformDimensionsChange()
    {
        if (_layout && transform is RectTransform canvas && canvas.rect.width > 0 && canvas.rect.height > 0)
            _layout.localScale = Vector3.one * Mathf.Min(canvas.rect.width / 1920f, canvas.rect.height / 1080f);
    }

    internal static void Show(Transform parent, Action descend, Action leave)
    {
        foreach (Transform child in parent) child.gameObject.SetActive(false);
        var root = SagaMenu.Create(parent, "Coronation");
        SagaHud.Place(root, .5f, .5f, 1920, 1080);
        var viewport = parent.gameObject.AddComponent<DeepVictory>();
        viewport._layout = root;
        viewport.OnRectTransformDimensionsChange();
        var backdrop = HubUi.Art(root, "Darkness", null, 960, 540, 5760, 3240);
        backdrop.color = new Color32(7, 10, 20, 255);
        backdrop.raycastTarget = true;
        HubUi.Art(root, "Hell", BossAtlas.Current["Hall"].Sprite, 960, 540, 1920, 1080, false).color =
            new Color32(183, 142, 135, 255);
        HubUi.Art(root, "Parchment", SagaArt.Card(true), 1300, 540, 1165, 1018, false);
        bool first = Journey.VictoryPage != 1;
        Coronation(root, first);
        if (first) Prologue();
        else Depths();

        void Prologue()
        {
            var music = BootStrap.MusicManager;
            music.PauseMusic();
            var page = SagaMenu.Place(SagaMenu.Create(root, "VictoryStory"));
            Heading(page, DataBook.Text("Deep.Crown", "Да здравствует новый Владыка!"));
            Paragraph(page, "Congratulations", DataBook.Text("Deep.Victory", "Поздравляем! Вы победили Владыку пламени."), 295, 88, HubUi.Mint);
            Paragraph(page, "Crown", DataBook.Text("Deep.Shards", "Корона рассыпалась у ваших ног. Но стоило вам сделать шаг к выходу, как осколки поднялись в воздух и сомкнулись у вас на голове."), 477, 221, HubUi.Pale);
            Paragraph(page, "Curse", DataBook.Text("Deep.Curse", "Теперь Владыка подземелья — вы. Ворота за спиной закрылись. До самой смерти вам суждено бродить по этим залам."), 696, 191, HubUi.Pale);
            HubUi.Action(page, "VictoryNext", 0, DataBook.Text("Deep.Below", "Что ждёт внизу?"), 1300, 886, 677, 134, () =>
            {
                if (Journey.VictoryPage == 1) return;
                Journey.VictoryPage = 1;
                Expedition.Save();
                music.ResumeAdventure();
                page.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(page.gameObject);
                Depths();
            });
        }

        void Depths()
        {
            var page = SagaMenu.Place(SagaMenu.Create(root, "VictoryDepths"));
            Heading(page, DeepGuide.Title);
            Paragraph(page, "Campaign", DataBook.Text("Deep.Campaign", "Вы прошли сюжетную кампанию. С 101-го этажа начинается бесконечный режим."), 242, 82, HubUi.Mint, 33);
            Paragraph(page, "Growth", DataBook.Text("Deep.Growth", "Последнего этажа здесь нет. Враги становятся сильнее, а вам открываются особые испытания и таланты Владыки."), 344, 110, HubUi.Pale, 32);
            Paragraph(page, "Records", DataBook.Text("Deep.Goal", "Дальше у вас одна цель — ставить рекорды в Храме Легенд. Как глубоко вы сумеете спуститься?"), 454, 96, HubUi.Pale, 32);
            HubUi.Text(page, "Score", DataBook.Format("Deep.Best",
                $"Зачищено этажей — {Campaign.Last}   ·   Рекорд — {Journey.BestFloor}"),
                34, 1300, 544, 919, 55, SagaMenu.Gold);
            var results = HubUi.Box(page, "Summary", 1300, 676, 926, 260);
            results.gameObject.AddComponent<CanvasGroup>();
            ExpeditionBar.CountIncome(results, Journey.Income, false, true);
            SagaHud.Place(results.Find("Income"), .5f, .5f, 872, 182, 0, 0);
            SagaHud.Place(results.Find("TotalGold"), .5f, .5f, 846, 86, 0, -138);
            bool chosen = false;
            HubUi.Action(page, "ContinueEndless", 0, DataBook.Text("Legends.Next", "Дальше"),
                1081, 909, 425, 109, () => Choose(descend));
            HubUi.Action(page, "FinishInHub", 4, DataBook.Text("ExpeditionBar.01", "В хаб"),
                1519, 909, 425, 109, () => Choose(leave));
            HubUi.Action(page, "VictoryGuide", 0, DataBook.Text("Deep.Guide", "Справочник"),
                402, 908, 519, 118, () =>
                {
                    if (chosen) return;
                    var guide = SagaMenu.Place(SagaMenu.Create(root, "VictoryGuidePage"));
                    DeepGuide.Show(guide, Journey.Passage.Skills, () => UnityEngine.Object.Destroy(guide.gameObject));
                });

            void Choose(Action action)
            {
                if (chosen) return;
                chosen = true;
                action();
            }
        }
    }

    private static void Heading(Transform page, string title)
    {
        HubUi.Text(page, "ResultTitle", title, 61, 1300, 148, 844, 102, SagaMenu.Gold, true);
    }

    private static void Paragraph(Transform page, string id, string text, float y, float height, Color color,
        int size = 39)
    {
        HubUi.Text(page, id, text, size, 1300, y, 906, height, color, wrap: true);
    }

    private static void Coronation(Transform root, bool animate)
    {
        const float center = 399;
        var atlas = BossAtlas.Current;
        var sequence = DOTween.Sequence().SetLink(root.gameObject);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1;
            var gate = HubUi.Art(root, "Gate", SagaArt.Frame(1), center + side * 142, 485, 498, 266, false);
            gate.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            gate.color = new Color32(242, 188, 143, 255);
            sequence.Insert(1.35f, gate.rectTransform.DOAnchorPos(new Vector2(center + side * 142, -485), .46f)
                .From(new Vector2(center + side * 265, -485)).SetEase(Ease.InCubic));
            var throne = HubUi.Art(root, "BrokenThrone", atlas[i == 0 ? "ThroneLeft" : "ThroneRight"].Sprite,
                center + side * 142, 608, 206, 323);
            throne.rectTransform.localRotation = Quaternion.Euler(0, 0, -side * 32);
        }
        var lord = SagaArt.Slice("Lords", 100, new Rect(878, 0, 896, 887), 1774, 887);
        var rim = HubUi.Art(root, "ShadowRim", lord, center, 332, 572, 570);
        rim.color = new Color32(255, 138, 58, 240);
        sequence.Insert(.82f, rim.DOFade(.94f, .52f).From(0));
        var shadow = HubUi.Art(root, "LordShadow", lord, center, 339, 559, 558);
        shadow.color = new Color32(25, 10, 28, 230);
        sequence.Insert(.86f, shadow.DOFade(.9f, .67f).From(0));
        for (int i = 0; i < 5; i++)
        {
            var step = HubUi.Art(root, "Step", SagaArt.Trim(1), center, 632 + i * 36, 308 + i * 55, 53, false);
            step.color = new Color32(255, 197, 96, 238);
            sequence.Insert(1.89f + .13f * i, step.DOFade(.94f, .22f).From(.11f));
        }

        var hero = Journey.Passage.Archer ? SagaArt.Actor(1) :
            SagaArt.Slice("VictoryViking", 0, new Rect(0, 0, 512, 512), 512, 512);
        HubUi.Art(root, "VictoryViking", hero, center, 462, 345, 345);
        // Пять обрезанных фрагментов одной короны стыкуются обратно без второй текстуры.
        for (int i = 0; i < 5; i++)
        {
            float x = center + (i - 2) * 32;
            var piece = HubUi.Box(root, "CrownShard", x, 286, 32.3f, 126);
            piece.gameObject.AddComponent<RectMask2D>();
            var crown = HubUi.Art(piece, "Crown", DeathArt.Crown, 16 - (i - 2) * 32, 63, 160, 120);
            crown.useSpriteMesh = true;
            sequence.Insert(.065f * i, piece.DOAnchorPos(new Vector2(x, -286), .87f)
                .From(new Vector2(center + (i - 2) * 105, -623 + i % 2 * 33)).SetEase(Ease.InOutCubic));
        }
        var flash = HubUi.Art(root, "Flash", DeathArt.Spark, center, 280, 276, 276);
        flash.color = new Color(1, .84f, .39f, 0);
        sequence.Insert(1.02f, flash.DOFade(1, .13f).SetLoops(2, LoopType.Yoyo));
        if (animate)
            sequence.InsertCallback(1.83f, () => BootStrap.MusicManager.PlaySound("Rattle", .45f));
        else sequence.Complete();
    }
}
