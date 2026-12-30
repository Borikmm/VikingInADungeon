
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


    internal System.Collections.Generic.List<Feat> DamageSources;

    private float _cardTime;
    private int _cards;
    internal float CardHeight()
    {
        _cards = Time.time - _cardTime < .32f ? (_cards + 1) % 4 : 0;
        _cardTime = Time.time;
        return .25f + _cards * .56f;
    }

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
        CombatFloat.Damage(this, Mathf.Min(_xp, damage));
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
        CombatFloat.Damage(this, Mathf.Min(_xp, damage));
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
        else if (this is DungeonBoss)
        {
            BootStrap.MusicManager.PlaySound("BossStep", oneSound: true);
        }

        var completionSource = new UniTaskCompletionSource();

        bool roll = this is Player hero && hero.Build.Skills.Ready(Feat.Roll) && ThisMapSell &&
            BattleSkills.Distance(ThisMapSell, cell) > 1;
        Tween move = roll
            ? transform.DOJump(cell.transform.position, .52f, 1, MoveAnimSpeed * 1.35f)
            : transform.DOMove(cell.transform.position, MoveAnimSpeed);
        move.OnComplete(() => completionSource.TrySetResult());

        await completionSource.Task;  // Ждём завершения анимации
    }



    public UniTask AttackAnimation(Transform target) => AttackAnimation(target, null);

    public async UniTask AttackAnimation(Transform target, System.Action onImpact)
    {
        Vector3 start = transform.position;
        Vector3 direction = (target.position - start).normalized;
        Vector3 contact = target.position - direction * .5f;
        bool hero = this is Player;
        await DOTween.Sequence().SetLink(gameObject)
            .Append(transform.DOMove(start - direction * .14f, hero ? .08f : .15f).SetEase(Ease.OutQuad))
            .Append(transform.DOMove(contact, .1f).SetEase(Ease.InQuad))
            .AppendCallback(() =>
            {
                BootStrap.MusicManager.PlaySound("Punch");
                onImpact?.Invoke();
            })
            .Append(transform.DOMove(start, hero ? .15f : .2f).SetEase(Ease.OutQuad))
            .AsyncWaitForCompletion();
    }
}
