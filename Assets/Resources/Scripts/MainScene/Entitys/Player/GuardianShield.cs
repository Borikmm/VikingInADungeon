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
    private static readonly Dictionary<int, (Sprite disc, Sprite bare, Sprite arm)> Layers = new();

    // The class guide always demonstrates the original blue armor.
    public static Sprite Icon => Parts(-1).disc;
    internal static bool IsIcon(Sprite sprite) => Layers.TryGetValue(-1, out var parts) && parts.disc == sprite;
    internal static (Sprite bare, Sprite arm) Illustration => (Parts(-1).bare, Parts(-1).arm);

    internal bool IsBarrier => Feats.Lure(_owner.Build.Skills.Rank(Feat.Lure), "barrier");

    // Shots follow the six hex rays, plus the mage's horizontal line through every second column.
    internal static GuardianShield Intercept(Enemy shooter, MapCell target)
    {
        var map = shooter.Map;
        var start = shooter.ThisMapSell;
        int rank = map.Model.Player.Build.Skills.Rank(Feat.Lure);
        if (!Feats.Lure(rank, shooter is Mag ? "magic" : "arrows"))
        {
            return null;
        }
        if (shooter is Mag && start.X != target.X)
        {
            if (start.Y != target.Y || (target.X - start.X) % 2 != 0) return null;
            int delta = start.X < target.X ? 2 : -2;
            for (int x = start.X + delta; x != target.X; x += delta)
            {
                var cell = map.GetCellWithXY(x, start.Y);
                if (cell.DroppedShield) return cell.DroppedShield;
            }
            return null;
        }
        int range = BattleSkills.Distance(start, target);
        for (var direction = HexDirection.Up; direction <= HexDirection.RightDown; direction++)
        {
            var cell = start;
            GuardianShield closest = null;
            for (int step = 0; step < range && cell; step++)
            {
                cell = BattleSkills.Next(map, cell, direction);
                if (cell == target) return closest;
                if (cell && !closest) closest = cell.DroppedShield;
            }
        }
        return null;
    }

    internal void AbsorbShot()
    {
        if (_cell) PickupEffect.Label(_cell, _disc, Feats.Name(Feat.Lure));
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
            arm.sprite = set.arm;
            arm.sortingOrder = _actor.sortingOrder + 1;
            hand = arm.transform;
            // Both layers share the entire body rectangle, pivot and parent animation.
            hand.localScale = new Vector3(set.bare.bounds.size.x / set.arm.bounds.size.x,
                set.bare.bounds.size.y / set.arm.bounds.size.y, 1);
        }
        hand.gameObject.SetActive(true);
        if (_owner.Build.ArmorPoints > 0)
        {
            Equip(_actor);
        }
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
        PickUp();
    }

    internal static void Recall(Player owner)
    {
        var build = owner.Build;
        if (build.ArmorPoints != 0 || !build.Skills.Ready(Feat.Call)) return;
        foreach (var cell in owner.Map.Model.NumberDictMapCells.Values)
        {
            var shield = cell.DroppedShield;
            if (!shield || shield._owner != owner) continue;
            build.Skills.Spend(Feat.Call);
            shield.PickUp();
            SkillFX.Signal(owner, Feat.Call);
            return;
        }
    }

    private void PickUp()
    {
        _cell.DroppedShield = null;
        _cell.RemoveObjectInside(gameObject);
        if (_cell.Hollow)
        {
            _owner.Map.Model.WisdomCells.Add((_cell.X, _cell.Y));
        }
        int before = _owner.Build.ArmorPoints;
        if (_owner.Build.RecoverShield())
        {
            BattleSkills.Armor(_owner, Feat.Skin);
            Equip(_actor);
            BootStrap.MusicManager.PlaySound("Pickup");
            PickupEffect.Label(_owner.ThisMapSell, _disc, DataBook.Text("GuardianShield.01", "Блок +") +
                (_owner.Build.ArmorPoints - before));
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

    private static (Sprite disc, Sprite bare, Sprite arm) Parts(int tier)
    {
        if (Layers.TryGetValue(tier, out var cached) && cached.disc)
        {
            return cached;
        }
        // Disc rectangles, in local pixels from the bottom left of each guard.
        var (size, shield) = tier switch
        {
            0 => (new Vector2(440, 478), new Rect(5, 55, 199, 236)),
            1 => (new Vector2(445, 477), new Rect(5, 53, 206, 232)),
            2 => (new Vector2(487, 490), new Rect(6, 56, 230, 238)),
            3 => (new Vector2(490, 488), new Rect(6, 54, 242, 239)),
            4 => (new Vector2(478, 492), new Rect(6, 47, 246, 250)),
            5 => (new Vector2(481, 502), new Rect(8, 68, 242, 240)),
            _ => (new Vector2(483, 489), new Rect(7, 51, 239, 251))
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
            // The replacement sleeve also covers the leg hidden behind the disc.
            // Exclude the old boot and the loose edge of the cloak below it.
            if (t < .14f)
            {
                float edge = tier >= 2 ? Mathf.Lerp(.61f, .43f, t / .14f) : .45f;
                return (edge, 1);
            }
            float y = (t * size.y - shield.center.y) / (shield.height * .5f + 3);
            float left = Mathf.Abs(y) > 1 ? 0
                : (shield.center.x + (shield.width * .5f + 3) * Mathf.Sqrt(1 - y * y)) / size.x;
            return (t < .23f ? Mathf.Max(.42f, left) : left, 1);
        });
        bare.name = original.name;

        int index = tier + 1;
        var arm = SagaArt.Slice("Gauntlets", index,
            new Rect(index % 4 * 256, (1 - index / 4) * 256, 256, 256), 1024, 512);
        Layers[tier] = (disc, bare, arm);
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
