using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Викинг. Умеет пользоваться топором
/// </summary>
public class PlayerViking : Player
{
    // Настройки для атаки с радиусом
    [SerializeField] private float _anim1;
    [SerializeField] private float _anim2;
    [SerializeField] private float _anim3;
    [SerializeField] private float _anim4;
    [SerializeField] private float _anim7;
    [Header("--------------")]


    private VikingUIManager _vikingUIManager;

    private AxeThrow _startWeapon;

    public VikingKillerService KillerService { get; private set; }


    private bool _obraktamode = false;

    public Button MilleeButton => _vikingUIManager.MeeleAttackButton;


    public void SpawnRageBar()
    {
        _vikingUIManager.SpawnRageBar(this);
    }

    public void DestroySpawnRageBar()
    {
        _vikingUIManager.DestroyRageBar();
    }


    public async override UniTask GetDamage(int damage, BaseEntity whoAttacked)
    {
        if (_obraktamode)
        {
            await whoAttacked.GetDamage(damage + 10, this);
        }
        await base.GetDamage(damage, whoAttacked);
    }

    public async override UniTask<bool> GetDamage(int damage)
    {
        return await base.GetDamage(damage);
    }


    public void SetObratkaMode(bool state)
    {
        _obraktamode = state;
    }

    public void KillEnemy()
    {
        _vikingUIManager.KillEnemy();
        if (Build.Path == HeroPath.Berserker && XP > 0 && Model.IsHaveWeapon)
        {
            Heal(2);
        }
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
    }

    public override void InitPlayer()
    {
        KillerService = new VikingKillerService(this);
        // Получаем стартовый топор
        _startWeapon = GetComponentInChildren<AxeThrow>();
        _startWeapon.gameObject.GetComponent<SpriteRenderer>().enabled = false; 
        base.InitPlayer();
    }

    public override void OnEvent(ChangePlayerMode @event)
    {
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
        var cell = axe.GetComponentInParent<MapCell>();
        if (cell)
        {
            cell.RemoveObjectInside(axe.gameObject);
        }
        MSManager.PlayerAxe = null;
        _model.SetWeapon(axe);
        _model.RangeAttack = Build.Path == HeroPath.Thrower ? 2.4f : axe.RangeDistance;
        axe.GetComponent<SpriteRenderer>().enabled = true;

        axe.transform.SetParent(transform);
        axe.transform.position = transform.position + new Vector3(0.49f, 0.21f, 0);
        axe.transform.rotation = Quaternion.identity;
        _vikingUIManager.SetImageWeapon(axe.gameObject.GetComponent<SpriteRenderer>());
    }

    protected override void SetStartWeapon()
    {
        SetAxe(_startWeapon);
    }

    protected override void InitModel()
    {
        _model = new VikingModel();


        _startWeapon.Init(_model.RangeAttack);
    }

    // По хорошему вообще надо сделать класс игрока тестового. Тогда все будет классно
    public override void SetIsTutor()
    {
        _vikingUIManager.HiddenWeapon();
        _vikingUIManager.MeeleAttackButton.gameObject.SetActive(false);
        _vikingUIManager.RangeAttackButton.gameObject.SetActive(false);
        base.SetIsTutor();
    }


    public void OnnMellieButton()
    {
        _vikingUIManager.MeeleAttackButton.gameObject.SetActive(true);
    }

    public override void ResetPlayer()
    {
        DestroySpawnRageBar();
        _vikingUIManager.Init(_startWeapon);

        KillerService.Dis();

        base.ResetPlayer();
    }


    public void OnRangeAttack()
    {
        _vikingUIManager.RangeAttackButton.gameObject.SetActive(true);
    }


    public async UniTask RadiusAttackAnimation(Vector2 target)
    {
        Transform weaponTransform = _UIManager.WeaponNow.transform;
        Transform playerTransform = transform;


        // ?? Находим точку перед целью
        float stopDistance = 0.5f; // Регулируй, насколько раньше останавливаемся
        target = Vector2.MoveTowards(target, playerTransform.position, stopDistance);



        Vector3 attackDirection = (target - (Vector2)playerTransform.position).normalized;

        // ?? Позиции для анимации
        Vector3 startWeaponPos = weaponTransform.position;

        Vector3 leftWeaponPos = target + (Vector2)(attackDirection * _anim7) + new Vector2(_anim1, _anim2); // Чуть влево и вверх
        Vector3 rightWeaponPos = target + (Vector2)(attackDirection * _anim7) + new Vector2(_anim3, _anim4); // Чуть вправо и вниз

        Vector3 endWeaponPos = target - ((Vector2)(attackDirection * _anim7)); // Завершение удара

        Vector3 startPlayerPos = playerTransform.position;
        Vector3 backPlayerPos = startPlayerPos - attackDirection * 0.1f; // Отклонение назад
        Vector3 forwardPlayerPos = startPlayerPos + attackDirection * 0.1f; // Рывок вперёд

        // 1?? Игрок отклоняется назад
        await playerTransform
            .DOMove(backPlayerPos, 0.1f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();

        // 2?? Оружие летит по дуге к цели
        await weaponTransform
            .DOPath(new Vector3[] { leftWeaponPos, rightWeaponPos, endWeaponPos }, 0.2f, PathType.CatmullRom)
            .SetEase(Ease.OutQuad)
            .AsyncWaitForCompletion();

        // 3?? Игрок дёргается вперёд при ударе
        await playerTransform
            .DOMove(forwardPlayerPos, 0.05f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();

        // 4?? Возвращаем игрока в исходное положение
        await playerTransform
            .DOMove(startPlayerPos, 0.1f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();

        // 5?? Оружие возвращается в исходное положение
        await weaponTransform
            .DOMove(startWeaponPos, 0.1f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();
    }

    protected override void ChangeStartXP()
    {
        if (AchievementsManager.Instance.CheckAchievement("Stage5"))
        {
            _xp++;
        }
        if (AchievementsManager.Instance.CheckAchievement("Stage10"))
        {
            _xp++;
        }
    }
}
