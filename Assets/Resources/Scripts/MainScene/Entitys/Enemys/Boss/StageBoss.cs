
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

    protected MapCell FindClosestCell(MapCell playerCell)
    {
        if (playerCell == null || !_enemy.IsAlife) return null;

        // Определяем слой клеток
        LayerMask layerMask = 1 << 6; // Слой 6 - клетки
        float searchRadius = 1f; // Радиус поиска соседей

        // Найти все соседние клетки вокруг врага
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(_enemy.ThisMapSell.transform.position, searchRadius, layerMask);

        // Переменная для хранения ближайшей клетки
        MapCell closestCell = null;
        float minDistance = float.MaxValue;

        // Перебираем найденные клетки
        foreach (Collider2D col in hitColliders)
        {
            var mapCell = col.GetComponent<MapCell>();

            if (mapCell == null || mapCell == _enemy.ThisMapSell) continue; // Пропускаем текущую клетку
            if (mapCell.gameObject.layer == 7) continue; // Игнорируем клетки, например, стены

            // Проверяем, свободна ли клетка
            if (mapCell.EntityInside is BaseEntity entity && entity.IsAlife) continue;

            // Рассчитываем расстояние до игрока
            float distanceToPlayer = Vector3.Distance(mapCell.transform.position, playerCell.transform.position);

            // Обновляем ближайшую клетку
            if (distanceToPlayer < minDistance)
            {
                minDistance = distanceToPlayer;
                closestCell = mapCell;
            }
        }

        return closestCell;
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
        transform
            .DOMove(startPos, 0.2f)
            .SetEase(Ease.InOutQuad)
            .AsyncWaitForCompletion();
    }

}

