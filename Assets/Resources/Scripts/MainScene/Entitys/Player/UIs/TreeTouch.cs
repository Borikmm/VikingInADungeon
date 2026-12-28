using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Observe the standard Button. Its release and drag handling remains the only source of clicks.
internal sealed class TreeTouch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    private Graphic[] _graphics;
    private SagaFocus _outline;
    private bool _inside;
    private bool _pressed;

    internal static Button Bind(RectTransform target, UnityAction click)
    {
        var button = HubUi.Bind(target, click);
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        var touch = target.gameObject.AddComponent<TreeTouch>();
        touch._graphics = target.GetComponentsInChildren<Graphic>(true);
        return button;
    }

    private void Paint()
    {
        float gain = _inside ? _pressed ? 1.35f : 1.16f : 1;
        foreach (var graphic in _graphics)
        {
            graphic.canvasRenderer.SetColor(new Color(gain, gain, gain, 1));
        }
    }

    public void OnPointerEnter(PointerEventData data)
    {
        _inside = !data.dragging;
        Paint();
    }

    public void OnPointerExit(PointerEventData data)
    {
        _inside = false;
        Paint();
    }

    public void OnPointerDown(PointerEventData data)
    {
        _pressed = data.button == PointerEventData.InputButton.Left;
        Paint();
    }

    public void OnPointerUp(PointerEventData data)
    {
        _pressed = false;
        Paint();
    }

    public void OnSelect(BaseEventData data)
    {
        if (data is PointerEventData)
        {
            return;
        }
        if (!_outline)
        {
            _outline = SagaFocus.Create(transform);
            _outline.rectTransform.sizeDelta = new Vector2(8, 8);
        }
        _outline.enabled = true;
        GetComponentInParent<TreeScroll>()?.Reveal((RectTransform)transform);
    }

    public void OnDeselect(BaseEventData data)
    {
        if (_outline)
        {
            _outline.enabled = false;
        }
    }
}
