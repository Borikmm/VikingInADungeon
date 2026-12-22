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

    private static readonly Dictionary<(string, int), Sprite> Sprites = new();

    public static Sprite Actor(int index) => Slice("Cast", index, Actors[index]);
    public static Sprite Item(int index) => Slice("Objects", index, Items[index]);
    public static Sprite Portrait(int index) => Slice("Portraits", index, new Rect(index * 256, 0, 256, 256));

    public static Sprite Frame(int index) =>
        Slice("Frames", index, new Rect(index % 2 == 0 ? 16 : 843, index < 2 ? 520 : 211, 814, 210));

    public static Sprite Action(int index) =>
        Slice("Actions", index, new Rect(index % 2 == 0 ? 32 : 859, index < 2 ? 482 : 39, 782, 414));

    public static Sprite ArcherAction(int index) =>
        Slice("ActionsArcher", index, new Rect(109, index == 1 ? 662 : 73, 1036, 522));

    public static Sprite Card(bool achievement) =>
        Slice("Cards", achievement ? 1 : 0, new Rect(achievement ? 770 : 34, 16, 733, 993));

    public static Sprite Background(bool menu) =>
        Slice(menu ? "Menu" : "Dungeon", 0, new Rect(0, 0, 1672, 941));

    private static Sprite Slice(string sheet, int index, Rect area)
    {
        if (Sprites.TryGetValue((sheet, index), out var cached) && cached)
        {
            return cached;
        }
        var texture = Resources.Load<Texture2D>("Saga/" + sheet);
        var sprite = Sprite.Create(texture, area, Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        sprite.name = sheet + index;
        Sprites[(sheet, index)] = sprite;
        return sprite;
    }

    public static void Fit(SpriteRenderer renderer, Sprite sprite, float width, float height, int order)
    {
        var parent = renderer.transform.parent;
        var scale = parent ? parent.lossyScale : Vector3.one;
        renderer.sprite = sprite;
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
        var sprite = Actor(index);
        float height = index switch { 0 => 1.20f, 1 => 1.13f, 5 => 1.32f, _ => 1.02f };
        float width = height * sprite.rect.width / sprite.rect.height;
        Fit(view, sprite, width, height, index < 2 ? 60 : 40);

        // Align the centre between the boots, independent of bows, shields and cloaks.
        float footX = index switch { 0 => 0.55f, 1 => 0.54f, 3 => 0.58f, 5 => 0.55f, _ => 0.5f };
        view.transform.position = entity.transform.position +
            new Vector3((0.5f - footX) * width, height * 0.5f - 0.38f, 0);
        return view;
    }
}
