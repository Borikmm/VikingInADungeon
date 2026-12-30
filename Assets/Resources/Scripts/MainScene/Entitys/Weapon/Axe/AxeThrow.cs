using Cysharp.Threading.Tasks;
using UnityEngine;


public class AxeThrow : MonoBehaviour, IPlayerInteraction, IWeapon
{
    internal const int FreeOrder = 80;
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
        SagaArt.Fit(GetComponent<SpriteRenderer>(), HubArt.Weapon(Expedition.Axe?.Tier ?? 0), 0.53f, 0.69f, FreeOrder);
        _damage = 5;
        _rangeDamage = 7;
        _rangeDistance = range;
    }

    // Корутину для анимации полета
    private async UniTask<float> ThrowAxeProcess(Vector3 targetPosition)
    {

        BootStrap.MusicManager.PlaySound("AxeCast");
        GetComponent<SpriteRenderer>().sortingOrder = FreeOrder;
        float startAngle = Mathf.DeltaAngle(0, transform.eulerAngles.z);

        // Начальная и конечная позиции
        Vector3 startPosition = transform.position;

        // Расчет угла втыкания
        Vector3 direction = (targetPosition - startPosition).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        float elapsedTime = 0f;
        // Keep the full turn of the axe, even on the shortest throw.
        float duration = flightTime * Mathf.Clamp(.17f + Vector3.Distance(startPosition, targetPosition) * .075f, .22f, .42f);

        while (this && elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);

            // Интерполяция позиции
            transform.position = Vector3.Lerp(startPosition, targetPosition, t);

            // Вращение топора
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(startAngle, rotationSpeed, t));
            if (t >= 1f)
            {
                break;
            }

            await UniTask.Yield(PlayerLoopTiming.Update);
        }

        // Устанавливаем конечное положение
        if (!this) return 0;
        transform.position = targetPosition;

        // Поворачиваем топор в сторону цели
        transform.rotation = Quaternion.Euler(0, 0, angle - 90f);

        return duration;
    }


    public async UniTask<float> ThrowAxe(Vector3 targetPosition)
    {
        return await ThrowAxeProcess(targetPosition);
    }

    public void Interact()
    {
        
    }
}
