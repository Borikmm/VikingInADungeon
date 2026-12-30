using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

// Номера клеток нужны только на границе сохранения. В бою печать и роль следуют за фигурой.
[Serializable]
public sealed class DeepSnapshot
{
    [Serializable]
    public sealed class Rift
    {
        public int Cell, Left;
        public bool Fresh;
    }

    public int Floor;
    public DeepTrial Trial;
    public int Carrier, Marked, HunterTurns, RainTurns;
    public int Smoke, Banner, Kills;
    public List<int> Rain = new();
    public List<int> Steps = new();
    public List<Rift> Rifts = new();
}

internal sealed class DeepBattle
{
    private readonly Map _map;
    private readonly Player _hero;
    private readonly DeepMarks _marks;
    private Enemy _carrier, _marked;
    internal readonly DeepSnapshot State;
    internal bool Fast => (State.HunterTurns + 1L) % DeepRules.HuntEvery == 0;
    internal Enemy Carrier => Alive(_carrier) ? _carrier : null;
    internal Enemy Marked => Alive(_marked) ? _marked : null;
    private RunSkills Skills => _hero.Build.Skills;
    private IEnumerable<Enemy> Enemies => _map.entitiesOnMap.OfType<Enemy>().Where(Alive);
    private static bool Alive(Enemy enemy) => enemy && enemy.IsAlife && enemy.ThisMapSell;

    private DeepBattle(Map map, DeepSnapshot state)
    {
        _map = map;
        _hero = map.Model.Player;
        _marks = new DeepMarks(map);
        State = state;
    }

    internal static void Enter(Map map, int floor, FloorSnapshot saved = null)
    {
        map.Deep?.Finish();
        if (floor <= Campaign.Last || saved?.Cleared == true) return;
        // Старую партию продолжаем без ретроактивного назначения испытания и эффектов.
        var data = saved?.Deep;
        if (saved != null && data?.Floor != floor) return;
        var battle = new DeepBattle(map, data ?? new DeepSnapshot { Floor = floor, Trial = DeepRules.Trial(floor) });
        map.Deep = battle;
        if (data != null)
        {
            battle._carrier = battle.At(data.Carrier);
            battle._marked = battle.At(data.Marked);
        }
        else battle.SetUp();
        battle.Refresh();
    }

    internal DeepSnapshot Capture()
    {
        State.Carrier = Carrier ? Carrier.ThisMapSell.Number : 0;
        State.Marked = Marked ? Marked.ThisMapSell.Number : 0;
        return State;
    }

    private Enemy At(int cell) => cell > 0 ? BattleSkills.At(_map.GetCellWithNumber(cell)) : null;

    private void SetUp()
    {
        if (State.Trial is DeepTrial.Bearer or DeepTrial.Hunt)
        {
            _carrier = Enemies.Where(e => e.Type == EnemyType.warrior && e.GetType() == typeof(Warrior))
                .OrderBy(e => e.IsRare).ThenBy(e => e.ThisMapSell.Number).FirstOrDefault();
        }
        if (Skills.Ready(Feat.HuntSeal))
        {
            _marked = Enemies.OrderByDescending(e => e.FullHealth).ThenBy(e => e.ThisMapSell.Number).FirstOrDefault();
        }
        if (Skills.Ready(Feat.ReturnBanner)) State.Banner = _hero.ThisMapSell.Number;
    }

    internal bool Protected(Enemy enemy) => State.Trial == DeepTrial.Bearer && Carrier && enemy != Carrier &&
        Alive(enemy) && BattleSkills.Distance(enemy.ThisMapSell, Carrier.ThisMapSell) == 1;

    internal int Mitigate(Enemy enemy, int damage) => Protected(enemy) ? DeepRules.Guard(damage) : damage;

    internal void Acting(BaseEntity actor)
    {
        if (State.Trial == DeepTrial.Hunt && actor == Carrier)
            State.HunterTurns = (int)((State.HunterTurns + 1L) % DeepRules.HuntEvery);
    }

    internal bool Accelerated(Enemy enemy) =>
        State.Trial == DeepTrial.Hunt && enemy == Carrier && State.HunterTurns == 0;

    // Выстрел уже прошёл проверку отмены и лежащего щита. Дым срабатывает на трассе, а не у цели.
    internal int Intercept(Enemy shooter, MapCell target, int damage)
    {
        if (damage <= 0 || State.Smoke <= 0 || !Skills.Ready(Feat.SmokeTrail)) return damage;
        var smoke = _map.GetCellWithNumber(State.Smoke);
        if (!smoke || !GuardianShield.Crosses(shooter, target, smoke)) return damage;
        Skills.Spend(Feat.SmokeTrail);
        State.Smoke = 0;
        Refresh();
        SkillFX.Signal(_hero, Feat.SmokeTrail);
        return Math.Max(0, damage - Skills.Power(Feat.SmokeTrail));
    }

