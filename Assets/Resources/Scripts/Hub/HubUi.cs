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

    internal static void Glint(Transform parent, float x, float y)
    {
        var sparkle = Art(parent, "Spark", HubArt.Star, x, y, 34, 34).rectTransform;
        sparkle.DOScale(.2f, .8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
            .SetLink(sparkle.gameObject);
    }
}
