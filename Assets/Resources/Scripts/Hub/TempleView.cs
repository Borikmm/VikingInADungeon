using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static class TempleView
{
    private static readonly Rect[] Stages =
    {
        new(75, 540, 408, 408), new(537, 540, 460, 460), new(1037, 540, 484, 484),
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
            var spark = HubUi.Art(temple, "Spark", HubArt.Star, 108, 136, 41, 41);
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

    internal static void Draw(RectTransform page, Action close, Action refresh)
    {
        int current = Temple.Level;
        var wall = HubUi.Plate(page, "Wall", 7, 960, 597, 1812, 884);
        HubUi.Cross(wall, "ShopBack", 1732, 80, () => close());
        HubUi.Plate(page, "Sanctuary", 6, 384, 596, 565, 780);
        HubUi.Text(page, "Level", DataBook.Format("Temple.Level", $"Уровень {current} из 5"),
            53, 384, 274, 495, 82, SagaMenu.Gold, true);
        HubUi.Art(page, "Shadow", HubArt.Shadow, 384, 708, 451, 88, false);
        HubUi.Art(page, "Temple", Icon, 384, 532, 446, 446);
        for (int i = 1; i <= Temple.MaxLevel; i++)
        {
            var star = HubUi.Art(page, "Star-" + i, HubArt.Star, 384 + (i - 3) * 70, 791, 54, 54);
            if (i > current)
            {
                star.color = new Color32(143, 148, 166, 166);
            }
            Row(page, i, current, refresh);
        }
        bool complete = current == Temple.MaxLevel;
        string message = complete ? DataBook.Text("Temple.Top", "Храм достиг пятого уровня")
            : DataBook.Text("Temple.Permanent", "Дары храма остаются с тобой навсегда.");
        HubUi.Text(page, complete ? "Complete" : "Permanent", message, 34, 384, 887, 463, 110,
            complete ? HubUi.Mint : SagaMenu.Cream, wrap: true);
    }

    private static void Row(RectTransform page, int level, int current, Action refresh)
    {
        bool next = level == current + 1;
        bool owned = level <= current;
        var row = HubUi.Plate(page, "Gift-" + level, next ? 2 : 6, 1205, 278 + (level - 1) * 159, 1022, 144);
        var number = HubUi.Plate(row, "Badge", owned ? 0 : next ? 7 : 4, 82, 72, 81, 81);
        HubUi.Text(number, "Level", level.ToString(), 38, 40, 40, 60, 53, SagaMenu.Gold);
        HubUi.Text(row, "Bonus", Gift(level), 31, 396, 72, 516, 103,
            owned ? HubUi.Mint : HubUi.Pale, wrap: true).alignment = TMPro.TextAlignmentOptions.MidlineLeft;
        HubUi.Bind(row, () => Choose(page, level, refresh));
        row.gameObject.AddComponent<TempleHover>();
        if (owned)
        {
            HubUi.Text(row, "Earned", DataBook.Text("Temple.Bought", "Получено"),
                33, 826, 72, 265, 70, HubUi.Mint);
            return;
        }

        int gems = Temple.Gems(level);
        HubUi.Price(row, gems > 0 ? 748 : 826, 72, Temple.Gold(level));
        if (gems > 0)
        {
            HubUi.Price(row, 905, 72, gems, true);
        }
    }

    private static void Choose(RectTransform page, int level, Action refresh)
    {
        if (level != Temple.Level + 1)
        {
            HubUi.Alert(page, level <= Temple.Level ? DataBook.Text("Temple.GiftOwned", "Этот дар уже действует.")
                : DataBook.Format("Temple.Previous", $"Сначала нужно улучшить храм до уровня {level - 1}."));
            return;
        }
        int gold = Temple.Gold(level);
        int gems = Temple.Gems(level);
        bool shortGold = Expedition.Gold < gold;
        bool shortGems = Fellowship.Stones < gems;
        if (shortGold || shortGems)
        {
            HubUi.Alert(page, shortGold && shortGems ? DataBook.Text("Temple.Need", "Не хватает золота и камней")
                : shortGold ? DataBook.Text("Temple.Gold", "Не хватает золота")
                : DataBook.Text("Temple.Stones", "Не хватает камней"));
            return;
        }

        var dialog = HubUi.Dialog(page, "ConfirmGift");
        HubUi.Text(dialog, "Question", DataBook.Format("Temple.Confirm", $"Улучшить храм до уровня {level}?"),
            48, 485, 132, 816, 130, SagaMenu.Cream, wrap: true);
        HubUi.Price(dialog, gems > 0 ? 385 : 485, 239, gold, width: 168);
        if (gems > 0)
        {
            HubUi.Price(dialog, 585, 239, gems, true, 168);
        }
        HubUi.Action(dialog, "RaiseTemple", 0, DataBook.Text("Temple.Upgrade", "Улучшить"),
            286, 369, 366, 115, () =>
            {
                if (Expedition.Save(Temple.TryRaise(BootStrap.GameInfoManager.Pack, level)))
                {
                    refresh();
                }
                else
                {
                    HubUi.Dismiss(dialog);
                }
            });
        HubUi.Action(dialog, "CancelGift", 7, DataBook.Text("Temple.Cancel", "Отмена"),
            684, 369, 366, 115, () => HubUi.Dismiss(dialog));
    }

    private static string Gift(int level) => level switch
    {
        1 => DataBook.Text("Temple.Reward1", "После зачистки этажа на выбор даётся ещё одна карта награды."),
        2 => DataBook.Text("Temple.Reward2", "Раз за вылазку можно заменить все карты награды и выбрать из новых."),
        3 => DataBook.Text("Temple.Reward3", "После сбора огненной руны вторая остаётся на поле. Можно забрать обе."),
        4 => DataBook.Text("Temple.Reward4", "На каждом пятом этаже без босса появляется хранитель с самоцветом."),
        _ => DataBook.Text("Temple.Reward5", "Первый смертельный удар за вылазку оставит тебе одно красное сердце.")
    };
}

internal sealed class TempleHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private SagaFocus _frame;

    private void Awake()
    {
        _frame = SagaFocus.Create(transform);
        _frame.enabled = false;
    }

    public void OnPointerEnter(PointerEventData eventData) => _frame.enabled = true;
    public void OnPointerExit(PointerEventData eventData) => _frame.enabled = false;
}
