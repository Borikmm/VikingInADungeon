using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

// Keep a single animated sprite. A shield hides more than the left forearm:
// the sleeve, cape, belt and boot underneath must come from the same outfit.
internal static class GuardianPose
{
    internal static Sprite WithoutShield(Sprite guard, Vector2 size, int tier)
    {
        var atlas = guard.texture;
        var frame = guard.rect;
        var vertices = new List<Vector2>();
        var uv = new List<Vector2>();
        var triangles = new List<ushort>();

        // Contours are rows (Y, left, right) from the top left of the original
        // guard frame. Sample the neighbouring figure, or mirror the far boot.
        void Patch(float offsetX, float direction, params (int y, int left, int right)[] rows)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                var (y, left, right) = rows[i];
                Row(i, y, left, right, y, offsetX + direction * left, offsetX + direction * right);
            }
        }

        void Row(int index, float y, float left, float right, float sourceY, float sourceLeft, float sourceRight)
        {
            int v = vertices.Count;
            Point(left, sourceLeft);
            Point(right, sourceRight);
            if (index == 0) return;
            triangles.Add((ushort)(v - 2));
            triangles.Add((ushort)(v - 1));
            triangles.Add((ushort)v);
            triangles.Add((ushort)v);
            triangles.Add((ushort)(v - 1));
            triangles.Add((ushort)(v + 1));

            void Point(float x, float u)
            {
                vertices.Add(new Vector2(x, size.y - y) / size * frame.size);
                var pixel = frame.position + new Vector2(u, size.y - sourceY) / size * frame.size;
                uv.Add(new Vector2(pixel.x / atlas.width, pixel.y / atlas.height));
            }
        }

        if (tier == 0)
        {
            // Blue trainee tunic, patched sleeve and fist of the unshielded trainee.
            Patch(513, -1, (175,116,261), (211,113,261), (242,156,261), (295,154,261),
                (306,138,261), (357,120,261), (407,86,261), (478,87,261));
            Patch(-1013, 1, (178,148,170), (195,91,177), (232,18,178), (260,27,178), (290,30,176),
                (310,25,196), (331,89,195), (345,110,184), (355,124,170), (364,146,162), (367,156,160));
            Patch(0, 1, (0,0,440), (184,0,440), (185,152,440), (191,159,440), (222,184,440),
                (246,202,440), (270,211,440), (341,224,440), (403,235,440), (478,240,440));
        }
        else if (tier == 2)
        {
            // The Jarl's other poses have differently coloured cloaks. Extend
            // the blue folds from the hem, then draw the steel vambrace over them.
            Row(0, 176, 127, 175, 439, 12, 132);
            Row(1, 202, 95, 205, 440, 11, 132);
            Row(2, 258, 62, 232, 441, 10, 132);
            Row(3, 318, 33, 210, 442, 9, 132);
            Row(4, 370, 18, 202, 443, 8, 132);
            Row(5, 445, 7, 178, 445, 7, 132);
            Patch(-1021, 1, (218,191,254), (224,169,262), (246,135,257), (259,129,269), (277,124,268),
                (310,134,277), (328,163,269), (350,178,284), (368,179,273), (392,158,262),
                (409,157,252), (411,174,252), (435,167,255), (441,156,250));
            Patch(0, 1, (0,0,487), (185,0,487), (192,135,487), (217,202,487), (235,241,487), (290,269,487),
                (353,264,487), (389,255,487), (411,222,487), (436,172,487), (441,137,487), (443,0,487), (490,0,487));
        }
        else if (tier < 0)
        {
            // The blue armour in the lesson has no counterpart on Paths.
            Patch(595, -1, (170,176,299), (214,171,299), (250,174,299), (286,235,299),
                (318,212,299), (333,187,299), (417,118,298), (489,112,298));
            Row(0, 124, 45, 165, 105, 45, 165);
            Row(1, 175, 43, 184, 145, 43, 184);
            Row(2, 216, 50, 207, 178, 50, 207);
            Row(3, 224, 88, 201, 184, 88, 201);
            Row(4, 233, 109, 187, 191, 109, 187);
            Patch(575, -1, (196,74,164), (220,66,178), (259,63,246), (300,64,245), (329,128,243));
            Patch(0, 1, (0,0,483), (175,0,483), (183,65,483), (186,140,483), (209,194,483),
                (228,231,483), (246,240,483), (270,256,483), (378,263,483), (489,265,483));
        }
        else
        {
            // These sets already include a complete matching pose. Register by
            // the axe hand so the grip stays fixed while the shield drops.
            var other = HubArt.Hero(HeroPath.None, false, tier).rect;
            var delta = HubArt.Palm(HeroPath.Guardian, tier) - HubArt.Palm(HeroPath.None, tier);
            var centre = frame.size * .5f + delta * frame.height;
            var origin = other.center - centre * (other.height / frame.height);
            var start = (origin - frame.position) / frame.size * size;
            var end = start + size * (other.height / frame.height);
            Row(0, 0, 0, size.x, size.y - end.y, start.x, end.x);
            Row(1, size.y, 0, size.x, size.y - start.y, start.x, end.x);
        }

        var pose = Sprite.Create(atlas, frame, Vector2.one * .5f, guard.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        pose.name = guard.name;
        pose.OverrideGeometry(vertices.ToArray(), triangles.ToArray());
        using var coordinates = new NativeArray<Vector2>(uv.ToArray(), Allocator.Temp);
        pose.SetVertexAttribute(VertexAttribute.TexCoord0, coordinates);
        return pose;
    }
}
