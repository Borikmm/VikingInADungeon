using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class TankSkeleton : Warrior
{
    private int Mitigate(int damage)
    {
        return damage > 0 && DamageSources?.Contains(Feat.Thor) != true && UseSpecial()
            ? Mathf.Max(0, damage - DataBook.Int("rare.armour", 2))
            : damage;
    }

    public override UniTask<bool> GetDamage(int damage) => base.GetDamage(Mitigate(damage));

    public override UniTask GetDamage(int damage, BaseEntity whoAttacked) =>
        base.GetDamage(Mitigate(damage), whoAttacked);

    protected override void InitEntity()
    {
        InitRanked(EnemyType.tank);
    }
}
