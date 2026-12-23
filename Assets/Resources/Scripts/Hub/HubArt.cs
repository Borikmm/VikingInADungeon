using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public static class HubArt
{
    // Rectangles use bottom-left pixels in the original PNGs, before Unity scales the sheets.
    private static readonly Rect[] Trainee =
    {
        new(71, 511, 397, 468), new(572, 511, 387, 503), new(1037, 511, 440, 478),
        new(55, 14, 424, 457), new(553, 14, 388, 465), new(1052, 14, 394, 465)
    };

    private static readonly Rect[] Jarl =
    {
        new(5, 522, 481, 498), new(540, 522, 426, 499), new(1022, 522, 487, 502),
        new(22, 14, 464, 501), new(517, 14, 437, 496), new(1018, 14, 447, 496)
    };

    private static readonly Rect[] Stalls =
    {
        new(31, 643, 576, 589), new(645, 649, 587, 566), new(31, 24, 562, 580), new(634, 23, 597, 584)
    };

    private static readonly Dictionary<(string, int), Sprite> Cache = new();

    public static Sprite Coin => Goods(0);
    public static Sprite EmptySlot => Goods(1);
    internal static Sprite Star => Goods(10);
    internal static Sprite Shadow => Goods(11);
    internal static Sprite Bag => Goods(7);

    public static Sprite Hero(HeroPath path, bool archer, int tier)
    {
        int i = Figure(path, archer);
        return tier switch
        {
            0 => Clip("Trainees", i, Trainee[i], 1536, 1024),
            2 => Clip("Jarls", i, Jarl[i], 1536, 1024),
            _ => archer ? SagaArt.Actor(1) : SagaArt.Viking(path)
        };
    }

    public static Sprite Portrait(HeroPath path, bool archer, int tier)
    {
        int i = Figure(path, archer);
        return tier switch
        {
            0 => Clip("TraineesPortraits", i, new Rect(24 + i % 3 * 512, i < 3 ? 530 : 18, 462, 473), 1536, 1024),
            2 => Clip("JarlsPortraits", i, new Rect(18 + i % 3 * 512, i < 3 ? 541 : 28, 471, 480), 1536, 1024),
            _ => archer ? SagaArt.Portrait(1) : SagaArt.VikingPortrait(path)
        };
    }

    // Centre between the warrior's boots. Capes, weapons and shields have different widths.
    public static float FootX(HeroPath path, bool archer, int tier)
    {
        if (archer)
        {
            return tier switch { 0 => .485f, 2 => .515f, _ => .54f };
        }
        return (tier, path) switch
        {
            (0, HeroPath.Berserker) => .45f,
            (0, HeroPath.Guardian) => .53f,
            (0, HeroPath.Thrower) => .48f,
            (0, _) => .445f,
            (2, HeroPath.Berserker) => .54f,
            (2, HeroPath.Guardian) => .59f,
            (2, _) => .60f,
            (_, HeroPath.Berserker) => .455f,
            (_, HeroPath.Guardian) => .525f,
            (_, HeroPath.Thrower) => .535f,
            _ => .55f
        };
    }

    public static Vector3 AxeOffset(HeroPath path, int tier)
    {
        if (tier == 1)
        {
            return SagaArt.AxeOffset(path);
        }
        // Calibrated to the empty hand at the right edge, with the grip below the axe head.
        return (tier, path) switch
        {
            (0, HeroPath.Berserker) => new Vector3(.52f, .31f),
            (0, HeroPath.Guardian) => new Vector3(.55f, .285f),
            (0, HeroPath.Thrower) => new Vector3(.56f, .32f),
            (0, _) => new Vector3(.57f, .305f),
            (2, HeroPath.Berserker) => new Vector3(.47f, .34f),
            _ => new Vector3(.48f, .34f)
        };
    }

    public static Sprite Weapon(int tier, bool archer = false)
    {
        return tier == 0 ? SagaArt.Item(archer ? 4 : 3) : Goods((archer ? 14 : 12) + (tier == 2 ? 1 : 0));
    }

    public static Sprite Icon(GearItem item)
    {
        bool archer = BootStrap.GameInfoManager?.PlayerClassNow == PlayerClasses.archer;
        return item.Kind switch
        {
            GearKind.Axe => Weapon(item.Tier, archer),
            GearKind.Skin => Portrait(HeroPath.None, archer, item.Tier),
            GearKind.Insurance => Goods(2),
            GearKind.Bomb => Goods(3),
            GearKind.Immunity => Goods(4),
            GearKind.Power => Goods(5),
            GearKind.Armor => Goods(6),
            _ => Bag
        };
    }

    public static Sprite Rune(int index) => Goods(index == 1 ? 8 : 9);

    public static void Shine(SpriteRenderer view)
    {
        // Only the artwork floats. The parent stays at the tile centre for pickup and combat.
        view.transform.DOLocalMoveY(view.transform.localPosition.y + .075f, .72f)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(view.gameObject);
        var spark = new GameObject("Shine").AddComponent<SpriteRenderer>();
        spark.transform.SetParent(view.transform, false);
        SagaArt.Fit(spark, Star, .34f, .34f, view.sortingOrder + 1);
        spark.transform.position = view.transform.position + new Vector3(.28f, .26f);
        spark.transform.DOScale(spark.transform.localScale * .12f, .51f)
            .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(view.gameObject);
    }

    internal static Sprite Stall(int index) => Clip("Shops", index, Stalls[index], 1254, 1254);

    private static int Figure(HeroPath path, bool archer)
    {
        if (archer)
        {
            return path == HeroPath.Scout ? 5 : 4;
        }
        return path switch
        {
            HeroPath.Berserker => 1,
            HeroPath.Guardian => 2,
            HeroPath.Thrower => 3,
            _ => 0
        };
    }

    private static Sprite Goods(int index) =>
        Clip("HubGoods", index, new Rect(index % 4 * 256, (3 - index / 4) * 256, 256, 256), 1024, 1024);

    private static Sprite Clip(string sheet, int index, Rect area, int width, int height)
    {
        if (Cache.TryGetValue((sheet, index), out var cached) && cached)
        {
            return cached;
        }
        var texture = Resources.Load<Texture2D>("Saga/" + sheet);
        var scale = new Vector2((float)texture.width / width, (float)texture.height / height);
        var rect = new Rect(area.position * scale, area.size * scale);
        var sprite = Sprite.Create(texture, rect, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        sprite.name = sheet + index;
        Cache[(sheet, index)] = sprite;
        return sprite;
    }
}
