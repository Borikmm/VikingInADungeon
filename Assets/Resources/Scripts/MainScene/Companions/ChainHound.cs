using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

public sealed class ChainHound : Enemy, IShowRangeAttack
{
    private readonly List<MapCell> _lane = new();
    private readonly List<MapCell> _splash = new();
    private MapCell _prisoner;
    private MapCell _previous;
    private Tween _windup;
    private SpriteRenderer _warning;
    public bool IsCharging => _lane.Count != 0;
    internal static readonly Color SplashTint = new(1f, .47f, .1f);
    internal static int Radius => DataBook.Int("hound.range", 3);
    internal static int Impact => DataBook.Int("hound.damage", 20);
    internal static int Splash => DataBook.Int("hound.splash", 10);

    internal void Guard(MapCell prisoner)
    {
        _prisoner = prisoner;
        AssignRank(EnemyType.warrior, 3);
        _xp = DataBook.Int("hound.hp", 50);
        _damage = Impact;
    }

    internal void CaptureGuard(EnemySnapshot saved)
    {
        saved.Prisoner = _prisoner.Number;
        saved.Previous = _previous ? _previous.Number : 0;
        saved.Lane = _lane.Select(cell => cell.Number).ToArray();
        saved.Splash = _splash.Select(cell => cell.Number).ToArray();
        saved.FacingLeft = _spriteRenderer && _spriteRenderer.flipX;
    }

    private void RestoreGuard(EnemySnapshot saved)
    {
        _spriteRenderer.flipX = saved.FacingLeft;
        _previous = saved.Previous > 0 ? Map.GetCellWithNumber(saved.Previous) : null;
        if (saved.Lane == null || saved.Lane.Length == 0)
        {
            return;
        }
        void Mark(int[] indices, List<MapCell> cells, Color color)
        {
            foreach (int number in indices)
            {
                var cell = Map.GetCellWithNumber(number);
                if (cell)
                {
                    cells.Add(cell);
                    Map.Presenter.RecolorToAnyColorCell(cell, color);
                }
            }
        }
        Mark(saved.Lane, _lane, Color.red);
        Mark(saved.Splash ?? System.Array.Empty<int>(), _splash, SplashTint);
        ShowWindup();
    }

    protected override void InitEntity()
    {
        _spriteRenderer.sprite = Allies.Portrait(3);
        _spriteRenderer.flipX = true;
        InitRanked(EnemyType.warrior);
        _warning = new GameObject("Hound charge").AddComponent<SpriteRenderer>();
        _warning.transform.SetParent(transform, false);
        _warning.transform.localPosition = new Vector3(.28f, .52f);
        SagaArt.Fit(_warning, DeathArt.Spark, .53f, .51f, 72);
        _warning.enabled = false;
        if (SavedState != null)
        {
            RestoreGuard(SavedState);
        }
    }

    public override void Move(MapCell target)
    {
    }

    public void ShowAttackRange()
    {
        Map.Presenter.SeeEnemysMove = true;
        if (!IsCharging)
        {
            foreach (var cell in Map.Model.NumberDictMapCells.Values)
            {
                if (Allies.Distance(ThisMapSell, cell) <= Radius)
                {
                    Map.Presenter.RecolorToGreenCell(cell);
                }
            }
        }
    }

    public override async UniTask Action()
    {
        if (!IsAlife || _isDeadOnNextIter || !Map.Model.Player.IsAlife)
        {
            return;
        }

        var hero = Map.GetPlayerCell();
        _spriteRenderer.flipX = hero.X < ThisMapSell.X;
        if (IsCharging)
        {
            await DashAsync(hero);
            return;
        }
        if (Allies.Distance(ThisMapSell, hero) <= Radius)
        {
            Aim(hero);
            return;
        }

        var next = Map.Presenter.GetNeighbors(ThisMapSell)
            .Where(c => c.CanEnemyEnter && Allies.Distance(c, _prisoner) == 1)
            .OrderBy(c => c == _previous).FirstOrDefault();
        if (!next && Allies.Distance(ThisMapSell, _prisoner) > 1)
        {
            next = Map.Presenter.NextStepToward(ThisMapSell, _prisoner);
        }
        if (next)
        {
            _previous = ThisMapSell;
            _spriteRenderer.flipX = next.X < ThisMapSell.X;
            await MoveToOpenCell(next);
            if (this && hero && Allies.Distance(ThisMapSell, hero) <= Radius)
            {
                Aim(hero);
            }
        }
    }

    private void Aim(MapCell hero)
    {
        var cell = ThisMapSell;
        while (cell != hero)
        {
            var next = Map.Presenter.GetNeighbors(cell)
                .Where(c => Allies.Distance(c, hero) < Allies.Distance(cell, hero))
                .OrderBy(c => Vector3.Distance(c.transform.position, hero.transform.position))
                .First();
            _lane.Add(next);
            cell = next;
            Map.Presenter.RecolorToAnyColorCell(next, Color.red);
        }
        foreach (var edge in Map.Presenter.GetNeighbors(hero))
        {
            if (!_lane.Contains(edge) && !edge.IsBlocked)
            {
                _splash.Add(edge);
                Map.Presenter.RecolorToAnyColorCell(edge, SplashTint);
            }
        }
        ShowWindup();
        BootStrap.MusicManager.PlaySound("Button");
    }

    private void ShowWindup()
    {
        _warning.enabled = true;
        _windup = _warning.DOFade(.22f, .23f).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    internal int Threat(MapCell cell) => _lane.Contains(cell) ? Impact : _splash.Contains(cell) ? Splash : 0;

    private async UniTask DashAsync(MapCell hero)
    {
        int damage = Threat(hero);
        var aim = _lane[_lane.Count - 1];
        var landing = _lane.LastOrDefault(c => c.CanEnemyEnter);
        Cancel();
        if (landing)
        {
            landing.SetObjectOnCellBaforeAnim(gameObject);
        }
        var end = (landing ? landing : ThisMapSell).transform.position;
        await DOTween.Sequence().SetLink(gameObject)
            .Append(transform.DOJump(aim.transform.position, .25f, 1, .23f).SetEase(Ease.InQuad))
            .AppendCallback(() => BootStrap.MusicManager.PlaySound("Punch"))
            .Append(transform.DOMove(end, .15f).SetEase(Ease.OutQuad))
            .AsyncWaitForCompletion();
        if (!this)
        {
            return;
        }
        if (landing)
        {
            Map.MoveToCell(ThisMapSell, landing, gameObject);
        }
        if (damage > 0 && Map.Model.Player && Map.Model.Player.IsAlife)
        {
            await Map.Model.Player.GetDamage(damage, this);
        }
    }

    private void Cancel()
    {
        _windup?.Kill();
        _warning.enabled = false;
        _warning.color = Color.white;
        foreach (var cell in _lane.Concat(_splash))
        {
            Map.Presenter.RecolorToAnyColorCell(cell, cell.DefaultColor);
        }
        _lane.Clear();
        _splash.Clear();
    }

    protected override void Dead()
    {
        Cancel();
        base.Dead();
    }
}
