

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
    [SerializeField] private GameObject _axe;


    private int _maxXP;

    [SerializeField] private GameObject _UIPrefub;
    private Slider _xpSlider;

    private StagesManager _manager;

    private int CanChangeStage;
    private int CanChangeStageStart = 20; // Количество урона которое нужно получить чтобы сменилась стадия
    private bool firstChangeStage = true; // для смены первой стадии нужно 10 урона

    public async override UniTask Action()
    {
        await _manager.Action();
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
        BootStrap.EventBus.Raise(new EnemyDead(this));
        _isAlife = false;
        _spriteRenderer.color = new Color(73f / 255f, 73f / 255f, 73f / 255f, 0.71f);


        AchievementsManager.Instance.AddProgress("Finall", 1);

        //enabled = false;

    }

    public async override UniTask<bool> GetDamage(int damage)
    {

        if (_manager.CurrentStage is TankStage a)
        {

            var value = a.GetDamage();
            if (!value)
            {
                await UniTask.Delay(400);
                return false;
            }
        }


        if (_xp - damage <= 0)
        {

            _manager.Dead();

            Destroy(_xpSlider.transform.parent.gameObject);

            Dead();



            return true;
        }
        else
        {
            _xp -= damage;
        }

        if (!_isAlife) return false;


        await GetDamageAnimation(0.7f);


        if (firstChangeStage)
        {
            CanChangeStage = 10;
            firstChangeStage = false;
        }

        CanChangeStage -= damage;



        if (CanChangeStage <= 0)
        {
            var stage = Random.Range(0, 2);

            if (stage == 0)
            {
                //_manager.ChangeStage<KillerStage>();
                _manager.ChangeStage<TankStage>();
            }
            else
            {
                _manager.ChangeStage<KillerStage>();
            }

            CanChangeStage = CanChangeStageStart;
        }


        ChangeSlider();

        return false;


    }

    public void ChangeDamage(int col)
    {
        _damage = col;
    }

    protected override void InitEntity()
    {
        _enemyType = EnemyType.Boss;
        _xp = 100;
        _maxXP = _xp;
        _damage = 2;

        CanChangeStage = CanChangeStageStart;

        _manager = new StagesManager();
        _manager.Init(this, _axe);



        var pref = Instantiate(_UIPrefub);
        pref.transform.SetParent(GameObject.FindGameObjectWithTag("Canvas").transform, false);

        _xpSlider = pref.GetComponentInChildren<Slider>();

        _xpSlider.value = _xp;
    }

    private void ChangeSlider()
    {
        var new_value = ((float)_xp*1) / (float)_maxXP;
        _xpSlider.value = new_value;
    }
}

