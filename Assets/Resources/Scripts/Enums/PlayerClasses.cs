
public enum PlayerClasses
{
    viking,
    archer
}

// Recruiting an ally never changes the list of playable classes.
internal static class HeroRoster
{
#if UNITY_EDITOR
    // Opt in only in tests of the future GD-18 class. Editor play also defaults to Viking.
    internal static bool Archer { get; set; }
#else
    internal static bool Archer => false;
#endif

    internal static bool Allows(HeroPath path) =>
        Archer || path is not (HeroPath.Sniper or HeroPath.Scout);
}
