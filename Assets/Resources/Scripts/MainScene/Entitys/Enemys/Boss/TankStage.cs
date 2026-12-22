using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class TankStage : StageBoss
{
    [SerializeField] private GameObject _shieldPrefab;
    [SerializeField] private int _armor;

    private List<GameObject> spawnedObjects = new List<GameObject>();
    private List<float> angles = new List<float>(); // Угол для каждого объекта
    [SerializeField] private float _baseRadius = 1.5f; // Базовый радиус круга
    [SerializeField] private float rotationSpeed = 50f; // Скорость вращения (градусов в секунду)
    private int _armorRemain;

    private bool _skipMove = false;

    void Update()
    {
        RotateObjectsAroundBoss();
    }

    void RotateObjectsAroundBoss()
    {
        for (int i = 0; i < spawnedObjects.Count; i++)
        {
            if (spawnedObjects[i] == null) continue;

            // Двигаем угол по времени
            angles[i] += rotationSpeed * Time.deltaTime * Mathf.Deg2Rad;

            // Пересчитываем позицию
            spawnedObjects[i].transform.position = CalculatePosition(angles[i]);
        }
    }

    Vector3 CalculatePosition(float angle)
    {
        float radiusX = _baseRadius + _armorRemain * 0.1f;
        float radiusY = _baseRadius * 0.8f;

        return new Vector3(
            transform.position.x + Mathf.Cos(angle) * radiusX,
            transform.position.y + Mathf.Sin(angle) * radiusY,
            transform.position.z
        );
    }

    private void ResetArmor()
    {
        // Удаляем старые щиты
        foreach (var shield in spawnedObjects)
        {
            Destroy(shield);
        }
        spawnedObjects.Clear();
        angles.Clear();

        _armorRemain = _armor;

        for (int i = 0; i < _armorRemain; i++)
        {
            float angle = i * Mathf.PI * 2 / _armorRemain; // Расчёт угла
            angles.Add(angle); // Сохраняем угол для вращения

            Vector3 spawnPosition = CalculatePosition(angle);
            var shield = Instantiate(_shieldPrefab, spawnPosition, Quaternion.identity);
            shield.transform.SetParent(transform, true);
            spawnedObjects.Add(shield);
        }
    }

    public bool GetDamage()
    {
        if (_armorRemain <= 0 || spawnedObjects.Count == 0)
            return true; // Если брони нет, можно получать урон

        _armorRemain--;

        var shield = spawnedObjects[0]; // Берём первый щит
        spawnedObjects.RemoveAt(0); // Удаляем его из списка
        angles.RemoveAt(0); // Удаляем его угол

        Destroy(shield);

        return _armorRemain <= 0;
    }

    public override void Init(DungeonBoss enemy, GameObject axe)
    {
        base.Init(enemy, axe);
    }

    public async override UniTask Action()
    {
        if (!_skipMove)
        {
            MoveEnemyTowardsPlayer(_enemy.Map.GetPlayerCell());
            _skipMove = true;
        }
        else
        {
            _skipMove = false;
        }
    }

    public async void MoveEnemyTowardsPlayer(MapCell playerCell)
    {
        var player = playerCell.EntityInside;

        if (!player.IsAlife) return;

        float distanceToPlayerFromHere = Vector3.Distance(_enemy.ThisMapSell.transform.position, playerCell.transform.position);

        if (distanceToPlayerFromHere <= 1.2f)
        {
            await AttackAnimation(player.transform);
            player.GetDamage(_damage);
            return;
        }

        var cell = FindClosestCell(playerCell);

        if (cell != null)
        {
            cell.SetObjectOnCellBaforeAnim(gameObject);
            await _enemy.MovePlayerAsync(cell);
            _enemy.Map.MoveToCell(_enemy.ThisMapSell, cell, gameObject);
        }
    }

    protected override void WhatDoWhenEnterToStage()
    {
        ResetArmor();
        _enemy.ChangeColor(Color.black);
    }

    public override void WhatDoWhenExitFromStage()
    {
    }
}
