using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Занимается контролем над UI. Сменяет картинки
/// </summary>
public abstract class PlayerUIManager : MonoBehaviour
{
    /// <summary>
    /// Image картинки оружия, которое сейчас стоит
    /// </summary>
    [SerializeField] protected Image _nowWeaponImage;

    public Image WeaponNowSprite => _nowWeaponImage;

    /// <summary>
    /// Обьект/спрайт оружия, которое сейчас стоит
    /// </summary>
    protected SpriteRenderer _currentWeapon;


    public SpriteRenderer WeaponNow => _currentWeapon;

    public PlayerUIManager()
    {

    }


    //public void SetImage

}

