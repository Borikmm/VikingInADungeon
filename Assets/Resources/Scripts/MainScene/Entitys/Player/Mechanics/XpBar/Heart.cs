
using UnityEngine;
using UnityEngine.UI;

public class Heart : MonoBehaviour
{

    [SerializeField] private Image _filledSprite;


    private int _hpMax;

    private int _hpNow;

    /// <summary>
    /// 
    /// </summary>
    /// <returns>False если надо удалить</returns>
    public bool GetDamage()
    {
        _hpNow -= 1;


        if (_hpNow == 0 )
        {
            return false;
        }
        else
        {
            ChangeImage();
            return true;
        }
    }

    /// <summary>
    /// Меняем иконку Heart
    /// </summary>
    private void ChangeImage()
    {
        _filledSprite.fillAmount = (float)(_hpNow-1) / (float)(_hpMax-1);
    }

    public void ResetHeart(int col)
    {
        _hpMax = col;

        if (_hpMax > 1)
        {
            _filledSprite.fillAmount = 1f;
        }
        else
        {
            _filledSprite.fillAmount = 0f;
        }

        ResetXp();
    }

    public void Init()
    {
        
    }

    public void ResetXp()
    {
        _hpNow = _hpMax;
    }


}

