using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

internal sealed class AllyUnit : BaseEntity
{
    private bool _visitor;
    private int _damage;
    private int _armour;
    private TextMeshPro _status;
    private SpriteRenderer _heart;
    private AllyBadge _badge;
    private SpriteRenderer _ring;
    private Transform _stun;
    private bool _retired;

    internal int Id { get; private set; }
    internal bool CanSwap => !_visitor;
    internal int Guard => _armour;
    internal int FullHealth { get; private set; }
    internal int Arrows { get; private set; }
    internal int ShotDamage => _damage;
    internal int KnifeDamage => Fellowship.KnifeDamage(_damage);
    internal int ActivePower => UsingKnife ? KnifeDamage : _damage;

    internal bool UsingKnife
    {
        get
        {
            if (Id != 1 || _visitor) return false;
            if (Arrows == 0) return true;
            foreach (var actor in Map.entitiesOnMap)
            {
                if (actor is Enemy enemy && enemy && enemy.IsAlife && enemy.ThisMapSell &&
                    Allies.Distance(ThisMapSell, enemy.ThisMapSell) == 1) return true;
            }
            return false;
        }
    }

    internal static AllyUnit Place(Map map, MapCell cell, int id, bool visitor)
    {
        var unit = new GameObject(visitor ? "Waiting ally" : "Summoned ally").AddComponent<AllyUnit>();
        unit.Map = map;
        unit.Id = id;
        unit._visitor = visitor;
        unit._isAlife = !visitor || id == 0;
        unit._xp = visitor ? DataBook.Int("rescue.vikingHealth", 8) : Fellowship.Health(id);
        unit._damage = visitor ? DataBook.Int("rescue.vikingDamage", 3) : Fellowship.Power(id);
        unit._armour = visitor ? 0 : Fellowship.Defense(id);
        unit.FullHealth = unit._xp;
        if (!visitor && id == 1) unit.Arrows = Fellowship.ArrowLimit;
        unit.Occupy(cell);
        unit.InitEntity();
        return unit;
    }

    internal void Resume(int health, int armour, int quiver)
    {
        if (!_isAlife) return;
        _xp = health;
        _armour = armour;
        if (Id == 1 && !_visitor && quiver > 0) Arrows = Mathf.Min(Arrows, quiver - 1);
        UpdateStatus();
        if (_xp <= 0)
        {
            _isAlife = false;
            if (_visitor) Stun();
            else Retire();
        }
    }

    protected override void Start()
    {
        // Initialized when placed, including when summoned during an active turn.
    }

    protected override void InitEntity()
    {
        _ring = CellMarker.Create(transform, true);
        _ring.color = HubUi.Mint;
        _spriteRenderer = Art("Companion", Allies.Portrait(Id), 1.03f, 1.02f, 0, .13f, 42);
        if (!_visitor)
        {
            var full = _spriteRenderer.transform.localScale;
            _spriteRenderer.transform.localScale = full * .35f;
            _spriteRenderer.transform.DOScale(full, .3f).SetEase(Ease.OutBack).SetLink(gameObject);
            _badge = new AllyBadge(this);
            return;
        }
        Art("Ribbon", SagaArt.Plate(7), 1.02f, .31f, 0, -.28f, 65);
        _status = new GameObject("Companion state", typeof(RectTransform)).AddComponent<TextMeshPro>();
        _status.transform.SetParent(transform, false);
        _status.transform.localPosition = Vector3.down * .28f;
        _status.rectTransform.sizeDelta = new Vector2(.84f, .26f);
        // Use the Cyrillic glyph atlas directly. A fallback submesh can disappear
        // behind the badge when TMP rebuilds materials after a guide closes.
        _status.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback")
            ?? SagaHud.Readable;
        _status.fontSize = 2.45f;
        _status.enableAutoSizing = false;
        _status.alignment = TextAlignmentOptions.Midline;
        _status.textWrappingMode = TextWrappingModes.NoWrap;
        _status.fontStyle = FontStyles.Bold;
        _status.sortingOrder = 69;
        _status.color = HubUi.Mint;
        if (_isAlife)
        {
            _heart = Art("Heart", SagaArt.Item(8), .19f, .17f, -.16f, -.28f, 68);
            UpdateStatus();
        }
        else if (Id == 1)
        {
            for (int i = -1; i <= 1; i++)
            {
                var tie = Art("Bonds", SagaArt.Trim(0), .76f, .069f, 0, i * .093f, 62);
                tie.transform.localRotation = Quaternion.Euler(0, 0, 8f * i);
            }
            Stun();
        }
        else
        {
            _status.text = "…";
        }
    }

