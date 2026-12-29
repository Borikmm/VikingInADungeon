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

    // Bottom-left pixel coordinates from docs/concepts/HubInventory/Banners/atlas.cjs.
    private static readonly Rect[] Regions =
    {
        new(1566, 778, 260, 96), // Gold
        new(1550, 670, 260, 96), // Gems
        new(6, 669, 828, 153), // Banner
        new(1902, 1146, 72, 72), // Pen
        new(1566, 888, 278, 98), // Menu
        new(698, 503, 941, 67), // Notice
        new(846, 608, 310, 74), // Forge
        new(1170, 608, 310, 74), // Armor
        new(1494, 584, 275, 74), // Supplies
        new(6, 580, 389, 74), // Temple
        new(410, 580, 274, 74), // Gate
        new(6, 836, 528, 214), // Skin
        new(546, 836, 528, 214), // Weapon
        new(1086, 836, 468, 214), // Bag
        new(1614, 1828, 329, 214), // Slots
        new(1810, 1658, 147, 156), // Socket
        new(1778, 1350, 124, 128), // Plus
        new(1614, 1630, 184, 184), // Help
        new(1902, 1070, 64, 64), // Diamond
        new(1810, 1490, 147, 156), // Empty
        new(1614, 1466, 152, 152), // Pack
        new(6, 1063, 1594, 979), // Guide
        new(1914, 1353, 120, 125), // Shield
        new(1614, 1117, 276, 101), // Selected
        new(1614, 1001, 276, 101), // Tab
        new(846, 697, 691, 125), // Row
        new(1614, 1230, 379, 108)  // Back
    };

    private static TMP_FontAsset _font;

    internal static Sprite Art(BannerArt region) =>
        SagaArt.Slice("Banners", (int)region, Regions[(int)region], 2048, 2048);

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
