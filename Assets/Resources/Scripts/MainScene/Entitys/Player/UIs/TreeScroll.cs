using UnityEngine;
using UnityEngine.UI;

// The viewport encloses only the collection. Changing a description never resets its position.
internal sealed class TreeScroll : ScrollRect
{
    internal static RectTransform Create(RectTransform parent, int rows)
    {
        const float width = 1016;
        const float height = 497;
        var area = HubUi.Box(parent, "TreeScroll", 515, 275, width, height);
        if (rows <= 4)
        {
            return area;
        }

        SagaMenu.Art(area, null, true).color = Color.clear;
        area.gameObject.AddComponent<RectMask2D>();
        var strip = HubUi.Box(area, "Collection", width / 2, 0, width, height / 4 * rows);
        strip.pivot = new Vector2(.5f, 1);
        var scroll = area.gameObject.AddComponent<TreeScroll>();
        scroll.viewport = area;
        scroll.content = strip;
        scroll.horizontal = false;
        scroll.movementType = MovementType.Clamped;
        scroll.scrollSensitivity = 55;
        return strip;
    }

    internal void Reveal(RectTransform target)
    {
        StopMovement();
        var area = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, target);
        float offset = Mathf.Max(0, viewport.rect.yMin - area.min.y) - Mathf.Max(0, area.max.y - viewport.rect.yMax);
        var position = content.anchoredPosition;
        position.y = Mathf.Clamp(position.y + offset, 0, content.rect.height - viewport.rect.height);
        content.anchoredPosition = position;
    }
}
