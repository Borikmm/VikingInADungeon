using UnityEngine;

// The neighbouring flat-top hexes share the corners of their rectangular UI bounds.
internal sealed class HubHex : MonoBehaviour, ICanvasRaycastFilter
{
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        var tile = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(tile, screenPoint, eventCamera, out var point))
        {
            return false;
        }
        var bounds = tile.rect;
        return 2 * Mathf.Abs(point.x / bounds.width) + Mathf.Abs(point.y / bounds.height) <= 1;
    }
}
