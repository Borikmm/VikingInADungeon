using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;



public enum PlayerMods
{
    Idle,
    Move,
    SwordAttack,
    RangeAttack,
    SpartaAttack
}


/// <summary>
/// Базовый класс игрока. Содержит инфу общую для всех игроков, а также функционал.
/// </summary>
public abstract class Player : BaseEntity, IEventReceiver<ChangePlayerMode>
{
    [SerializeField] private int _xpPlayer;

    [Header("--------------")]
    [SerializeField] private float _anim1;
    [SerializeField] private float _anim2;
    [SerializeField] private float _anim3;
    [SerializeField] private float _anim4;
    [SerializeField] private float _anim7;
    [Header("--------------")]

    // XP bar
    [SerializeField] GameObject _playerXPBarPrefub;
    protected GameObject _xpBar;
    protected XPBar _playerXPBar;


    // Control UI
    [SerializeField] protected GameObject _playerUI;

    protected PlayerUIManager _UIManager;

    // Менеджер режимов атаки
    protected PlayerModsManager _modsManager;


    // Модель игрока, которая содержит всякое
    protected PlayerModel _model;


    public PlayerModel Model => _model;

    // Canvas чтобы просто спавнить UI
    private Transform _canvas;


    // Механика скорости игрока и двойного хода
    private SpeedManager _speedManager;



    [HideInInspector] public PlayerSkillsManager SkillsManager;
    [HideInInspector] public EffectsReloadingManager EffectsReloadManager;



    public PlayerMode ModeNow => _modsManager.PlayerModeNow;



    public bool IsTutor = false;


    /// <summary>
    /// Переменная говорит, можно ли игроку сменять режим атаки сейчас
    /// </summary>
    public bool CanAction = true;


    public void RedrawMayBeMove()
    {
        _modsManager.RedrawModeAction();
    }


    public void InfinityAction()
    {
        try
        {
            _modsManager.InfinityAction();
        }
        catch
        {
            Debug.Log("Ошибка в _modsManager.InfinityAction(");
        }
    }


    public void SetArmorToHP(int value)
    {
        _model.Armor = value;
        _playerXPBar.Armor = value;
        _playerXPBar.SetHeartArmor(value);
    }

    public void DeleteUI()
    {
        Destroy(_playerUI);
    }


    public void AddSpeed(int col)
    {
        _speedManager.AddSpeed(col);

        _model.Speed = _speedManager.Speed;

        EffectsReloadManager.OpenReloadEffect("Winter");


    }

    public void AddDamage(int value)
    {
        _model.HandDamage += value;
        _model.BaseHandDamage += value;
        _model.RangeDamage += value;
    }

    public void AddAttackRange(int col)
    {
        _model.RadiusAttack += col;
    }

    public void ChangeArmor(int value)
    {
        _model.Armor += value;

        // Меняем армор у xpBar
        _playerXPBar.Armor = _model.Armor;
    }



    /// <summary>
    /// Когда игрок нажал на зеленую клетку, то отправляем ее текущему моду чтобы он ее обработал
    /// </summary>
    /// <param name="to"></param>
    public async UniTask ActionFromMode(MapCell to)
    {
        // Это событие нужно для сброса Ragemode
        BootStrap.EventBus.Raise(new NextIterAlways());


        await _modsManager.ModeNowAction(to);




        if (!_speedManager.CheckDoubleMove())
        {
            // Игрок сходил а значит пора закончить ход
            NextIter();
        }
        else
        {

            EffectsManager.RunEffect("Winter");

            ModeNow.ModeSeeCells();
        }

        

    }

    /// <summary>
    /// Ход игрока закончился, что делать
    /// </summary>
    protected virtual void NextIter()
    {
        BootStrap.EventBus.Raise(new NextIter());
    }


    public void RedrawModeAction()
    {
        _modsManager.RedrawModeAction();
    }

    protected override void Dead()
    {
        BootStrap.EventBus.Raise(new GameOver());
    }

    public virtual void SetIsTutor()
    {
        IsTutor = true;
    }

    public virtual void ResetPlayer()
    {
        _model.ResetModel();

        _playerXPBar.ResetInit();

        _xp = _xpPlayer;
        if (AchievementsManager.Instance.CheckAchievement("Stage5"))
        {
            _xp += 1;

            if (AchievementsManager.Instance.CheckAchievement("Stage10"))
            {
                _xp += 1;

                if (AchievementsManager.Instance.CheckAchievement("Stage15"))
                {
                    _xp += 1;

                    if (AchievementsManager.Instance.CheckAchievement("Stage20"))
                    {
                        _xp += 1;
                    }
                }
            }
        }




        _playerXPBar.Armor = _model.Armor;
        _playerXPBar.SetXp(_xp);


        // Тут лучше сделать выключение всех скилов или вообще сброс менеджера
        SkillsManager.OffSkill(SkillsMap.VikingDefense);


        EffectsReloadManager.CloseReloadEffect("Winter");
    }


