using UnityEngine;

// The real projectile and the teaching card sample the same hand-shaped flame loop.
internal static class MageFlame
{
    private const int Frames = 8;
    private const int Width = 176;
    private const int Height = 96;
    private static readonly Sprite[] Sprites = new Sprite[Frames];

    internal static Sprite Frame(float seconds)
    {
        if (!Sprites[0])
        {
            Draw();
        }
        return Sprites[Mathf.FloorToInt(seconds * 22) % Frames];
    }

    private static void Draw()
    {
        var atlas = new Texture2D(Width, Height * Frames, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[Width * Height * Frames];
        for (int i = 0; i < Frames; i++)
        {
            float phase = i * (2 * Mathf.PI / Frames);
            for (int x = 0; x < Width; x++)
            {
                float dx = x - 116;
                float back = Mathf.Clamp01(-dx / 111);
                float ripple = Mathf.Sin(phase + back * 9) * 8 * back;
                for (int y = 0; y < Height; y++)
                {
                    float dy = y - Height / 2f - ripple;
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    float waves = Mathf.Sin(dy * .35f - phase) * .17f;
                    float edge = Mathf.Min(radius - 28, Mathf.Abs(dy) - 31 * (1 - back + waves * back));
                    if (dx > 0)
                    {
                        edge = radius - 29;
                    }
                    if (back > .15f)
                    {
                        float fork = Mathf.Abs(dy - Mathf.Sign(dy) * (8 + 33 * back + ripple));
                        edge = Mathf.Min(edge, fork - 13 * (1 - 1.4f * back));
                    }
                    float core = Mathf.Min(radius, Mathf.Max(Mathf.Abs(dy) * 1.1f, -dx * .33f));
                    if (dx > 0)
                    {
                        core = radius;
                    }
                    float glow = Mathf.Max(0, 1 - Mathf.Max(0, edge) / 21) * (1 - back);
                    var shade = new Color32(255, 95, 14, (byte)(162 * glow));
                    if (edge < 0 && x > 4)
                    {
                        shade = edge > -2 ? new Color32(124, 26, 12, 255)
                            : edge > -7 ? new Color32(255, 62, 16, 255)
                            : edge > -11 ? new Color32(255, 135, 9, 255)
                            : new Color32(255, 224, 51, 255);
                    }
                    if (core < 12 + Mathf.Cos(phase) * 1.7f)
                    {
                        shade = new Color32(255, 255, 219, 255);
                    }
                    if (Mathf.Abs(dx - 3) + Mathf.Abs(dy - 3) * .35f < 7 ||
                        Mathf.Abs(dx - 3) * .35f + Mathf.Abs(dy - 3) < 7)
                    {
                        shade = Color.white;
                    }
                    pixels[Width * (i * Height + y) + x] = shade;
                }
            }
        }
        atlas.SetPixels32(pixels);
        atlas.Apply(false, true);
        for (int i = 0; i < Frames; i++)
        {
            Sprites[i] = Sprite.Create(atlas, new Rect(0, i * Height, Width, Height),
                new Vector2(.5f, .5f), 150, 0, SpriteMeshType.FullRect);
            Sprites[i].name = "MageFlame" + i;
        }
    }
}
