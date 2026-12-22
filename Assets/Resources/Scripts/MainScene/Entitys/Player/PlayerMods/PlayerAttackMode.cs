using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



public class PlayerAttackMode : PlayerMode
{

    // Ближайшие клетки, клетки вокруг этой клетки
    private Collider2D[] _nearestCells;

    private bool NeedNewTry = true;
    private MapCell oldNearCell;
    /// <summary>
    /// Событие которое вызывается при смене положения игрока на карте
    /// </summary>
    public Action AChangeOldCell;

    public PlayerAttackMode(Map map, Player thisplayer, PlayerModel model) : base(map, thisplayer, model)
    {
        AChangeOldCell += ChangeOldCell;
        AChangeOldCell.Invoke();
    }


    private void ChangeOldCell()
    {
        LayerMask layerMask = 1 << 6; // Слой, на котором находятся искомые объекты
        _nearestCells = Physics2D.OverlapCircleAll(_thisPlayer.transform.position, _model.MileeRangeAttack, layerMask);

        _nearestCells = _nearestCells
        .Where(cell =>
        {
            var mapcell = cell.GetComponent<MapCell>();
            // Убираем свою клетку, чтобы ее нельзя было ударить
            return _thisPlayer.ThisMapSell != mapcell;
        })
        .ToArray();



    }

    public override void InfinityAction()
    {
        // Если радиус не 2 и больше, то выходим и отдаем доступ ModeSeeCells()
        if (_thisPlayer.Model.RadiusAttack < 2) return;



        Vector2 cursor_pos = Camera.main.ScreenToWorldPoint(Input.mousePosition);


        var cellsList = _nearestCells.OrderBy(cell => Vector3.Distance(cell.transform.position, cursor_pos)).ToList();

        MapCell nearestCell = cellsList.First().GetComponent<MapCell>();


        if (oldNearCell != nearestCell)
        {

            _map.Presenter.ClearPlayerMove();
            oldNearCell = nearestCell;
            NeedNewTry = true;
        }


        if (NeedNewTry)
        {
            //Debug.Log("Определяю новые зеленые клетки:");

            Vector2 direction = (nearestCell.transform.position - _thisPlayer.ThisMapSell.transform.position).normalized;

            // Угол поворота (120 градусов)
            float angleInDegrees = 120f;
            float angleInRadians = angleInDegrees * Mathf.Deg2Rad;

            // Вычисление косинуса и синуса угла
            float cosTheta = Mathf.Cos(angleInRadians);
            float sinTheta = Mathf.Sin(angleInRadians);

            Vector2 leftDirection = new Vector2(
                direction.x * cosTheta - direction.y * sinTheta,
                direction.x * sinTheta + direction.y * cosTheta
            ); // Поворот на 120 градусов влево


            RaycastHit2D[] hits = Physics2D.RaycastAll(nearestCell.transform.position, leftDirection);

            Debug.DrawRay(nearestCell.transform.position, leftDirection * 1000, Color.green);

            var col = nearestCell.GetComponent<Collider2D>();
            foreach (var hit in hits)
            {
                if (hit.collider != col) // Игнорируем коллайдер текущего объекта
                {
                    //Debug.Log($"Я столкнулся с {hit.collider.name}");
                    var cell = hit.collider.gameObject.GetComponent<MapCell>();
                    if (cell != null)
                    {
                        if (Map.ThisCellHaveLifeEntity(cell))
                        {
                            _map.Presenter.RecolorToGreenCell(cell);
                        }
                            
                    }
                    break; // Прерываем цикл после первого попадания
                }
            }


            if (_thisPlayer.Model.RadiusAttack > 2)
            {
                // Угол поворота (-120 градусов для поворота вправо)
                angleInDegrees = -120f; // Изменяем на -120 вместо 120
                angleInRadians = angleInDegrees * Mathf.Deg2Rad;

                // Вычисление косинуса и синуса угла
                cosTheta = Mathf.Cos(angleInRadians);
                sinTheta = Mathf.Sin(angleInRadians);

                Vector2 rightDirection = new Vector2(
                    direction.x * cosTheta - direction.y * sinTheta,
                    direction.x * sinTheta + direction.y * cosTheta
                ); // Поворот на 120 градусов вправо

                hits = Physics2D.RaycastAll(nearestCell.transform.position, rightDirection);

                Debug.DrawRay(nearestCell.transform.position, rightDirection * 1000, Color.green);

                col = nearestCell.GetComponent<Collider2D>();
                foreach (var hit in hits)
                {
                    if (hit.collider != col) // Игнорируем коллайдер текущего объекта
                    {
                        var cell = hit.collider.gameObject.GetComponent<MapCell>();
                        if (cell != null)
                        {
                            if (Map.ThisCellHaveLifeEntity(cell))
                            {
                                _map.Presenter.RecolorToGreenCell(cell);
                            }
                        }
                        break; // Прерываем цикл после первого попадания
                    }
                }
            }


            //Debug.Log($"Крашу: {nearestCell.name}");

            if (Map.ThisCellHaveLifeEntity(nearestCell))
                _map.Presenter.RecolorToGreenCell(nearestCell);
  
            

            NeedNewTry = false;

            oldNearCell = nearestCell;
        }


    }

    public async override UniTask ModeAction(MapCell cell)
    {
        if (!cell.Hollow)
        {
            // Проверяем на клетке был враг
            var target = cell.EntityInside;


            if (_thisPlayer.Model.RadiusAttack > 1)
            {
                Vector2 sum = Vector2.zero;

                foreach (var obj in _map.Presenter.GreenCells)
                {
                    if (obj != null)
                    {
                        sum += (Vector2)obj.transform.position;
                    }
                }
                sum = sum / _map.Presenter.GreenCells.Count;

                List<MapCell> newList = new(_map.Presenter.GreenCells);

                await ((PlayerViking)_thisPlayer).RadiusAttackAnimation(sum);
                foreach (var item in newList)
                {
                    // Отправляем сигнал обьекту что с ним повзоимодействовали
                    await item.EntityInside.GetDamage(_model.HandDamage);
                }

            }
            else
            {
                if (target is Enemy)
                {
                    // Проигрываем анимацию атаки
                    await _thisPlayer.AttackAnimation(target.transform);
                }
                // Отправляем сигнал обьекту что с ним повзоимодействовали
                await cell.EntityInside.GetDamage(_model.HandDamage);
                _map.Presenter.ClearPlayerMove();
            }


        }
        BootStrap.EventBus.Raise(new CanAction());
    }

    public override void ModeSeeCells()
    {
        // Если радиус больше 1, то выходим и отдаем доступ InfinityAction()
        if (_thisPlayer.Model.RadiusAttack > 1) return;


        LayerMask layerMask = 1 << 6; // Слой, на котором находятся искомые объекты
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(_thisPlayer.ThisMapSell.transform.position, 0.8f, layerMask);
        foreach (Collider2D col in hitColliders)
        {
            var cell = col.GetComponent<MapCell>();

            // Проверки на атаки

            // Убираем саму себя клетку
            if (cell == _thisPlayer.ThisMapSell) continue;

            // Убираем пустые клетки
            if (cell.Hollow) continue;

            // Убираем клетки в которых не Entity: Building и др
            if (cell.EntityInside == null) continue;

            // Убираем мертвых
            if (!cell.EntityInside.IsAlife) continue;



            _map.Presenter.RecolorToGreenCell(cell);
        }
    }


}

