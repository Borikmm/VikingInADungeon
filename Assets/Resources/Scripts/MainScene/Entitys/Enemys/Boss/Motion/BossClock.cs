// FX-03. Generated from Swift/clock.js with Unity/clock.cjs.
// Runtime time is measured only during an action. Source time drives everything
// that uses the original Shot markers, including sound, travel and recovery.
internal readonly struct BossClock
{
    internal readonly float PrepareRate;
    private readonly float _a, _ta, _b, _tb, _c, _tc, _d, _td;

    private BossClock(float rate, float a, float ta, float b = 0, float tb = 0,
        float c = 0, float tc = 0, float d = 0, float td = 0)
    {
        PrepareRate = rate;
        _a = a; _ta = ta;
        _b = b; _tb = tb;
        _c = c; _tc = tc;
        _d = d; _td = td;
    }

    internal static BossClock For(string move, bool ice, bool lord, float finish = 0f)
    {
        if (move == "chase") move = "jump";
        if (move == "wave" && ice) move = "iceWave";
        if (move == "phase" && lord) move = "lordPhase";
        if (move == "death" && lord) move = "lordDeath";
        if (move == "death" && ice) move = "iceDeath";
        return move switch
        {
            "melee" => new BossClock(1f, 0.41f, 0.19f, 0.21f, 0.15f, 0.59f, 0.34f),
            "shield" => new BossClock(2f, 0.32f, 0.16f, 0.84f, 0.43f),
            "fury" => new BossClock(1.925f, 0.31f, 0.18f, 0.88f, 0.45f),
            "throw" => new BossClock(1f, 0.48f, 0.25f, 0.38f, 0.22f, 0.56f, 0.28f, 0.34f, 0.21f),
            "shard" => new BossClock(1f, 0.49f, 0.25f, 0.46f, 0.25f, 0.59f, 0.33f),
            "ram" => new BossClock(2f, 0.61f, 0.35f, 0.23f, 0.14f),
            "iceWave" => new BossClock(2f, 0.85f, 0.49f, 0.51f, 0.27f),
            "strip" => new BossClock(1.333333f, 0.29f, 0.15f, 0.44f, 0.365f, 0.25f, 0.12f),
            "jump" => new BossClock(1.797101f, 0.64f, 0.345f, finish > 1.3f ? finish - 0.64f : 0.72f, 0.39f),
            "wave" => new BossClock(1.614035f, 0.88f, 0.475f, 0.71f, 0.385f),
            "rays" => new BossClock(1.636364f, 0.72f, 0.385f),
            "echo" => new BossClock(1.5f, finish > 0f ? finish : 0.72f, 0.385f),
            "lordPhase" => new BossClock(1f, 0.1f, 0.065f, 1.04f, 0.71f),
            "phase" => new BossClock(1f, 0.07f, 0.05f, 0.42f, 0.26f),
            "split" => new BossClock(1f, 1.2f, 0.8f),
            "spent" => new BossClock(1f, 0.74f, 0.44f),
            "lordDeath" => new BossClock(1f, 1.94f, 1.42f),
            "iceDeath" => new BossClock(1f, 1.12f, 0.7f),
            "death" => new BossClock(1f, 0.83f, 0.51f),
            "step" => new BossClock(1f, 0.29f, 0.175f, 0.05f, 0.04f),
            "rock" => new BossClock(1f, 0.64f, 0.385f),
            "break" => new BossClock(1f, 0.56f, 0.35f),
            "hurt" => new BossClock(1f, 0.22f, 0.145f),
            "block" => new BossClock(1f, 0.22f, 0.145f),
            _ => new BossClock(1f, 1f, 1f)
        };
    }

    // Do not lose time at a breakpoint, even if a single Update spans the whole attack.
    internal float Source(float seconds, float finish)
    {
        float t = seconds;
        if (t <= 0f) return 0f;
        float src = 0f;
        if (!Pass(ref t, ref src, _a, _ta) &&
            !Pass(ref t, ref src, _b, _tb) &&
            !Pass(ref t, ref src, _c, _tc) &&
            !Pass(ref t, ref src, _d, _td)) src += t;
        return src >= finish - 0.000001f ? finish : src;
    }

    private static bool Pass(ref float t, ref float src, float span, float duration)
    {
        if (duration <= 0f) return false;
        if (t < duration)
        {
            src += span * (t / duration);
            return true;
        }
        t -= duration;
        src += span;
        return false;
    }
}
