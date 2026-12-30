using System;
using UnityEngine;

// A passage describes the permanent build. These values belong to the current turn only.
[Serializable]
internal sealed class PlayerSnapshot
{
    public int Cell, Health, MaxHealth, Axe, Shield;
    public bool HealOnKill, ShieldPending;
    public int ShieldsPending;
    public System.Collections.Generic.List<int> DroppedShields;
    public int SpeedRemaining, AgilityPeriod, AgilityRemaining;
    public bool BonusTurn;
    public int Ward, ProtectedTurns, EmpoweredTurns, ExtraDamage, Arrows, FreeSteps;
    public int GritPower;
    public bool CrySpent, RankedGuard;
    public int Guard, AimedShots, OpeningShots, ArmorPoints, Steps;
    public FloorBonus Bonus;
    public bool DashReady, IsBossFloor, AfterStep;
    public int[] ChargesUsed;
    public bool Charged, Grit, Covered, BonusStep, HasRune, Killed;
}

public sealed partial class RunBuild
{
    internal void CaptureTurn(PlayerSnapshot state)
    {
        state.Ward = Ward;
        state.ProtectedTurns = ProtectedTurns;
        state.EmpoweredTurns = EmpoweredTurns;
        state.ExtraDamage = ExtraDamage;
        state.DashReady = DashReady;
        state.Bonus = Bonus;
        state.Arrows = Arrows;
        state.FreeSteps = FreeSteps;
        state.Guard = Guard;
        state.RankedGuard = true;
        state.CrySpent = CrySpent;
        state.GritPower = Skills.GritPower;
        state.AimedShots = AimedShots;
        state.OpeningShots = OpeningShots;
        state.ArmorPoints = ArmorPoints;
        state.IsBossFloor = IsBossFloor;
        state.Steps = Steps;
        state.AfterStep = _afterStep;
        state.ChargesUsed = Skills.ChargesUsed;
        state.Charged = Skills.Charged;
        state.Grit = Skills.Grit;
        state.Covered = Skills.Covered;
        state.BonusStep = Skills.BonusStep;
        state.HasRune = Skills.HasRune;
        state.Killed = Skills.Killed;
    }

    internal void RestoreTurn(PlayerSnapshot state)
    {
        Ward = state.Ward;
        ProtectedTurns = state.ProtectedTurns;
        EmpoweredTurns = state.EmpoweredTurns;
        ExtraDamage = state.ExtraDamage;
        DashReady = state.DashReady;
        Bonus = state.Bonus;
        Arrows = state.Arrows;
        FreeSteps = state.FreeSteps;
        // Old snapshots stored a one-shot damage reduction instead of remaining hits.
        Guard = Math.Clamp(state.RankedGuard ? state.Guard : state.Guard > 0 ? GuardHits(SupportRank) : 0,
            0, GuardHits(SupportRank));
        CrySpent = state.CrySpent;
        AimedShots = state.AimedShots;
        OpeningShots = state.OpeningShots;
        ArmorPoints = state.ArmorPoints;
        IsBossFloor = state.IsBossFloor;
        Steps = state.Steps;
        _afterStep = state.AfterStep;
        Skills.ChargesUsed = state.ChargesUsed;
        Skills.Charged = state.Charged;
        int grit = Skills.Rank(Feat.Grit);
        Skills.GritPower = grit == 0 ? 0 : Math.Clamp(
            state.Grit && state.GritPower == 0 ? Skills.Power(Feat.Grit) : state.GritPower, 0, Feats.Cap(Feat.Grit, grit));
        Skills.Covered = state.Covered;
        Skills.BonusStep = state.BonusStep;
        Skills.HasRune = state.HasRune;
        Skills.Killed = state.Killed;
    }
}

public partial class SpeedManager
{
    internal void CaptureTurn(PlayerSnapshot state)
    {
        state.SpeedRemaining = _speedRemaining;
        state.AgilityPeriod = _agilityPeriod;
        state.AgilityRemaining = _agilityRemaining;
        state.BonusTurn = BonusTurn;
    }

    internal void RestoreTurn(PlayerSnapshot state)
    {
        _speedRemaining = state.SpeedRemaining;
        _agilityPeriod = state.AgilityPeriod;
        _agilityRemaining = state.AgilityRemaining;
        BonusTurn = state.BonusTurn;
        ColMoveForNextDoubleMove = Remaining;
    }
}

public abstract partial class Player
{
    internal PlayerSnapshot CaptureTurn()
    {
        var axe = MSManager.PlayerAxe ? MSManager.PlayerAxe.GetComponentInParent<MapCell>() : null;
        var state = new PlayerSnapshot
        {
            Cell = ThisMapSell.Number,
            Health = XP,
            MaxHealth = MaxHealth,
            Axe = axe ? axe.Number : 0,
            HealOnKill = _healOnKill,
            ShieldsPending = _shieldsPending
        };
        Build.CaptureTurn(state);
        _speedManager.CaptureTurn(state);
        return state;
    }

    internal void RestoreTurn(Descent passage, PlayerSnapshot state)
    {
        passage.Apply(this, continuingTurn: true);
        // Achievements earned on this expedition can change the next expedition's starting health.
        if (state.MaxHealth != MaxHealth)
        {
            _playerXPBar.ResetInit();
            _playerXPBar.SetXp(state.MaxHealth);
        }
        _xp = Mathf.Clamp(state.Health, 0, MaxHealth);
        _playerXPBar.GetDamage(MaxHealth - _xp);
        _isAlife = _xp > 0;
        Build.WardLimit = MaxHealth;
        Build.RestoreTurn(state);
        _healOnKill = state.HealOnKill;
        _shieldsPending = state.ShieldPending ? 1 : state.ShieldsPending;
        _speedManager.RestoreTurn(state);
        if (_speedManager.Remaining > 0 || _speedManager.BonusTurn)
        {
            _doubleTurnBadge ??= new DoubleTurnBadge(_canvas);
        }
        if (state.Axe > 0 && this is PlayerViking viking)
        {
            var axe = GetComponentInChildren<AxeThrow>();
            viking.CleanWeapon();
            var cell = Map.GetCellWithNumber(state.Axe);
            cell.SetObjectInside(axe.gameObject);
            Map.Model.WisdomCells.Remove((cell.X, cell.Y));
            MSManager.PlayerAxe = axe;
            var renderer = axe.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = AxeThrow.FreeOrder;
            renderer.enabled = true;
            axe.transform.rotation = Quaternion.Euler(0, 0, -21);
            if (cell.Pickup) axe.transform.position += new Vector3(.26f, -.06f);
        }
        if (state.DroppedShields != null && state.DroppedShields.Count > 0)
        {
            foreach (int number in state.DroppedShields)
            {
                GuardianShield.Place(this, _spriteRenderer, Map.GetCellWithNumber(number));
            }
        }
        else if (state.Shield > 0)
        {
            GuardianShield.Place(this, _spriteRenderer, Map.GetCellWithNumber(state.Shield));
        }
        else if (Build.Path == HeroPath.Guardian && Build.ArmorPoints > 0)
        {
            GuardianShield.Equip(_spriteRenderer);
        }
        RefreshStatus();
    }
}
