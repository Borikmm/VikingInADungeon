using System;
using UnityEngine;

internal static class TalentArt
{
    // Первые 30 клеток идут в порядке Feat, закреплённом в сохранениях.
    internal static Sprite Get(Feat feat) => feat switch
    {
        Feat.CheatDeath => TempleArt.Gift3,
        Feat.Thor => TempleArt.Gift4,
        _ when Feats.Unbounded(feat) => Legacy(Index(feat) - 50),
        _ => Slice(Index(feat))
    };

    internal static int Index(Feat feat) => feat switch
    {
        Feat.Giant => 44,
        Feat.Hunger => 45,
        Feat.Lure => 46,
        Feat.Call => 47,
        Feat.CheatDeath => 48,
        Feat.Thor => 49,
        _ when Feats.Unbounded(feat) => 50 + (int)feat - (int)Feat.HuntSeal,
        _ => (int)feat
    };

    internal static Sprite Get(string id) => Slice(Index(id));

    internal static Sprite Legacy(int index) =>
        SagaArt.Slice("Legacy", index, new Rect(index * 128, 0, 128, 128), 1024, 128);

    internal static int Index(string id) => id switch
    {
        "fury" => 30,
        "guard" => 31,
        "riposte" => 32,
        "bastion" => 33,
        "swing" => 34,
        "agility" => 35,
        "ambush" => 36,
        "quiver" => 37,
        "movingShot" => 38,
        "haste" => 39,
        "speed" => 40,
        "ward" => 41,
        "dash" => 42,
        "strike" => 43,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    private static Sprite Slice(int index)
    {
        const int size = 192;
        const int columns = 8;
        const int rows = 6;
        var cell = new Rect(index % columns * size, (rows - 1 - index / columns) * size, size, size);
        return SagaArt.Slice("Talents", index, cell, columns * size, rows * size);
    }
}
