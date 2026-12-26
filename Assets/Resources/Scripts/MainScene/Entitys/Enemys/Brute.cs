using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

public sealed class Brute : Warrior
{
    private SpriteRenderer _warning;
    private Tween _windup;
    private Vector3 _basePosition;
    private Vector3 _warningPosition;

    public bool IsCharging { get; private set; }

    protected override void InitEntity()
    {
        InitRanked(EnemyType.brute);
        _warning = new GameObject("Double strike").AddComponent<SpriteRenderer>();
        _warning.transform.SetParent(transform, false);
        SagaArt.Fit(_warning, EnemyArt.Windup, 0.61f, 0.36f, 69);
        _warning.enabled = false;
        if (SavedState?.Charging == true)
        {
            StartCharging();
        }
    }

    public override async UniTask Action()
    {
        if (_isDeadOnNextIter || !IsAlife)
        {
            return;
        }

        var hero = Map.GetPlayerCell();
        var player = hero.EntityInside;
        if (!player || !player.IsAlife)
        {
            StopCharging();
            return;
        }

        if (!IsAdjacent((hero.X, hero.Y)))
        {
            StopCharging();
            await MoveEnemyTowardsPlayer(hero);
            return;
        }

        // Movement, preparing the swing and striking are three distinct enemy actions.
        if (!IsCharging)
        {
            StartCharging();
            return;
        }

        StopCharging();
        await AttackAnimation(player.transform);
        if (this && player && player.IsAlife)
        {
            await player.GetDamage(_damage * DataBook.Int("brute.factor", 2), this);
        }
    }

    internal void CancelIfOutOfReach((int, int) position)
    {
        if (IsCharging && !IsAdjacent(position))
        {
            StopCharging();
        }
    }

    internal override bool CanTargetHero(MapCell hero) => IsAdjacent((hero.X, hero.Y));

    private bool IsAdjacent((int, int) position) =>
        FlatHexGrid.Distance((ThisMapSell.X, ThisMapSell.Y), position) <= (IsRare ? DataBook.Int("rare.bruteRange", 2) : 1);

    private void StartCharging()
    {
        IsCharging = true;
        _warning.enabled = true;
        _basePosition = _spriteRenderer.transform.localPosition;
        // Leave the face and club clear when the hero underneath pushes up the rank plate.
        var above = Map.Presenter.GetUpLineCell(ThisMapSell.Number);
        var hero = Map.GetPlayerCell();
        bool overHero = hero.X == ThisMapSell.X && hero.Y < ThisMapSell.Y;
        bool canLift = above && !above.EntityInside;
        float lift = overHero && canLift ? 0.18f : 0f;
        _spriteRenderer.transform.localPosition = _basePosition + Vector3.up * lift;
        _warningPosition = canLift
            ? new Vector3(0.27f, 0.68f + lift)
            : new Vector3(hero.X > ThisMapSell.X ? -0.51f : 0.51f, 0.36f);
        AnimateWindup(0);
        _windup = DOVirtual.Float(0, 1, 0.36f, AnimateWindup)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable);
    }

    private void AnimateWindup(float progress)
    {
        _spriteRenderer.transform.localRotation = Quaternion.Euler(0, 0, -4f - progress * 9f);
        _warning.transform.localPosition = _warningPosition + Vector3.up * (progress * 0.06f);
        _warning.color = Color.Lerp(Color.white, new Color32(255, 202, 102, 255), progress);
    }

    private void StopCharging()
    {
        if (!IsCharging)
        {
            return;
        }
        IsCharging = false;
        _windup.Kill();
        _warning.enabled = false;
        _spriteRenderer.transform.localPosition = _basePosition;
        _spriteRenderer.transform.localRotation = Quaternion.identity;
    }

    protected override void Dead()
    {
        StopCharging();
        base.Dead();
    }
}
