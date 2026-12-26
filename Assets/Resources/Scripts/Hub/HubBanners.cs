using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

internal enum BannerArt
{
    Gold, Gems, Banner, Pen, Menu, Notice, Forge, Armor, Supplies, Temple, Gate,
    Skin, Weapon, Bag, Slots, Socket, Plus, Help, Diamond, Empty, Pack,
    Guide, Shield, Selected, Tab, Row, Back
}

internal static class HubBanners
{
    internal static readonly Color Ink = new Color32(78, 27, 6, 255);
    internal static readonly Color Cream = new Color32(255, 247, 226, 255);
    internal static readonly Color Gold = new Color32(255, 237, 145, 255);

    // Bottom-left pixel coordinates from Planes/Concepts/HubInventory/Banners/atlas.cjs.
    private static readonly Rect[] Regions =
    {
        new(1530, 190, 260, 96), // Gold
        new(582, 182, 260, 96), // Gems
        new(6, 309, 828, 153), // Banner
        new(1934, 214, 72, 72), // Pen
        new(1238, 188, 278, 98), // Menu
        new(6, 23, 941, 67), // Notice
        new(854, 204, 310, 74), // Forge
        new(854, 116, 310, 74), // Armor
        new(6, 104, 275, 74), // Supplies
        new(1530, 104, 389, 74), // Temple
        new(294, 104, 274, 74), // Gate
        new(906, 804, 528, 214), // Skin
        new(1446, 804, 528, 214), // Weapon
        new(906, 576, 468, 214), // Bag
        new(1386, 576, 329, 214), // Slots
        new(1730, 438, 147, 156), // Socket
        new(1070, 434, 124, 128), // Plus
        new(1730, 606, 184, 184), // Help
        new(1934, 138, 64, 64), // Diamond
        new(1890, 438, 147, 156), // Empty
        new(906, 410, 152, 152), // Pack
        new(6, 474, 886, 544), // Guide
        new(1206, 437, 120, 125), // Shield
        new(6, 193, 276, 101), // Selected
        new(294, 193, 276, 101), // Tab
        new(1338, 301, 691, 125), // Row
        new(846, 290, 379, 108)  // Back
    };

    private static TMP_FontAsset _font;

    internal static Sprite Art(BannerArt region) =>
        SagaArt.Slice("Banners", (int)region, Regions[(int)region], 2048, 1024);

    internal static RectTransform Panel(Transform parent, string name, BannerArt region, float x, float y,
        float scale = 1)
    {
        var rect = Regions[(int)region];
        return HubUi.Art(parent, name, Art(region), x, y, rect.width * scale, rect.height * scale).rectTransform;
    }

    internal static TMP_Text Text(Transform parent, string name, string content, float size,
        float x, float y, float w, float h, Color color)
    {
        if (!_font)
        {
            // One dynamic SDF atlas serves both screens and the editable name.
            _font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("Fonts/Nunito-900"), 72, 8,
                GlyphRenderMode.SDFAA, 1024, 1024);
            _font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { SagaHud.Readable };
        }
        var text = HubUi.Text(parent, name, content, size, x, y, w, h, color, true);
        text.font = _font;
        text.fontSize = size;
        return text;
    }
}
