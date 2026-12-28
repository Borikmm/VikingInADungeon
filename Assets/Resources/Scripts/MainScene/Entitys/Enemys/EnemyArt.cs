using UnityEngine;

internal static class EnemyArt
{
    private static readonly Sprite[] Plates = new Sprite[3];
    private static readonly Sprite[] WidePlates = new Sprite[3];
    private static readonly Color32 Ink = new(18, 19, 24, 255);
    private static readonly Color32 Gold = new(255, 192, 65, 255);
    private static readonly Color32 Light = new(255, 241, 187, 255);
    private static readonly Color32 Bronze = new(150, 73, 21, 255);
    private static Sprite _shield;

    public static Sprite Shield => _shield ? _shield : _shield = Draw(108, 120, ShieldPixel);

    private static Sprite _windup;
    public static Sprite Windup => _windup ? _windup : _windup = Draw(144, 84, WindupPixel);

    private static Color32 WindupPixel(int x, int y)
    {
        int dx = Mathf.Abs(x);
        int dy = Mathf.Abs(y);
        int edge = Mathf.Max(Mathf.Max(dx - 71, dy - 40), dx + dy - 89);
        if (edge > 0)
        {
            return default;
        }
        if (edge > -5)
        {
            return Ink;
        }
        if (edge > -9)
        {
            return Gold;
        }

        // Draw ×2 directly so the combat warning stays readable at 36 px in every font.
        int cross = Mathf.Abs(x + 24);
        bool times = cross < 18 && dy < 18 && Mathf.Abs(cross - dy) < 7;
        int n = x - 21;
        bool two = Mathf.Abs(n) <= 16 && dy < 24 &&
            (dy > 13 || (y > 5 && n > 6) || (dy <= 14 && Mathf.Abs(y - n * 0.8f) < 6));
        return times || two ? Light : new Color32(182, 18, 12, 255);
    }

    public static Sprite Plate(int rank, bool wide = false)
    {
        var plates = wide ? WidePlates : Plates;
        if (!plates[rank - 1])
        {
            int width = wide ? 300 : 256;
            plates[rank - 1] = Draw(width, 76, (x, y) => PlatePixel(x, y, rank, width / 2));
        }
        return plates[rank - 1];
    }

    private static Color32 PlatePixel(int x, int y, int rank, int radius)
    {
        int dx = Mathf.Abs(x);
        int dy = Mathf.Abs(y);
        int edge = Mathf.Max(Mathf.Max(dx - radius + 1, dy - 34), dx + dy - radius - 17);
        if (edge > 0)
        {
            return default;
        }
        Color32 metal = rank switch
        {
            1 => new Color32(237, 167, 107, 255),
            2 => new Color32(96, 235, 255, 255),
            _ => Gold
        };
        if (dx <= 28)
        {
            // Roman numerals cut into the central metal clasp.
            if (dx >= 25 || dy >= 30)
            {
                return Ink;
            }
            for (int i = 0; i < rank; i++)
            {
                int centre = (2 * i - rank + 1) * 7;
                if (dy <= 19 && Mathf.Abs(x - centre) <= (dy >= 14 ? 6 : 3))
                {
                    return Ink;
                }
            }
            return y >= 23 ? Light : metal;
        }
        if (edge >= -2)
        {
            return Ink;
        }
        if (edge >= -6)
        {
            return metal;
        }

        // A diagonal sword, with separate blade, crossguard and grip.
        int scale = radius > 128 ? 6 : 4;
        int centreX = radius > 128 ? 47 : 55;
        int along = (x - centreX + y) * scale / 4;
        int across = (x - centreX - y) * scale / 4;
        if (along >= -17 && along <= -10 && Mathf.Abs(across) <= 23)
        {
            return Gold;
        }
        if (along < -17 && along >= -36 && Mathf.Abs(across) <= 5)
        {
            return Light;
        }
        if (along > -10 && Mathf.Abs(across) <= 11 && along + Mathf.Abs(across) <= 37)
        {
            return across > 0 ? new Color32(153, 191, 212, 255) : new Color32(255, 255, 255, 255);
        }
        return Ink;
    }

    private static Color32 ShieldPixel(int x, int y)
    {
        int dx = Mathf.Abs(x);
        int edge = Mathf.Max(Mathf.Max(dx - 52, y + dx / 4 - 58), dx - y - 58);
        if (edge > 0)
        {
            return default;
        }
        if (edge >= -4)
        {
            return Ink;
        }
        if (edge >= -11)
        {
            return y < -5 ? Bronze : Gold;
        }
        if (edge >= -14)
        {
            return Ink;
        }
        int gem = dx + Mathf.Abs(y - 10);
        if (gem < 24)
        {
            return gem > 18 ? Ink : gem > 10 ? Gold : x < 0 ? Light : Bronze;
        }
        if (dx < 4 || Mathf.Abs(y - dx + 30) < 4)
        {
            return Gold;
        }
        return x < 0 ? new Color32(48, 132, 175, 255) : new Color32(21, 69, 108, 255);
    }

    private static Sprite Draw(int width, int height, System.Func<int, int, Color32> pixel)
    {
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[y * width + x] = pixel(x - width / 2, y - height / 2);
            }
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { filterMode = FilterMode.Point };
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * 0.5f,
            100, 0, SpriteMeshType.FullRect);
    }
}
