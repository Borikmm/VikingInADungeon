using DG.Tweening;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class PickupEffect
{
    private static readonly Sprite[] CratePieces = new Sprite[4];
    private static readonly Sprite[] BarrelPieces = new Sprite[4];

    private static Transform Root(MapCell cell, string name)
    {
        var root = new GameObject(name).transform;
        root.position = cell.transform.position;
        root.SetParent(cell.transform, true);
        return root;
    }

    private static SpriteRenderer Place(Transform parent, Sprite sprite, float width, float height, int order)
    {
        var view = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        view.transform.SetParent(parent, false);
        SagaArt.Fit(view, sprite, width, height, order);
        return view;
    }

    public static void Scatter(MapCell cell, SpriteRenderer view)
    {
        var root = Root(cell, "Broken crate");
        root.position = view.transform.position;
        var crate = view.sprite;
        var area = crate.rect;
        var half = area.size * 0.5f;
        var size = view.bounds.extents;
        var pieces = crate == FieldArt.Barrel ? BarrelPieces : CratePieces;
        var parts = new Transform[pieces.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!pieces[i])
            {
                var point = area.position + new Vector2(i % 2 * half.x, i / 2 * half.y);
                pieces[i] = Sprite.Create(crate.texture, new Rect(point, half), Vector2.one * 0.5f, 100, 0,
                    SpriteMeshType.FullRect);
            }
            parts[i] = Place(root, pieces[i], size.x, size.y, 70).transform;
        }
        Vector3 scale = parts[0].localScale;
        void Animate(float t)
        {
            if (!root)
            {
                return;
            }
            for (int i = 0; i < parts.Length; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                bool upper = i >= 2;
                float x = size.x * 0.5f + (upper ? 0.3f : 0.22f) * t;
                float y = size.y * (upper ? 0.5f : -0.5f) + (upper ? 0.9f : 0.4f) * t * (1 - t) - 0.23f * t;
                parts[i].localPosition = new Vector3(x * side, y);
                parts[i].localRotation = Quaternion.Euler(0, 0, side * t * (upper ? -162 : 117));
                parts[i].localScale = scale * (1f - t * t);
            }
        }
        Animate(0);
        DOVirtual.Float(0, 1, 0.38f, Animate).SetEase(Ease.Linear)
            .SetLink(root.gameObject, LinkBehaviour.KillOnDisable).OnKill(() => Clear(root));
    }

    public static void Label(MapCell cell, Sprite icon, string title)
    {
        var root = Root(cell, "Loot label");
        float y = cell.Y >= 6 ? -0.77f : 1.05f;
        root.position += Vector3.up * y;
        Place(root, SagaArt.Frame(1), 2.67f, 0.64f, 90);
        Place(root, icon, 0.46f, 0.46f, 91).transform.localPosition = Vector3.left * 0.86f;
        var text = new GameObject("Bonus", typeof(RectTransform)).AddComponent<TextMeshPro>();
        text.transform.SetParent(root, false);
        text.rectTransform.sizeDelta = new Vector2(1.63f, 0.46f);
        text.transform.localPosition = Vector3.right * 0.24f;
        text.font = SagaHud.Font;
        text.fontSize = 3.5f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 2.2f;
        text.fontSizeMax = 3.5f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Midline;
        text.color = new Color32(255, 235, 181, 255);
        text.sortingOrder = 92;
        text.text = title;
        var size = root.localScale;
        root.localScale = Vector3.zero;
        DOTween.Sequence().SetLink(root.gameObject, LinkBehaviour.KillOnDisable)
            .Append(root.DOScale(size, 0.14f).SetEase(Ease.OutBack))
            .AppendInterval(0.65f)
            .Append(root.DOScale(Vector3.zero, 0.14f).SetEase(Ease.InQuad))
            .OnKill(() => Clear(root));
    }

    private static void Clear(Transform root)
    {
        if (root)
        {
            Object.Destroy(root.gameObject);
        }
    }
}