    internal async UniTask Step(MapCell from)
    {
        var to = _hero.ThisMapSell;
        if (!from || !to || from == to || MSManager.MapHollow) return;
        if (Skills.Ready(Feat.SmokeTrail)) State.Smoke = from.Number;
        if (State.Banner == to.Number && State.Kills >= DeepRules.Kills && Skills.Spend(Feat.ReturnBanner))
        {
            State.Banner = 0;
            int missing = _hero.MaxHealth - _hero.XP;
            if (missing > 0) _hero.Heal(Math.Min(missing, Skills.Power(Feat.ReturnBanner)));
            SkillFX.Signal(_hero, Feat.ReturnBanner);
        }
        if (Skills.Ready(Feat.ThunderRing) && !State.Steps.Contains(to.Number))
        {
            State.Steps.Add(to.Number);
            if (State.Steps.Count >= DeepRules.Runes)
            {
                var targets = Enemies.OrderBy(e => BattleSkills.Distance(to, e.ThisMapSell))
                    .ThenBy(e => e.ThisMapSell.Number).Take(DeepRules.Targets).ToArray();
                if (targets.Length > 0 && Skills.Spend(Feat.ThunderRing))
                {
                    State.Steps.Clear();
                    await Hit(targets, Feat.ThunderRing);
                }
            }
        }
        Refresh();
    }

    // Вызывается только в момент нанесения урона героем. Окружение и помощники идут своим путём.
    internal void Killed(Enemy victim, MapCell cell, bool weapon)
    {
        if (!cell || MSManager.MapHollow) return;
        if (State.Banner > 0 && State.Kills < DeepRules.Kills) State.Kills++;
        if (weapon && Skills.Spend(Feat.FlameLegacy))
        {
            State.Rifts.Add(new DeepSnapshot.Rift { Cell = cell.Number, Left = DeepRules.Crack, Fresh = true });
        }
        if (weapon && Marked && Marked != victim && Skills.Spend(Feat.HuntSeal))
        {
            // Получение урона синхронно, только вспышка заканчивается позже.
            BattleSkills.Damage(Marked, Skills.Power(Feat.HuntSeal), Feat.HuntSeal).Forget();
        }
        Refresh();
    }

    internal void Entered(Enemy enemy)
    {
        int address = enemy.ThisMapSell.Number;
        for (int i = State.Rifts.Count - 1; i >= 0 && Alive(enemy); i--)
        {
            if (State.Rifts[i].Cell != address) continue;
            State.Rifts.RemoveAt(i);
            var targets = Enemies.Where(e => BattleSkills.Distance(e.ThisMapSell, enemy.ThisMapSell) <= 1).ToArray();
            Hit(targets, Feat.FlameLegacy).Forget();
        }
        Refresh();
    }

    private UniTask<bool[]> Hit(Enemy[] targets, Feat feat)
    {
        int power = Skills.Power(feat);
        return UniTask.WhenAll(targets.Select(e => BattleSkills.Damage(e, power, feat)).ToArray());
    }

    internal async UniTask BeforeReply()
    {
        if (State.Rain.Count == 0) return;
        bool heroHit = State.Rain.Contains(_hero.ThisMapSell.Number);
        var victims = Enemies.Where(e => State.Rain.Contains(e.ThisMapSell.Number)).ToArray();
        int damage = EnemyRanks.Stats(EnemyType.warrior, 3).damage + Campaign.BonusDamage;
        _marks.Impact(State.Rain);
        State.Rain.Clear();
        Refresh();
        var heroHitTask = heroHit ? _hero.TakeHazardAsync(damage) : UniTask.FromResult(false);
        var hits = victims.Select(e => e.GetDamage(damage)).ToArray();
        await heroHitTask;
        await UniTask.WhenAll(hits);
    }

    internal void AfterReply()
    {
        State.Smoke = 0;
        foreach (var crack in State.Rifts)
        {
            if (crack.Fresh) crack.Fresh = false;
            else crack.Left--;
        }
        State.Rifts.RemoveAll(crack => crack.Left <= 0);
        if (State.Trial == DeepTrial.Rain && ++State.RainTurns >= DeepRules.RainEvery)
        {
            State.RainTurns = 0;
            MarkRain();
        }
        Refresh();
    }

    private void MarkRain()
    {
        var hero = _hero.ThisMapSell;
        var exits = _map.Presenter.GetNeighbors(hero).Where(c => c.CanHeroEnter && !c.HasCrate).ToList();
        var safe = exits.Count == 0 ? hero : exits[Random.Range(0, exits.Count)];
        var candidates = _map.Model.NumberDictMapCells.Values
            .Where(c => c != safe && !c.IsBlocked && !c.HasCrate).ToList();
        // Гарантируем путь для обычного шага, даже у края. Если герой заперт, его не метим.
        if (candidates.Remove(hero)) State.Rain.Add(hero.Number);
        var foes = candidates.Where(c => BattleSkills.At(c)).ToList();
        while (State.Rain.Count < DeepRules.RainCells && candidates.Count > 0)
        {
            var pool = foes.Count > 0 ? foes : candidates;
            var target = pool[Random.Range(0, pool.Count)];
            candidates.Remove(target);
            State.Rain.Add(target.Number);
            foes.Clear();
        }
    }

    internal void Refresh()
    {
        if (_map && _map.Deep == this) _marks.Draw(this, Skills);
    }

    internal void Finish()
    {
        _marks.Clear();
        _map.Deep = null;
    }
}
