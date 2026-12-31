using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Менеджер эффектов. Может вызывать эфекты на экране
/// </summary>
public class EffectsManager : MonoBehaviour 
{
    [SerializeField] GameObject _effectObjectA;

    private static GameObject _effectObject; // Держатель для партиклов и спрайта

    private static ParticleSystem _particles;
    private static Image _objectForRotation;


    public List<BaseEffect> _effects = new();

    private static Dictionary<string, BaseEffect> _effectsDict = new();



    public static bool CanWinter = true;


    private void Start()
    {
        foreach (var effect in _effects)
        {
            if (!_effectsDict.ContainsKey(effect.Name))
                _effectsDict.Add(effect.Name, effect);
        }
        _effectObject = _effectObjectA;

        _particles = _effectObject.GetComponentInChildren<ParticleSystem>();
        _objectForRotation = _effectObject.GetComponentInChildren<Image>();

    }

    /// <summary>
    /// Эффект двойного хода
    /// </summary>
    public static void RunEffect(string name)
    {
        if (name == "Winter")
        {
            if (!CanWinter) return;
        }


        _effectObject.SetActive(true);

        _objectForRotation.sprite = _effectsDict[name].Sprite;
        var main = _particles.main;
        main.startColor = _effectsDict[name].Color;

        Sequence sequence = DOTween.Sequence();

        // 1. Увеличиваем спрайт (эффект появления)
        sequence.Append(_objectForRotation.transform.DOScale(new Vector3(5, 5, 5), 0.75f)
            .SetEase(Ease.OutBack));

        // 2. Вращение запускаем сразу вместе с увеличением
        sequence.Insert(0f, _objectForRotation.transform.DORotate(new Vector3(0, 180, 0), 0.5f, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear));

        // 3. После увеличения сразу уменьшаем обратно
        sequence.Append(_objectForRotation.transform.DOScale(new Vector3(1, 1, 1), 0.75f)
            .SetEase(Ease.InBack));

        // 2. Вращение запускаем сразу вместе с увеличением
        sequence.Join(_objectForRotation.transform.DORotate(new Vector3(0, 360, 0), 0.75f, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear));

        // 4. Запускаем партиклы и выполняем дополнительный код
        sequence.AppendCallback(() =>
        {
            _particles?.Play();
            _effectObject.SetActive(false);
            _objectForRotation.transform.rotation = Quaternion.identity;
        });

        // Запускаем всю цепочку
        sequence.Play();
    }


}
