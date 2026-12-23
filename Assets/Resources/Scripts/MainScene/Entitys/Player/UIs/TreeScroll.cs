using DG.Tweening;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class TreeScroll : ScrollRect
{
    private Tween _jump;

    internal void Jump(bool common)
    {
        _jump?.Kill();
        StopMovement();
        _jump = DOTween.To(() => verticalNormalizedPosition, value => verticalNormalizedPosition = value,
            common ? 0f : 1f, .34f).SetEase(Ease.InOutSine).SetLink(gameObject);
    }

    public override void OnBeginDrag(PointerEventData eventData)
    {
        _jump?.Kill();
        base.OnBeginDrag(eventData);
    }

    public override void OnScroll(PointerEventData data)
    {
        _jump?.Kill();
        base.OnScroll(data);
    }
}
