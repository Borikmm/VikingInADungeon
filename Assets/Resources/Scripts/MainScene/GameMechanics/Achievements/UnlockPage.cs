using UnityEngine;

[System.Serializable]
public sealed class UnlockPage
{
    public enum Emblem
    {
        Wait, Paths, Abyss, Axe, SkeletonArcher, Mage, Archer, Knife, Chasm, Boss,
        PowerRune, ShieldRune, Rocks, Barrel, Ice, Chandelier, Horn, Forge
    }

    public Emblem art;
    public string title;
    [TextArea] public string tip;
    public string bonus;

    public bool IsEnemy => art is Emblem.SkeletonArcher or Emblem.Mage or Emblem.Boss;

    public Sprite Icon => art switch
    {
        Emblem.Wait => SagaArt.Action(3),
        Emblem.Paths => SagaArt.Item(7),
        Emblem.Abyss or Emblem.Chasm => SagaArt.Item(1),
        Emblem.Axe => SagaArt.Item(3),
        Emblem.SkeletonArcher or Emblem.Mage or Emblem.Boss => null,
        Emblem.Archer => SagaArt.Actor(1),
        Emblem.Knife => SagaArt.ArcherAction(1),
        Emblem.PowerRune => HubArt.Rune(1),
        Emblem.ShieldRune => HubArt.Rune(2),
        Emblem.Rocks => SagaArt.Landscape(3),
        Emblem.Barrel => FieldArt.Barrel,
        Emblem.Ice => FieldArt.Ice,
        Emblem.Chandelier => FieldArt.Chandelier,
        Emblem.Horn => FieldArt.Horn,
        Emblem.Forge => FieldArt.Forge,
        _ => null
    };
}
