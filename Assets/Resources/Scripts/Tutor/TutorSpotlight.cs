using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// A feathered opening in the full-screen shade, in canvas units.
public sealed class TutorSpotlight : Image
{
    private const int Segments = 64;
    private const float Shade = .968f;
    private Vector3 _worldCentre;
    private float _radius;
    private RectTransform _panel;
    private Vector2 _panelSize;
    private SagaFocus _border;
    private float _opacity;
    private float _scatter = 1;
    private Tween _motion;
    private Transform _stat;
    private float _pointerSide;
    private float _pointerPhase;

    public void FocusStat(Enemy enemy, bool damage)
    {
        Focus(enemy.transform, 88, true);
        _pointerSide = damage ? 1 : -1;
        DOVirtual.Float(0, 1, .52f, phase =>
        {
            // Badge creation can run after Player.Start, on the same frame.
            if (!_stat && enemy)
            {
                _stat = enemy.transform.Find("Enemy badge/Rank " + enemy.Rank);
            }
            _pointerPhase = phase;
            SetVerticesDirty();
        }).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    private void DrawPointer(VertexHelper mesh)
    {
        // Use the same projection as the spotlight even when the canvas resized this frame.
        Vector2 centre = rectTransform.InverseTransformPoint(_stat.position);
        float edge = Mathf.Abs(rectTransform.InverseTransformVector(Vector3.right * .5f).x);
        Vector2 dir = Vector2.right * _pointerSide;
        Vector2 tip = centre + dir * (edge + 3 + 15 * _pointerPhase);
        Triangle(tip, 53, new Color32(16, 11, 5, 255));
        Triangle(tip + dir * 8, 41, SagaMenu.Gold);
        Triangle(tip + dir * 15, 25, SagaMenu.Cream);

        void Triangle(Vector2 corner, float size, Color tint)
        {
            int k = mesh.currentVertCount;
            Vector2 tail = corner + dir * size;
            mesh.AddVert(corner, tint, Vector2.zero);
            mesh.AddVert(tail + Vector2.up * (.55f * size), tint, Vector2.zero);
            mesh.AddVert(tail - Vector2.up * (.55f * size), tint, Vector2.zero);
            mesh.AddTriangle(k, k + 1, k + 2);
        }
    }

    public void FocusPanel(RectTransform panel, Vector2 size)
    {
        _panel = panel;
        _panelSize = size;
        Focus(panel, 1, true);
        _border = SagaFocus.Create(transform);
        SagaHud.Place(_border.rectTransform, .5f, .5f, size.x, size.y);
    }

    private void LateUpdate()
    {
        if (_panel && _border)
        {
            _border.rectTransform.anchoredPosition = rectTransform.InverseTransformPoint(_panel.TransformPoint(_panel.rect.center));
            _border.rectTransform.localScale = Vector3.one * _radius;
        }
    }

    public void Focus(Transform focus, float radius, bool reading)
    {
        canvasRenderer.cullTransparentMesh = false;
        raycastTarget = reading;
        _motion?.Kill();
        var centre = focus ? focus.position : _worldCentre;
        if (focus && focus.TryGetComponent<Player>(out _))
        {
            centre.y += .18f;
        }
        var origin = _opacity == 0 ? centre : _worldCentre;
        float oldRadius = _radius;
        float oldOpacity = _opacity;
        float newOpacity = reading ? Shade : 0f;
        _scatter = 0;
        _motion = DOTween.To(() => 0f, t =>
        {
            float u = Mathf.SmoothStep(0, 1, t * 1.8f);
            _radius = Mathf.Lerp(oldRadius, focus ? radius : 0f, u);
            _worldCentre = Vector3.Lerp(origin, centre, u);
            _opacity = Mathf.Lerp(oldOpacity, newOpacity, u);
            _scatter = t;
            SetVerticesDirty();
        }, 1f, .68f).SetEase(Ease.Linear).SetLink(gameObject);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        // Both board and canvas use the same orthographic camera. Reproject on layout changes.
        var worldCentre = _panel ? _panel.TransformPoint(_panel.rect.center) : _worldCentre;
        Vector2 centre = rectTransform.InverseTransformPoint(worldCentre);
        var shade = new Color(.004f, .016f, .024f, _opacity);
        if (_opacity > .001f)
        {
            float extent = rectTransform.rect.size.magnitude * 1.1f;
            for (int i = 0; i <= Segments; i++)
            {
                float a = i * (2 * Mathf.PI / Segments);
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                bool panel = _panelSize.x > 0;
                if (panel)
                {
                    dir = Vector2.Scale(dir / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y)), _panelSize * .5f);
                }
                var light = new Color(1f, .72f, .25f, .75f * _opacity);
                mesh.AddVert(centre + dir * (_radius * (panel ? .96f : .83f)), _radius > 0 ? Color.clear : shade, Vector2.zero);
                mesh.AddVert(centre + dir * _radius, _radius > 0 ? light : shade, Vector2.zero);
                mesh.AddVert(centre + dir * (_radius * (panel ? 1.015f : 1.04f)), shade, Vector2.zero);
                mesh.AddVert(centre + dir.normalized * extent, shade, Vector2.zero);
                if (i == 0)
                {
                    continue;
                }
                for (int j = i * 4; j < i * 4 + 3; j++)
                {
                    mesh.AddTriangle(j - 4, j, j - 3);
                    mesh.AddTriangle(j, j + 1, j - 3);
                }
            }
        }
        if (_stat)
        {
            DrawPointer(mesh);
        }
        if (_scatter >= 1)
        {
            return;
        }
        // Fixed directions keep the level randomizer independent of the UI.
        float pulse = Mathf.Sin(_scatter * Mathf.PI);
        for (int i = 0; i < 24; i++)
        {
            float a = i * 2.4f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 start = new Vector2(63 + (i % 2 == 0 ? -390 : 390), rectTransform.rect.yMax - 80);
            if (i % 3 == 0 && _radius > 30)
            {
                start = centre + dir * _radius;
            }
            Vector2 p = start + dir * ((1 - Mathf.Pow(1 - _scatter, 2)) * (55 + i * 3));
            float size = (4 + i % 5) * pulse;
            var glow = new Color(1, .61f + .12f * (i % 4), .31f, pulse);
            int k = mesh.currentVertCount;
            mesh.AddVert(p + Vector2.up * size * 1.6f, glow, Vector2.zero);
            mesh.AddVert(p + Vector2.right * size, glow, Vector2.zero);
            mesh.AddVert(p + Vector2.down * size * 1.6f, glow, Vector2.zero);
            mesh.AddVert(p + Vector2.left * size, glow, Vector2.zero);
            mesh.AddTriangle(k, k + 1, k + 2);
            mesh.AddTriangle(k, k + 2, k + 3);
        }
    }
}
