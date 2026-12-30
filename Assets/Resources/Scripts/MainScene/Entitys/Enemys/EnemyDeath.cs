using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed class EnemyDeath
{
    private readonly Transform _root;
    private readonly MapCell _cell;
    private readonly float _side;
    private readonly List<Fragment> _fragments = new(18);
    private SpriteRenderer _bone;

    private struct Fragment
    {
        public Transform View;
        public Vector3 Scale;
        public Vector2 From;
        public Vector2 To;
        public float Lift;
        public float Spin;
        public float Delay;
        public float Duration;
        public bool IsSpark;
    }

    private EnemyDeath(Enemy enemy)
    {
        _cell = enemy.ThisMapSell;
        _root = new GameObject("Death burst").transform;
        _root.position = _cell.transform.position;
        _root.SetParent(_cell.transform, true);
        _side = _cell.X == enemy.Map.Model.PlayerPosition.Item1
            ? ((_cell.Number & 1) == 0 ? 1f : -1f)
            : Mathf.Sign(_cell.X - enemy.Map.Model.PlayerPosition.Item1);
    }

    public static void Play(Enemy enemy)
    {
        if (!enemy.ThisMapSell)
        {
            return;
        }

        var burst = new EnemyDeath(enemy);
        bool boss = enemy is DungeonBoss;
        bool magic = enemy is Mag;
        BootStrap.MusicManager.PlaySound(boss ? "BossFall" : magic ? "Crumble" : "Bones");
        float duration = boss ? 0.74f : magic ? 0.60f : 0.48f;
        if (boss)
        {
            burst.ShatterArmour();
        }
        else if (magic)
        {
            burst.Extinguish();
        }
        else
        {
            burst.ScatterBones(enemy);
        }

        // One scaled clock for all fragments. Nothing here participates in the turn queue.
        burst.Animate(0);
        DOVirtual.Float(0, duration, duration, burst.Animate)
            .SetEase(Ease.Linear)
            .SetLink(burst._root.gameObject, LinkBehaviour.KillOnDisable)
            .OnComplete(burst.Settle)
            .OnKill(burst.CleanUp);
    }

    private void ScatterBones(Enemy enemy)
    {
        Sparks(6, 0.28f, new Color32(255, 160, 47, 255));
        Toss(DeathArt.Bone, 0.24f, new(-0.11f, -0.17f), new(-0.31f, -0.23f), 0.05f, -159, 0.37f);
        Toss(DeathArt.Bone, 0.21f, new(0.14f, 0.1f), new(0.36f, 0.04f), 0.16f, 226, 0.41f);
        Toss(DeathArt.Bone, 0.22f, new(-0.29f, -0.05f), new(-0.46f, -0.07f), 0.065f, -268, 0.39f);
        if (enemy is Archer)
        {
            Toss(SagaArt.Item(4), 0.15f, new(0.25f, 0.02f), new(0.28f, -0.19f), 0.08f, 87, 0.45f);
        }
        else if (enemy is Brute)
        {
            Toss(DeathArt.Club, 0.52f, new(0.18f, 0.22f), new(0.34f, -0.07f), 0.085f, -184, 0.45f);
        }
        else if (enemy is Assassin)
        {
            Toss(DeathArt.Blade, 0.26f, new(-0.3f, 0.02f), new(-0.44f, -0.19f), 0.11f, -155, 0.42f);
            Toss(DeathArt.Blade, 0.26f, new(0.28f, -0.09f), new(0.45f, -0.2f), 0.12f, 220, 0.44f);
        }
        else
        {
            bool tank = enemy is TankSkeleton;
            Toss(tank ? EnemyArt.Shield : SagaArt.Item(5), tank ? 0.38f : 0.28f, new(0.28f, 0.01f),
                new(0.355f, -0.15f), 0.055f, 129, 0.42f);
            Toss(DeathArt.Helmet, 0.31f, new(-0.185f, 0.24f), new(-0.31f, -0.08f), 0.105f, 216, 0.46f);
        }
        Toss(DeathArt.Skull, 0.285f, new(0.013f, 0.16f), new(0.07f, -0.12f), 0.135f, -73, 0.47f);
        _bone = Toss(DeathArt.Bone, 0.31f, new(0.04f, -0.11f), new(0.2f, -0.2f), 0.035f, 206, 0.46f);
    }

    private void Extinguish()
    {
        Sparks(9, 0.49f, new Color32(77, 247, 255, 255));
        Sparks(6, 0.41f, new Color32(156, 63, 232, 255), 0.15f);
        Toss(DeathArt.Crystal, 0.27f, new(-0.25f, 0.23f), new(-0.27f, -0.07f), 0.14f, 98, 0.49f);
        Toss(DeathArt.Skull, 0.31f, new(0, 0.21f), new(0.13f, -0.14f), 0.11f, -54, 0.43f);
    }

    private void ShatterArmour()
    {
        Sparks(10, 0.52f, new Color32(252, 76, 19, 255));
        Sparks(7, 0.47f, new Color32(255, 194, 45, 255), 0.22f);
        Toss(DeathArt.Blade, 0.36f, new(-0.27f, 0.09f), new(-0.29f, -0.16f), 0.12f, 87, 0.54f);
        Toss(DeathArt.Visor, 0.35f, new(0.205f, 0.07f), new(0.26f, -0.175f), 0.07f, -164, 0.55f);
        Toss(DeathArt.Crown, 0.46f, new(0, 0.26f), new(-0.05f, -0.09f), 0.125f, -53, 0.73f);
    }

    private void Sparks(int count, float duration, Color tint, float delay = 0f)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = 2f * Mathf.PI * i / count + 0.4f + delay * 3;
            var direction = new Vector2(0.52f * Mathf.Cos(angle), 0.34f * Mathf.Sin(angle));
            var star = Toss(DeathArt.Spark, i % 3 == 0 ? 0.22f : 0.14f, new(0, 0.03f),
                direction, 0, 120, duration, delay + i % 3 * 0.02f);
            star.color = i % 3 == 1 ? Color.white : tint;
        }
    }

    private SpriteRenderer Toss(Sprite sprite, float width, Vector2 from, Vector2 to, float lift,
        float spin, float duration, float delay = 0f)
    {
        var view = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        view.transform.SetParent(_root, false);
        bool spark = sprite == DeathArt.Spark;
        SagaArt.Fit(view, sprite, width, width * sprite.rect.height / sprite.rect.width, spark ? 10 : 9);
        _fragments.Add(new Fragment
        {
            View = view.transform, Scale = view.transform.localScale,
            From = new Vector2(from.x * _side, from.y), To = new Vector2(to.x * _side, to.y),
            Lift = lift, Spin = spin * _side, Delay = delay, Duration = duration, IsSpark = spark
        });
        return view;
    }

    private void Animate(float age)
    {
        if (!_root)
        {
            return;
        }

        foreach (var piece in _fragments)
        {
            float t = Mathf.Clamp01((age - piece.Delay) / piece.Duration);
            float progress;
            float height;
            float size;
            if (piece.IsSpark)
            {
                progress = 1 - (1 - t) * (1 - t);
                height = 0;
                size = Mathf.Sin(t * Mathf.PI);
            }
            else
            {
                // A ballistic fall followed by one shorter, weaker rebound.
                float flight = Mathf.Clamp01(t / 0.72f);
                float rebound = Mathf.Clamp01((t - 0.72f) / 0.28f);
                progress = flight * 0.86f + rebound * 0.14f;
                height = 4 * (piece.Lift * flight * (1 - flight) + 0.046f * rebound * (1 - rebound));
                size = _bone && piece.View == _bone.transform ? 1 : 1f - Mathf.InverseLerp(0.69f, 1, t);
            }
            var position = Vector2.Lerp(piece.From, piece.To, progress);
            position.y += height;
            piece.View.localPosition = position;
            piece.View.localRotation = Quaternion.Euler(0, 0, piece.Spin * progress);
            piece.View.localScale = piece.Scale * Mathf.Max(0, size);
        }
    }

    private void Settle()
    {
        if (!_bone || !_cell)
        {
            return;
        }
        // Keep only one small floor detail, below step markers, carried weapons and living actors.
        var previous = _cell.transform.Find("Fallen bone");
        if (previous)
        {
            Object.Destroy(previous.gameObject);
        }
        _bone.name = "Fallen bone";
        _bone.sortingOrder = 1;
        _bone.transform.SetParent(_cell.transform, true);
    }

    private void CleanUp()
    {
        if (_root)
        {
            Object.Destroy(_root.gameObject);
        }
    }
}
