using System.Collections.Generic;
using UnityEngine;

public static class SagaArt
{
    private static readonly Rect[] Actors =
    {
        new(20,553,462,450), new(543,554,403,450), new(1095,554,394,434),
        new(21,49,436,419), new(573,45,364,442), new(1018,41,500,457)
    };

    private static readonly Rect[] Items =
    {
        new(41,876,358,314), new(448,876,357,315), new(869,881,323,312),
        new(132,439,232,361), new(553,426,149,400), new(849,441,355,359),
        new(50,158,354,109), new(442,61,369,275), new(857,56,348,306)
    };

    private static readonly Rect[] LandscapeItems =
    {
        new(60, 662, 533, 541), new(673, 664, 534, 534),
        new(51, 37, 534, 552), new(637, 80, 587, 443)
    };

    private static readonly Dictionary<(string, int), Sprite> Sprites = new();

    public static Sprite Actor(int index) => Slice("Cast", index, Actors[index]);
    private static readonly Rect[] RankedEnemies =
    {
        new(44, 860, 312, 326), new(446, 860, 343, 359), new(847, 860, 371, 378),
        new(50, 432, 303, 375), new(441, 431, 358, 397), new(851, 426, 384, 414),
        new(41, 32, 323, 326), new(440, 32, 343, 345), new(849, 32, 373, 362),
        new(60, 856, 304, 323), new(468, 856, 308, 352), new(860, 856, 361, 388),
        new(22, 460, 334, 338), new(428, 460, 349, 345), new(833, 461, 398, 363),
        new(51, 30, 299, 371), new(454, 29, 310, 379), new(843, 28, 384, 401)
    };

    internal static Sprite Ranked(EnemyType type, int rank)
    {
        int row = type switch
        {
            EnemyType.tank => 0, EnemyType.brute => 1, EnemyType.killer => 2,
            EnemyType.warrior => 3, EnemyType.archer => 4, EnemyType.mag => 5, _ => -1
        };
        if (row < 0)
        {
            return Actor(type == EnemyType.Boss ? 5 : 2);
        }
        int tile = row * 3 + Mathf.Clamp(rank, 1, 3) - 1;
        return Slice(row < 3 ? "Bulwarks" : "Raiders", tile, RankedEnemies[tile], 1254, 1254);
    }

    public static Sprite Assassin => Ranked(EnemyType.killer, 1);
    public static Sprite Tank => Ranked(EnemyType.tank, 1);
    public static Sprite Brute => Ranked(EnemyType.brute, 1);
    public static Sprite Item(int index) => Slice("Objects", index, Items[index]);
    public static Sprite Portrait(int index) => Slice("Portraits", index, new Rect(index * 256, 0, 256, 256));

    public static Sprite Landscape(int index) => Slice("Landscape", index, LandscapeItems[index], 1254, 1254);

    public static Sprite Viking(HeroPath path) => path switch
    {
        HeroPath.Berserker => Slice("Paths", 0, new Rect(64, 524, 405, 495), 1536, 1024),
        HeroPath.Guardian => Slice("Paths", 1, new Rect(503, 523, 483, 489), 1536, 1024),
        HeroPath.Thrower => Slice("Paths", 2, new Rect(1028, 523, 469, 477), 1536, 1024),
        _ => Actor(0)
    };

    public static Sprite VikingPortrait(HeroPath path) => path switch
    {
        HeroPath.Berserker => Slice("Paths", 3, new Rect(15, 17, 482, 492), 1536, 1024),
        HeroPath.Guardian => Slice("Paths", 4, new Rect(523, 14, 483, 495), 1536, 1024),
        HeroPath.Thrower => Slice("Paths", 5, new Rect(1030, 16, 484, 493), 1536, 1024),
        _ => Portrait(0)
    };

    public static Sprite Frame(int index) =>
        Slice("Frames", index, new Rect(index % 2 == 0 ? 16 : 843, index < 2 ? 520 : 211, 814, 210),
            border: new Vector4(153, 101, 153, 101), pixelsPerUnit: 156);

    public static Sprite Plate(int index) =>
        Slice("Plates", index, new Rect(index % 2 * 512, (3 - index / 2) * 256, 512, 256),
            border: new Vector4(74, 74, 74, 74), pixelsPerUnit: 215);

    public static Sprite Trim(int index) =>
        Slice("Trim", index, new Rect(0, (2 - index) * 264, 1840, 264));

    public static Sprite RewardPlate(int index) =>
        Slice("RewardPlates", index, new Rect(index % 2 * 488, index < 2 ? 660 : 0, 488, 660));

    public static Sprite TaskPanel => Slice("Tasks", 0, new Rect(0, 0, 670, 1464));

    public static Sprite TaskBanner(int index) =>
        Slice("Tasks", index + 1, new Rect(684, 1240 - index * 232, 310, 216));

    public static Sprite Insignia(int index) =>
        Slice("Insignia", index, new Rect(index * 128, 0, 128, 128));

    public static Sprite Symbol(int index) =>
        Slice("Symbols", index, new Rect(index % 4 * 256 + 8, index < 4 ? 276 : 20, 240, 216));

    public static Sprite Action(int index) =>
        Slice("Actions", index, new Rect(index % 2 == 0 ? 32 : 859, index < 2 ? 482 : 39, 782, 414));

    public static Sprite ArcherAction(int index) =>
        Slice("ActionsArcher", index, new Rect(109, index == 1 ? 662 : 73, 1036, 522));

    public static Sprite Card(bool achievement) =>
        Slice("Cards", achievement ? 1 : 0, new Rect(achievement ? 770 : 34, 16, 733, 993));

