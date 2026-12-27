using DG.Tweening;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class PickupEffect
{
    private static readonly Sprite[] CratePieces = new Sprite[4];
    private static readonly Sprite[] BarrelPieces = new Sprite[4];
    private static readonly Sprite[] IcePieces = new Sprite[4];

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
        bool ice = view.sprite == FieldArt.Ice;
        var root = Root(cell, ice ? "Ice shatter" : "Broken crate");
        root.position = view.transform.position;
        var crate = view.sprite;
        var area = crate.rect;
        var half = area.size * 0.5f;
        var size = view.bounds.extents;
        var pieces = ice ? IcePieces : crate == FieldArt.Barrel ? BarrelPieces : CratePieces;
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

    private static Vector3 HintPosition(Map map, MapCell origin, float width)
    {
        var centre = origin.transform.position;
        var first = map.GetCellWithXY(0, 0).transform.position;
        var last = map.GetCellWithXY(map.Model.X - 1, map.Model.Y - 1).transform.position;
        bool overHero = origin.EntityInside is Player;
        // Incoming damage numbers stack and rise directly above the hero.
        float side = width * .5f + (overHero ? 1.85f : .78f);
        Vector3 best = centre;
        float bestScore = float.MaxValue;
        // Prefer a nearby gap, leaving the chain itself and every adjacent combatant exposed.
        foreach (float dx in new[] { 0f, side, -side })
        {
            foreach (float dy in new[] { 0f, 1.12f, -1.12f, 2.16f, -2.16f })
            {
                var point = centre + new Vector3(dx, dy);
                if (dx == 0 && (dy == 0 || overHero && dy > 0) || point.x < first.x + width * .5f - .5f ||
                    point.x > last.x - width * .5f + .5f || point.y < first.y || point.y > last.y)
                {
                    continue;
                }
                float score = dx * dx + dy * dy;
                foreach (var cell in map.Model.NumberDictMapCells.Values)
                {
                    var offset = cell.transform.position - point;
                    if (cell == origin || Mathf.Abs(offset.x) > width * .5f + .6f || Mathf.Abs(offset.y) > 1.16f)
                    {
                        continue;
                    }
                    if (cell.EntityInside || cell.HasAlly)
                    {
                        score += 100f;
                    }
                    else if (cell.Fixture || cell.Pickup || cell.DroppedShield || cell.AvoidIce)
                    {
                        score += 15f;
                    }
                }
                if (score < bestScore)
                {
                    bestScore = score;
                    best = point;
                }
            }
        }
        return best;
    }

    public static void Label(MapCell cell, Sprite icon, string title, Map avoidActors = null)
    {
        bool wide = avoidActors;
        float width = wide ? 3.7f : 2.67f;
        float height = wide ? .88f : .64f;
        var root = Root(cell, "Loot label");
        root.position = wide ? HintPosition(avoidActors, cell, width) :
            cell.transform.position + Vector3.up * (cell.Y >= 6 ? -.77f : 1.05f);
        Place(root, SagaArt.Frame(1), width, height, 90);
        Place(root, icon, .46f, .46f, 91).transform.localPosition = Vector3.left * (width * .5f - .48f);
        var text = new GameObject("Bonus", typeof(RectTransform)).AddComponent<TextMeshPro>();
        text.transform.SetParent(root, false);
        text.rectTransform.sizeDelta = new Vector2(width - 1.04f, height - .18f);
        text.transform.localPosition = Vector3.right * .24f;
        text.font = SagaHud.Font;
        text.fontSize = 3.5f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 2.2f;
        text.fontSizeMax = 3.5f;
        text.textWrappingMode = wide ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Midline;
        text.color = new Color32(255, 235, 181, 255);
        text.sortingOrder = 92;
        text.text = title;
        var size = root.localScale;
        root.localScale = Vector3.zero;
        DOTween.Sequence().SetLink(root.gameObject, LinkBehaviour.KillOnDisable)
            .Append(root.DOScale(size, .14f).SetEase(wide ? Ease.OutQuad : Ease.OutBack))
            .AppendInterval(wide ? 1.35f : .65f)
            .Append(root.DOScale(Vector3.zero, .14f).SetEase(Ease.InQuad))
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
