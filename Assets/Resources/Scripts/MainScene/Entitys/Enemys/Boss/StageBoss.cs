using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

public abstract class StageBoss : MonoBehaviour
{
    [SerializeField] protected Sprite Sprite;

    [SerializeField] protected int _damage;

    protected DungeonBoss _enemy;

    protected GameObject _axe;
    public virtual void Init(DungeonBoss enemy, GameObject axe)
    {
        _damage = this switch
        {
            TankStage => DungeonBoss.Setting("tankDamage", 1, 2, 3),
            KillerStage => DungeonBoss.Setting("killerDamage", 1, 3, 4),
            _ => DungeonBoss.Setting("damage", 1, 2, 3)
        };
        _enemy = enemy;
        _axe = axe;
    }


    public abstract UniTask Action();

    protected abstract void WhatDoWhenEnterToStage();
    public abstract void WhatDoWhenExitFromStage();

    public virtual void Dead()
    {

    }

    public void EnterToStage()
    {
        //_enemy.ChangeSprite(Sprite);
        WhatDoWhenEnterToStage();
        _enemy.ChangeDamage(_damage);
    }

    protected async UniTask Pursue(MapCell playerCell)
    {
        if (playerCell == null || !_enemy.IsAlife)
        {
            return;
        }

        var from = _enemy.ThisMapSell;
        if (FlatHexGrid.Distance((from.X, from.Y), (playerCell.X, playerCell.Y)) == 1)
        {
            await Strike(playerCell);
            return;
        }

        await _enemy.MoveToOpenCell(_enemy.Map.Presenter.NextStepToward(from, playerCell));
    }

    protected async UniTask Strike(MapCell playerCell)
    {
        var player = playerCell.EntityInside;
        if (player == null || !player.IsAlife)
        {
            return;
        }

        await AttackAnimation(player.transform);
        if (this && player && player.IsAlife)
        {
            await player.GetDamage(_damage, _enemy);
        }
    }

    protected async UniTask AttackAnimation(Transform target)
    {
        Vector3 startPos = transform.position;
        Vector3 attackPos = target.position;

        // ?? Находим точку перед целью
        float stopDistance = 0.5f; // Регулируй, насколько раньше останавливаемся
        Vector3 stopBeforeTarget = Vector3.MoveTowards(attackPos, startPos, stopDistance);

        Vector3 backPos = startPos + (startPos - attackPos).normalized * 0.2f;

        // 1?? Откат назад
        await transform
            .DOMove(backPos, 0.15f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();

        // 2?? Рывок вперёд (но не до цели, а перед ней)
        await transform
            .DOMove(stopBeforeTarget, 0.1f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();

        // 3?? Возвращение в исходную позицию
        await transform
            .DOMove(startPos, 0.2f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();
    }

}
