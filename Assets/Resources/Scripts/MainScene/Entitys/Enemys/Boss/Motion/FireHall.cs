using UnityEngine;
using UnityEngine.UI;

// Background only. Coordinates and emitter parameters follow Fire/Kit/Arena/replay.js.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class FireHall : Graphic
{
    internal static FireHall Current { get; private set; }
    private readonly BossBatch _draw = new();
    private BossAtlas _atlas;
    private int _phase;
    private float _clock, _change = -5, _victory = float.PositiveInfinity;
    public override Texture mainTexture => material.mainTexture;

    internal static void Set(Image background, Map map, int floor)
    {
        if (Current)
        {
            Current.gameObject.SetActive(false);
            Destroy(Current.gameObject);
            Current = null;
        }
        if (floor != 100) return;
        var atlas = BossAtlas.Current;
        background.sprite = atlas["Hall"].Sprite;
        var root = SagaMenu.Create(background.transform, "HeartOfRagnarok");
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var hall = root.gameObject.AddComponent<FireHall>();
        hall.useLegacyMeshGeneration = false;
        hall.raycastTarget = false;
        hall._atlas = atlas;
        hall.material = atlas.Material("Hall");
        Current = hall;
        foreach (var cell in map.Model.NumberDictMapCells.Values)
        {
            int index = cell.X + 11 * cell.Y + 1;
            if (index < 1 || index > 88) continue;
            var tile = atlas["Tile" + index.ToString("00")];
            var stone = cell.transform.Find("Stone").GetComponent<SpriteRenderer>();
            SagaArt.Fit(stone, tile.Sprite, tile.Width * BossAtlas.Unit, tile.Height * BossAtlas.Unit, 0);
        }
    }

    internal void Phase(int phase)
    {
        if (_phase == phase) return;
        _change = _phase == 0 ? -5 : _clock;
        _phase = phase;
    }

    internal void Victory()
    {
        if (float.IsPositiveInfinity(_victory)) _victory = _clock;
    }

    private void Update()
    {
        if (Time.deltaTime <= 0) return;
        int previous = (int)(_clock * 30);
        _clock += Time.deltaTime;
        if (previous != (int)(_clock * 30)) SetVerticesDirty();
    }

    private static float Smooth(float v) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(v));

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_atlas == null) return;
        var rect = rectTransform.rect;
        _draw.Clear();
        _draw.Origin = new Vector2(rect.xMin, -rect.yMax);
        _draw.Scale = new Vector2(rect.width / 1920f, rect.height / 1080f);
        float age = (_clock - _change) * (1.04f / .71f);
        float fall = _phase >= 3 ? Smooth(age / .81f) : 0;
        float snap = Smooth(((_clock - _victory) * (1.94f / 1.42f) - .43f) / 1.44f);
        float heat = (_phase >= 3 ? 1.55f : _phase == 2 ? Smooth(age / 1.1f) : 0) * (1 - snap);
        var origin = _draw.Origin;
        var scale = _draw.Scale;
        for (int side = -1; side <= 1; side += 2)
        {
            _draw.Origin = origin + Vector2.right * (960 * scale.x);
            _draw.Scale = new Vector2(side * scale.x, scale.y);
            Lava(heat, snap);
            foreach (var e in _atlas.Links)
            {
                float j = e[0], f = e[1], phi = e[2], z = Mathf.Clamp01(snap * 1.35f - e[3]);
                float x = 66 + f * 670 + fall * 97 * (1 - f) + z * (j < 14 ? -32 : 38) * phi;
                float y = 96 - 54 * f + phi * (33 + 7 * fall) + fall * 7 * (1 - f)
                    + z * z * (63 + 309 * phi + e[4]);
                _draw.Draw(_atlas[j % 2 == 0 ? "LinkWide" : "LinkNarrow"], x, y,
                    -.08f + .16f * Mathf.Cos(Mathf.PI * f) + z * e[5], 1 - Smooth((z - .4f) / .6f));
            }
            if (snap > 0) Burst(374, 91, snap * 1.14f, false);
        }
        _draw.Origin = origin;
        _draw.Scale = scale;
        _draw.Draw(_atlas["ThroneLeft"], 960 - fall * 88, 83 + fall * 12, -fall * .68f);
        _draw.Draw(_atlas["ThroneRight"], 960 + fall * 88, 83 + fall * 12, fall * .68f);
        if (_phase >= 3 && age < 1.1f)
        {
            Burst(960, 72, age, true);
            foreach (var e in _atlas.Chips)
            {
                float u = Mathf.Clamp01((age - e[2]) / .74f);
                _draw.Draw(_atlas.Parts[(int)e[1]], 960 + e[3] * (90 + 420 * u),
                    76 - e[4] * u * (1 - u) + 57 * u * u, 4 * u + e[0], 1 - Smooth((u - .76f) / .24f));
            }
        }
        if (snap > 0) _draw.Draw(_atlas["Dusk"], 0, 0, 0, .78f * snap);
        _draw.Show(vh);
    }

    private void Sized(BossAtlas.Part art, float x, float y, float angle, float alpha, float w, float h) =>
        _draw.Draw(art, x, y, angle, alpha, w / art.Width, h / art.Height);

    private void Lava(float heat, float snap)
    {
        float t = _clock;
        _draw.Draw(_atlas["LavaBand"], 652, 80, 0, .13f + .33f * heat + .075f * Mathf.Sin(t * 5));
        foreach (var e in _atlas.Drops)
        {
            float alpha = (.16f + .44f * heat) * (.45f + .55f * Mathf.Sin(e[0] + 4 * t));
            if (alpha > .01f)
                Sized(_atlas["Drop"], e[1], 160 + (e[2] + t * e[3]) % 777, .11f, alpha, e[4] * 2, e[5] * 2);
        }
        foreach (var e in _atlas.Embers)
        {
            if (e[0] >= 65 + 65 * heat) break;
            float u = (t * e[2] + e[3]) % 1;
            Sized(_atlas.Parts[(int)e[5]], e[1] + Mathf.Sin(3 * t + e[0]) * 12, 1090 - 971 * u, .14f,
                Mathf.Sin(Mathf.PI * u) * (.59f + .19f * heat), e[4] * 2, e[4] * 2);
        }
        for (int i = 0; i < 6; i++)
        {
            float d = 2 * (118 + 17 * Mathf.Sin(i + t * 4));
            Sized(_atlas["LavaGlow"], 730, 169 + i * 160, 0, (.14f + .15f * heat) * (1 - snap), d, d);
        }
        foreach (var e in _atlas.Flames)
        {
            float h = e[3] * heat * Mathf.Sin(Mathf.PI * ((t * .86f + e[2]) % 1));
            if (h > 1) _draw.Draw(_atlas["Flame"], e[0], e[1], frame: Mathf.Clamp(Mathf.RoundToInt(h) - 1, 0, 153));
        }
    }

    private void Burst(float x, float y, float t, bool crash)
    {
        if (t > .94f) return;
        float scale = crash ? 1.31f : 1;
        if (t < .25f)
        {
            float k = 1 - Mathf.Pow(1 - t / .31f, 3);
            float d = (90 + 112 * k) * scale;
            Sized(_atlas["FlashGlow"], x, y, 0, (1 - k) * 1.25f, d, d);
            foreach (var e in _atlas.Flash)
                Sized(_atlas.Parts[(int)e[0]], x, y, e[1], 1 - Smooth(t / .23f),
                    e[2] * (.52f + .65f * k) * scale, 20 * scale);
            float s = 96 * (1 - t / .25f) * scale;
            Sized(_atlas["FlashStar"], x, y, 0, 1, s, s);
        }
        foreach (var e in _atlas.Shards)
        {
            int j = (int)e[0];
            if (!crash && j >= 25) break;
            float a = e[1], u = e[2], v = e[3];
            float q = t / (.35f + u * (crash ? .62f : .35f));
            if (q >= 1) continue;
            float dx = Mathf.Cos(a) * (78 + 133 * v) * t;
            float dy = Mathf.Sin(a) * (94 + 163 * u) * t - 162 * t + 397 * t * t;
            float r = ((crash ? 4 : 2) + (crash ? 17 : 8) * v) * scale * (j % 4 == 0 ? 1.72f : 2);
            string key = (j % 4) switch { 0 => "ShardStar", 1 => "Shard1", 2 => "Shard2", _ => "Shard3" };
            Sized(_atlas[key], x + dx * scale, y + dy * scale, j % 4 == 0 ? 0 : a + 3 * q,
                1 - Smooth((q - .54f) / .45f), r, r);
        }
    }
}
