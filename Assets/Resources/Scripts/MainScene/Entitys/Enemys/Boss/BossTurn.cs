using System;
using System.Collections.Generic;
using System.Linq;

internal enum BossStep
{
    Start, Shield, Pursue, Fury, Ram, Substitute, Strip, Ember, Jump, Crown, Rays, Rotate
}

// One settled response. Unity serializes values, never scene objects. Both halves of
// the Lord use the same instance and rejoin it on the first frame after loading.
[Serializable]
internal sealed class BossTurn
{
    public BossStep Step;
    public int Ordinary, SeriesPhase, Strike, Axis, Target, Damage, EchoDamage;
    public bool Chase, TrailShown, JumpShown;
    public int[] Zone = Array.Empty<int>();
    public int[] Trail = Array.Empty<int>();
    public int[] Echo = Array.Empty<int>();

    internal BossTurn Copy() => (BossTurn)MemberwiseClone(); // Replace arrays, never mutate in place.

    internal void Mark(BossStep step, IEnumerable<MapCell> cells, int power, MapCell target = null)
    {
        Step = step;
        Zone = cells.Select(cell => cell.Number).ToArray();
        Damage = power;
        Target = target ? target.Number : 0;
    }

    internal void Clear(BossStep next = BossStep.Start)
    {
        Zone = Array.Empty<int>();
        Echo = Array.Empty<int>();
        Target = Damage = EchoDamage = 0;
        Step = next;
    }

    internal void Present(DungeonBoss boss, bool restored = false)
    {
        var motion = boss.Motion;
        var map = boss.Map;
        bool axe = boss.Role != "crown";
        bool crown = boss.Role != "axe";
        if (axe && Campaign.CurrentFloor == 100)
            motion.Trail(Trail.Select(map.GetCellWithNumber));
        string clip = Step switch
        {
            BossStep.Shield => "shield",
            BossStep.Fury => "fury",
            BossStep.Ram => "ram",
            BossStep.Strip when axe => "strip",
            BossStep.Jump => Chase ? "chase" : "jump",
            BossStep.Rays or BossStep.Rotate when crown => "rays",
            _ => null
        };
        if (clip != null && Zone.Length > 0)
        {
            var target = Target > 0 ? map.GetCellWithNumber(Target) : null;
            motion.Warn(clip, Zone.Select(map.GetCellWithNumber), Damage, restored, target);
        }
        if (axe && Echo.Length > 0)
            motion.Warn("echo", Echo.Select(map.GetCellWithNumber), EchoDamage, restored);
    }
}
