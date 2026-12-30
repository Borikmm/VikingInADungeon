using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal static class HubUi
{
    internal static readonly Color Mint = new Color32(126, 255, 206, 255);
    internal static readonly Color Ember = new Color32(255, 151, 111, 255);
    internal static readonly Color Frost = new Color32(137, 222, 255, 255);
    internal static readonly Color Pale = new Color32(248, 243, 214, 255);

    // All coordinates are centres in the same 1920 × 1080 reference space.
    internal static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = SagaMenu.Create(parent, name);
        SagaHud.Place(rect, 0, 1, w, h, x, -y);
        return rect;
    }

    internal static Image Art(Transform parent, string name, Sprite sprite, float x, float y,
        float w, float h, bool fit = true)
    {
        var image = SagaMenu.Art(Box(parent, name, x, y, w, h), sprite);
        image.preserveAspect = fit;
        return image;
    }

    internal static RectTransform Plate(Transform parent, string name, int index, float x, float y,
        float w, float h)
    {
        return Art(parent, name, SagaArt.Plate(index), x, y, w, h, false).rectTransform;
    }

    internal static TMP_Text Text(Transform parent, string name, string content, float size,
        float x, float y, float w, float h, Color color, bool title = false, bool wrap = false)
    {
        var label = SagaMenu.Label(Box(parent, name, x, y, w, h), content, size, color);
        if (!title)
        {
            label.font = SagaHud.Readable;
            label.fontStyle = FontStyles.Bold;
        }
        label.fontSizeMin = Mathf.Min(23, size);
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.alignment = TextAlignmentOptions.Midline;
        return label;
    }

    internal static Button Bind(RectTransform rect, UnityAction click, bool sound = true)
    {
        if (!rect.TryGetComponent<Image>(out var image))
        {
            image = rect.gameObject.AddComponent<Image>();
            image.color = Color.clear;
        }
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() =>
        {
            if (Time.timeScale <= 0 || !button || !button.isActiveAndEnabled || !button.IsInteractable())
            {
                return;
            }
            if (sound)
            {
                BootStrap.MusicManager.PlaySound("Button");
            }
            click();
        });
        return button;
    }

    internal static Button Action(Transform parent, string name, int plate, string title,
        float x, float y, float width, float height, UnityAction click)
    {
        var rect = Plate(parent, name, plate, x, y, width, height);
        Text(rect, "Caption", title, 37, width / 2, height / 2, width * .84f, height * .74f, Pale);
        return Bind(rect, click);
    }

    internal static Sprite Symbol(int index) =>
        SagaArt.Slice("Construction", 6 + index, new Rect(288 + index * 64, 0, 64, 64), 768, 256);

    internal static void Price(Transform parent, float x, float y, int amount, bool gems = false, float width = 144)
    {
        bool enough = amount <= (gems ? Fellowship.Stones : Expedition.Gold);
        int index = enough ? 0 : 1;
        var frame = SagaArt.Slice("Construction", 4 + index, new Rect(index * 144, 0, 144, 64), 768, 256);
        float s = width / 144;
        Art(parent, gems ? "GemFrame" : "PriceFrame", frame, x, y, width, 64 * s);
        Art(parent, gems ? "Gem" : "Coin", gems ? Allies.Gem : HubArt.Coin,
            x - 40 * s, y, 40 * s, 40 * s);
        Text(parent, gems ? "Stones" : "Price", amount.ToString(), 34 * s,
            x + 21 * s, y, 74 * s, 45 * s, enough ? new Color32(106, 255, 161, 255) : new Color32(255, 127, 123, 255));
    }

    internal static void Cross(Transform parent, string name, float x, float y, UnityAction click)
    {
        var rect = Box(parent, name, x, y, 100, 100);
        var badge = SagaArt.Slice("TempleMarks", 0, new Rect(0, 0, 160, 160));
        var image = Art(rect, "Cross", badge, 50, 50, 96, 96);
        Bind(rect, click).targetGraphic = image;
    }

    internal static RectTransform Dialog(Transform page, string name)
    {
        var shade = Art(page, name, null, 960, 540, 1920, 1080);
        shade.raycastTarget = true;
        shade.color = new Color32(8, 11, 24, 207);
        var dialog = Plate(shade.transform, "Panel", 6, 960, 540, 970, 500);
        var fade = shade.gameObject.AddComponent<CanvasGroup>();
        fade.DOFade(1, .2f).From(0).SetLink(shade.gameObject);
        dialog.DOScale(1, .22f).From(.91f).SetEase(Ease.OutCubic).SetLink(shade.gameObject);
        return dialog;
    }

    internal static void Dismiss(RectTransform dialog)
    {
        var shade = dialog.parent.gameObject;
        shade.SetActive(false);
        Object.Destroy(shade);
    }

    internal static RectTransform Info(Transform page, string id, string title, Sprite icon, string bodyId,
        string text, bool cross = false)
    {
        var dialog = Dialog(page, id);
        dialog.GetComponent<Image>().enabled = false;
        var frame = SagaMenu.Place(SagaMenu.Create(dialog, "Frame"));
        ForgeHint.Decorate(frame, 970, 500, icon, !cross);
        var heading = HubBanners.Text(dialog, "Title", title, 43, 464, 53, 700, 65, ForgeHint.Ink);
        heading.alignment = TextAlignmentOptions.MidlineLeft;
        // A custom hub name is player input. Only a trusted workbook title can carry markup.
        heading.richText = GameTextStyle.Key(title) != null;
        heading.parseCtrlCharacters = false;
        var description = HubBanners.Text(dialog, bodyId, text, cross ? 34 : 41, 485, 219, 840, 220, ForgeHint.Ink);
        description.textWrappingMode = TextWrappingModes.Normal;
        return dialog;
    }

    internal static void Alert(Transform page, string message, string title = null, Sprite icon = null)
    {
        var dialog = Info(page, "Alert", title ?? HubBanner.Name, icon ? icon : HubBanners.Art(BannerArt.Help),
            "Message", message);
        Action(dialog, "Dismiss", 4, DataBook.Text("HubTour.01", "Понятно"), 485, 393, 380, 111,
            () => Dismiss(dialog));
    }

    internal static void Glint(Transform parent, float x, float y)
    {
        var sparkle = Art(parent, "Spark", HubArt.Star, x, y, 34, 34).rectTransform;
        sparkle.DOScale(.2f, .8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
            .SetLink(sparkle.gameObject);
    }
}
