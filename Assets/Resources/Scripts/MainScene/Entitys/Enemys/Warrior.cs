using Cysharp.Threading.Tasks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public class Warrior : Enemy
{
    [SerializeField] SpriteRenderer _weapon;

    protected override void Dead()
    {
        var color = _weapon.color;
        color.a = 0.3f;
        _weapon.color = color;
        base.Dead();
    }

    protected override void InitEntity()
    {
        _enemyType = EnemyType.warrior;
        _xp = 5;
        _damage = 1;
    }


    public override void Move(MapCell target)
    {
    }

    public async override UniTask Action()
    {
        if (!_isDeadOnNextIter)
            await MoveEnemyTowardsPlayer(Map.GetPlayerCell());
    }

    public async UniTask MoveEnemyTowardsPlayer(MapCell playerCell)
    {

        var player = playerCell.EntityInside;

        if(!player.IsAlife) return;

        // Определяем слой клеток
        LayerMask layerMask = 1 << 6; // Предположим, слой клеток — 6

        // Радиус поиска соседей (можно настроить в зависимости от размера поля)
        float searchRadius = 1f;

        // Найти все соседние клетки вокруг врага
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(ThisMapSell.transform.position, searchRadius, layerMask);


        // Проверяем, не стоим ли мы возле игрока
        float distanceToPlayerFromHere = Vector3.Distance(ThisMapSell.transform.position, playerCell.transform.position);

        if (distanceToPlayerFromHere <= 1.2f)
        {
            await AttackAnimation(player.transform);

            player.GetDamage(_damage, this);
            return;
        }


        // Кортеж = дистанция и приоритет
        Dictionary<Collider2D, (float, int)> cellsAndItsDist = new Dictionary<Collider2D, (float, int)>();

        // Хранение ближайшей клетки
        MapCell bestCell = null;

        
        float minDistanceToPlayer = float.MaxValue;

        // Перебираем соседние клетки
        foreach (Collider2D col in hitColliders)
        {
            // Текущий приоритет клетки. По умолчанию 5
            int prioritet = 5;

            var mapCell = col.GetComponent<MapCell>();

            // Пропускаем текущую клетку врага 
            if (mapCell == ThisMapSell)
                continue;

            if (mapCell.gameObject.layer == 7) continue;

            if (!mapCell.Hollow )
            {
                if (mapCell.EntityInside != null)
                {
                    if (mapCell.EntityInside.IsAlife)
                    {
                        continue;
                    }
                    if (!mapCell.EntityInside.IsAlife)
                    {
                        prioritet = 4;
                    }
                }
                else
                {
                    continue;
                }
            }

            // Рассчитываем расстояние до игрока
            float distanceToPlayer = Vector3.Distance(mapCell.transform.position, playerCell.transform.position);



            cellsAndItsDist[col] = (distanceToPlayer, prioritet);

        }

        if (cellsAndItsDist.Count >= 2)
        {
            // Находим два минимальных значения float
            var minValues = cellsAndItsDist
                .OrderBy(pair => pair.Value.Item1)
                .Take(2)
                .ToList();

            var firstMin = minValues[0];
            var secondMin = minValues[1];


            //Debug.Log(firstMin.Value.Item1);
            //Debug.Log(secondMin.Value.Item1);

            var distance1 = firstMin.Value.Item1;
            var distance2 = secondMin.Value.Item1;

            var difference = Math.Abs(distance1 - distance2);

            var proritet1 = firstMin.Value.Item2;
            var proritet2 = secondMin.Value.Item2;


            if (difference <= 0.5f)
            {
                // Сравниваем значения int
                if (proritet1 > proritet2 || proritet1 == proritet2)
                {

                    //if (Math.Max(secondMin.Value.Item1, firstMin.Value.Item1) - Math.Min(secondMin.Value.Item1, firstMin.Value.Item1) > 0.2f)
                    //{
                    //    bestCell = secondMin.Key.GetComponent<MapCell>();
                    //}
                    //else
                    //{
                    bestCell = firstMin.Key.GetComponent<MapCell>();
                    //}


                }
                else if (proritet1 < proritet2)
                {
                    bestCell = secondMin.Key.GetComponent<MapCell>();
                }
            }
            else
            {
                bestCell = firstMin.Key.GetComponent<MapCell>();
            }


        }
        else if (cellsAndItsDist.Count == 1)
        {
            bestCell = cellsAndItsDist.FirstOrDefault().Key.GetComponent<MapCell>();
        }
        

        // Если есть подходящая клетка, перемещаем врага
        // Перемещаем врага в лучшую клетку
        if (bestCell != null)
        {
            bestCell.SetObjectOnCellBaforeAnim(gameObject);
            await MovePlayerAsync(bestCell);
            Map.MoveToCell(ThisMapSell, bestCell, gameObject);
        }
    }
}

