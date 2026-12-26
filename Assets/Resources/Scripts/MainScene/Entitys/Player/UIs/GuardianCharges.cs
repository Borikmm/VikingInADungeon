using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

internal sealed class GuardianCharges
{
    private readonly TMP_Text _pickup;
    private readonly List<(Image socket, Image shield)> _slots = new();
    private int _ready = -1;

    public GuardianCharges(TMP_Text pickup)
    {
        _pickup = pickup;
        Transform row = pickup.transform.parent;
        row.GetChild(0).gameObject.SetActive(false);
        row.GetComponent<Image>().raycastTarget = true;
        row.gameObject.AddComponent<ShieldHint>();
        pickup.text = DataBook.Text("QuestPanel.04", "Щит");
        SagaHud.Place(row, 0, 1, 309, 86, 171, -394);
        SagaHud.Place(pickup.transform, .5f, .5f, 98, 65, -81);
    }

    public void Display(int capacity, int ready, float height)
    {
        while (_slots.Count < capacity)
        {
            var socket = SagaHud.Image(_pickup.transform.parent, "Socket" + _slots.Count, TreeArt.Ring(false, false));
            var shield = SagaHud.Image(socket.transform, "Charge", GuardianShield.Icon);
            shield.useSpriteMesh = true;
            shield.gameObject.SetActive(false);
            _slots.Add((socket, shield));
        }

        float pitch = Mathf.Min(110, 160f / Mathf.Max(capacity, 1));
        float size = Mathf.Min(height * .78f, pitch - 3);
        for (int i = 0; i < _slots.Count; i++)
        {
            var (socket, shield) = _slots[i];
            socket.gameObject.SetActive(i < capacity);
            float offset = 48 + (i - (capacity - 1) * .5f) * pitch;
            SagaHud.Place(socket.transform, .5f, .5f, size, size, offset);

            // Layout may refresh during a hit. Only animate a change of charge.
            shield.rectTransform.sizeDelta = new Vector2(size, size);
            if ((i < ready) != (i < _ready))
            {
                Animate(shield, i < ready);
            }
        }
        _ready = ready;
    }

    private static void Animate(Image shield, bool restored)
    {
        var rect = shield.rectTransform;
        rect.DOKill();
        shield.gameObject.SetActive(true);
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        shield.color = Color.white;
        var motion = DOTween.Sequence().SetTarget(rect).SetLink(shield.gameObject);
        if (restored)
        {
            rect.localScale = Vector3.one * .35f;
            motion.Append(rect.DOScale(1, .3f).SetEase(Ease.OutBack));
            return;
        }

        motion.Append(rect.DOScale(1.13f, .07f))
            .Append(rect.DOAnchorPos(new Vector2(12, -33), .22f).SetEase(Ease.InQuad))
            .Join(rect.DOLocalRotate(new Vector3(0, 0, -90), .22f))
            .Join(rect.DOScale(.48f, .22f))
            .Join(shield.DOFade(0, .22f).SetEase(Ease.InQuad))
            .OnComplete(() => shield.gameObject.SetActive(false));
    }
}

internal sealed class ShieldHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Image _note;
    public void OnPointerEnter(PointerEventData data)
    {
        if (_note) return;
        var canvas = GetComponent<Image>().canvas;
        _note = SagaHud.Image(canvas.transform, "ShieldHint", null);
        _note.color = new Color32(4, 22, 26, 250);
        SagaHud.Place(_note.transform, 0, 1, 408, 88, 548, -394);
        SagaHud.GoldBorder(_note.rectTransform);
        var label = SagaHud.Text(_note.transform, DataBook.Text("Shield.Hint", "Блокирует один удар."), 32);
        LessonCard.Readable(label, 32);
        SagaHud.Place(label.transform, .5f, .5f, 386, 64);
    }

    public void OnPointerExit(PointerEventData data) => OnDisable();

    private void OnDisable()
    {
        if (!_note) return;
        _note.gameObject.SetActive(false);
        Destroy(_note.gameObject);
        _note = null;
    }
}
