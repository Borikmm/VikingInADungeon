using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class VikingUIManager : PlayerUIManager
{
    [SerializeField] private Sprite _hollowWeaponSprite;


    // <summary>
    // Текст количества убийств
    // </summary>
    //[SerializeField] private TMP_Text _killedEnemys;

    /// <summary>
    /// Префаб rage bar
    /// </summary>
    [SerializeField] private GameObject _rageBarPrefub;


    /// <summary>
    /// Скрипт который управляет топором
    /// </summary>
    private AxeThrow _axeThrow;


    private RageBar _rageBar;


    public Button MeeleAttackButton;
    public Button RangeAttackButton;

    public void Init(AxeThrow axe)
    {
        _axeThrow = axe;
        RefreshThrow();
    }

    public void RefreshThrow()
    {
        RangeAttackButton.gameObject.SetActive(AchievementsManager.Instance.CheckReward("AxeRangeAttack"));
    }


    public void SetImageWeapon(SpriteRenderer weapon)
    {
        _currentWeapon = weapon;
        _nowWeaponImage.sprite = weapon.sprite;
    }


    public void DestroyRageBar()
    {
        if (_rageBar != null)
        {
            Destroy(_rageBar.gameObject);
            _rageBar = null;
        }
    }

    public void SpawnRageBar(PlayerViking player)
    {
        if (_rageBar == null)
        {
            var bar = Instantiate(_rageBarPrefub);
            bar.transform.SetParent(transform, false);
            _rageBar = bar.GetComponent<RageBar>();
            _rageBar.Init(player);
        }
    }


    public void KillEnemy()
    {
        // Добавляем в счетчик убийств
        //_killedEnemys.text = (Convert.ToInt16(_killedEnemys.text) + 1).ToString();

        // Добавляем ярости
        AddRage();
    }

    public void AddRage()
    {
        if (_rageBar != null)
            _rageBar.AddRage();
    }

    public void CleanWeapon()
    {
        _currentWeapon = null;
        _nowWeaponImage.sprite = _hollowWeaponSprite;
    }

    public async UniTask<float> DropAxe(Vector3 target)
    {
        if (_currentWeapon != null)
        {
            SeeWeapon();
            CleanWeapon();
            return await _axeThrow.ThrowAxe(target);
        }
        return 0;
    }




    public void SeeWeapon()
    {
        if (_currentWeapon != null)
        {
            _currentWeapon.enabled = true;
        }
    }

    public void HiddenWeapon()
    {
        if ( _currentWeapon != null )
        {
            _currentWeapon.enabled = false;
        }
        
    }

    public void AddRagePerKill()
    {
        _rageBar.RagePerKill += 1;
    }
}

