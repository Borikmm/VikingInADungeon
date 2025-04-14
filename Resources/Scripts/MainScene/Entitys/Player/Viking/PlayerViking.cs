
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;



/// <summary>
/// Викинг. Умеет пользоваться топором
/// </summary>
public class PlayerViking : Player
{


    private VikingUIManager _vikingUIManager;

    private AxeThrow _startWeapon;

    public VikingKillerService KillerService;


    private bool _obraktamode = false;

    public void SpawnRageBar()
    {
        _vikingUIManager.SpawnRageBar(this);
    }


    public async override UniTask GetDamage(int damage, BaseEntity whoAttacked)
    {
        if (_obraktamode)
        {
            whoAttacked.GetDamage(damage + 10, this);
        }
        await base.GetDamage(damage, whoAttacked);
    }

    public async override UniTask<bool> GetDamage(int damage)
    {
        await base.GetDamage(damage);
        return false;
    }


    public void SetObratkaMode(bool state)
    {
        _obraktamode = state;
    }

    public void KillEnemy()
    {
        _vikingUIManager.KillEnemy();
    }

    public void AddRagePerKill()
    {
        _vikingUIManager.AddRagePerKill();
    }

    public void CleanWeapon()
    {
        _vikingUIManager.CleanWeapon();
    }


    protected override void InitUIManager()
    {
        _UIManager = _playerUI.GetComponent<VikingUIManager>();

        _vikingUIManager = (VikingUIManager)_UIManager;

        _vikingUIManager.Init(_startWeapon);


        SetClicks();
        SetStartWeapon();
    }

    protected override void NextIter()
    {
        if (KillerService.KillTimerSpeed.IsAction)
        {
            EffectsManager.RunEffect("KillerMove");

            KillerService.KillTimerSpeed.ResetAction();
            return;
        }

        base.NextIter();
    }

    public override void Move(MapCell target)
    {
        // Сообщаем моду ближней атаки что мы изменили местоположение
        ((PlayerVikingModsManager)_modsManager).PlayerAttackMode.AChangeOldCell.Invoke();
    }

    public override void InitPlayer()
    {
        KillerService = new VikingKillerService(this);
        // Получаем стартовый топор
        _startWeapon = GetComponentInChildren<AxeThrow>();
        base.InitPlayer();
    }

    public override void OnEvent(ChangePlayerMode @event)
    {
        _vikingUIManager.HiddenWeapon();
        base.OnEvent(@event);
    }

    /// <summary>
    /// Устанавливаем клики на UI buttons
    /// </summary>
    private void SetClicks()
    {
        // Meele
        _vikingUIManager.MeeleAttackButton.onClick.AddListener(
        () =>
        {
            if (CanAction)
            {
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.SwordAttack));
                _vikingUIManager.SeeWeapon();
            }

        });

        // Range
        _vikingUIManager.RangeAttackButton.onClick.AddListener(
        () =>
        {
            if (CanAction)
            {
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.RangeAttack));
                _vikingUIManager.SeeWeapon();
            }
        });
    }

    protected override void InitModsManager()
    {
        _modsManager = new PlayerVikingModsManager(Map, this, _model, _vikingUIManager, _startWeapon.gameObject);
    }


    public void SetAxe(AxeThrow axe)
    {
        _model.SetWeapon(axe);

        axe.transform.SetParent(transform);
        axe.transform.localPosition = Vector3.zero;
        axe.transform.rotation = Quaternion.identity;
        _vikingUIManager.SetImageWeapon(axe.gameObject.GetComponent<SpriteRenderer>());
    }

    protected override void SetStartWeapon()
    {
        _vikingUIManager.SetImageWeapon(_startWeapon.gameObject.GetComponent<SpriteRenderer>());
    }

    protected override void InitModel()
    {
        _model = new VikingModel();


        _startWeapon.Init(_model.RangeAttack);
    }

    // По хорошему вообще надо сделать класс игрока тестового. Тогда все будет классно
    public override void SetIsTutor()
    {
        _vikingUIManager.MeeleAttackButton.gameObject.SetActive(false);
        base.SetIsTutor();
    }


    public void OnnMellieButton()
    {
        _vikingUIManager.MeeleAttackButton.gameObject.SetActive(true);
    }

    public override void ResetPlayer()
    {
        _vikingUIManager.Init(_startWeapon);
        base.ResetPlayer();
    }


    public void OnRangeAttack()
    {
        _vikingUIManager.RangeAttackButton.gameObject.SetActive(true);
    }

}

