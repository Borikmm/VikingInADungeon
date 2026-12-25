using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

internal sealed class TaskHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    internal RectTransform Target;

    public void OnPointerEnter(PointerEventData eventData) => Highlight(1.09f);
    public void OnPointerExit(PointerEventData eventData) => Highlight(1f);

    private void Highlight(float scale)
    {
        Target.DOKill();
        Target.DOScale(scale, .13f).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
    }

    private void OnDisable()
    {
        if (Target)
        {
            Target.localScale = Vector3.one;
        }
    }
}
