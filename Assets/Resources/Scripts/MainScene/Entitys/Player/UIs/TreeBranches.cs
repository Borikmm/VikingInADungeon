using UnityEngine;

// Left half of each layout in Ash/Layout.json. The opposite curves are its exact reflection.
internal static class TreeBranches
{
    private static readonly (Vector2 Anchor, Rect Bounds)[] Archer =
    {
        (new Vector2(221, 249), new Rect(213, 157, 310, 217))
    };

    private static readonly (Vector2 Anchor, Rect Bounds)[] Viking =
    {
        (new Vector2(109, 141), new Rect(101, 133, 422, 141)),
        (new Vector2(327, 84), new Rect(319, 76, 204, 198)),
        (new Vector2(121, 344), new Rect(113, 252, 410, 122)),
        (new Vector2(337, 408), new Rect(329, 258, 194, 158))
    };

    internal static bool TryDraw(Transform map, TreeEntry[] nodes, out Vector2[] positions)
    {
        int count = nodes.Length;
        positions = new Vector2[count];
        if (count != 2 && count != 8)
        {
            return false;
        }
        var shape = count == 2 ? Archer : Viking;
        int columns = count == 2 ? 2 : 4;
        for (int i = 0; i < count; i++)
        {
            bool mirror = i % columns >= columns / 2;
            int index = mirror ? i / columns * columns + columns - 1 - i % columns : i;
            var (anchor, bounds) = shape[index / columns * (columns / 2) + index % columns];
            float x = bounds.center.x;
            if (mirror)
            {
                anchor.x = 1030 - anchor.x;
                x = 1030 - x;
            }
            positions[i] = anchor;
            string key = $"links/{count}/{index + 1:00}-";
            AshArt.Part(map, key + "wood", x, bounds.center.y, bounds.width, bounds.height, mirror);
            AshArt.Part(map, key + (nodes[i].Shown.Active ? "mint" : "amber"),
                x, bounds.center.y, bounds.width, bounds.height, mirror);
        }
        return true;
    }
}
