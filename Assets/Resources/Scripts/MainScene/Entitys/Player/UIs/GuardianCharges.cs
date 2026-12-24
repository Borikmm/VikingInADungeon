using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class GuardianCharges
{
    private readonly TMP_Text _pickup;
    private readonly Image _fallen;
    private readonly Image[] _knots = new Image[2];
    private readonly List<(Image socket, Image shield)> _slots = new();
    private int _ready = -1;

    public GuardianCharges(TMP_Text pickup)
    {
        _pickup = pickup;
        Transform row = pickup.transform.parent;
        _fallen = row.GetChild(0).GetComponent<Image>();
        for (int i = 0; i < _knots.Length; i++)
        {
            _knots[i] = SagaHud.Image(row, "Knot", SagaArt.Insignia(0));
            SagaHud.Place(_knots[i].transform, .5f, .5f, 35, 35, i == 0 ? -117 : 117);
        }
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

        float pitch = Mathf.Min(110, 202f / Mathf.Max(capacity, 1));
        float size = Mathf.Min(height * .78f, pitch - 3);
        foreach (var knot in _knots)
        {
            knot.enabled = ready > 0;
        }
        for (int i = 0; i < _slots.Count; i++)
        {
            var (socket, shield) = _slots[i];
            socket.gameObject.SetActive(i < capacity);
            socket.enabled = ready > 0;
            float offset = (i - (capacity - 1) * .5f) * pitch;
            SagaHud.Place(socket.transform, .5f, .5f, size, size, offset);

            // Layout may refresh during a hit. Only animate a change of charge.
            shield.rectTransform.sizeDelta = new Vector2(size, size);
            if ((i < ready) != (i < _ready))
            {
                Animate(shield, i < ready);
            }
        }
        if (_ready != ready)
        {
            _fallen.enabled = _pickup.enabled = ready == 0;
            if (ready == 0)
            {
                _fallen.CrossFadeAlpha(0, 0, false);
                _pickup.CrossFadeAlpha(0, 0, false);
                _fallen.CrossFadeAlpha(1, .32f, false);
                _pickup.CrossFadeAlpha(1, .32f, false);
            }
            _ready = ready;
        }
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
