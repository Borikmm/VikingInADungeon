using UnityEngine;
using UnityEngine.UI;

// A drawn pointer has no event handlers. A pulse makes both taps visible on touchscreens.
public sealed class LessonCursor : Image
{
    private static Sprite _arrow;
    private RectTransform _spark;

    internal static LessonCursor Draw(Transform board)
    {
        var glow = GuideIllustration.Picture(board, "Click", DeathArt.Spark, Vector2.zero, 153);
        glow.GetComponent<Image>().color = new Color32(255, 227, 70, 255);
        var rect = SagaMenu.Create(board, "Cursor");
        SagaHud.Place(rect, .5f, .5f, 90, 106);
        rect.pivot = new Vector2(0, 1);
        var cursor = rect.gameObject.AddComponent<LessonCursor>();
        if (!_arrow)
        {
            _arrow = Arrow();
        }
        cursor.sprite = _arrow;
        cursor.raycastTarget = false;
        cursor._spark = glow;
        return cursor;
    }

    // Use the ordinary HUD image renderer, including on mobile WebGL canvases.
    private static Sprite Arrow()
    {
        const int width = 90;
        const int height = 106;
        var pixels = new Color32[width * height];
        var outline = new Vector2[]
        {
            new(0, 0), new(5, 76), new(23, 58), new(43, 95), new(60, 86), new(40, 50), new(68, 46)
        };
        Layer(1.09f, 0, 0, new Color32(19, 9, 0, 255));
        Layer(.88f, 4, 7, new Color32(255, 190, 32, 255));
        Layer(.67f, 8, 14, Color.white);
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);

        void Layer(float scale, int left, int top, Color32 shade)
        {
            for (int y = top; y < height; y++)
            {
                float row = (y - top) / scale;
                for (int x = left; x < width; x++)
                {
                    bool inside = false;
                    var a = outline[^1];
                    foreach (var b in outline)
                    {
                        if (a.y > row != b.y > row &&
                            (x - left) / scale < a.x + (row - a.y) * (b.x - a.x) / (b.y - a.y))
                        {
                            inside = !inside;
                        }
                        a = b;
                    }
                    if (inside)
                    {
                        pixels[(height - 1 - y) * width + x] = shade;
                    }
                }
            }
        }
    }

    internal void Press(Vector2 from, Vector2 to, float progress)
    {
        float tap = Mathf.InverseLerp(.73f, 1, progress);
        rectTransform.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, progress / .73f));
        rectTransform.localScale = Vector3.one * (.82f - .29f * Mathf.Sin(Mathf.PI * tap));
        _spark.anchoredPosition = to;
        _spark.localScale = Vector3.one * Mathf.Max(0, Mathf.Sin(Mathf.PI * tap));
    }
}
