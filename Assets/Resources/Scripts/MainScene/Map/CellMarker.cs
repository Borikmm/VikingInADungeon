using UnityEngine;

internal static class CellMarker
{
    private static Sprite _step;
    private static Sprite _hero;

    public static SpriteRenderer Create(Transform parent, bool hero)
    {
        if (!_step)
        {
            _step = Draw(false);
            _hero = Draw(true);
        }
        var marker = new GameObject(hero ? "Hero outline" : "Step marker").AddComponent<SpriteRenderer>();
        marker.transform.SetParent(parent, false);
        const float radius = 0.53f;
        SagaArt.Fit(marker, hero ? _hero : _step, radius * MapCell.WidthFactor * 2,
            Mathf.Sqrt(3) * radius, 2);
        return marker;
    }

    // One shared pair of flat-top hex outlines. The dot differentiates legal steps from danger by shape.
    private static Sprite Draw(bool hero)
    {
        const int width = 192;
        const int height = 124;
        var pixels = new Color32[width * height];
        var ink = new Color32(21, 41, 32, 255);
        var rim = hero ? new Color32(255, 192, 47, 255) : new Color32(84, 255, 173, 255);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - width / 2f);
                float dy = Mathf.Abs(y + 0.5f - height / 2f);
                float edge = Mathf.Max(2 * dy / height, 2 * dx / width + dy / height);
                float centre = dx * dx + dy * dy;
                int index = y * width + x;
                if (edge >= 0.825f && edge < 0.99f)
                {
                    pixels[index] = edge < 0.862f || edge >= 0.956f ? ink : rim;
                }
                else if (!hero && centre <= 225)
                {
                    pixels[index] = centre < 144 ? new Color32(255, 251, 211, 255) : ink;
                }
            }
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false);
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * 0.5f,
            100, 0, SpriteMeshType.FullRect);
        texture.Apply(false, true);
        return sprite;
    }
}
