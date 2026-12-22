
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

public abstract class BaseEntity : MonoBehaviour
{

    public float MoveAnimSpeed = 0.4f;

    protected int _xp;
    public int XP => _xp;

    protected Animator _animator;

    protected bool _isAlife = true;

    public bool IsAlife => _isAlife;

    protected SpriteRenderer _spriteRenderer;

    [HideInInspector] public MapCell ThisMapSell;


    /// <summary>
    /// Передаем карту чтобы можно было с ней взаимодействовать
    /// </summary>
    [HideInInspector] public Map Map;


    private bool isTakingDamage = false; // Флаг анимации урона


    /// <summary>
    /// Идет в указанную клетку
    /// </summary>
    /// <param name="target"></param>
    public abstract void Move(MapCell target);


    protected virtual void Dead()
    {
        _spriteRenderer.sortingOrder = 5;
        _isAlife = false;
        _spriteRenderer.color = new Color(73f / 255f, 73f / 255f, 73f / 255f, 0.28f);
        enabled = false;
    }

    /// <summary>
    /// Вызывается при старте игры
    /// </summary>
    protected abstract void InitEntity();


    private void InitParametres()
    {
        _animator = GetComponentInChildren<Animator>();
        if ( _animator == null )
        {
            //Debug.LogWarning($"У обьекта {name} нет animator!");
        }
        _spriteRenderer = SagaArt.PlaceActor(this);
    }


    protected virtual void Start()
    {
        InitParametres();
        InitEntity();
    }

    /// <summary>
    /// Анимация получения урона
    /// </summary>
    protected virtual async UniTask GetDamageAnimation(float duration)
    {

        if (isTakingDamage || !this) return;
        isTakingDamage = true; // Устанавливаем флаг


        float elapsedTime = 0f;
        Color initialColor = _spriteRenderer.color;

        // Фаза затемнения до красного
        while (this && elapsedTime < duration)
        {
            _spriteRenderer.color = Color.Lerp(initialColor, Color.red, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            await UniTask.Yield(PlayerLoopTiming.Update);
        }

        elapsedTime = 0f;

        // Фаза возврата цвета обратно
        while (this && elapsedTime < duration)
        {
            _spriteRenderer.color = Color.Lerp(Color.red, initialColor, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            await UniTask.Yield(PlayerLoopTiming.Update);
        }

        // Убедимся, что цвет точно вернулся
        if (!this) return;
        _spriteRenderer.color = initialColor;


        isTakingDamage = false; // Сбрасываем флаг после завершения
    }

    public virtual async UniTask GetDamage(int damage, BaseEntity whoAttacked)
    {
        if (_xp - damage <= 0)
        {
            Dead();
            return;
        }
        else
        {
            _xp -= damage;
        }
        await GetDamageAnimation(0.13f);
    }

    public void ChangeSprite(Sprite sprite)
    {
        _spriteRenderer.sprite = sprite;
    }

    public virtual async UniTask<bool> GetDamage(int damage)
    {
        if (_xp - damage <= 0)
        {
            Dead();
            return true;
        }
        else
        {
            _xp -= damage;
        }
        await GetDamageAnimation(0.13f);
        return false;
    }


    // Метод для ожидания завершения DoTween
    public async UniTask MovePlayerAsync(MapCell cell)
    {
        cell.Hollow = false;
        if (this is Player)
        {
            BootStrap.MusicManager.PlaySound("Step");
        }

        var completionSource = new UniTaskCompletionSource();

        transform
            .DOMove(cell.transform.position, MoveAnimSpeed)  // Перемещаем объект
            .OnComplete(() => completionSource.TrySetResult());  // Уведомляем, что DoTween завершился

        await completionSource.Task;  // Ждём завершения анимации
    }



    public async UniTask AttackAnimation(Transform target)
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

        BootStrap.MusicManager.PlaySound("Punch");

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
