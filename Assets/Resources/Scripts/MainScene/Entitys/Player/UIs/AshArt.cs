using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UI-06. Only the static tree, field and card backing are flattened. The remaining layers are interactive.
internal static class AshArt
{
    internal static readonly Color Ink = new Color32(50, 25, 10, 255);
    internal static readonly Color Cream = new Color32(255, 246, 220, 255);
    internal static readonly Color Gold = new Color32(255, 213, 115, 255);
    internal static readonly Color Mint = new Color32(120, 255, 208, 255);
    private static readonly Dictionary<string, Sprite> Pieces = new();

    internal static Sprite Get(string id)
    {
        if (!Pieces.TryGetValue(id, out var sprite) || !sprite)
        {
            foreach (var piece in Resources.LoadAll<Sprite>("Saga/AshTree"))
            {
                Pieces[piece.name.Replace('_', '/')] = piece;
            }
        }
        return Pieces[id];
    }

    internal static Image Part(Transform parent, string key, float x, float y, float w, float h,
        bool flipX = false, bool flipY = false)
    {
        var image = HubUi.Art(parent, key.Replace('/', '_'), Get(key), x, y, w, h, false);
        image.transform.localScale = new Vector3(flipX ? -1 : 1, flipY ? -1 : 1, 1);
        return image;
    }

    internal static TMP_Text Label(Transform parent, string id, string value, float size,
        float x, float y, float w, float h, Color color, bool wrap = false)
    {
        var text = HubBanners.Text(parent, id, value, size, x, y, w, h, color);
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = Mathf.Min(size, 15);
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.lineSpacing = wrap ? -5 : 0;
        text.raycastTarget = false;
        return text;
    }

    internal static string Mark(string text) => string.IsNullOrEmpty(text) || text.Contains("<color=")
        ? text : TalentText.Emphasize(text);

    internal static void Check(Transform parent, float x, float y, float w = 34)
    {
        var check = Part(parent, "badge/circle", x, y, w, w);
        check.name = "TreeActive";
        Part(check.transform, "glyph/check-ink", w / 2, w / 2, w * .65f, w * .65f);
    }

    internal static void Icon(Transform parent, TalentNode node, float x, float y, float size, bool portrait)
    {
        if (!node.Known)
        {
            var mark = Part(parent, "glyph/question", x, y, Mathf.Min(35, size * .5f), Mathf.Min(40, size * .54f));
            mark.name = "Unknown";
            return;
        }

        if (portrait)
        {
            var disk = Part(parent, "portrait/underlay", x, y, size, size);
            disk.gameObject.AddComponent<Mask>();
            parent = disk.transform;
            x = y = size / 2;
        }
        float iconSize = size * (portrait ? 1.08f : .87f);
        var icon = HubUi.Art(parent, "Icon", node.Icon, x, y, iconSize, iconSize);
        icon.useSpriteMesh = icon.sprite == GuardianShield.Icon;
    }

    internal static void Medal(Transform parent, TalentNode node, string shape, string state, float x, float y, float size)
    {
        Part(parent, shape + "/shadow", x, y + 5, size, size);
        Part(parent, shape + "/face-" + state, x, y, size, size);
        Part(parent, shape + "/ring-" + state, x, y, size, size);
        Icon(parent, node, x, y, size, node.ParentId == null || node.Path != HeroPath.None && node.Rank == 0);
    }
}
