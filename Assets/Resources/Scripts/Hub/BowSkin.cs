using System.Collections.Generic;
using UnityEngine;

// The original bow is part of each archer's illustration. Draw the new bow behind the fist
// and omit the original limbs from the body mesh, with the same placement in both scenes.
internal static class BowSkin
{
    private static readonly Dictionary<Sprite, Sprite> Bodies = new();

    internal static (Sprite body, Sprite bow, Vector2 offset) Outfit(HeroPath path, int armor)
    {
        Sprite original = HubArt.Hero(path, true, armor);
        var weapon = Expedition.Axe;
        if (weapon == null)
        {
            return (original, null, Vector2.zero);
        }

        bool scout = path == HeroPath.Scout;
        var grip = armor switch
        {
            0 => new Vector2(scout ? .91f : .918f, .48f),
            1 => new Vector2(.91f, .5f),
            2 => new Vector2(.89f, .53f),
            3 => new Vector2(.91f, .53f),
            4 => new Vector2(.88f, .53f),
            _ => new Vector2(scout ? .895f : .89f, .50f)
        };
        if (!Bodies.TryGetValue(original, out var body) || !body)
        {
            body = Cut(original, grip, armor);
            Bodies[original] = body;
        }
        var bow = HubArt.Weapon(weapon.Tier, true);
        float ratio = original.rect.width / original.rect.height;
        var offset = new Vector2((grip.x - .5f) * ratio - .043f, grip.y - .5f);
        return (body, bow, offset);
    }

    internal static void Attach(SpriteRenderer view, Sprite bow, Vector2 offset, float height)
    {
        var existing = view.transform.Find("Bow");
        if (!bow)
        {
            if (existing)
            {
                existing.gameObject.SetActive(false);
            }
            return;
        }
        var renderer = existing ? existing.GetComponent<SpriteRenderer>()
            : new GameObject("Bow").AddComponent<SpriteRenderer>();
        renderer.gameObject.SetActive(true);
        renderer.transform.SetParent(view.transform, false);
        SagaArt.Fit(renderer, bow, height * .39f, height, view.sortingOrder - 1);
        renderer.transform.position = view.transform.position + (Vector3)offset * height;
    }

    private static Sprite Cut(Sprite original, Vector2 grip, int armor)
    {
        Rect rect = original.rect;
        var body = Sprite.Create(original.texture, rect, Vector2.one * .5f, original.pixelsPerUnit,
            0, SpriteMeshType.FullRect);
        body.name = original.name;
        float boot = armor switch { 0 => .846f, 1 => .867f, 2 => .876f, 3 => .894f, _ => .84f };
        float hip = armor switch { 0 or 1 => .825f, 2 => .82f, 3 => .835f, _ => .798f };
        float head = armor switch { 1 => .759f, 2 => .745f, 3 => .768f, 4 => .705f, 5 => .64f, _ => .732f };
        var vertices = new Vector2[]
        {
            new(0, 0), new(boot, 0), new(boot, .026f), new(hip, .134f), new(hip, grip.y - .064f),
            new(1, grip.y - .064f), new(1, grip.y + .064f),
            new(.79f, grip.y + .064f), new(.772f, .75f), new(head, armor >= 2 ? .967f : .881f), new(head, 1),
            new(0, 1), new(0, grip.y)
        };
        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i] *= rect.size;
        }
        var indices = new ushort[(vertices.Length - 2) * 3];
        for (ushort i = 0; i < vertices.Length - 2; i++)
        {
            indices[3 * i] = (ushort)(vertices.Length - 1);
            indices[3 * i + 1] = (ushort)(i + 1);
            indices[3 * i + 2] = i;
        }
        body.OverrideGeometry(vertices, indices);
        return body;
    }
}
