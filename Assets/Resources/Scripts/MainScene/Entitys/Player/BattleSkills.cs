using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;

// The same geometry drives highlights and the action, including on odd columns.
internal static class BattleSkills
{
    internal static int Distance(MapCell from, MapCell to) =>
        FlatHexGrid.Distance((from.X, from.Y), (to.X, to.Y));

    internal static MapCell Next(Map map, MapCell cell, HexDirection direction)
    {
        var (x, y) = FlatHexGrid.Step((cell.X, cell.Y), direction);
        return x < 0 || x >= map.X || y < 0 || y >= map.Y ? null : map.GetCellWithXY(x, y);
    }

    internal static MapCell Behind(Player player, MapCell target)
    {
        int distance = Distance(player.ThisMapSell, target);
        for (int d = 0; d < 6; d++)
        {
            var cell = player.ThisMapSell;
            for (int i = 0; i < distance && cell; i++)
            {
                cell = Next(player.Map, cell, (HexDirection)d);
            }
            if (cell == target)
            {
                return Next(player.Map, target, (HexDirection)d);
            }
        }
        return null;
    }

    internal static Enemy At(MapCell cell) =>
        cell && cell.EntityInside is Enemy enemy && enemy.IsAlife ? enemy : null;

    internal static IEnumerable<Enemy> Neighbors(Player player, MapCell center)
    {
        foreach (var cell in player.Map.Presenter.GetNeighbors(center))
        {
            var enemy = At(cell);
            if (enemy)
            {
                yield return enemy;
            }
        }
    }

    internal static void ShowRoll(Player player)
    {
        int count = player.Build.Skills.Power(Feat.Roll);
        if (count < 1 || !player.Build.Skills.Ready(Feat.Roll))
        {
            return;
        }
        for (int d = 0; d < 6; d++)
        {
            var cell = Next(player.Map, player.ThisMapSell, (HexDirection)d);
            for (int n = 0; n < count && At(cell); n++)
            {
                cell = Next(player.Map, cell, (HexDirection)d);
                if (cell && !cell.HasCrate && cell.CanHeroEnter)
                {
                    player.Map.Presenter.RecolorToGreenCell(cell);
                    break;
                }
            }
        }
    }

    internal static void Roll(Player player)
    {
        SkillFX.Signal(player, Feat.Roll);
        if (player.Build.Skills.Rank(Feat.Roll) < 2) return;
        foreach (var enemy in Neighbors(player, player.ThisMapSell))
        {
            if (enemy is Archer or Mag) enemy.Stun();
        }
    }

    internal static bool StopShot(Enemy enemy)
    {
        if (enemy.Map.Events?.AttacksBlocked == true)
        {
            return true;
        }
        if (!enemy.Silenced)
        {
            return false;
        }
        enemy.Silenced = false;
        SkillFX.Signal(enemy, Feat.Disarm);
        return true;
    }

    internal static async UniTask Approach(Enemy enemy)
    {
        var player = enemy.Map.Model.Player;
        if (!player || player.XP <= 0 || enemy.Intercepted || !enemy.IsAlife ||
            !player.Build.Skills.Ready(Feat.Intercept) || Distance(enemy.ThisMapSell, player.ThisMapSell) != 1)
        {
            return;
        }
        enemy.Intercepted = true;
        await Trigger(player, enemy, Feat.Intercept);
    }

    internal static void AfterStep(Player player)
    {
        var skills = player.Build.Skills;
        if (skills.Ready(Feat.Disarm))
        {
            foreach (var enemy in Neighbors(player, player.ThisMapSell))
            {
                if ((enemy is Mag || enemy is Archer) && !enemy.Stunned && !enemy.Silenced && skills.Spend(Feat.Disarm))
                {
                    enemy.Silenced = true;
                    SkillFX.Signal(enemy, Feat.Disarm);
                }
            }
        }
    }

    internal static void Collected(Player player) => player.Build.Skills.HasRune = true;
    internal static void Crate(Player player, MapCell cell) => Armor(player, Feat.Stock);

    internal static void Armor(Player player, Feat feat)
    {
        var build = player.Build;
        if (player.XP > 0 && build.Ward < build.WardLimit && build.Skills.Spend(feat))
        {
            int before = build.Ward;
            build.AddArmor(build.Skills.Power(feat));
            SkillFX.Signal(player, feat, "+" + (build.Ward - before));
            player.RefreshStatus();
        }
    }

