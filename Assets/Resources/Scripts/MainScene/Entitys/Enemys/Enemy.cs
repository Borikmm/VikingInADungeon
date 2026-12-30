using Cysharp.Threading.Tasks;
using System;
using UnityEngine;


public enum EnemyType
{
    warrior,
    warriorTutor,
    archer,
    killer,
    mag,
    Boss,
    tank,
    brute
}


[SelectionBase]
public abstract class Enemy : BaseEntity, IMainLoopAction
{
    protected EnemyType _enemyType;
    protected int _damage;
    private EnemyBadge _badge;
    private SpriteRenderer _crystal;
    private bool _spent;
    private bool _fallen;
    public bool IsRare { get; private set; }

    internal bool Rooted, Silenced, Dented, Intercepted;
    internal bool Stunned { get; private set; }
    private Transform _stars;
    private Transform _hornMark;
    internal int FullHealth { get; private set; }

    public EnemyType Type => _enemyType;
    public int Rank { get; private set; }
    public int Damage => _damage;
    internal bool SpecialSpent => _spent;
    internal EnemySnapshot SavedState { get; private set; }

    internal void RestoreState(EnemySnapshot saved)
    {
        // Set stats before Start creates the badge and restores the active combat phase.
        SavedState = saved;
        _enemyType = saved.Type;
        Rank = saved.Rank;
        _xp = saved.Health;
        FullHealth = saved.FullHealth;
        _damage = saved.Damage;
        IsRare = saved.Rare;
        _spent = saved.Spent;
        Rooted = saved.Rooted;
        Silenced = saved.Silenced;
        Stunned = saved.Stunned;
        Dented = saved.Dented;
        Intercepted = saved.Intercepted;
    }

    protected override void Start()
    {
        base.Start();
        if (Stunned) Stun();
        SavedState = null;
    }

    // The guide can read these values as soon as the wave is placed, before Unity calls Start.
    internal void AssignRank(EnemyType type, int rank)
    {
        (_xp, _damage) = EnemyRanks.Stats(type, rank);
        _xp += Campaign.BonusHealth;
        FullHealth = _xp;
        _damage += Campaign.BonusDamage;
        _enemyType = type;
        Rank = rank;
    }

    internal void MakeRare()
    {
        if (IsRare)
        {
            return;
        }
        IsRare = true;
        _xp += DataBook.Int("rare.health", 2);
        FullHealth = _xp;
    }

    protected bool SpecialReady => IsRare && !_spent;

    internal virtual bool CanTargetHero(MapCell hero) => Allies.Distance(ThisMapSell, hero) == 1;

    protected bool UseSpecial()
    {
        if (!SpecialReady)
        {
            return false;
        }
        _spent = true;
        return true;
    }

    protected void Restore(int amount)
    {
        _xp += amount;
        _badge?.SetHealth(_xp);
    }

    protected void InitRanked(EnemyType type)
    {
        if (Rank == 0)
        {
            AssignRank(type, 1);
        }
        if (this is not (ChainHound or HostileRoger))
        {
            float anchor = type == EnemyType.archer ? .58f : type == EnemyType.mag ? .55f : .5f;
            SagaArt.FitActor(_spriteRenderer, SagaArt.Ranked(type, Rank), 1.02f, anchor, 40);
        }
        _badge = new EnemyBadge(this, _spriteRenderer);
        if (IsRare)
        {
            _spriteRenderer.color = new Color32(71, 188, 255, 255);
            _crystal = RareDrop.Mark(transform);
        }
    }

    private void LateUpdate()
    {
        // A neighbour can arrive or leave while this enemy stands still.
        _badge?.PlaceAboveNeighbour(this);
        bool disarmed = IsAlife && Map && Map.Events?.AttacksBlocked == true;
        if (disarmed && !_hornMark)
        {
            _hornMark = EnemyEffects.Disarm(transform);
        }
        else if (!disarmed && _hornMark)
        {
            Destroy(_hornMark.gameObject);
            _hornMark = null;
        }
    }

    internal void Stun()
    {
        Stunned = true;
        if (!_stars) _stars = EnemyEffects.Stars(transform);
    }

    internal void SkipStunnedTurn()
    {
        Stunned = false;
        // A whole response can take just one frame. Leave the stars visible through the skipped action.
        if (_stars)
        {
            Destroy(_stars.gameObject, .54f);
            _stars = null;
        }
    }

    protected override UniTask GetDamageAnimation(float duration)
    {
        _badge?.SetHealth(_xp);
        return base.GetDamageAnimation(duration);
    }



    /// <summary>
    /// Переменная которая нужна для того, чтобы когда игрок метнул в него топор этот челн е ходил
    /// </summary>
    protected bool _isDeadOnNextIter;


    public void IsDead()
    {
        _isDeadOnNextIter = true;
    }

    /// <summary>
    /// Что делать каждый цикл игры
    /// </summary>
    public abstract UniTask Action();

    public override UniTask<bool> GetDamage(int damage) =>
        base.GetDamage(Map ? Map.Deep?.Mitigate(this, damage) ?? damage : damage);

    public override UniTask GetDamage(int damage, BaseEntity whoAttacked) =>
        base.GetDamage(Map ? Map.Deep?.Mitigate(this, damage) ?? damage : damage, whoAttacked);

    internal async UniTask MoveToOpenCell(MapCell destination)
    {
        if (Rooted || destination == null || !destination.CanEnemyEnter)
        {
            return;
        }

        // The badge and sprite keep their origin until arrival. The next actor sees the new board.
        Map.Presenter.ReserveMove(ThisMapSell, destination, gameObject);
        await MovePlayerAsync(destination);
        if (this && destination)
        {
            Map.Presenter.FinishMove(destination, gameObject);
            if (IsAlife) await BattleSkills.Approach(this);
        }
    }

    protected MapCell FindFiringPosition(MapCell playerCell, Func<MapCell, MapCell, bool> canShoot)
    {
        MapCell best = null;
        int farthest = 0;
        foreach (var candidate in Map.Presenter.GetNeighbors(ThisMapSell))
        {
            if (!candidate.CanEnemyEnter)
            {
                continue;
            }

            int distance = FlatHexGrid.Distance((candidate.X, candidate.Y), (playerCell.X, playerCell.Y));
            if (distance > farthest && canShoot(candidate, playerCell))
            {
                farthest = distance;
                best = candidate;
            }
        }

        return best ?? Map.Presenter.NextStepToward(ThisMapSell, playerCell);
    }

    internal void Fall()
    {
        // Броня не спасает от бездны. Смерть проходит через обычную выдачу наград.
        _fallen = true;
        Dead();
    }

    protected override void Dead()
    {
        if (!_isAlife)
        {
            return;
        }

        _isAlife = false;
        _xp = 0;
        enabled = false;
        _badge?.Hide();
        if (_hornMark) _hornMark.gameObject.SetActive(false);
        if (_stars) _stars.gameObject.SetActive(false);
        if (_crystal)
        {
            RareDrop.Finish(_crystal);
        }
        _spriteRenderer.enabled = false;
        if (!_fallen && this is not DungeonBoss)
        {
            EnemyDeath.Play(this);
        }
        BootStrap.EventBus.Raise(new EnemyDead(this));
    }
}
