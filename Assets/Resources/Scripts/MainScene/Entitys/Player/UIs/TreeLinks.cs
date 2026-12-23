using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// All paths share one UI mesh. The lines are drawn behind the medallions and
// clipped by the same viewport, so dragging never separates a node from its links.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class TreeLinks : MaskableGraphic
{
    private readonly List<(Vector2[] line, bool known, bool active)> _routes = new();

    internal void Add(bool known, bool active, params Vector2[] points)
    {
        _routes.Add((points, known, active));
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var corner = new Vector2(rectTransform.rect.xMin, rectTransform.rect.yMax);
        for (int pass = 0; pass <= 2; pass++)
        {
            foreach (var route in _routes)
            {
                if (pass != (route.active ? 2 : route.known ? 1 : 0))
                {
                    continue;
                }

                Color32 metal = route.active ? new Color32(73, 255, 195, 255)
                    : route.known ? new Color32(253, 199, 96, 255) : new Color32(129, 121, 92, 255);
                Color32 shine = route.active ? new Color32(237, 255, 221, 255)
                    : route.known ? new Color32(255, 246, 190, 255) : new Color32(186, 168, 126, 255);
                if (route.active)
                {
                    Stroke(26, new Color32(25, 255, 201, 49));
                }
                Stroke(16, new Color32(15, 15, 9, 255));
                Stroke(route.active ? 12 : 9, metal);
                Stroke(route.active ? 5 : 3, shine);

                void Stroke(float width, Color32 tint)
                {
                    // Join neighbouring edges at their common bevel. Overlapping
                    // square caps would otherwise leave bright spikes on elbows.
                    Vector2 Normal(int i)
                    {
                        var segment = route.line[i] - route.line[i - 1];
                        return new Vector2(segment.y, segment.x).normalized;
                    }

                    var previous = Normal(1);
                    for (int i = 0; i < route.line.Length; i++)
                    {
                        var next = i + 1 < route.line.Length ? Normal(i + 1) : previous;
                        var side = (previous + next) * (.5f * width / (1 + Vector2.Dot(previous, next)));
                        var center = corner + new Vector2(route.line[i].x, -route.line[i].y);
                        int index = mesh.currentVertCount;
                        mesh.AddVert(center - side, tint, Vector2.zero);
                        mesh.AddVert(center + side, tint, Vector2.zero);
                        if (i > 0)
                        {
                            mesh.AddTriangle(index - 2, index - 1, index + 1);
                            mesh.AddTriangle(index - 2, index + 1, index);
                        }
                        previous = next;
                    }
                }
            }
        }
    }
}
