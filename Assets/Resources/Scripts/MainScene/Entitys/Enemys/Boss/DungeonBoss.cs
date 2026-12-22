using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public enum StagesBoss
{
    Standart,
    Killer,
    Tank
}

public class DungeonBoss : Enemy
{
    private const int MaxHealth = 40;
    private const int ShieldThreshold = 26;
    private const int KillerThreshold = 13;

    [SerializeField] private GameObject _axe;
    [SerializeField] private GameObject _UIPrefub;

    private GameObject _healthPanel;
    private Slider _xpSlider;
    private StagesManager _manager;

    public override UniTask Action()
    {
        return _manager.Action();
    }

    public void ChangeColor(Color color)
    {
        _spriteRenderer.color = color;
    }

    public override void Move(MapCell target)
    {
    }

    protected override void Dead()
    {
        _manager.Dead();
        Destroy(_healthPanel);
        _isAlife = false;
        _spriteRenderer.color = new Color(73f / 255f, 73f / 255f, 73f / 255f, 0.71f);
        BootStrap.EventBus.Raise(new EnemyDead(this));
        AchievementsManager.Instance.AddProgress("Finall", 1);
    }

    private void OnDestroy()
    {
        // The HUD is on the scene canvas, outside the board that owns this enemy.
        if (_healthPanel != null)
        {
            Destroy(_healthPanel);
        }
    }

    internal static StagesBoss PhaseAt(int health)
    {
        if (health <= KillerThreshold)
        {
            return StagesBoss.Killer;
        }
        return health <= ShieldThreshold ? StagesBoss.Tank : StagesBoss.Standart;
    }

    public override async UniTask GetDamage(int damage, BaseEntity whoAttacked)
    {
        await GetDamage(damage);
    }

    public override async UniTask<bool> GetDamage(int damage)
    {
        if (!_isAlife || damage <= 0)
        {
            return false;
        }

        if (_manager.CurrentStage is TankStage tank && !tank.GetDamage())
        {
            await UniTask.Delay(200);
            return false;
        }

        _xp = Mathf.Max(0, _xp - damage);
        _xpSlider.normalizedValue = (float)_xp / MaxHealth;
        if (_xp == 0)
        {
            Dead();
            return true;
        }

        await GetDamageAnimation(0.15f);
        if (!this || !_isAlife)
        {
            return false;
        }

        switch (PhaseAt(_xp))
        {
            case StagesBoss.Tank when !(_manager.CurrentStage is TankStage):
                _manager.ChangeStage<TankStage>();
                break;
            case StagesBoss.Killer when !(_manager.CurrentStage is KillerStage):
                _manager.ChangeStage<KillerStage>();
                break;
        }
        return false;
    }

    public void ChangeDamage(int col)
    {
        _damage = col;
    }

    protected override void InitEntity()
    {
        _enemyType = EnemyType.Boss;
        _xp = MaxHealth;
        var axe = _axe.GetComponentInChildren<SpriteRenderer>(true);
        axe.enabled = true;
        SagaArt.Fit(axe, SagaArt.Item(3), 0.44f, 0.7f, 65);
        _manager = new StagesManager();
        _manager.Init(this, _axe);
        _healthPanel = Instantiate(_UIPrefub, GameObject.Find("Canvas").transform, false);
        _xpSlider = _healthPanel.GetComponentInChildren<Slider>();
        SagaHud.Place(_healthPanel.transform, 0.5f, 1, 396, 32, 0, -116);
        SagaHud.Place(_xpSlider.transform, 0.5f, 0.5f, 355, 38);
        _xpSlider.fillRect.GetComponent<Image>().color = new Color32(235, 62, 33, 255);
        foreach (var image in _healthPanel.GetComponentsInChildren<Image>())
        {
            image.raycastTarget = false;
        }
        _xpSlider.interactable = false;
        _xpSlider.normalizedValue = 1f;
    }
}
