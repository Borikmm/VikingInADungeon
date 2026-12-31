using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One reusable mesh per sorting layer. Atlas UVs are in Unity space, draw calls in kit space.
internal sealed partial class BossBatch
{
    private readonly List<Vector3> _points = new();
    private readonly List<Vector2> _uv = new();
    private readonly List<Color32> _tints = new();
    private readonly List<int> _indices = new();
    private readonly Mesh _mesh;
    private readonly MeshRenderer _view;
    private readonly BossAtlas _atlas = BossAtlas.Current;
    internal Vector2 Origin;
    internal Vector2 Scale = Vector2.one;

    internal BossBatch() { }

    internal BossBatch(Transform root, string name, string sheet, int order)
    {
        _mesh = new Mesh { name = name };
        _mesh.MarkDynamic();
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root, false);
        var parent = root.lossyScale;
        go.transform.localScale = new Vector3(BossAtlas.Unit / parent.x, BossAtlas.Unit / parent.y, 1);
        go.GetComponent<MeshFilter>().sharedMesh = _mesh;
        _view = go.GetComponent<MeshRenderer>();
        _view.sortingOrder = order;
        _view.sharedMaterial = _atlas.Material(sheet);
    }

    internal void Dispose()
    {
        if (_mesh) Object.Destroy(_mesh);
    }

    internal void Clear()
    {
        _points.Clear();
        _uv.Clear();
        _tints.Clear();
        _indices.Clear();
        Origin = default;
        Scale = Vector2.one;
    }

    internal void Show()
    {
        bool visible = _indices.Count > 0;
        if (_view.enabled != visible) _view.enabled = visible;
        if (!visible) return;
        _mesh.Clear();
        _mesh.SetVertices(_points);
        _mesh.SetUVs(0, _uv);
        _mesh.SetColors(_tints);
        _mesh.SetTriangles(_indices, 0);
    }

    internal void Show(VertexHelper vh)
    {
        vh.Clear();
        for (int i = 0; i < _points.Count; i++) vh.AddVert(_points[i], _tints[i], _uv[i]);
        for (int i = 0; i < _indices.Count; i += 3)
            vh.AddTriangle(_indices[i], _indices[i + 1], _indices[i + 2]);
    }

    internal void Draw(string id, Vector2 position, float age = 0, float opacity = 1, float rotation = 0,
        float scale = 1, float flip = 1)
    {
        if (age < 0 || opacity <= 0) return;
        var part = _atlas[id];
        int frame = part.Sample(age);
        if (frame >= 0) Draw(part, position.x, position.y, rotation, opacity, scale * flip, scale, frame);
    }

    internal void Draw(BossAtlas.Part part, float x, float y, float angle = 0, float alpha = 1,
        float sx = 1, float sy = 1, int frame = 0)
    {
        if (alpha <= 0 || sx == 0 || sy == 0) return;
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
        Quad(part, frame, new Vector2(x, y), new Vector2(c * sx, s * sx), new Vector2(-s * sy, c * sy),
            alpha, -part.PivotX, part.Width, 0, 1);
    }

    internal void Bone(in BossAtlas.Layer bone, Vector2 offset, float opacity)
    {
        var part = bone.Art;
        var p = new Vector2(bone.X, bone.Y) + offset;
        var x = new Vector2(bone.A, bone.B);
        var y = new Vector2(bone.C, bone.D);
        float alpha = opacity * bone.Alpha;
        if (part.Span == 0)
        {
            Quad(part, 0, p, x, y, alpha, -part.PivotX, part.Width, 0, 1);
            return;
        }
        float start = part.PivotX, end = start + part.Span;
        Quad(part, 0, p, x, y, alpha, -start, start + 1, 0, (start + 1) / part.Width);
        if (bone.Length > 0)
            Quad(part, 0, p, x, y, alpha, 0, bone.Length, start / part.Width, end / part.Width);
        Quad(part, 0, p, x, y, alpha, bone.Length - 1, part.Width - end + 1, (end - 1) / part.Width, 1);
    }

    private Vector3 Point(Vector2 p) => new(Origin.x + p.x * Scale.x, -Origin.y - p.y * Scale.y, 0);

    private void Quad(BossAtlas.Part art, int frame, Vector2 p, Vector2 u, Vector2 v, float alpha,
        float left, float width, float from, float to)
    {
        int i = _points.Count;
        var a = p + left * u - art.PivotY * v;
        var dx = width * u;
        var dy = art.Height * v;
        _points.Add(Point(a));
        _points.Add(Point(a + dx));
        _points.Add(Point(a + dx + dy));
        _points.Add(Point(a + dy));
        var rect = art.Frames[frame];
        const float k = 1f / 2048;
        float x0 = (rect.x + .5f + from * (rect.width - 1)) * k;
        float x1 = (rect.x + .5f + to * (rect.width - 1)) * k;
        float y0 = (rect.yMax - .5f) * k;
        float y1 = (rect.y + .5f) * k;
        _uv.Add(new Vector2(x0, y0));
        _uv.Add(new Vector2(x1, y0));
        _uv.Add(new Vector2(x1, y1));
        _uv.Add(new Vector2(x0, y1));
        var color = new Color32((byte)(art.Add ? 0 : 255), 255, 255, (byte)(255 * Mathf.Clamp01(alpha)));
        for (int n = 0; n < 4; n++) _tints.Add(color);
        _indices.Add(i);
        _indices.Add(i + 1);
        _indices.Add(i + 2);
        _indices.Add(i);
        _indices.Add(i + 2);
        _indices.Add(i + 3);
    }
}
