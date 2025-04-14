

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EffectsReloadingManager : MonoBehaviour
{
    [SerializeField] GameObject _grid;

    [SerializeField] private List<EffectReload> _effects = new();

    public void OpenReloadEffect(string name)
    {
        var effect = _effects.Where(a => a.Name == name).FirstOrDefault();

        if (effect != null)
        {
            effect.gameObject.SetActive(true);
            Debug.LogWarning(SpeedManager.ColIterForDouble);
            effect.Init(SpeedManager.ColIterForDouble);
            effect.OnReload();
        }
        else
        {
            Debug.LogWarning($"Такого эффекта перезарядки нету! {name}");
        }

    }

    public void CloseReloadEffect(string name)
    {
        var effect = _effects.Where(a => a.Name == name).FirstOrDefault();
        if (effect != null)
        {
            effect.gameObject.SetActive(false);
        }
    }
}

