using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class VikingSeal : Graphic
{
    // Outer silhouette of the hero and axe on the 1672 × 941 menu illustration.
    private static readonly Vector2[] Contour =
    {
        new(0, 517), new(34, 499), new(55, 472), new(30, 468), new(20, 455),
        new(20, 443), new(39, 453), new(78, 427), new(75, 414), new(88, 406),
        new(148, 411), new(166, 408), new(135, 407), new(120, 397), new(136, 389),
        new(105, 383), new(90, 357), new(112, 355), new(88, 340), new(76, 310),
        new(102, 319), new(83, 293), new(79, 263), new(87, 255), new(123, 283),
        new(162, 300), new(165, 282), new(205, 273), new(211, 251), new(227, 241),
        new(252, 246), new(285, 234), new(295, 220), new(281, 204), new(295, 191),
        new(330, 179), new(372, 199), new(403, 230), new(431, 274), new(445, 322),
        new(444, 361), new(434, 390), new(410, 351), new(387, 332), new(359, 319),
        new(333, 318), new(353, 333), new(431, 416),
        new(460, 412), new(492, 426), new(519, 450), new(527, 477), new(522, 503),
        new(575, 550), new(580, 571), new(561, 600), new(536, 602), new(497, 566),
        new(507, 623), new(501, 653), new(493, 669), new(540, 758), new(561, 815),
        new(578, 889)
    };

    private ForgeHint _hint;

    internal static void Create(Transform buttons)
    {
        var area = SagaMenu.Place(SagaMenu.Create(buttons, "VikingSeal"));
        var seal = area.gameObject.AddComponent<VikingSeal>();
        seal.raycastTarget = false;
        var portrait = SagaMenu.Place(SagaMenu.Create(area, "VikingPortrait"), .064f, .34f, .238f, .635f);
        HubUi.Bind(portrait, () =>
        {
            if (seal._hint)
            {
                seal._hint.Hide();
                return;
            }
            seal._hint = ForgeHint.Open(portrait, "VikingHint", ForgeHint.Anchor.Lock);
            seal._hint.transform.SetParent(area, false);
            seal._hint.Closed += () => seal._hint = null;
            seal._hint.Describe(DataBook.Text("SagaMenu.15", "Викинг"), SagaArt.Portrait(0),
                DataBook.Text("VikingSeal.Hint", "Не терпит скучных подземелий. Если за дверью тихо, первым заходит топор."));
        });
    }

    protected override void OnDisable()
    {
        if (_hint) _hint.Hide();
        base.OnDisable();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        MenuOutline.Draw(mesh, rectTransform.rect, Contour);
    }
}

internal static class MenuOutline
{
    internal static void Draw(VertexHelper mesh, Rect rect, Vector2[] contour)
    {
        Vector2 Point(Vector2 p) => new(rect.xMin + p.x * rect.width / 1672, rect.yMax - p.y * rect.height / 941);
        float unit = rect.height / 941;
        if (unit <= 0) return;
        float phase = 0;
        for (int i = 1; i < contour.Length; i++)
        {
            Vector2 a = Point(contour[i - 1]);
            Vector2 delta = Point(contour[i]) - a;
            float length = delta.magnitude / unit;
            Vector2 tangent = delta.normalized * unit;
            Vector2 normal = Vector2.Perpendicular(tangent);
            for (float x = -phase; x < length; x += 24)
            {
                if (x + 14 <= 0) continue;
                var from = a + tangent * Mathf.Max(0, x);
                var to = a + tangent * Mathf.Min(length, x + 14);
                Strip(from, to, normal * 3.5f, new Color32(57, 27, 4, 225));
                Strip(from, to, normal * 1.8f, new Color32(255, 213, 106, 255));
            }
            phase = (phase + length) % 24;
        }

        void Strip(Vector2 from, Vector2 to, Vector2 n, Color32 tint)
        {
            int v = mesh.currentVertCount;
            mesh.AddVert(from - n, tint, Vector2.zero);
            mesh.AddVert(from + n, tint, Vector2.zero);
            mesh.AddVert(to + n, tint, Vector2.zero);
            mesh.AddVert(to - n, tint, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2);
            mesh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