    internal static void Style(UnityEngine.UI.Image image)
    {
        SagaSampling.Apply(image);
        image.type = image.sprite && image.sprite.border != Vector4.zero
            ? UnityEngine.UI.Image.Type.Sliced
            : UnityEngine.UI.Image.Type.Simple;
        if (image.sprite && image.sprite.texture.name == "Cards" && !image.TryGetComponent<CarvedBorder>(out _))
        {
            image.gameObject.AddComponent<CarvedBorder>();
        }
    }

    public static Sprite Background(bool menu) =>
        Slice(menu ? "Menu" : "Dungeon", 0, new Rect(0, 0, 1672, 941), 1672, 941);

    internal static Sprite Slice(string sheet, int index, Rect area, int sourceWidth = 0, int sourceHeight = 0,
        Vector4 border = default, float pixelsPerUnit = 100)
    {
        if (Sprites.TryGetValue((sheet, index), out var cached) && cached)
        {
            return cached;
        }
        var texture = Resources.Load<Texture2D>("Saga/" + sheet);
        if (sourceWidth > 0 && sourceHeight > 0)
        {
            // These sheets are downsampled during import. Unity can round each axis separately.
            var scale = new Vector2((float)texture.width / sourceWidth, (float)texture.height / sourceHeight);
            area = new Rect(area.position * scale, area.size * scale);
            // Rounding can put the last edge a fraction of a pixel outside a downsampled sheet.
            if (area.xMax > texture.width) area.xMax = texture.width;
            if (area.yMax > texture.height) area.yMax = texture.height;
        }
        var sprite = Sprite.Create(texture, area, Vector2.one * 0.5f, pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
        sprite.name = sheet + index;
        Sprites[(sheet, index)] = sprite;
        return sprite;
    }

    public static void Fit(SpriteRenderer renderer, Sprite sprite, float width, float height, int order)
    {
        var parent = renderer.transform.parent;
        var scale = parent ? parent.lossyScale : Vector3.one;
        renderer.sprite = sprite;
        SagaSampling.Apply(renderer);
        renderer.sortingOrder = order;
        renderer.transform.localScale = new Vector3(
            width / (scale.x * sprite.bounds.size.x),
            height / (scale.y * sprite.bounds.size.y), 1);
    }

    public static SpriteRenderer PlaceActor(BaseEntity entity)
    {
        int index = entity switch
        {
            PlayerViking => 0, PlayerArcher => 1, Archer => 3, Mag => 4, DungeonBoss => 5, _ => 2
        };
        foreach (var old in entity.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!old.GetComponent<AxeThrow>())
            {
                old.enabled = false;
            }
        }

        if (entity is Player)
        {
            CellMarker.Create(entity.transform, true);
        }
        var view = new GameObject("Saga").AddComponent<SpriteRenderer>();
        view.transform.SetParent(entity.transform, false);
        if (entity is PlayerViking viking)
        {
            FitViking(view, viking.Build.Path, viking.IsTutor);
            return view;
        }

        if (entity is PlayerArcher archer)
        {
            FitArcher(view, archer.Build.Path);
            return view;
        }

        float height = index == 5 ? 1.32f : 1.02f;
        float footX = index switch { 3 => 0.58f, 5 => 0.55f, _ => 0.5f };
        var sprite = entity switch
        {
            DungeonBoss when Campaign.CurrentFloor is 50 or 100 => Slice("Lords", Campaign.CurrentFloor,
                new Rect(Campaign.CurrentFloor == 50 ? 0 : 878, 0, Campaign.CurrentFloor == 50 ? 878 : 896, 887), 1774, 887),
            global::Assassin => Assassin,
            global::Brute => Brute,
            TankSkeleton => Tank,
            _ => Actor(index)
        };
        FitActor(view, sprite, height, footX, 40);
        return view;
    }

    internal const int VikingOrder = 60;

    public static void FitViking(SpriteRenderer view, HeroPath path, bool tutor = false)
    {
        int tier = Expedition.Skin?.Tier ?? 0;
        float footX = tutor ? .55f : HubArt.FootX(path, false, tier);
        var actor = tutor ? Viking(path) : HubArt.Hero(path, false, tier);
        FitActor(view, actor, 1.2f, footX, VikingOrder);
    }

    public static void FitArcher(SpriteRenderer view, HeroPath path)
    {
        int tier = Expedition.Skin?.Tier ?? 0;
        var (body, bow, offset) = BowSkin.Outfit(path, tier);
        FitActor(view, body, 1.13f, HubArt.FootX(path, true, tier), 60);
        BowSkin.Attach(view, bow, offset, 1.13f);
    }

    // The prologue uses Cast/Paths instead of an equipped outfit.
    internal static Vector2 TutorialPalm(HeroPath path) => path switch
    {
        HeroPath.Berserker => new Vector2(419 - 266.5f, 252.5f - 270) / 495,
        HeroPath.Guardian => new Vector2(936 - 744.5f, 256.5f - 269) / 489,
        HeroPath.Thrower => new Vector2(1448 - 1262.5f, 262.5f - 270) / 477,
        _ => new Vector2(438 - 251, 246 - 285) / 450
    };

    public static Vector3 AxeOffset(HeroPath path)
    {
        var frame = Viking(path).rect;
        var palm = TutorialPalm(path) - Vector2.right * (.05f * frame.width / frame.height);
        return HubArt.HeldCenter(palm * 1.2f + Vector2.up * .22f, .69f);
    }

    internal static void FitActor(SpriteRenderer view, Sprite sprite, float height, float footX, int order)
    {
        // Align the centre between the boots, independent of bows, shields and cloaks.
        float width = height * sprite.rect.width / sprite.rect.height;
        Fit(view, sprite, width, height, order);
        view.transform.position = view.transform.parent.position +
            new Vector3((.5f - footX) * width, height * .5f - .38f, 0);
    }
}
