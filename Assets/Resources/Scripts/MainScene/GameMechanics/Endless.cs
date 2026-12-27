// Only enemy rosters repeat. Rewards, records, terrain and skill charges use the actual floor.
internal static class Endless
{
    internal const int RecoveryPercent = 50;
    private const int First = Campaign.Last + 1;
    private const int WaveCount = 9;
    private const int EntryRelief = 2;
    internal const int HealthInterval = 3;
    internal const int DamageInterval = 20;
    internal const int KillInterval = 40;

    internal static int Wave(int floor) => floor < First
        ? floor
        : Campaign.Last - WaveCount + (floor - First) % WaveCount;

    // Brief grace for melee builds after the boss. Repeating rosters never reset the growth.
    internal static int HealthBonus(int floor) =>
        System.Math.Max(0, DataBook.Int("wave.99.hp", 8) - EntryRelief) + (floor - First) / HealthInterval;

    internal static int DamageBonus(int floor) =>
        System.Math.Max(0, DataBook.Int("wave.99.damage", 2) - EntryRelief) + (floor - First) / DamageInterval;

    // A kill offsets only part of an enemy hit. More vulnerable paths receive twice as much.
    internal static int KillRecovery(int floor, bool doubled) =>
        floor < First ? 0 : (1 + (floor - First) / KillInterval) * (doubled ? 2 : 1);

    // Floor 101 starts at full health via Descent.Apply. A restored turn never pays this again.
    internal static int Recovery(int floor, int maximum) => AfterFloor(floor - 1, maximum);

    internal static int AfterFloor(int floor, int maximum) =>
        floor < First ? 0 : (int)(((long)maximum * RecoveryPercent + 99) / 100);
}