    internal static bool CancelStep(Player player)
    {
        if (!player.Build.Skills.BonusStep || !player.CanAction || player.IsBusy)
        {
            return false;
        }
        player.Build.Skills.BonusStep = false;
        player.CompleteFieldAction();
        return true;
    }

    internal static bool ExtraStep(Player player)
    {
        var skills = player.Build.Skills;
        bool rune = skills.HasRune;
        bool kill = skills.Killed;
        skills.Killed = skills.HasRune = false;
        if (MSManager.MapHollow || player.XP <= 0 || !(kill || rune))
        {
            return false;
        }
        var feat = kill ? Feat.Chase : Feat.Retreat;
        if (!skills.Spend(feat))
        {
            return false;
        }
        skills.BonusStep = true;
        SkillFX.Signal(player, feat);
        BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
        return true;
    }

    internal static void Waiting(Player player)
    {
        if (player.Build.Skills.Ready(Feat.Rest) && !Neighbors(player, player.ThisMapSell).Any())
        {
            Armor(player, Feat.Rest);
        }
    }

    internal static void Returning(Player player, MapCell axe)
    {
        if (!axe)
        {
            return;
        }
        var skills = player.Build.Skills;
        if (skills.Ready(Feat.Hook) && FieldEvents.Hook(player, axe))
        {
            skills.Spend(Feat.Hook);
            SkillFX.Signal(player, Feat.Hook);
        }
        if (!skills.Ready(Feat.ReturnHit))
        {
            return;
        }

        // Pick the closest enemy to the hero on the segment, including the axe cell.
        Vector3 start = player.ThisMapSell.transform.position;
        Vector3 line = axe.transform.position - start;
        float limit = line.sqrMagnitude + .001f;
        Enemy target = null;
        foreach (var entity in player.Map.entitiesOnMap)
        {
            if (entity is not Enemy enemy || !enemy || !enemy.IsAlife)
            {
                continue;
            }
            Vector3 delta = enemy.ThisMapSell.transform.position - start;
            if (delta.sqrMagnitude >= limit || Vector3.Dot(delta, line) < 0 ||
                (delta - Vector3.Project(delta, line)).sqrMagnitude > .32f)
            {
                continue;
            }
            limit = delta.sqrMagnitude;
            target = enemy;
        }
        if (target)
        {
            Trigger(player, target, Feat.ReturnHit).Forget();
        }
    }

    // GetDamage changes health before yielding for animation. Both victims of one swing
    // receive damage at the moment of impact and share its charged weapon.
    private static UniTask<bool> Apply(Enemy enemy, int amount, List<Feat> effects, bool weapon = false)
    {
        if (!enemy || !enemy.IsAlife)
        {
            return UniTask.FromResult(false);
        }
        enemy.DamageSources = effects;
        try
        {
            var cell = enemy.ThisMapSell;
            var hit = enemy.GetDamage(amount);
            if (enemy && !enemy.IsAlife && enemy.Map) enemy.Map.Deep?.Killed(enemy, cell, weapon);
            return hit;
        }
        finally
        {
            enemy.DamageSources = null;
        }
    }

    internal static UniTask<bool> Damage(Enemy enemy, int amount, Feat feat) =>
        Apply(enemy, amount, new List<Feat> { feat });

    internal static UniTask<bool> HeroDamage(Enemy enemy, int amount) => Apply(enemy, amount, null);

    private static UniTask<bool> Trigger(Player player, Enemy enemy, Feat feat)
    {
        var skills = player.Build.Skills;
        return enemy && enemy.IsAlife && skills.Spend(feat)
            ? Damage(enemy, skills.Power(feat), feat) : UniTask.FromResult(false);
    }

    internal static bool Healthy(Enemy target) => target.XP >=
        (target is DungeonBoss boss ? boss.HealthLimit : target.FullHealth);

    internal static bool Wall(MapCell cell) => cell && (cell.HasCrate || cell.IsRock);

    internal static bool WallBonus(Player player, MapCell target, MapCell behind) =>
        player.Build.Skills.Rank(Feat.Wall) >= 3
            ? player.Map.Presenter.GetNeighbors(target).Any(Wall)
            : Wall(behind);

