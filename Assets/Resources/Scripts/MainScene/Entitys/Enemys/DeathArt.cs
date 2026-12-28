using UnityEngine;

internal static class DeathArt
{
    // One small set of fragments for the entire game. Trim artwork in the source atlas
    // without enabling Read/Write or allocating copies of the character textures.
    public static readonly Sprite Skull = Cut("Skull", new(1245, 177),
        new(1184, 137), new(1234, 127), new(1295, 132), new(1309, 171),
        new(1297, 211), new(1269, 242), new(1205, 252), new(1202, 204), new(1177, 194));
    public static readonly Sprite Helmet = Cut("Helmet", new(1261, 94),
        new(1160, 143), new(1184, 73), new(1244, 33), new(1308, 41),
        new(1354, 93), new(1367, 159), new(1280, 130), new(1214, 131));
    public static readonly Sprite Crystal = Cut("Crystal", new(632, 625),
        new(581, 644), new(574, 597), new(599, 603), new(630, 539), new(662, 589),
        new(685, 568), new(684, 626), new(626, 664));
    public static readonly Sprite Crown = Cut("Crown", new(1278, 600),
        new(1195, 550), new(1230, 566), new(1240, 521), new(1277, 557),
        new(1290, 557), new(1310, 522), new(1327, 555), new(1357, 534),
        new(1343, 612), new(1280, 619), new(1220, 633));
    public static readonly Sprite Visor = Cut("Visor", new(1278, 662),
        new(1224, 629), new(1289, 617), new(1344, 608), new(1347, 647),
        new(1320, 690), new(1260, 714), new(1235, 694));
    public static readonly Sprite Blade = Cut("Blade", new(1053, 645),
        new(1018, 663), new(1038, 615), new(1077, 583), new(1144, 561),
        new(1130, 617), new(1186, 662), new(1193, 707), new(1134, 692),
        new(1103, 706), new(1072, 752), new(1068, 811), new(1029, 762));
    public static readonly Sprite Bone = Draw(true);
    public static readonly Sprite Spark = Draw(false);

    private static Sprite _club;
    public static Sprite Club => _club ? _club : _club = CutTexture(SagaArt.Brute.texture, 1254,
        "Club", new(818, 244), new(537, 247), new(537, 139), new(581, 141), new(614, 75),
        new(809, 2), new(944, 69), new(987, 119), new(960, 184), new(1068, 309),
        new(1038, 372), new(1065, 433), new(958, 522), new(902, 479), new(863, 492),
        new(764, 421), new(696, 338), new(631, 288));

    private static Sprite Cut(string name, Vector2 centre, params Vector2[] outline) =>
        CutTexture(SagaArt.Actor(2).texture, 0, name, centre, outline);

    private static Sprite CutTexture(Texture2D texture, int originalWidth, string name, Vector2 centre,
        params Vector2[] outline)
    {
        if (originalWidth > 0)
        {
            float scale = (float)texture.width / originalWidth;
            centre *= scale;
            for (int i = 0; i < outline.Length; i++)
            {
                outline[i] *= scale;
            }
        }
        var min = centre;
        var max = centre;
        foreach (var point in outline)
        {
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        // Silhouettes are traced from the top left. Sprite mesh vertices start at the bottom left.
        Vector2 Vertex(Vector2 point) => new(point.x - min.x, max.y - point.y);
        var bounds = new Rect(min.x, texture.height - max.y, max.x - min.x, max.y - min.y);
        var sprite = Sprite.Create(texture, bounds, Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        var vertices = new Vector2[outline.Length + 1];
        var triangles = new ushort[outline.Length * 3];
        vertices[0] = Vertex(centre);
        for (int i = 0; i < outline.Length; i++)
        {
            vertices[i + 1] = Vertex(outline[i]);
            triangles[3 * i + 1] = (ushort)((i + 1) % outline.Length + 1);
            triangles[3 * i + 2] = (ushort)(i + 1);
        }
        sprite.OverrideGeometry(vertices, triangles);
        sprite.name = name;
        return sprite;
    }

    private static Sprite Draw(bool bone)
    {
        const int width = 112;
        int height = bone ? 44 : width;
        var pixels = new Color32[width * height];
        var ink = new Color32(35, 22, 18, 255);
        var shadow = new Color32(190, 115, 49, 255);
        var ivory = new Color32(255, 231, 169, 255);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - width * 0.5f);
                float dy = y + 0.5f - height * 0.5f;
                int index = y * width + x;
                if (bone)
                {
                    float tip = new Vector2(dx - 41f, Mathf.Abs(dy) - 8f).magnitude - 13f;
                    float edge = Mathf.Min(tip, Mathf.Max(dx - 40f, Mathf.Abs(dy) - 10f));
                    if (edge < 0f)
                    {
                        pixels[index] = edge > -4f ? ink : dy < 0 && edge > -8f ? shadow : ivory;
                    }
                }
                else if (Mathf.Sqrt(dx) + Mathf.Sqrt(Mathf.Abs(dy)) < 7.5f)
                {
                    pixels[index] = Color.white;
                }
            }
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * 0.5f,
            100, 0, SpriteMeshType.FullRect);
        texture.Apply(false, true);
        sprite.name = bone ? "Bone" : "Spark";
        return sprite;
    }
}
