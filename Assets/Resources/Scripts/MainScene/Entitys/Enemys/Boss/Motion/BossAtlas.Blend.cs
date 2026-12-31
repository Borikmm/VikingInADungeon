using UnityEngine;

// FX-03. Frame remains the exact, discrete-key API.
internal sealed partial class BossAtlas
{
    internal Pose SamplePose(int id, float seconds)
    {
        const float samplesPerSecond = 30f;
        const float sampleTolerance = .00003f;
        var frames = _clips[id];
        float position = Mathf.Clamp(seconds * samplesPerSecond, 0f, frames.Length - 1);
        int start = (int)position;
        float fraction = position - start;

        // A time obtained as key / 30f can land just short of an attachment change.
        if (fraction >= 1f - sampleTolerance)
        {
            start++;
            fraction = 0f;
        }

        var left = frames[start];
        if (fraction <= sampleTolerance || start + 1 == frames.Length)
        {
            return new Pose(left, left, 0f);
        }

        return new Pose(left, frames[start + 1], fraction);
    }

    internal readonly struct Pose
    {
        private readonly Layer[] _left;
        private readonly Layer[] _right;
        private readonly float _fraction;

        internal Pose(Layer[] left, Layer[] right, float fraction)
        {
            _left = left;
            _right = right;
            _fraction = fraction > 0f && SameSlots(left, right) ? fraction : 0f;
        }

        internal int Count => _left.Length;

        internal Layer this[int index] => _fraction == 0f
            ? _left[index]
            : Layer.Blend(_left[index], _right[index], _fraction);

        // Array order identifies repeated flames and crown rays within their role.
        // Changes to the draw list are discrete: never search by sprite name alone.
        private static bool SameSlots(Layer[] left, Layer[] right)
        {
            if (left.Length != right.Length) return false;
            for (int i = 0; i < left.Length; i++)
            {
                if (left[i].Role != right[i].Role || left[i].Art != right[i].Art) return false;
            }

            return true;
        }
    }

    internal readonly partial struct Layer
    {
        internal static Layer Blend(in Layer from, in Layer to, float t)
        {
            float det0 = from.A * from.D - from.B * from.C;
            float det1 = to.A * to.D - to.B * to.C;
            if (det0 * det1 <= 0f) return from;

            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            const float emberJump = 20f;
            if (dx * dx + dy * dy > emberJump * emberJump &&
                from.Art.Name is "Light/Flare" or "Light/Ember" or "Light/Cinder")
            {
                // A respawn is not a flight from the old spark to the new one.
                return from;
            }

            float dot = from.A * to.A + from.B * to.B;
            float cross = from.A * to.B - from.B * to.A;
            if (dot < 0f && Mathf.Abs(cross) <= -.001f * dot) return from;

            return new Layer(from, to, t, dot, cross);
        }

        private Layer(in Layer from, in Layer to, float t, float dot, float cross)
        {
            Art = from.Art;
            Role = from.Role;
            X = from.X + t * (to.X - from.X);
            Y = from.Y + t * (to.Y - from.Y);
            Alpha = from.Alpha + t * (to.Alpha - from.Alpha);
            Length = from.Length + t * (to.Length - from.Length);

            // For equal directions, both matrices already share a local axis.
            if (cross == 0f)
            {
                A = from.A + t * (to.A - from.A);
                B = from.B + t * (to.B - from.B);
                C = from.C + t * (to.C - from.C);
                D = from.D + t * (to.D - from.D);
                return;
            }

            // Remove the relative rotation, blend scale and shear in the same basis,
            // then rotate both axes together. Avoid shrinking during a fast spin.
            float unit = 1f / Mathf.Sqrt(dot * dot + cross * cross);
            float cos = dot * unit;
            float sin = cross * unit;
            float x = 1f + t * (cos - 1f);
            float y = t * sin;
            float norm = 1f / Mathf.Sqrt(x * x + y * y);
            x *= norm;
            y *= norm;

            float a = from.A + t * (cos * to.A + sin * to.B - from.A);
            float b = from.B + t * (cos * to.B - sin * to.A - from.B);
            float c = from.C + t * (cos * to.C + sin * to.D - from.C);
            float d = from.D + t * (cos * to.D - sin * to.C - from.D);
            A = x * a - y * b;
            B = y * a + x * b;
            C = x * c - y * d;
            D = y * c + x * d;
        }
    }
}
