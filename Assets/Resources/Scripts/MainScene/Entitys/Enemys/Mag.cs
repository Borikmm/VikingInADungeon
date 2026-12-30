using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public class Mag : Enemy, IShowRangeAttack
{

    [SerializeField] private int attackRange = 2; // Радиус атаки

    [SerializeField] GameObject _fireballPrefub;
    private GameObject _fireball;
    [SerializeField] float _fireballSpeed;

    protected override void InitEntity()
    {
        attackRange = DataBook.Int("mag.range", attackRange);
        InitRanked(EnemyType.mag);
    }

    public override void Move(MapCell target)
    {

    }
    private async UniTask CastAsync(Transform target)
    {
        BootStrap.MusicManager.PlaySound("Magic");
        Vector3 launch = transform.position;
        Vector3 direction = target.position - launch;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        _fireball = Instantiate(_fireballPrefub, launch, Quaternion.Euler(0, 0, angle));
        // Retain the prefab's render layer, but use the same animation as the lesson.
        if (_fireball.TryGetComponent<Animator>(out var animation))
        {
            animation.enabled = false;
        }
        var image = _fireball.GetComponent<SpriteRenderer>();
        image.sprite = MageFlame.Frame(0);
        float duration = Mathf.Clamp(direction.magnitude / Mathf.Max(.1f, _fireballSpeed), .28f, .58f);
        Vector3 end = Vector3.MoveTowards(target.position, launch, .17f);
        await DOVirtual.Float(0, 1, duration, progress =>
        {
            image.sprite = MageFlame.Frame(progress * duration);
            image.transform.position = Vector3.Lerp(launch, end, progress);
            float scale = .43f + .62f * Mathf.SmoothStep(0, 1, progress * 4);
            scale += .25f * Mathf.SmoothStep(0, 1, (progress - .8f) * 5);
            image.transform.localScale = Vector3.one * scale;
        }).SetEase(Ease.InQuad).SetLink(_fireball).AsyncWaitForCompletion();
    }

    public async override UniTask Action()
    {
        if (!_isDeadOnNextIter)
        {
            await MoveMagTowardsPlayer(ThisMapSell, Map.GetPlayerCell());
        }
    }

    internal override bool CanTargetHero(MapCell hero) => CanShootPlayer(ThisMapSell, hero);

    private bool CanShootPlayer(MapCell thisCell, MapCell playerCell)
    {
        var attackableCells = GetAttackableCells(thisCell.Number);

        foreach (var cell in attackableCells)
        {
            if (cell == playerCell)
            {
                return true;
            }
        }

        return false;
    }

    private async UniTask MoveMagTowardsPlayer(MapCell thisCell, MapCell playerCell)
    {
        var player = playerCell.EntityInside;
        if (player == null || !player.IsAlife)
        {
            return;
        }

        if (CanShootPlayer(thisCell, playerCell))
        {
            if (BattleSkills.StopShot(this))
            {
                return;
            }
            var shield = GuardianShield.Intercept(this, playerCell);
            await CastAsync(shield ? shield.transform : playerCell.transform);
            if (this)
            {
                Destroy(_fireball);
                if (shield)
                {
                    shield.AbsorbShot();
                }
                else if (player && player.IsAlife)
                {
                    int before = player.XP;
                    int hit = Map.Deep?.Intercept(this, playerCell, _damage) ?? _damage;
                    if (hit > 0) await player.GetDamage(hit, this);
                    if (this && IsAlife && player && player.XP < before && UseSpecial())
                    {
                        Restore(DataBook.Int("rare.leech", 2));
                    }
                }
            }
            return;
        }

        await MoveToOpenCell(FindFiringPosition(playerCell, CanShootPlayer));
    }

    public List<MapCell> GetUpDownLines(int cellId)
    {
        int Down = cellId, Up = cellId;

        List<MapCell> result = new List<MapCell>();

        for (int i = 0; i < attackRange; i++)
        {
            AddNotNull(result, Map.Presenter.GetUpLineCell(ref Up));
            AddNotNull(result, Map.Presenter.GetDownLineCell(ref Down));
        }

        return result;
    }

    public List<MapCell> GetLeftRightDoubleLines(int cellId)
    {
        List<MapCell> result = new List<MapCell>();

        var left = Map.GetCellWithNumber(cellId);
        var right = left;
        for (int i = 2; i <= attackRange; i += 2)
        {
            left = left ? Map.Presenter.GetLeftDoubleCell(left.Number) : null;
            right = right ? Map.Presenter.GetRightDoubleCell(right.Number) : null;
            AddNotNull(result, left);
            AddNotNull(result, right);
        }

        return result;
    }

    private List<MapCell> GetAttackableCells(int cellId)
    {

        List<MapCell> result = GetUpDownLines(cellId);

        result.AddRange(GetLeftRightDoubleLines(cellId));

        var origin = Map.GetCellWithNumber(cellId);
        foreach (var cell in Map.Presenter.GetNeighbors(origin))
        {
            if (!cell.IsBlocked && !result.Contains(cell))
            {
                result.Add(cell);
            }
        }
        return result;

    }

    private void AddNotNull(List<MapCell> list, MapCell value)
    {
        if (value != null)
        {
            if (value.gameObject.layer == 7) return;

            if (value.IsBlocked) return;

            list.Add(value);
        }
    }

    public void ShowAttackRange()
    {
        if (_isDeadOnNextIter) return;

        //Debug.Log($"Получаю клетки вокруг {ThisMapSell.Number}");
        var attackableCells = GetAttackableCells(ThisMapSell.Number);

        // Перекрашиваем клетки, на которые лучник может атаковать
        Map.Presenter.SeeEnemysMove = true;
        foreach (var cell in attackableCells)
        {
            Map.Presenter.RecolorToGreenCell(cell);
        }
    }
}