    private SpriteRenderer Art(string name, Sprite sprite, float w, float h, float x, float y, int order)
    {
        var image = new GameObject(name).AddComponent<SpriteRenderer>();
        image.transform.SetParent(transform, false);
        SagaArt.Fit(image, sprite, w, h, order);
        image.transform.localPosition = new Vector3(x, y);
        return image;
    }

    internal void RefreshCaption()
    {
        if (_status)
        {
            _status.ForceMeshUpdate(true, true);
            _status.sortingOrder = 69;
        }
    }

    internal void RefreshBadge() => _badge?.Refresh();

    private void UpdateStatus()
    {
        if (_visitor)
        {
            _status.transform.localPosition = new Vector3(.095f, -.28f);
            _status.text = _xp.ToString();
        }
        else RefreshBadge();
    }

    private void Occupy(MapCell target)
    {
        Leave();
        ThisMapSell = target;
        target.Helper = this;
        target.Hollow = false;
        Map.Model.WisdomCells.Remove((target.X, target.Y));
        transform.SetParent(target.transform, true);
        transform.position = target.transform.position;
        RefreshBadge();
    }

    private void Leave()
    {
        if (!ThisMapSell || ThisMapSell.Helper != this)
        {
            return;
        }
        ThisMapSell.Helper = null;
        ThisMapSell.Hollow = ThisMapSell.ContainsObjects.Count == 0;
        var pos = (ThisMapSell.X, ThisMapSell.Y);
        if (ThisMapSell.Hollow && !Map.Model.WisdomCells.Contains(pos))
        {
            Map.Model.WisdomCells.Add(pos);
        }
    }

    internal void SwapWithHero(MapCell previous)
    {
        if (CanSwap)
        {
            Occupy(previous);
        }
    }

    public override void Move(MapCell target)
    {
        var from = transform.position;
        Occupy(target);
        transform.position = from;
        transform.DOJump(target.transform.position, .16f, 1, .22f).SetLink(gameObject);
    }

    internal async UniTask FightAsync()
    {
        var foes = Map.entitiesOnMap.OfType<Enemy>().Where(e => e && e.IsAlife)
            .OrderBy(e => Allies.Distance(ThisMapSell, e.ThisMapSell)).ThenBy(e => e.XP);
        foreach (var foe in foes)
        {
            int range = Arrows > 0 ? Fellowship.ArrowRange : 1;
            var target = foe.ThisMapSell;
            int distance = Allies.Distance(ThisMapSell, target);
            if (distance > range)
            {
                if (_visitor)
                {
                    return;
                }
                var next = Map.Presenter.NextStepToward(ThisMapSell, target);
                if (!next || !next.CanEnemyEnter)
                {
                    continue;
                }
                _spriteRenderer.flipX = next.X < ThisMapSell.X;
                Move(next);
                await UniTask.Delay(225, cancellationToken: destroyCancellationToken);
                return;
            }

            _spriteRenderer.flipX = target.X < ThisMapSell.X;
            bool shoot = Id == 1 && distance > 1;
            int damage = Id == 1 && !shoot ? KnifeDamage : _damage;
            if (shoot)
            {
                Arrows--;
                RefreshBadge();
                await ProjectileAsync(ThisMapSell, target, true);
            }
            else
            {
                await AttackAnimation(foe.transform);
            }
            if (this && foe && foe.IsAlife)
            {
                await foe.GetDamage(damage);
                if (this) RefreshBadge();
            }
            return;
        }
    }

