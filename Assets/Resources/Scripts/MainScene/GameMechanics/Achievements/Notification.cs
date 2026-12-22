
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.ParticleSystem;

public class Notification : MonoBehaviour
{
    [SerializeField] private Image _sprite;
    [SerializeField] private TMP_Text _text;
    


    public void ShowNotification(Sprite sprite, string text)
    {
        _sprite.sprite = sprite;
        _text.text = text;

        Vector3 startPosition = transform.position; // Сохраняем начальную позицию

        Sequence sequence = DOTween.Sequence();

        // 1. Выезжает влево
        sequence.Append(transform.DOMove(startPosition + (Vector3.left * 4.3f), 1f)
            .SetEase(Ease.OutBack));

        // 2. Задержка 2 сек.
        sequence.AppendInterval(2f);

        // 3. Возвращаем на исходную позицию
        sequence.Append(transform.DOMove(startPosition, 1f)
            .SetEase(Ease.InBack));

        // Запускаем всю цепочку
        sequence.Play();
    }
}

