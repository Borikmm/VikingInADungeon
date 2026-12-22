using Cysharp.Threading.Tasks;
using UnityEngine;


public class AxeThrow : MonoBehaviour, IPlayerInteraction, IWeapon
{
    public float flightTime = 1.0f;     // Время полета топора
    public float rotationSpeed = 360f; // Скорость вращения (градусов в секунду)

    private int _damage;
    private int _rangeDamage;
    private float _rangeDistance;
    public int Damage { get => _damage; set => _damage = value; }
    public int RangeDamage { get => _rangeDamage; set => _rangeDamage = value; }
    public float RangeDistance { get => _rangeDistance; set => _rangeDistance = value; }

    public void Init(float range)
    {
        SagaArt.Fit(GetComponent<SpriteRenderer>(), SagaArt.Item(3), 0.43f, 0.67f, 80);
        _damage = 5;
        _rangeDamage = 7;
        _rangeDistance = range;
    }

    // Корутину для анимации полета
    private async UniTask<float> ThrowAxeProcess(Vector3 targetPosition)
    {

        BootStrap.MusicManager.PlaySound("DropAxe");

        // Начальная и конечная позиции
        Vector3 startPosition = transform.position;

        // Расчет угла втыкания
        Vector3 direction = (targetPosition - startPosition).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        float elapsedTime = 0f;

        while (this && elapsedTime < flightTime)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / flightTime;

            // Интерполяция позиции
            transform.position = Vector3.Lerp(startPosition, targetPosition, t);

            // Вращение топора
            transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);

            await UniTask.Yield(PlayerLoopTiming.Update);
        }

        // Устанавливаем конечное положение
        if (!this) return 0;
        transform.position = targetPosition;

        // Поворачиваем топор в сторону цели
        transform.rotation = Quaternion.Euler(0, 0, angle - 90f);

        return flightTime;
    }


    public async UniTask<float> ThrowAxe(Vector3 targetPosition)
    {
        return await ThrowAxeProcess(targetPosition);
    }

    public void Interact()
    {
        
    }
}