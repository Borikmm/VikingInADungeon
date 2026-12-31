using UnityEngine;

// FX-03. The ribbon follows the blade itself, including the world-space lunge.
internal sealed partial class BossMotion
{
    // Sample the original lunge along the real attack direction. Preserve the
    // cached lunge of the current frame for the remaining hit effects.
    private Vector2 RibbonOffset(in BossAtlas.Pose sample)
    {
        var saved = _lunge;
        var delta = Lunge(_shot.Id, in sample);
        _lunge = saved;
        return delta;
    }

    private void BladeTrail()
    {
        // _elapsed and _shot.Contact are both in the original source seconds.
        bool lord = _action == "strip", heavy = _action == "fury";
        float d = _elapsed - _shot.Contact;
        float first, last, alpha, radius;
        if (lord)
        {
            float age = .15f + d * (d < 0f ? .15f / .29f : .365f / .44f);
            if (age <= .012f || age >= .255f) return;
            alpha = Mathf.SmoothStep(0f, 1f, (age - .012f) / .066f) *
                    (1f - Mathf.SmoothStep(0f, 1f, (age - .154f) / .101f));
            first = Mathf.Max(.006f, age - .122f);
            last = Mathf.Min(.155f, age);
            radius = _role == "axe" ? 15f * .163f / .208f : 15f;
        }
        else
        {
            float span = heavy ? .277f : .201f;
            if (d <= -span || d >= .164f) return;
            alpha = Mathf.SmoothStep(0f, 1f, (d + span) / .092f) *
                    (1f - Mathf.SmoothStep(0f, 1f, (d - .029f) / .135f));
            first = Mathf.Max(-span, d - span);
            last = Mathf.Min(.021f, d);
            radius = heavy ? 30.4f : 20f;
        }
        const int steps = 16;
        var edge = _atlas[lord ? "Lord/Axe" : IsIce ? "Jarl/Axe" : "Warden/Axe"];
        var ray = _atlas[lord ? "Fire/Ray" : IsIce ? "IceRage" : "FireRage"];
        float u = lord ? -53f : IsIce ? -13f / .176f : -27f / .313f;
        float v = lord ? -187f : IsIce ? -40f / .176f : -36f / .313f;
        var origin = _body.Origin;
        if (!lord)
        {
            var current = _atlas.SamplePose(_shot.Id, _shot.Resume + _elapsed);
            origin -= RibbonOffset(in current);
        }
        int slot = -1;
        // Gather first, so an unavailable weapon never leaves a half-drawn arc.
        System.Span<Vector2> path = stackalloc Vector2[steps + 1];
        for (int j = 0; j <= steps; j++)
        {
            float time = Mathf.Lerp(first, last, j / (float)steps);
            float offset = lord ? (time - .15f) * (time <= .15f ? .29f / .15f : .44f / .365f) : time;
            float source = _shot.Resume + _shot.Contact + offset;
            var view = _atlas.SamplePose(_shot.Id, source);
            if (slot < 0 || slot >= view.Count || view[slot].Art != edge)
            {
                slot = 0;
                while (slot < view.Count && view[slot].Art != edge) slot++;
                if (slot == view.Count) return;
            }

            var layer = view[slot];
            if (layer.Role != 1 && layer.Role != 2) return;
            var p = new Vector2(layer.X + u * layer.A + v * layer.C,
                                layer.Y + u * layer.B + v * layer.D);
            path[j] = origin + Vector2.Scale(p, _body.Scale);
            if (!lord) path[j] += RibbonOffset(in view);
        }

        _back.BladeRibbon(ray, path, radius, alpha, lord);
    }
}

internal sealed partial class BossBatch
{
    // One connected strip in the current boss's existing batch. Read the
    // centre line of the gradient on the same atlas as the other effects.
    internal void BladeRibbon(BossAtlas.Part ray, System.ReadOnlySpan<Vector2> path, float radius, float alpha, bool lord)
    {
        var rect = ray.Frames[0];
        const float k = 1f / 2048f;
        float u = (rect.x + .5f * rect.width) * k;
        float top = (rect.yMax - .5f) * k, bottom = (rect.y + .5f) * k;
        var tint = new Color32((byte)(ray.Add ? 0 : 255), 255, 255, (byte)(255 * Mathf.Clamp01(alpha)));
        int n = path.Length - 1;
        for (int j = 0; j <= n; j++)
        {
            float x = j / (float)n;
            var tangent = path[Mathf.Min(j + 1, n)] - path[Mathf.Max(j - 1, 0)];
            var normal = new Vector2(-tangent.y, tangent.x).normalized;
            float taper = Mathf.Max(0f, Mathf.Sin(Mathf.PI * x));
            float w = radius * (lord ? Mathf.Pow(taper, .77f) * (.67f + .44f * x) : taper * (.6f + x));
            int i = _points.Count;
            _points.Add(Point(path[j] - normal * w));
            _points.Add(Point(path[j] + normal * w));
            _uv.Add(new Vector2(u, top));
            _uv.Add(new Vector2(u, bottom));
            _tints.Add(tint);
            _tints.Add(tint);
            if (j == 0) continue;
            _indices.Add(i - 2);
            _indices.Add(i - 1);
            _indices.Add(i);
            _indices.Add(i);
            _indices.Add(i - 1);
            _indices.Add(i + 1);
        }
    }
}