    protected abstract void SetStartWeapon();

    public override async UniTask GetDamage(int damage, BaseEntity whoAttacked)
    {
        if (!AchievementsManager.Instance.CheckAchievement("Get50Damage"))
        {
            AchievementsManager.Instance.AddProgress("Get50Damage", 1);
        }
        else
        {
            AchievementsManager.Instance.AddProgress("Get100Damage", 1);
        }

        _playerXPBar.GetDamage(damage);

        // Сделай так, чтоюы у сердец была броня. Эта броня есть у всех сердец, и она рушиться, когда тебя бьют
        _xp = _playerXPBar.XP;

        if (_xp <= 0)
        {
            Dead();
            return;
        }

        await GetDamageAnimation(0.7f);
    }

    public override async UniTask<bool> GetDamage(int damage)
    {

        if (!AchievementsManager.Instance.CheckAchievement("Get50Damage"))
        {
            AchievementsManager.Instance.AddProgress("Get50Damage", 1);
        }
        else
        {
            AchievementsManager.Instance.AddProgress("Get100Damage", 1);
        }

        //Debug.Log($"Я получаю урон: {damage}");
        _playerXPBar.GetDamage(damage);

        // Сделай так, чтоюы у сердец была броня. Эта броня есть у всех сердец, и она рушиться, когда тебя бьют
        _xp = _playerXPBar.XP;

        if (_xp <= 0)
        {
            Dead();
            return true;
        }

        await GetDamageAnimation(0.7f);
        return false;
    }

    /// <summary>
    /// Вызывается при спавне игрока до InitEntity
    /// </summary>
    public virtual void InitPlayer()
    {
        _canvas = GameObject.FindGameObjectWithTag("Canvas").transform;
        SpawnXPBar();
        SpawnPlayerUI();
        InitUIManager();
        InitModel();

        _speedManager = new SpeedManager();
        _speedManager.Init(_model.Speed);
    }

    protected abstract void InitUIManager();

    private void SpawnPlayerUI()
    {
        _playerUI = Instantiate(_playerUI);
        _playerUI.transform.SetParent(_canvas, false);
        _playerUI.transform.SetAsFirstSibling();

        SkillsManager = _playerUI.GetComponentInChildren<PlayerSkillsManager>();
        SkillsManager.Init(this);


        EffectsReloadManager = _playerUI.GetComponentInChildren<EffectsReloadingManager>();
    }


    protected abstract void InitModel();


    protected override void InitEntity()
    {
        _xp = _xpPlayer;

        if (AchievementsManager.Instance.CheckAchievement("Stage5"))
        {
            _xp += 1;

            if (AchievementsManager.Instance.CheckAchievement("Stage10"))
            {
                _xp += 1;

                if (AchievementsManager.Instance.CheckAchievement("Stage15"))
                {
                    _xp += 1;

                    if (AchievementsManager.Instance.CheckAchievement("Stage20"))
                    {
                        _xp += 1;
                    }
                }
            }
        }


        _playerXPBar.Armor = _model.Armor;
        _playerXPBar.SetXp(_xp);


        BootStrap.EventBus.Register(this as IEventReceiver<ChangePlayerMode>);

        InitModsManager();
    }

    protected abstract void InitModsManager();

    public virtual void OnEvent(ChangePlayerMode @event)
    {
        _modsManager.ChangeMode(@event.Mode);
    }

    private void SpawnXPBar()
    {
        _xpBar = Instantiate(_playerXPBarPrefub);
        _xpBar.transform.SetParent(_canvas, false);

        _playerXPBar = _xpBar.GetComponent<XPBar>();

        _xpBar.transform.SetAsFirstSibling();
    }


    public void PlusMaxXP(int col)
    {
        _xp += col;
        _playerXPBar.PlusMaxXP(col);
    }


    public void FullHeal()
    {
        _playerXPBar.Heal(30);
        _xp = _playerXPBar.StartXP;
    }

    public void Heal(int col)
    {
        _playerXPBar.Heal(col);
        _xp = _playerXPBar.XP;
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
        playerTransform
            .DOMove(startPlayerPos, 0.1f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();

        // 5?? Оружие возвращается в исходное положение
        weaponTransform
            .DOMove(startWeaponPos, 0.1f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();
    }
}