    internal static async UniTask ProjectileAsync(MapCell start, MapCell end, bool arrow)
    {
        BootStrap.MusicManager.PlaySound(arrow ? "Arrow" : "Bones");
        var shot = new GameObject(arrow ? "Friendly arrow" : "Thrown bone").AddComponent<SpriteRenderer>();
        shot.transform.SetParent(start.transform, true);
        shot.transform.position = start.transform.position;
        SagaArt.Fit(shot, arrow ? SagaArt.Item(6) : DeathArt.Bone, .78f, arrow ? .21f : .32f, 101);
        Vector3 direction = end.transform.position - start.transform.position;
        shot.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        if (!arrow)
        {
            shot.transform.DORotate(Vector3.forward * 540, .31f, RotateMode.FastBeyond360).SetLink(shot.gameObject);
        }
        await shot.transform.DOMove(end.transform.position, .31f).SetEase(Ease.Linear)
            .SetLink(shot.gameObject).AsyncWaitForCompletion();
        if (shot)
        {
            Destroy(shot.gameObject);
        }
    }

    internal async UniTask TakeAttackAsync(Enemy attacker)
    {
        await attacker.AttackAnimation(transform);
        if (!this || !_isAlife || !attacker || !attacker.IsAlife)
        {
            return;
        }
        await TakeHitAsync(attacker.Damage);
    }

    internal async UniTask TakeHitAsync(int damage)
    {
        int blocked = Mathf.Min(_armour, damage);
        _armour -= blocked;
        int taken = Mathf.Min(_xp, damage - blocked);
        _xp -= taken;
        UpdateStatus();
        CombatFloat.Damage(this, taken);
        if (_xp <= 0)
        {
            _isAlife = false;
            if (_visitor)
            {
                Stun();
            }
            else
            {
                Retire();
            }
            return;
        }
        await GetDamageAnimation(.085f);
    }

    private void Stun()
    {
        if (_heart)
        {
            _heart.enabled = false;
        }
        _status.transform.localPosition = Vector3.down * .28f;
        _status.text = Id == 1 ? DataBook.Text("AllyUnit.01", "Связан") : DataBook.Text("AllyUnit.02", "Оглушён");
        _status.fontSize = Id == 1 ? 2.14f : 1.75f;
        _status.color = SagaMenu.Gold;
        _spriteRenderer.transform.localRotation = Quaternion.Euler(0, 0, 17);
        _spriteRenderer.transform.localPosition = Vector3.zero;
        _stun = new GameObject("Stunned").transform;
        _stun.SetParent(transform, false);
        _stun.localPosition = Vector3.up * .55f;
        for (int i = 0; i < 3; i++)
        {
            var spark = Art("Star", HubArt.Star, .18f, .18f, .25f * (i - 1), i == 1 ? .63f : .52f, 72);
            spark.transform.SetParent(_stun, true);
        }
        _stun.DOLocalRotate(Vector3.forward * 16, .37f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    internal void MarkReady()
    {
        if (_heart)
        {
            _heart.enabled = false;
        }
        _status.transform.localPosition = Vector3.down * .28f;
        _status.fontSize = 2.37f;
        _status.text = DataBook.Text("AllyUnit.03", "Сюда!");
        _status.color = HubUi.Mint;
        if (_stun)
        {
            _stun.gameObject.SetActive(false);
        }
        _ring.transform.DOScale(_ring.transform.localScale * 1.2f, .58f)
            .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        var sign = Art("Talk to me", HubArt.Star, .36f, .36f, 0, .64f, 72);
        sign.transform.DOLocalMoveY(.83f, .51f).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    internal void Retire()
    {
        if (_retired)
        {
            return;
        }
        _retired = true;
        _isAlife = false;
        Leave();
        transform.DOScale(Vector3.zero, .22f).SetEase(Ease.InBack).SetLink(gameObject)
            .OnComplete(() => Destroy(gameObject));
    }
}
