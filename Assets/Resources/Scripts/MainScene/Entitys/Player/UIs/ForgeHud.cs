using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// UI-05. Centres are measured from the top left, in the same units as BattleHud/Forge/Layout.json.
internal static class ForgeHud
{
    private static readonly Dictionary<string, Sprite> Sprites = new();
    private static readonly Color Cream = new Color32(255, 249, 223, 255);
    private static Material _outline;

    // Tiny counters use a lower bound. Detailed breakdowns always keep exact values.
    internal static string Compact(int value) => value switch
    {
        < 10000 => value.ToString(),
        < 1000000 => DataBook.Format("BattleHint.Thousands", $"{value / 1000}т"),
        < 1000000000 => DataBook.Format("BattleHint.Millions", $"{value / 1000000}м"),
        _ => DataBook.Format("BattleHint.Billions", $"{value / 1000000000}млрд")
    };

    internal static Sprite Get(string id)
    {
        if (!Sprites.TryGetValue(id, out var sprite) || !sprite)
        {
            foreach (var piece in Resources.LoadAll<Sprite>("Saga/BattleHud"))
            {
                Sprites[piece.name.Replace('_', '/')] = piece;
            }
        }
        return Sprites[id];
    }

    internal static Image Part(Transform parent, string id, float x, float y, float width = 0, float height = 0)
    {
        var sprite = Get(id);
        var image = SagaHud.Image(parent, sprite.name, sprite);
        var size = sprite.rect.size / 2;
        SagaHud.Place(image.transform, 0, 1, width > 0 ? width : size.x, height > 0 ? height : size.y, x, -y);
        return image;
    }

    internal static Image Layer(Transform parent, string id)
    {
        var sprite = Get(id);
        var image = SagaHud.Image(parent, sprite.name, sprite);
        var rect = SagaMenu.Place(image.transform);
        rect.offsetMin = new Vector2(-4, -8);
        rect.offsetMax = new Vector2(4, 4);
        return image;
    }

    internal static Image Plate(Transform parent, string face, bool corners = true, string rim = "gold")
    {
        Layer(parent, "frame/shadow");
        Layer(parent, "frame/rim-" + rim);
        var enamel = Layer(parent, face);
        // The face clips the repeated 12 × 12 hatch to the bevel, even when the path changes.
        enamel.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var tile = SagaHud.Image(enamel.transform, "Hatch", Get("frame/hatch"));
        tile.type = Image.Type.Tiled;
        var area = SagaMenu.Place(tile.transform);
        area.offsetMin = new Vector2(12, 16);
        area.offsetMax = new Vector2(-12, -12);
        Layer(parent, "frame/keyline");
        if (corners)
        {
            Part(parent, "frame/corner", 24, 19);
            var corner = Part(parent, "frame/corner", 24, 19).rectTransform;
            corner.anchorMin = corner.anchorMax = Vector2.right;
            corner.anchoredPosition = new Vector2(-24, 19);
            corner.localScale = new Vector3(-1, -1, 1);
        }
        return enamel;
    }

    internal static TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size)
    {
        var label = HubBanners.Text(parent, "Label", text, size, x, y, w, h, Cream);
        if (!_outline)
        {
            _outline = new Material(label.font.material) { name = "Nunito HUD" };
            _outline.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(8, 15, 33, 255));
            _outline.SetFloat(ShaderUtilities.ID_OutlineWidth, .19f);
        }
        label.fontSharedMaterial = _outline;
        label.fontSizeMin = Mathf.Min(19, size);
        return label;
    }

    internal static Button Button(Transform parent, string id, string face, UnityAction click)
    {
        var target = SagaHud.Image(parent, id, null);
        target.color = new Color(0, 0, 0, .01f);
        target.raycastTarget = true;
        var button = target.gameObject.AddComponent<Button>();
        button.targetGraphic = Plate(target.transform, face);
        button.onClick.AddListener(click);
        return button;
    }
}
