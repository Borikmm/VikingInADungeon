using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// One pooled HUD mesh. Each triangle retains its piece of the original heart.
internal sealed class WardShatter : Image
{
    private const float Lifetime = .44f;
    private static readonly Vector2[] Rim =
    {
        new(0, 0), new(0, .54f), new(0, 1), new(.48f, 1),
        new(1, 1), new(1, .41f), new(1, 0), new(.59f, 0), new(0, 0)
    };

    private struct Heart
    {
        internal Vector2 Position;
        internal float Size, Start;
    }

    private Heart[] _hearts;
    private Vector4 _uv;
    private float _end;

    internal static WardShatter Attach(Transform plate, int slots)
    {
        var view = new GameObject("WardShatter", typeof(RectTransform)).AddComponent<WardShatter>();
        view.transform.SetParent(plate, false);
        SagaHud.Place(view.transform, 0, .5f, 430, 170, 240, -36);
        view.raycastTarget = false;
        view.sprite = RewardArt.Armor;
        SagaSampling.Apply(view);
        view._uv = DataUtility.GetOuterUV(view.sprite);
        view._hearts = new Heart[slots];
        return view;
    }

    internal void Burst(int slot, RectTransform icon)
    {
        _hearts[slot] = new Heart
        {
            Position = icon.anchoredPosition - rectTransform.anchoredPosition,
            Size = icon.rect.width,
            Start = Time.time
        };
        _end = Time.time + Lifetime;
        enabled = true;
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        if (Time.time >= _end) enabled = false;
        else if (Time.deltaTime > 0) SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        foreach (var heart in _hearts)
        {
            float t = (Time.time - heart.Start) / Lifetime;
            if (heart.Size <= 0 || t >= 1) continue;
            var tint = new Color32(255, 255, 255, (byte)(255 * (1 - Mathf.SmoothStep(0, 1, (t - .36f) / .64f))));
            var crack = new Vector2(.46f, .52f);
            for (int i = 0; i < Rim.Length - 1; i++)
            {
                var middle = (crack + Rim[i] + Rim[i + 1]) / 3;
                var kick = (middle - crack).normalized * ((i & 1) == 0 ? 1f : .76f);
                var flight = kick * (t * (1.7f - .8f * t)) + Vector2.down * (t * t - .27f * t);
                var origin = heart.Position + heart.Size * (middle - Vector2.one * .5f + flight);
                float angle = t * ((i & 1) == 0 ? 1.7f : -2.3f);
                var x = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (heart.Size * (1 - t * t * .6f));
                var y = new Vector2(-x.y, x.x);
                int first = mesh.currentVertCount;
                for (int j = 0; j < 3; j++)
                {
                    var point = j == 0 ? crack : Rim[i + j - 1];
                    var local = point - middle;
                    var uv = new Vector2(Mathf.Lerp(_uv.x, _uv.z, point.x), Mathf.Lerp(_uv.y, _uv.w, point.y));
                    mesh.AddVert(origin + local.x * x + local.y * y, tint, uv);
                }
                mesh.AddTriangle(first, first + 1, first + 2);
            }
        }
    }
}
