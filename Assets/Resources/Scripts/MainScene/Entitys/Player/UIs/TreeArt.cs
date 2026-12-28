using UnityEngine;

// A small cast-metal badge, shared by the HUD and the skill map. Baked once at
// twice the displayed resolution, including mipmaps for smaller canvas scales.
internal static class TreeArt
{
    private enum Medal { Unknown, Known, Active, Tree, Icon }

    private static readonly Sprite[] Cache = new Sprite[5];
    private static readonly Color32 Ink = new(25, 16, 11, 255);
    private static readonly Color32 Gold = new(255, 202, 79, 255);
    private static readonly Color32 Mint = new(106, 255, 211, 255);

    public static Sprite Medallion => Get(Medal.Tree);
    public static Sprite Icon => Get(Medal.Icon);
    internal static Sprite Ring(bool known, bool active) => Get(active ? Medal.Active : known ? Medal.Known : Medal.Unknown);

    private static Sprite Get(Medal style)
    {
        if (Cache[(int)style])
        {
            return Cache[(int)style];
        }

        const int size = 240;
        var pixels = new Color32[size * size];
        bool active = style == Medal.Active;
        bool hidden = style == Medal.Unknown;
        Color bank = active ? Mint : hidden ? new Color32(167, 146, 98, 255) : Gold;
        Color edge = active ? new Color32(8, 129, 117, 255) : new Color32(140, 70, 18, 255);
        Color baseColor = hidden ? new Color32(35, 57, 67, 255) :
            active || style == Medal.Tree ? new Color32(1, 120, 110, 255) : new Color32(51, 72, 81, 255);
        if (style != Medal.Icon)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = i % size - 119.5f;
                float y = i / size - 119.5f;
                float radius = Mathf.Sqrt(x * x + y * y);
                if (radius > 119)
                {
                    continue;
                }

                if (radius < 94)
                {
                    pixels[i] = Color.Lerp(new Color32(3, 18, 25, 255), baseColor, .78f + .003f * y - .004f * radius);
                    continue;
                }

                float glint = Mathf.Abs(x * .006f + y * .005f);
                var metal = Color.Lerp(edge, bank, .3f + glint);
                if (!hidden && glint > .83f)
                {
                    metal = Color.Lerp(bank, Color.white, .72f);
                }
                // Twelve stamped lozenges between two bevels.
                float facet = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(y, x) * 6f / Mathf.PI + .5f, 1f) - .5f);
                float rune = Mathf.Abs(radius - 105f) + facet * 29f;
                pixels[i] = radius switch
                {
                    > 115 => Ink,
                    > 109 => metal,
                    > 100 => rune < 4.7f ? bank : Ink,
                    > 96 => metal,
                    _ => Ink
                };
            }
        }
        if (style is Medal.Tree or Medal.Icon)
        {
            DrawTree(pixels, size, style == Medal.Tree ? 1f : 1.32f);
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "Tree " + style, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
        };
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        sprite.name = texture.name;
        Cache[(int)style] = sprite;
        return sprite;
    }

    private static void DrawTree(Color32[] pixels, int size, float scale)
    {
        // Coordinates in a centred 240 × 240 square. Mirror each bough and root.
        void Dot(float x, float y, float radius, Color32 color)
        {
            x = x * scale + size * .5f;
            y = y * scale + size * .5f;
            radius *= scale;
            int left = Mathf.Max(0, Mathf.FloorToInt(x - radius));
            int right = Mathf.Min(size - 1, Mathf.CeilToInt(x + radius));
            int bottom = Mathf.Max(0, Mathf.FloorToInt(y - radius));
            int top = Mathf.Min(size - 1, Mathf.CeilToInt(y + radius));
            for (int j = bottom; j <= top; j++)
            {
                for (int i = left; i <= right; i++)
                {
                    if ((x - i) * (x - i) + (y - j) * (y - j) <= radius * radius)
                    {
                        pixels[j * size + i] = color;
                    }
                }
            }
        }

        void Limb(int x, int y, int endX, int endY, float width, Color32 ink)
        {
            for (int i = 0; i <= 40; i++)
            {
                Dot(Mathf.Lerp(x, endX, i / 40f), Mathf.Lerp(y, endY, i / 40f), width, ink);
            }
        }
        for (int pass = 0; pass <= 1; pass++)
        {
            var color = pass == 0 ? Ink : Gold;
            int border = pass == 0 ? 5 : 0;
            Limb(0, -70, 0, 44, 9 + border, color);
            for (int side = -1; side <= 1; side += 2)
            {
                Limb(0, -10, 52 * side, 25, 8 + border, color);
                Limb(0, -33, 40 * side, -62, 7 + border, color);
                Limb(0, -33, 42 * side, -26, 7 + border, color);
                Limb(42 * side, -26, 65 * side, -39, 7 + border, color);
            }
        }
        for (int side = -1; side <= 1; side++)
        {
            int x = 56 * side;
            int y = side == 0 ? 58 : 29;
            Dot(x, y, 27, Ink);
            Dot(x, y, 22, new Color32(255, 229, 132, 255));
            Dot(x, y, 13, side == 0 ? new Color32(244, 78, 20, 255) : Mint);
            Dot(x - 4, y + 5, 6, Color.white);
        }
    }
}
