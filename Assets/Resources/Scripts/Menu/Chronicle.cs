using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Both the personal chronicle and the hall of legends use the same carved surround.
internal sealed class Chronicle : MonoBehaviour
{
    internal static RectTransform Open(Transform canvas, string id, string title, System.Action closing = null)
    {
        var root = SagaMenu.Create(canvas, id);
        SagaHud.Place(root, .5f, .5f, 1920, 1080);
        root.gameObject.AddComponent<Chronicle>().OnRectTransformDimensionsChange();
        var shade = HubUi.Art(root, "Shade", null, 960, 540, 5760, 3240);
        shade.color = new Color32(1, 8, 16, 226);
        shade.raycastTarget = true;
        var panel = Frame(root, "Panel", 960, 540, 1630, 956);
        ForgeHud.Layer(panel, "quest/keyline");
        HubUi.Art(panel, "Ribbon", SagaArt.Trim(1), 815, 84, 1050, 128, false);
        HubUi.Text(panel, "Title", title, 64, 815, 79, 688, 100, SagaMenu.Gold, true);
        HubUi.Cross(panel, "Close" + id, 1545, 82, () =>
        {
            closing?.Invoke();
            root.gameObject.SetActive(false);
            Destroy(root.gameObject);
        });
        root.gameObject.AddComponent<CanvasGroup>().DOFade(1, .2f).From(0).SetLink(root.gameObject);
        return panel;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (transform.parent is RectTransform canvas && canvas.rect.width > 0 && canvas.rect.height > 0)
        {
            transform.localScale = Vector3.one * Mathf.Min(canvas.rect.width / 1920, canvas.rect.height / 1080);
        }
    }

    internal static RectTransform Frame(Transform parent, string name, float x, float y, float w, float h,
        string face = "frame/steel", string rim = "gold")
    {
        var area = HubUi.Box(parent, name, x, y, w, h);
        ForgeHud.Layer(area, "frame/shadow");
        ForgeHud.Layer(area, "frame/rim-" + rim);
        ForgeHud.Layer(area, face);
        ForgeHud.Layer(area, "frame/keyline");
        return area;
    }

    internal static void Portrait(Transform parent, float x, float y, float size, bool archer,
        HeroPath path = HeroPath.None)
    {
        HubUi.Art(parent, "Portrait", HubArt.Portrait(path, archer, 0), x, y, size, size);
        ForgeHud.Part(parent, "health/portrait-rim", x, y, size + 8, size + 8);
    }

    internal static TMP_Text Text(Transform parent, string name, string value, float font, float x, float y,
        float width, Color color, TextAlignmentOptions align = TextAlignmentOptions.Midline)
    {
        var text = HubBanners.Text(parent, name, value, font, x, y, width, font * 1.5f, color);
        text.alignment = align;
        text.fontSizeMin = Mathf.Min(font, 18);
        return text;
    }
}
