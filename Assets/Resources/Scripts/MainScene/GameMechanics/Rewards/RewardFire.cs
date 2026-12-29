using System;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

// Dynamic quads from the approved Forge atlas. A burst never creates one GameObject per spark.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class RewardFire : MaskableGraphic
{
    internal enum Tile
    {
        Sky, Hot, Heat, Star, Rays, Beam, Ember, Spark, Flash, Shock, Ring, Sweep, Arc, Trail, Edge
    }

    private static Texture2D _atlas;
    private Action<RewardFire> _draw;
    private VertexHelper _mesh;
    private Vector2 _origin;

    private RewardFire()
    {
        useLegacyMeshGeneration = false;
    }

    public override Texture mainTexture => _atlas;

    internal static RewardFire Create(Transform parent, string id, Action<RewardFire> draw)
    {
        if (!_atlas)
        {
            _atlas = Resources.Load<Texture2D>("Saga/RewardFire");
        }
        var rect = SagaMenu.Place(SagaMenu.Create(parent, id));
        var fire = rect.gameObject.AddComponent<RewardFire>();
        // The panel may be activated a frame before its cards receive their data and dimensions.
        // Only RewardStage.Tick and the card's focus handler enable a fully configured pass.
        fire.enabled = false;
        fire.raycastTarget = false;
        fire._draw = draw;
        return fire;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        _origin = new Vector2(bounds.xMin, bounds.yMax);
        _mesh = mesh;
        _draw?.Invoke(this);
        _mesh = null;
    }

    // All coordinates, including positive angles, follow the top-left origin of the design.
    internal void Stamp(Tile tile, float x, float y, float w, float h, float alpha, float angle = 0,
        float u0 = 0, float u1 = 1)
    {
        if (alpha < .005f || w <= 0 || h <= 0)
        {
            return;
        }
        int index = (int)tile;
        const float cell = .25f;
        const float pad = 4f / 1024;
        const float span = cell - 2 * pad;
        float u = (index % 4) * cell + pad;
        float v = 1 - index / 4 * cell - pad;
        var origin = _origin + new Vector2(x, -y);
        var right = new Vector2(Cos(angle), -Sin(angle));
        var top = Vector2.Perpendicular(right) * (.5f * h);
        var left = origin + right * ((u0 - .5f) * w);
        var last = origin + right * ((u1 - .5f) * w);
        var tint = new Color32(255, 255, 255, (byte)(Clamp01(alpha) * 255));
        int start = _mesh.currentVertCount;
        _mesh.AddVert(left + top, tint, new Vector2(u + u0 * span, v));
        _mesh.AddVert(last + top, tint, new Vector2(u + u1 * span, v));
        _mesh.AddVert(last - top, tint, new Vector2(u + u1 * span, v - span));
        _mesh.AddVert(left - top, tint, new Vector2(u + u0 * span, v - span));
        _mesh.AddTriangle(start, start + 1, start + 2);
        _mesh.AddTriangle(start, start + 2, start + 3);
    }

    internal void Streak(float w, float y, float h, float t, float intensity)
    {
        if (t <= 0 || t >= 1)
        {
            return;
        }
        float x = Lerp(-55, w + 55, t);
        const float size = 116;
        float left = Clamp01(.5f + (7 - x) / size);
        float right = Clamp01(.5f + (w - 7 - x) / size);
        if (left < right)
        {
            Stamp(Tile.Sweep, x, y, size, h, Sin(PI * t) * intensity, 0, left, right);
        }
    }

    internal void Line(Vector2 start, Vector2 end, float thickness, float intensity)
    {
        var direction = end - start;
        var center = (end + start) * .5f;
        Stamp(Tile.Edge, center.x, center.y, direction.magnitude * 1.08f, thickness * 9, intensity,
            Atan2(direction.y, direction.x));
    }

    // Keep visual seeds completely independent of UnityEngine.Random and saved reward draws.
    internal static float Noise(int seed)
    {
        double n = Math.Sin(seed * 72.97 + 41.77) * 43758.5453;
        return (float)(n - Math.Floor(n));
    }

    internal void Burst(float x, float y, float age, float scale, int count, int seed, float down = 0)
    {
        if (age < 0 || age > 1.3f)
        {
            return;
        }
        for (int i = 0; i < count; i++)
        {
            int z = seed * 3 + i * 8;
            float t = age / (.35f + .95f * Noise(z + 1));
            if (t >= 1)
            {
                continue;
            }
            float angle = Noise(z + 2) * 2 * PI;
            float velocity = (80 + Noise(z + 3) * 238) * scale;
            float vx = Cos(angle) * velocity;
            float vy = Sin(angle) * velocity * .78f + down;
            float px = x + vx * age;
            float py = y + vy * age + 135 * scale * age * age;
            float fade = Pow(1 - t, 1.4f);
            float length = (.5f + Noise(z) * 1.5f) * scale * 17;
            Stamp(Tile.Spark, px, py, length, length * fade, fade,
                Atan2(vy + 270 * scale * age, vx) + PI / 2);
            if (i % 4 == 0)
            {
                Stamp(Tile.Star, px, py, 22 * scale, 22 * scale, fade, t * PI);
            }
        }
    }

    internal void Flash(float x, float y, float radius, float age, float strength)
    {
        if (age < 0 || age >= 1)
        {
            return;
        }
        float t = 1 - Pow(1 - age, 3);
        float fade = Pow(1 - age, 1.85f) * strength;
        float d = radius * (.56f + 2.46f * t);
        Stamp(Tile.Heat, x, y, d * 1.9f, d, fade * .75f);
        Stamp(Tile.Flash, x, y, 2 * radius * (.4f + t * 1.6f), 44, fade);
        Stamp(Tile.Ring, x, y, d, d, fade);
        Stamp(Tile.Shock, x, y, d * 1.45f, d * 1.45f, fade);
    }
}
