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

    internal void CaptureDefense(EnemySnapshot saved)
    {
        saved.Armor = _armorRemain;
        saved.SkipDefense = _skipMove;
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

        _armorRemain = _enemy.SavedState?.Armor ?? DungeonBoss.Setting("armor", _armor, 4, 3);

        for (int i = 0; i < _armorRemain; i++)
        {
            float angle = i * Mathf.PI * 2 / _armorRemain; // Расчёт угла
            angles.Add(angle); // Сохраняем угол для вращения

            Vector3 spawnPosition = CalculatePosition(angle);
            var shield = Instantiate(_shieldPrefab, spawnPosition, Quaternion.identity);
            shield.transform.SetParent(transform, true);
            SagaArt.Fit(shield.GetComponentInChildren<SpriteRenderer>(), SagaArt.Item(5), 0.52f, 0.52f, 70);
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

        // The attack that shatters the final shield is still absorbed.
        return false;
    }

    public override async UniTask Action()
    {
        if (!_skipMove || Campaign.CurrentFloor == 100)
        {
            await Pursue(_enemy.Map.GetPlayerCell());
        }
        _skipMove = !_skipMove;
    }

    protected override void WhatDoWhenEnterToStage()
    {
        _skipMove = _enemy.SavedState?.SkipDefense ?? false;
        ResetArmor();
        _enemy.ChangeColor(new Color(0.45f, 0.65f, 0.85f));
    }

    public override void WhatDoWhenExitFromStage()
    {
        foreach (var shield in spawnedObjects)
        {
            Destroy(shield);
        }
        spawnedObjects.Clear();
        angles.Clear();
    }
}
