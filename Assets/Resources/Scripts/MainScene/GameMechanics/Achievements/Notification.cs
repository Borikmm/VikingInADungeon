using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Notification : MonoBehaviour
{
    [SerializeField] private Image _sprite;
    [SerializeField] private TMP_Text _text;

    private CanvasGroup _group;
    private Sequence _current;

    private void Awake()
    {
        _group = gameObject.AddComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.alpha = 0;
        SagaHud.Place(transform, 0, 0.5f, 336, 230, 183, 0);
        var panel = transform.GetChild(0);
        SagaHud.Place(panel, 0.5f, 0.5f, 326, 210);
        var image = panel.GetComponent<Image>();
        if (image)
        {
            image.sprite = null;
            image.color = new Color32(4, 23, 24, 242);
        }
        foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            label.font = SagaHud.Font;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 21;
            label.fontSizeMax = 33;
            label.color = new Color32(255, 235, 190, 255);
            if (label == _text)
            {
                SagaHud.Place(label.transform, 0.5f, 0.5f, 302, 130, 0, -26);
            }
            else
            {
                label.color = new Color32(255, 181, 73, 255);
                label.text = "Выполнено!";
                SagaHud.Place(label.transform, 0.5f, 0.5f, 302, 50, 0, 65);
            }
        }
        _sprite.gameObject.SetActive(false);
    }

    public void ShowNotification(Sprite sprite, string text)
    {
        _current?.Kill();
        _text.text = text;
        _group.alpha = 0;
        _current = DOTween.Sequence().SetLink(gameObject)
            .Append(_group.DOFade(1, 0.16f))
            .AppendInterval(2.4f)
            .Append(_group.DOFade(0, 0.22f))
            .OnKill(() => { if (_group) _group.alpha = 0; });
    }
}