    internal static async UniTask<bool> Attack(Player player, Enemy enemy, int damage,
        bool thrown = false, bool melee = false, bool secondary = false, bool grit = false)
    {
        if (!enemy || !enemy.IsAlife)
        {
            return false;
        }
        if (!player.HasAxe && !thrown && !player.Build.IsArcher)
        {
            return await HeroDamage(enemy, damage);
        }

        var skills = player.Build.Skills;
        var cell = enemy.ThisMapSell;
        var behind = Behind(player, cell);
        var effects = new List<Feat>(4);
        void Boost(Feat feat)
        {
            effects.Add(feat);
            damage += skills.Power(feat);
        }

        if (!secondary)
        {
            var condition = Healthy(enemy) ? Feat.Pierce : Feat.Finish;
            if (skills.Spend(condition))
            {
                Boost(condition);
            }
        }
        // HitPower already included prepared effects once, even for a two-target swing.
        if (skills.Charged)
        {
            effects.Add(Feat.Charge);
        }
        if (grit)
        {
            effects.Add(Feat.Grit);
        }
        if (enemy.Dented)
        {
            Boost(Feat.Dent);
            enemy.Dented = false;
        }
        if (WallBonus(player, cell, behind) && skills.Spend(Feat.Wall))
        {
            Boost(Feat.Wall);
        }

        int excess = (player.Map.Deep?.Mitigate(enemy, damage) ?? damage) - enemy.XP;
        var hit = Apply(enemy, damage, effects, true);
        bool killed = !enemy.IsAlife || enemy.XP <= 0;
        if (!melee)
        {
            skills.Charged = false;
        }
        if (killed)
        {
            skills.Killed = true;
            if (excess > 0 && At(behind) is Enemy next && skills.Spend(Feat.Split))
            {
                await Damage(next, Mathf.Min(excess, skills.Power(Feat.Split)), Feat.Split);
            }
        }
        else if (thrown && skills.Spend(Feat.Pin))
        {
            Pin(enemy);
            if (skills.Power(Feat.Pin) > 1)
            {
                var other = Neighbors(player, cell).FirstOrDefault(candidate => !candidate.Rooted);
                if (other)
                {
                    Pin(other);
                }
            }
        }
        if (thrown)
        {
            await Bounce(player, cell);
        }
        return await hit;
    }

    private static void Pin(Enemy enemy)
    {
        enemy.Rooted = true;
        SkillFX.Signal(enemy, Feat.Pin);
    }

    internal static async UniTask ThrownCrate(Player player, MapCell crate)
    {
        var skills = player.Build.Skills;
        if (skills.Ready(Feat.Chips))
        {
            var targets = Neighbors(player, crate).Take(2).ToArray();
            if (targets.Length > 0 && skills.Spend(Feat.Chips))
            {
                await UniTask.WhenAll(targets.Select(target => Damage(target, skills.Power(Feat.Chips), Feat.Chips)));
            }
        }
        await Bounce(player, crate);
    }

    private static async UniTask Bounce(Player player, MapCell target)
    {
        if (!player.Build.Skills.Ready(Feat.Bounce))
        {
            return;
        }

        // Resolve after Split or Chips. An empty ring costs no charge.
        var neighbors = Neighbors(player, target).Where(enemy => enemy.XP > 0).ToArray();
        if (neighbors.Length > 0)
        {
            int index = neighbors.Length == 1 ? 0 : Random.Range(0, neighbors.Length);
            await Trigger(player, neighbors[index], Feat.Bounce);
        }
    }

    internal static async UniTask DoubleSwing(Player player, BaseEntity[] targets, bool first, bool second, int repeated)
    {
        if (player.Build.Path != HeroPath.Berserker || !player.HasAxe || player.XP <= 0)
        {
            return;
        }

        int kills = (first ? 1 : 0) + (second ? 1 : 0);
        var skills = player.Build.Skills;
        if (kills == 1 && targets[first ? 1 : 0] is Enemy survivor && survivor && survivor.IsAlife &&
            skills.Spend(Feat.Press))
        {
            int rank = skills.Rank(Feat.Press);
            int extra = rank == 4 ? Mathf.Max(0, repeated) : skills.Power(Feat.Press);
            if (extra > 0 && await Damage(survivor, extra, Feat.Press))
            {
                kills++;
            }
            else if (rank == 3 && survivor && survivor.IsAlife)
            {
                survivor.Stun();
            }
        }
        FieldEvents.BerserkerSwing(Campaign.CurrentFloor, kills);
        if (kills == 2)
        {
            int heal = DataBook.Int("berserker.heal", 2);
            if (player.XP + heal > player.MaxHealth)
            {
                Armor(player, Feat.Overflow);
            }
            player.Heal(heal);
        }
    }
}
