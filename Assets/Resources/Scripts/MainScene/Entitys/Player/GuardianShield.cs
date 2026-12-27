using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// A spent block belongs to this floor, not the inventory of permanent runes.
public sealed class GuardianShield : MonoBehaviour, IPlayerInteraction
{
    private Player _owner;
    private MapCell _cell;
    private SpriteRenderer _actor;
    private Sprite _disc;
    private static readonly Dictionary<int, (Sprite disc, Sprite bare, Sprite hand, Sprite mail)> Layers = new();

    // The class guide always demonstrates the original blue armor.
    public static Sprite Icon => Parts(-1).disc;
    internal static bool IsIcon(Sprite sprite) => Layers.TryGetValue(-1, out var parts) && parts.disc == sprite;
    internal static (Sprite bare, Sprite hand, Sprite mail) Illustration
    {
        get
        {
            var set = Parts(-1);
            return (set.bare, set.hand, set.mail);
        }
    }

    private static MapCell Landing(Player owner)
    {
        var map = owner.Map;
        var start = owner.ThisMapSell;
        var choices = new HashSet<MapCell>();
        void Consider(MapCell cell)
        {
            if (cell.Hollow && cell.CanHeroEnter && !map.IsExit(cell) && !cell.Pickup && !cell.DroppedShield)
            {
                choices.Add(cell);
            }
        }

        // Only include the second ring when a walkable first step leads there.
        foreach (var near in map.Presenter.GetNeighbors(start))
        {
            if (!near.CanHeroEnter || map.IsExit(near))
            {
                continue;
            }
            Consider(near);
            foreach (var far in map.Presenter.GetNeighbors(near))
            {
                Consider(far);
            }
        }

        if (choices.Count == 0)
        {
            return null;
        }
        var cells = new List<MapCell>(choices);
        return cells[Random.Range(0, cells.Count)];
    }

    internal static bool TryDrop(Player owner, SpriteRenderer actor) => Place(owner, actor, Landing(owner));

    internal static bool Place(Player owner, SpriteRenderer actor, MapCell cell)
    {
        if (!cell)
        {
            // Completely surrounded. Retry once control returns and a cell is free.
            return false;
        }

        var shield = new GameObject("Guardian shield").AddComponent<GuardianShield>();
        owner.Map.Model.WisdomCells.Remove((cell.X, cell.Y));
        cell.SetObjectInside(shield.gameObject);
        cell.DroppedShield = shield;
        shield._cell = cell;
        shield._owner = owner;
        shield._actor = actor;
        shield.Fly();
        return true;
    }

    private void Fly()
    {
        var set = Parts(Expedition.Skin?.Tier ?? 0);
        _disc = set.disc;
        _actor.sprite = set.bare;
        var hand = _actor.transform.Find("Bracer");
        if (!hand)
        {
            var arm = new GameObject("Bracer").AddComponent<SpriteRenderer>();
            arm.transform.SetParent(_actor.transform, false);
            SagaArt.Fit(arm, set.hand, .36f, .31f, 59);
            hand = arm.transform;
            hand.position = _owner.transform.position + new Vector3(-.229f, .092f);
            hand.localRotation = Quaternion.Euler(0, 0, -69);
            var mail = new GameObject("Chainmail").AddComponent<SpriteRenderer>();
            mail.transform.SetParent(hand, false);
            mail.transform.rotation = Quaternion.identity;
            SagaArt.Fit(mail, set.mail, .43f, .62f, 58);
            mail.flipX = true;
            mail.transform.position = _owner.transform.position + new Vector3(-.114f, .005f);
        }
        hand.gameObject.SetActive(true);
        var view = new GameObject("Sun shield").AddComponent<SpriteRenderer>();
        view.transform.SetParent(transform, false);
        SagaArt.Fit(view, _disc, .68f, .7f, 81);
        Vector3 start = _owner.transform.position + new Vector3(-.32f, .07f);
        Vector3 end = transform.position + Vector3.up * .03f;
        view.transform.position = start;
        BootStrap.MusicManager.PlaySound("ShieldDrop");
        DOVirtual.Float(0f, 1f, .37f, t =>
        {
            view.transform.position = Vector3.Lerp(start, end, t) + Vector3.up * (3.4f * t * (1f - t));
            view.transform.rotation = Quaternion.Euler(0f, 0f, 360f * t);
        }).SetEase(Ease.Linear).SetLink(gameObject, LinkBehaviour.KillOnDisable)
            .OnComplete(() =>
            {
                view.sortingOrder = 8;
                view.transform.DOScale(view.transform.localScale * 1.14f, .62f)
                    .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                    .SetLink(gameObject, LinkBehaviour.KillOnDisable);
            });
    }

