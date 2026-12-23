using UnityEngine;
using UnityEngine.UI;

// One mesh for the outline and both moving lights. It never intercepts input.
public sealed class SagaFocus : Image
{
    private readonly Vector2[] _corners = new Vector2[8];
    private readonly float[] _lengths = new float[8];
    private float _nextFrame;
    private float _perimeter;

    public bool Banner { get; set; }

    public static SagaFocus Create(Transform parent)
    {
        var rect = SagaMenu.Place(SagaMenu.Create(parent, "FocusFrame"));
        var frame = rect.gameObject.AddComponent<SagaFocus>();
        frame.raycastTarget = false;
        frame.canvasRenderer.cullTransparentMesh = false;
        frame.color = SagaMenu.Gold;
        return frame;
    }

    private void Update()
    {
        if (Time.time < _nextFrame)
        {
            return;
        }
        _nextFrame = Time.time + 1f / 32;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        if (r.width < 5 || r.height < 5)
        {
            return;
        }

        if (Banner)
        {
            // Trace the rod and follow the V-shaped notch of the hanging cloth.
            _corners[0] = new Vector2(r.xMin + 3, r.yMax - 3);
            _corners[1] = new Vector2(r.xMax - 3, r.yMax - 3);
            _corners[2] = new Vector2(r.xMax - 3, r.yMax - 28);
            _corners[3] = new Vector2(r.xMax - 9, r.yMax - 34);
            _corners[4] = new Vector2(r.xMax - 9, r.yMin + 6);
            _corners[5] = new Vector2(r.center.x, r.yMin + 26);
            _corners[6] = new Vector2(r.xMin + 9, r.yMin + 6);
            _corners[7] = new Vector2(r.xMin + 9, r.yMax - 28);
        }
        else
        {
            float cut = Mathf.Min(32, Mathf.Min(r.width, r.height) * .17f);
            _corners[0] = new Vector2(r.xMin + cut, r.yMax);
            _corners[1] = new Vector2(r.xMax - cut, r.yMax);
            _corners[2] = new Vector2(r.xMax, r.yMax - cut);
            _corners[3] = new Vector2(r.xMax, r.yMin + cut);
            _corners[4] = new Vector2(r.xMax - cut, r.yMin);
            _corners[5] = new Vector2(r.xMin + cut, r.yMin);
            _corners[6] = new Vector2(r.xMin, r.yMin + cut);
            _corners[7] = new Vector2(r.xMin, r.yMax - cut);
        }

        _perimeter = 0;
        float pulse = .5f + .5f * Mathf.Cos(Time.time * 4);
        for (int i = 0; i < _corners.Length; i++)
        {
            Vector2 a = _corners[i];
            Vector2 b = _corners[(i + 1) % _corners.Length];
            Vector2 along = b - a;
            _lengths[i] = along.magnitude;
            _perimeter += _lengths[i];
            Vector2 normal = Vector2.Perpendicular(along / _lengths[i]);
            Strip(mesh, a, b, normal * (11 + pulse * 4), new Color(color.r, color.g, color.b, .15f));
            Strip(mesh, a, b, normal * 6, color);
            Strip(mesh, a, b, normal * (1 + pulse * 2), Color.white);
        }

        float distance = Time.time / 3.8f * _perimeter;
        Spark(mesh, distance, pulse);
        Spark(mesh, distance + _perimeter * .5f, 1 - pulse);
    }

    private void Spark(VertexHelper mesh, float distance, float pulse)
    {
        for (int i = 9; i >= 0; i--)
        {
            Vector2 p = EdgePoint(distance - i * 11);
            float size = i == 0 ? 14 + pulse * 6 : 8 - i * .6f;
            Vector2 x = Vector2.right * size;
            Vector2 y = Vector2.up * size;
            Color tint = Color.Lerp(Color.white, color, i / 9f);
            Quad(mesh, p + y, p + x, p - y, p - x, tint);
            if (i == 0)
            {
                x *= .72f;
                y *= .72f;
                Quad(mesh, p + x + y, p + x - y, p - x - y, p - x + y, tint);
            }
        }
    }

    private Vector2 EdgePoint(float distance)
    {
        distance = Mathf.Repeat(distance, _perimeter);
        for (int i = 0; i < _lengths.Length; i++)
        {
            if (distance <= _lengths[i])
            {
                return Vector2.Lerp(_corners[i], _corners[(i + 1) % _corners.Length], distance / _lengths[i]);
            }
            distance -= _lengths[i];
        }
        return _corners[0];
    }

    private static void Strip(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 side, Color tint)
    {
        Vector2 cap = Vector2.Perpendicular(side) * .45f;
        Quad(mesh, a + side + cap, b + side - cap, b - side - cap, a - side + cap, tint);
    }

    private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(a, tint, Vector2.zero);
        mesh.AddVert(b, tint, Vector2.zero);
        mesh.AddVert(c, tint, Vector2.zero);
        mesh.AddVert(d, tint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
