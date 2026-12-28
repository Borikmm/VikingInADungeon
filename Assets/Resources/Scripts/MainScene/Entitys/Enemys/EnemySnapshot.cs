using System;
using UnityEngine;

// A settled turn contains positions and pending attacks, never references to scene objects.
[Serializable]
internal sealed class EnemySnapshot
{
    public EnemyType Type;
    public int Cell;
    public int Rank;
    public int Health;
    public int FullHealth;
    public int Damage;
    public bool Rare;
    public bool Keeper;
    public bool Spent;
    public bool Rooted;
    public bool Silenced, Stunned;
    public bool Dented;
    public bool Intercepted;
    public bool Charging;
    public bool Roger;
    public bool Hound;
    public int Prisoner;
    public int Previous;
    public int[] Lane;
    public int[] Splash;
    public bool FacingLeft;
    public StagesBoss Phase;
    public bool SkipEntry;
    public bool SkipDefense;
    public int Armor;
    public int DashCountdown;
    public int[] Warning;
    public int AxeTarget;
    public float AxeAngle;

    internal static EnemySnapshot Capture(Enemy enemy)
    {
        if (enemy.SavedState != null)
        {
            return enemy.SavedState;
        }
        var state = new EnemySnapshot
        {
            Type = enemy is DungeonBoss ? EnemyType.Boss : enemy.Type,
            Cell = enemy.ThisMapSell.Number,
            Rank = enemy.Rank,
            Health = enemy.XP,
            FullHealth = enemy.FullHealth,
            Damage = enemy.Damage,
            Rare = enemy.IsRare,
            Keeper = enemy.IsKeeper,
            Spent = enemy.SpecialSpent,
            Rooted = enemy.Rooted,
            Silenced = enemy.Silenced,
            Stunned = enemy.Stunned,
            Dented = enemy.Dented,
            Intercepted = enemy.Intercepted,
            Charging = enemy is Brute { IsCharging: true },
            Roger = enemy is HostileRoger,
            Hound = enemy is ChainHound
        };
        if (enemy is DungeonBoss boss)
        {
            boss.CaptureStage(state);
        }
        else if (enemy is ChainHound hound)
        {
            hound.CaptureGuard(state);
        }
        return state;
    }

    internal Enemy Spawn(Map map, MapCell rescue)
    {
        var cell = map.GetCellWithNumber(Cell);
        if (!cell || cell.IsBlocked || cell.EntityInside || cell.HasAlly ||
            !map.Model.WisdomCells.Contains((cell.X, cell.Y)))
        {
            return null;
        }
        Enemy enemy;
        if (Hound)
        {
            var hound = new GameObject("Chain Hound").AddComponent<ChainHound>();
            hound.Guard(rescue ? rescue : map.GetCellWithNumber(Prisoner));
            enemy = hound;
        }
        else if (Roger)
        {
            enemy = new GameObject("Roger").AddComponent<HostileRoger>();
        }
        else
        {
            enemy = map.EntitysManager.CreateEnemy(Type);
        }
        enemy.RestoreState(this);
        map.SpawnEnemyOnCell(enemy, cell.X, cell.Y);
        return enemy;
    }
}
