using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

internal static class TempleView
{
    private static readonly Rect[] Stages =
    {
        new(37, 540, 484, 484), new(525, 540, 484, 484), new(1037, 540, 484, 484),
        new(18, 24, 514, 514), new(509, 24, 514, 514), new(1021, 24, 514, 514)
    };

    private static Sprite Stage(int level) => SagaArt.Slice("TempleStages", level, Stages[level], 1536, 1024);
    internal static Sprite Icon => Stage(Temple.Level);

    internal static void Celebrate(RectTransform square, Action finished)
    {
        var temple = square.Find(HubGround.Names[HubGround.Shrine]);
        var stall = temple.Find("Stall").GetComponent<Image>();
        var shade = HubUi.Art(square, "TempleUpgrade", null, 960, 540, 1920, 1080);
        shade.color = new Color32(2, 14, 16, 0);
        shade.raycastTarget = true;
        temple.SetAsLastSibling();
        temple.GetComponent<Button>().enabled = false;
        stall.sprite = Stage(Temple.Level - 1);
        var roof = stall.rectTransform;
        roof.pivot = new Vector2(.5f, 0);
        roof.anchoredPosition -= Vector2.up * roof.rect.height * .5f;

        var show = DOTween.Sequence().SetLink(square.gameObject, LinkBehaviour.KillOnDisable);
        show.Append(shade.DOFade(.55f, .22f))
            .Join(roof.DOScale(1.26f, .22f).SetEase(Ease.OutCubic))
            .Append(roof.DOScale(1.08f, .11f).SetEase(Ease.InQuad))
            .AppendCallback(() =>
            {
                BootStrap.MusicManager.PlaySound("Pickup");
                stall.sprite = Icon;
            })
            .Append(roof.DOScale(1.82f, .36f).SetEase(Ease.OutBack));
        for (int i = 0; i < 12; i++)
        {
            float angle = (i + .5f) * Mathf.PI / 12;
            var spark = HubUi.Art(temple, "Spark", HubArt.Star, 144, 101, 41, 41);
            var point = spark.rectTransform;
            point.localScale = Vector3.zero;
            var delta = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 1.45f) * (i % 2 == 0 ? 284 : 340);
            show.Insert(.31f, point.DOScale(1, .17f))
                .Insert(.31f, point.DOAnchorPos(point.anchoredPosition + delta, .66f).SetEase(Ease.OutCubic))
                .Insert(.57f, spark.DOFade(0, .4f));
        }
        show.Append(roof.DOScale(1, .23f).SetEase(Ease.InOutSine))
            .Join(shade.DOFade(0, .23f))
            .OnComplete(() => finished());
    }

    internal static void Draw(RectTransform page, Action refresh)
    {
        int current = Temple.Level;
        var shade = HubUi.Art(page, "Wall", null, 960, 604, 1812, 849);
        shade.color = new Color32(3, 26, 28, 230);
        HubUi.Text(page, "Permanent", DataBook.Text("Temple.Permanent",
            "Улучшай храм. Его дары остаются с тобой навсегда."), 39, 970, 239, 1690, 76, SagaMenu.Cream);

        HubUi.Art(page, "Temple", Icon, 395, 521, 534, 444);
        for (int i = 1; i <= Temple.MaxLevel; i++)
        {
            var star = HubUi.Art(page, "Star-" + i, HubArt.Star, 395 + (i - 3) * 70, 772, 55, 55);
            if (i > current)
            {
                star.color = new Color32(118, 126, 128, 194);
            }
        }
        HubUi.Text(page, "Level", DataBook.Format("Temple.Level", $"Уровень {current} из 5"),
            44, 395, 843, 520, 80, SagaMenu.Gold);
        for (int i = 1; i <= Temple.MaxLevel; i++)
        {
            Row(page, i, current);
        }
        if (current == Temple.MaxLevel)
        {
            HubUi.Text(page, "Complete", DataBook.Text("Temple.Top", "Храм достиг пятого уровня"),
                45, 1220, 935, 1170, 88, HubUi.Mint);
            return;
        }

        int next = current + 1;
        bool shortGold = Expedition.Gold < Temple.Gold(next);
        bool shortGems = Fellowship.Stones < Temple.Gems(next);
        bool ready = !shortGold && !shortGems;
        string label = ready ? DataBook.Format("Temple.Next", $"Улучшить до уровня {next}")
            : shortGold && shortGems ? DataBook.Text("Temple.Need", "Собери ещё золото и камни")
            : shortGold ? DataBook.Text("Temple.Gold", "Не хватает золота")
            : DataBook.Text("Temple.Stones", "Не хватает камней");
        var buy = HubUi.Action(page, "RaiseTemple", ready ? 0 : 4, label, 1241, 936, 820, 116, () =>
        {
            if (Expedition.Save(Temple.TryRaise(BootStrap.GameInfoManager.Pack, next)))
            {
                refresh();
            }
        });
        buy.interactable = ready;
        if (ready)
        {
            HubUi.Glint(buy.transform, 89, 39);
        }
    }

    private static void Row(Transform page, int level, int current)
    {
        bool next = level == current + 1;
        bool owned = level <= current;
        var row = HubUi.Art(page, "Gift-" + level, null, 1241, 351 + (level - 1) * 112, 1150, 104);
        row.color = next ? new Color32(16, 104, 87, 255) : new Color32(10, 52, 53, 241);
        var number = HubUi.Plate(row.transform, "Badge", owned ? 0 : 6, 62, 52, 86, 86);
        HubUi.Text(number, "Level", level.ToString(), 38, 43, 43, 62, 52, SagaMenu.Gold);
        HubUi.Text(row.transform, "Bonus", Gift(level), 31, 496, 52, 752, 94,
            owned ? HubUi.Mint : HubUi.Pale, wrap: true).alignment = TMPro.TextAlignmentOptions.MidlineLeft;
        if (owned)
        {
            HubUi.Text(row.transform, "Earned", DataBook.Text("Temple.Bought", "Получено"),
                33, 1003, 52, 261, 70, HubUi.Mint);
            return;
        }
        int gold = Temple.Gold(level);
        HubUi.Art(row.transform, "Coin", HubArt.Coin, 916, 52, 47, 47);
        HubUi.Text(row.transform, "Price", gold.ToString(), 30, 983, 52, 85, 66,
            next && gold > Expedition.Gold ? HubUi.Ember : SagaMenu.Gold);
        int gems = Temple.Gems(level);
        if (gems > 0)
        {
            HubUi.Art(row.transform, "Gem", Allies.Gem, 1054, 52, 48, 48);
            HubUi.Text(row.transform, "Stones", gems.ToString(), 30, 1104, 52, 54, 65,
                next && gems > Fellowship.Stones ? HubUi.Ember : HubUi.Frost);
        }
    }

    private static string Gift(int level) => level switch
    {
        1 => DataBook.Text("Temple.Reward1", "После зачистки этажа выбирай награду из ещё одной карты."),
        2 => DataBook.Text("Temple.Reward2", "Начинай каждую вылазку с дополнительным красным сердцем."),
        3 => DataBook.Text("Temple.Reward3", "Твой лук и топор наносят на 1 урона больше."),
        4 => DataBook.Text("Temple.Reward4", "В конце вылазки получай вдвое больше золота за каждую найденную руну."),
        _ => DataBook.Text("Temple.Reward5", "Когда редкий враг роняет камни, ты получаешь ещё один.")
    };
}
