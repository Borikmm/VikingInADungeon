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

    private static readonly string[] Masterworks = { "Hird", "Jarls", "Frost", "Dragon", "Asgard" };
    private static readonly Rect[,] Outfits =
    {
        {
            new(76, 512, 392, 467), new(565, 511, 394, 502), new(1031, 511, 445, 477),
            new(75, 14, 403, 458), new(553, 14, 387, 464), new(1054, 14, 391, 464)
        },
        {
            new(8, 522, 477, 491), new(534, 522, 434, 498), new(1022, 522, 487, 490),
            new(35, 13, 450, 471), new(507, 13, 431, 495), new(1019, 13, 431, 495)
        },
        {
            new(29, 522, 456, 489), new(515, 522, 451, 499), new(1018, 522, 490, 488),
            new(31, 14, 454, 479), new(517, 14, 413, 494), new(1031, 14, 411, 494)
        },
        {
            new(49, 523, 421, 492), new(527, 523, 438, 498), new(1003, 523, 478, 492),
            new(47, 13, 428, 495), new(520, 13, 416, 494), new(1038, 13, 412, 494)
        },
        {
            new(7, 522, 456, 502), new(503, 522, 464, 502), new(1028, 522, 481, 502),
            new(20, 14, 459, 498), new(501, 14, 468, 498), new(1004, 14, 480, 498)
        }
    };
    private static readonly Rect[] Axes =
    {
        new(121, 531, 332, 485), new(591, 528, 354, 489), new(1074, 527, 349, 491),
        new(100, 10, 376, 501), new(577, 9, 383, 502), new(1049, 9, 400, 503)
    };
    private static readonly Rect[] Stalls =
    {
        new(31, 643, 576, 589), new(645, 649, 587, 566), new(31, 24, 562, 580), new(634, 23, 597, 584)
    };

    private static readonly Dictionary<(string, int), Sprite> Cache = new();

    public static Sprite Coin => Goods(0);
    public static Sprite EmptySlot => Goods(1);
    public static Sprite Trophy => Clip("HallRelics", 0, new Rect(0, 0, 1, 1), 2, 1);
    public static Sprite BossBone => Clip("HallRelics", 1, new Rect(1, 0, 1, 1), 2, 1);
    internal static Sprite Star => Goods(10);
    internal static Sprite Shadow => Goods(11);
    internal static Sprite Bag => Goods(7);

    public static Sprite Hero(HeroPath path, bool archer, int tier)
    {
        int i = Figure(path, archer);
        return tier switch
        {
            0 => Clip("Trainees", i, Trainee[i], 1536, 1024),
            >= 1 => Clip(Masterworks[tier - 1], i, Outfits[tier - 1, i], 1536, 1024),
            _ => archer ? SagaArt.Actor(1) : SagaArt.Viking(path)
        };
    }

    public static Sprite Portrait(HeroPath path, bool archer, int tier)
    {
        // PortraitImporter pads above and to the right of the original 3 x 2 grid.
        int i = Figure(path, archer);
        return tier switch
        {
            0 => Clip("TraineesPortraits", i, new Rect(24 + i % 3 * 512, i < 3 ? 530 : 18, 462, 473), 2048, 1024),
            >= 1 and <= 4 => Clip(Masterworks[tier - 1] + "Portraits", i,
                new Rect(i % 3 * 320, i < 3 ? 320 : 0, 320, 320), 1024, 1024),
            5 => Clip("AsgardPortraits", i,
                new Rect(3 + i % 3 * 512, i < 3 ? 522 : 10, 506, 502), 2048, 1024),
            _ => archer ? SagaArt.Portrait(1) : SagaArt.VikingPortrait(path)
        };
    }

    // Centre between the warrior's boots. Capes, weapons and shields have different widths.
    public static float FootX(HeroPath path, bool archer, int tier)
    {
        if (archer)
        {
            return tier switch { 0 => .485f, 1 or 5 => .515f, 2 => .56f, _ => .54f };
        }
        return (tier, path) switch
        {
            (0, HeroPath.Berserker) => .45f,
            (0, HeroPath.Guardian) => .53f,
            (0, HeroPath.Thrower) => .48f,
            (0, _) => .445f,
            (1, HeroPath.Guardian) => .54f,
            (1, _) => .45f,
            (2, HeroPath.Guardian) => .536f,
            (4, HeroPath.Guardian) => .61f,
            (4, _) => .56f,
            (2 or 3, HeroPath.Berserker) => .55f,
            (3, HeroPath.Guardian) => .59f,
            (2 or 3, _) => .58f,
            (>= 2, HeroPath.Berserker) => .54f,
            (>= 2, HeroPath.Guardian) => .59f,
            (>= 2, _) => .60f,
            (_, HeroPath.Berserker) => .455f,
            (_, HeroPath.Guardian) => .525f,
            (_, HeroPath.Thrower) => .535f,
            _ => .55f
        };
    }

    // Palm centres measured from the top left of each 1536 × 1024 sheet.
    // Columns follow Figure: Viking, Berserker, Guardian, Thrower.
    private static readonly Vector2[,] Palms =
    {
        { new(419, 283), new(911, 282), new(1430, 288), new(434, 775) },
        { new(419, 283), new(911, 282), new(1430, 288), new(434, 775) },
        { new(445, 244), new(926, 244), new(1469, 244), new(445, 745) },
        { new(445, 244), new(926, 244), new(1469, 244), new(445, 745) },
        { new(430, 243), new(924, 243), new(1440, 243), new(434, 745) },
        { new(423, 242), new(924, 242), new(1469, 242), new(429, 746) }
    };

    internal static readonly Quaternion HeldAngle = Quaternion.Euler(0, 0, -12);

    // Keep the handle (71% down the axe), rather than its pivot, inside the fist.
    internal static Vector2 HeldCenter(Vector2 palm, float height) =>
        palm + (Vector2)(HeldAngle * Vector3.up) * (.21f * height);

    internal static Vector2 Palm(HeroPath path, int tier)
    {
        int i = Figure(path, false);
        Rect frame = tier == 0 ? Trainee[i] : Outfits[tier - 1, i];
        Vector2 point = Palms[tier, i];
        point.y = 1024 - point.y;
        return (point - frame.center) / frame.height;
    }

    public static Vector3 AxeOffset(HeroPath path, int tier)
    {
        int i = Figure(path, false);
        Rect frame = tier == 0 ? Trainee[i] : Outfits[tier - 1, i];
        float shift = (.5f - FootX(path, false, tier)) * frame.width / frame.height;
        return HeldCenter((Palm(path, tier) + Vector2.right * shift) * 1.2f + Vector2.up * .22f, .69f);
    }

    public static Sprite Weapon(int tier, bool archer = false)
    {
        if (!archer)
        {
            if (tier is >= 1 and <= 4)
            {
                var cell = new Rect((tier - 1) % 2, tier <= 2 ? 1 : 0, 1, 1);
                return Clip("ForgeAxes", tier, cell, 2, 2);
            }
            return Clip("Arsenal", tier, Axes[tier], 1536, 1024);
        }
        return tier switch
        {
            0 => SagaArt.Item(4),
            1 or 2 => SagaArt.Slice("Bows", tier, new Rect((tier - 1) * 256, 0, 256, 512), 512, 512),
            _ => Clip("MasterBows", tier, new Rect((tier - 3) * 256, 0, 256, 512), 768, 512)
        };
    }

    public static Sprite Icon(GearItem item)
    {
        bool archer = BootStrap.GameInfoManager?.PlayerClassNow == PlayerClasses.archer;
        return item.Kind switch
        {
            GearKind.Axe => Weapon(item.Tier, archer),
            GearKind.Skin => Portrait(HeroPath.None, archer, item.Tier),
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
        view.transform.DOLocalMoveY(view.transform.localPosition.y + .048f, .72f)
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
        // The game and UI use the same weapon names across both axe atlases.
        sprite.name = (sheet == "ForgeAxes" ? "Arsenal" : sheet) + index;
        Cache[(sheet, index)] = sprite;
        return sprite;
    }
}
