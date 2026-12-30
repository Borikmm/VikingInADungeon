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
    internal static int Setting(string key, int first, int frost, int fire)
    {
        return Campaign.CurrentFloor switch
        {
            50 => DataBook.Int("frost." + key, frost),
            100 => DataBook.Int("fire." + key, fire),
            _ => DataBook.Int("boss." + key, first)
        };
    }

    internal static int MaxHealth => Setting("hp", 40, 86, 155);
    private static int ShieldThreshold => Setting("shield", 26, 59, 104);
    private static int KillerThreshold => Setting("fury", 13, 30, 52);
    [SerializeField] private GameObject _axe;
    [SerializeField] private GameObject _UIPrefub;

    private GameObject _healthPanel;
    private Slider _xpSlider;
    private TMPro.TMP_Text _amount;
    private StagesManager _manager;
    private bool _shortCry;

    internal void CaptureStage(EnemySnapshot saved)
    {
        if (_manager == null)
        {
            // A save during initial setup may precede the first Unity Start.
            saved.Health = MaxHealth;
            saved.SkipEntry = true;
            return;
        }
        _manager.CaptureStage(saved);
    }

    public override UniTask Action()
    {
        return _manager.Action();
    }

    public void ChangeColor(Color color)
    {
        _spriteRenderer.color = Campaign.CurrentFloor <= 20 ? color : Color.Lerp(Color.white, color, .26f);
    }

    public override void Move(MapCell target)
    {
    }

    protected override void Dead()
    {
        BootStrap.MusicManager.EndTheme(MusicManager.Theme.Siege);
        _manager.Dead();
        Destroy(_healthPanel);
        base.Dead();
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

        CombatFloat.Damage(this, Mathf.Min(_xp, damage));
        _xp = Mathf.Max(0, _xp - damage);
        _xpSlider.normalizedValue = (float)_xp / MaxHealth;
        _amount.text = $"{_xp} / {MaxHealth}";
        if (_xp == 0)
        {
            Dead();
            return true;
        }

        // Alternation must not advance the random sequence used for combat and loot.
        BootStrap.MusicManager.PlaySound("BossArmor");
        BootStrap.MusicManager.PlaySound(_shortCry ? "BossPain" : "BossCry");
        _shortCry = !_shortCry;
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
        BootStrap.MusicManager.PlayTheme(MusicManager.Theme.Siege);
        _enemyType = EnemyType.Boss;
        _xp = SavedState?.Health ?? MaxHealth;
        var axe = _axe.GetComponentInChildren<SpriteRenderer>(true);
        axe.enabled = true;
        SagaArt.Fit(axe, SagaArt.Item(3), 0.44f, 0.7f, 65);
        _manager = new StagesManager();
        _manager.Init(this, _axe);
        _healthPanel = Instantiate(_UIPrefub, GameObject.Find("Canvas/BossReport").transform, false);
        _xpSlider = _healthPanel.GetComponentInChildren<Slider>();
        SagaHud.Place(_healthPanel.transform, .5f, .5f, 158, 26, 0, -17);
        SagaHud.Place(_xpSlider.transform, .5f, .5f, 152, 33);
        var track = _xpSlider.transform.Find("Background").GetComponent<Image>();
        track.color = new Color32(64, 21, 21, 255);
        var border = track.gameObject.AddComponent<Outline>();
        border.effectColor = new Color32(255, 190, 90, 255);
        border.effectDistance = new Vector2(2, -2);
        _xpSlider.fillRect.sizeDelta = Vector2.zero;
        _xpSlider.fillRect.GetComponent<Image>().color = new Color32(235, 62, 33, 255);
        foreach (var image in _healthPanel.GetComponentsInChildren<Image>())
        {
            image.raycastTarget = false;
        }
        _xpSlider.interactable = false;
        _xpSlider.normalizedValue = (float)_xp / MaxHealth;
        _amount = SagaHud.Text(_healthPanel.transform, $"{_xp} / {MaxHealth}", 20);
        _amount.font = SagaHud.Readable;
        _amount.fontStyle = TMPro.FontStyles.Bold;
        _amount.color = Color.white;
        _amount.raycastTarget = false;
        SagaHud.Place(_amount.transform, .5f, .5f, 142, 25);
    }
}
