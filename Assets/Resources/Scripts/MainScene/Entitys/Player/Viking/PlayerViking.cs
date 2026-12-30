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
    }

    public void AddRagePerKill()
    {
        _vikingUIManager.AddRagePerKill();
    }

    public void CleanWeapon()
    {
        _model.ResetWeapon();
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


    public void RefreshPath()
    {
        SagaArt.FitViking(_spriteRenderer, Build.Path, IsTutor);
        _portrait.sprite = IsTutor ? SagaArt.VikingPortrait(Build.Path)
            : HubArt.Portrait(Build.Path, false, Expedition.Skin?.Tier ?? 0);
        // A path may be chosen while the axe is still on the last enemy's tile.
        if (Model.IsHaveWeapon && _vikingUIManager.WeaponNow)
        {
            PlaceAxeInHand(_vikingUIManager.WeaponNow);
        }
    }

    private void PlaceAxeInHand(SpriteRenderer axe)
    {
        var offset = IsTutor ? SagaArt.AxeOffset(Build.Path)
            : HubArt.AxeOffset(Build.Path, Expedition.Skin?.Tier ?? 0);
        axe.sortingOrder = SagaArt.VikingOrder - 1;
        axe.transform.SetPositionAndRotation(transform.position + offset, HubArt.HeldAngle);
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
        var renderer = axe.GetComponent<SpriteRenderer>();
        renderer.enabled = true;
        axe.transform.SetParent(transform);
        PlaceAxeInHand(renderer);
        _vikingUIManager.SetImageWeapon(renderer);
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
        RefreshPath();
    }


    public void OnRangeAttack()
    {
        _vikingUIManager.RefreshThrow();
    }


    public async UniTask RadiusAttackAnimation(Vector2 target, System.Action onImpact = null)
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

        await DOTween.Sequence().SetLink(gameObject)
            .Append(playerTransform.DOMove(backPlayerPos, .08f))
            .Append(weaponTransform.DOPath(new[] { leftWeaponPos, rightWeaponPos, endWeaponPos },
                .16f, PathType.CatmullRom).SetEase(Ease.OutQuad))
            .Join(playerTransform.DOMove(forwardPlayerPos, .16f))
            .AppendCallback(() =>
            {
                BootStrap.MusicManager.PlaySound("Punch");
                onImpact?.Invoke();
            })
            .Append(playerTransform.DOMove(startPlayerPos, .15f))
            .Join(weaponTransform.DOMove(startWeaponPos, .15f))
            .OnComplete(() => weaponTransform.position = startWeaponPos)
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
