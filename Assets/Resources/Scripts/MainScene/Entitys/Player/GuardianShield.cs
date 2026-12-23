using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// A spent block belongs to this floor, not the inventory of permanent runes.
public sealed class GuardianShield : MonoBehaviour, IPlayerInteraction
{
    private Player _owner;
    private MapCell _cell;
    private SpriteRenderer _actor;
    private static Sprite _disc;

    public static Sprite Icon
    {
        get
        {
            PrepareSprites();
            return _disc;
        }
    }
    private static Sprite _unguarded;
    private static Sprite _bracer;
    private static Sprite _mail;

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

    internal static bool TryDrop(Player owner, SpriteRenderer actor)
    {
        var cell = Landing(owner);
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
        PrepareSprites();
        _actor.sprite = _unguarded;
        var hand = _actor.transform.Find("Bracer");
        if (!hand)
        {
            var arm = new GameObject("Bracer").AddComponent<SpriteRenderer>();
            arm.transform.SetParent(_actor.transform, false);
            SagaArt.Fit(arm, _bracer, .49f, .42f, 59);
            hand = arm.transform;
            hand.position = _owner.transform.position + new Vector3(-.263f, .114f);
            hand.localRotation = Quaternion.Euler(0, 0, -69);
            var mail = new GameObject("Chainmail").AddComponent<SpriteRenderer>();
            mail.transform.SetParent(hand, false);
            mail.transform.rotation = Quaternion.identity;
            SagaArt.Fit(mail, _mail, .43f, .62f, 58);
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
            .OnComplete(() => view.sortingOrder = 8);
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
            Equip(_actor);
            BootStrap.MusicManager.PlaySound("Pickup");
            PickupEffect.Label(_cell, _disc, "Блок +" + _owner.Build.ArmorPoints);
            _owner.RefreshStatus();
        }
        Destroy(gameObject);
    }

    internal static void Equip(SpriteRenderer actor)
    {
        actor.sprite = SagaArt.Viking(HeroPath.Guardian);
        var arm = actor.transform.Find("Bracer");
        if (arm)
        {
            arm.gameObject.SetActive(false);
        }
    }

    // Submeshes of the original atlas separate the blue sun shield from the knight.
    // The bracer behind it uses the matching gauntlet on his other arm.
    private static void PrepareSprites()
    {
        if (_disc)
        {
            return;
        }
        var original = SagaArt.Viking(HeroPath.Guardian);
        Rect region = original.rect;
        var scale = region.size / new Vector2(483, 489);
        var disc = new Rect(region.position + new Vector2(7, 51) * scale, new Vector2(239, 251) * scale);
        _disc = Strip(original.texture, disc, 24, t =>
        {
            float radius = Mathf.Sqrt(Mathf.Max(0, t * (1 - t))) * .99f;
            return (.5f - radius, .5f + radius);
        });
        _unguarded = Strip(original.texture, region, 64, t =>
        {
            float y = (t * 489 - 176) / 128;
            float left = Mathf.Abs(y) > 1 ? 0 : (127 + 122 * Mathf.Sqrt(1 - y * y)) / 483;
            return (left, 1);
        });
        // Mirror the guard's other armoured hip beneath the hand when the shield is on the ground.
        _mail = Sprite.Create(original.texture,
            new Rect(region.position + new Vector2(250, 34) * scale, new Vector2(136, 232) * scale),
            Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        var hand = new Rect(region.position + new Vector2(348, 155) * scale, new Vector2(134, 121) * scale);
        _bracer = Strip(original.texture, hand, 12, t => (t * .46f, 1f));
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