    public void Interact()
    {
        if (!_cell || _cell.DroppedShield != this || _cell.EntityInside != _owner)
        {
            return;
        }
        _cell.DroppedShield = null;
        if (_owner.Build.RecoverShield())
        {
            BattleSkills.Armor(_owner, Feat.Skin);
            Equip(_actor);
            BootStrap.MusicManager.PlaySound("Pickup");
            PickupEffect.Label(_cell, _disc, DataBook.Text("GuardianShield.01", "Блок +") + _owner.Build.ArmorPoints);
            _owner.RefreshStatus();
        }
        Destroy(gameObject);
    }

    internal static void Equip(SpriteRenderer actor)
    {
        actor.sprite = HubArt.Hero(HeroPath.Guardian, false, Expedition.Skin?.Tier ?? 0);
        var arm = actor.transform.Find("Bracer");
        if (arm)
        {
            arm.gameObject.SetActive(false);
        }
    }

    private static (Sprite disc, Sprite bare, Sprite hand, Sprite mail) Parts(int tier)
    {
        if (Layers.TryGetValue(tier, out var cached) && cached.disc)
        {
            return cached;
        }
        // Disc, hip and gauntlet rectangles, in local pixels from the bottom left of each guard.
        var (size, shield, hip, glove) = tier switch
        {
            0 => (new Vector2(440, 478), new Rect(5, 55, 199, 236),
                new Rect(207, 48, 132, 235), new Rect(315, 167, 123, 108)),
            1 => (new Vector2(445, 477), new Rect(5, 53, 206, 232),
                new Rect(214, 39, 130, 214), new Rect(320, 165, 121, 106)),
            2 => (new Vector2(487, 490), new Rect(6, 56, 230, 238),
                new Rect(239, 35, 128, 226), new Rect(365, 195, 119, 106)),
            3 => (new Vector2(490, 488), new Rect(6, 54, 242, 239),
                new Rect(251, 37, 116, 227), new Rect(368, 195, 119, 106)),
            4 => (new Vector2(478, 492), new Rect(6, 47, 246, 250),
                new Rect(255, 35, 109, 228), new Rect(355, 195, 119, 106)),
            5 => (new Vector2(481, 502), new Rect(8, 68, 242, 240),
                new Rect(251, 38, 114, 231), new Rect(359, 195, 119, 106)),
            _ => (new Vector2(483, 489), new Rect(7, 51, 239, 251),
                new Rect(250, 34, 136, 232), new Rect(348, 155, 134, 121))
        };
        var original = HubArt.Hero(HeroPath.Guardian, false, tier);
        var region = original.rect;
        var scale = region.size / size;
        Rect Local(Rect r) => new(region.position + r.position * scale, r.size * scale);

        var disc = Strip(original.texture, Local(shield), 24, t =>
        {
            float radius = Mathf.Sqrt(Mathf.Max(0, t * (1 - t))) * .99f;
            return (.5f - radius, .5f + radius);
        });
        var bare = Strip(original.texture, region, 64, t =>
        {
            if (tier >= 2 && t < .13f)
            {
                // Hide the disconnected tip of the Jarl's cloak below the removed shield.
                return (.274f, 1);
            }
            float y = (t * size.y - shield.center.y) / (shield.height * .5f + 3);
            float left = Mathf.Abs(y) > 1 ? 0
                : (shield.center.x + (shield.width * .5f + 3) * Mathf.Sqrt(1 - y * y)) / size.x;
            return (left, 1);
        });
        bare.name = original.name;

        // Mirror the guard's other armoured hip beneath the hand when the shield is on the ground.
        var mail = Sprite.Create(original.texture, Local(hip), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        var hand = Strip(original.texture, Local(glove), 12, t => (t * .46f, 1f));
        Layers[tier] = (disc, bare, hand, mail);
        return Layers[tier];
    }

    private static Sprite Strip(Texture2D atlas, Rect rect, int rows, System.Func<float, (float, float)> span)
    {
        var sprite = Sprite.Create(atlas, rect, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        var vertices = new Vector2[(rows + 1) * 2];
        var indices = new ushort[rows * 6];
        for (int i = 0; i <= rows; i++)
        {
            float t = (float)i / rows;
            var (left, right) = span(t);
            vertices[2 * i] = new Vector2(left, t) * rect.size;
            vertices[2 * i + 1] = new Vector2(right, t) * rect.size;
            if (i == rows)
            {
                break;
            }
            int v = 2 * i;
            int k = 6 * i;
            indices[k] = (ushort)v;
            indices[k + 1] = (ushort)(v + 2);
            indices[k + 2] = (ushort)(v + 1);
            indices[k + 3] = (ushort)(v + 1);
            indices[k + 4] = (ushort)(v + 2);
            indices[k + 5] = (ushort)(v + 3);
        }
        sprite.OverrideGeometry(vertices, indices);
        return sprite;
    }
}
