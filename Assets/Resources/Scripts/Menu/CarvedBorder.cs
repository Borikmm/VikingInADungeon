using UnityEngine;
using UnityEngine.UI;

// A nine-slice would stretch the rune in the middle of the lower rail. Reserve its own strip.
public sealed class CarvedBorder : BaseMeshEffect
{
    private static readonly float[] Columns = { 0, 282, 325, 408, 451, 733 };
    private static readonly float[] Rows = { 0, 105, 689, 993 };

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || graphic is not Image image || !image.sprite || image.sprite.texture.name != "Cards")
        {
            return;
        }
        var rect = image.GetPixelAdjustedRect();
        var source = image.sprite.rect;
        var texture = image.sprite.texture;
        float scale = Mathf.Min(.82f, Mathf.Min(rect.width / source.width, rect.height / source.height));
        mesh.Clear();
        for (int j = 0; j < Rows.Length; j++)
        {
            float y = j < 2 ? rect.yMin + Rows[j] * scale : rect.yMax - (source.height - Rows[j]) * scale;
            for (int i = 0; i < Columns.Length; i++)
            {
                float x = i switch
                {
                    < 2 => rect.xMin + Columns[i] * scale,
                    < 4 => rect.center.x + (Columns[i] - source.width * .5f) * scale,
                    _ => rect.xMax - (source.width - Columns[i]) * scale
                };
                var uv = new Vector2((source.x + Columns[i]) / texture.width, (source.y + Rows[j]) / texture.height);
                int k = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, y), image.color, uv);
                if (i > 0 && j > 0)
                {
                    mesh.AddTriangle(k - Columns.Length - 1, k - 1, k);
                    mesh.AddTriangle(k - Columns.Length - 1, k, k - Columns.Length);
                }
            }
        }
    }
}
