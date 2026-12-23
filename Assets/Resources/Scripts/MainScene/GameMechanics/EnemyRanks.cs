public static class EnemyRanks
{
    public static (int hp, int damage) Stats(EnemyType type, int rank)
    {
        if (rank < 1 || rank > 3)
        {
            throw new System.ArgumentOutOfRangeException(nameof(rank));
        }
        return type switch
        {
            EnemyType.warrior => rank == 1 ? (1, 1) : (2, rank == 2 ? 1 : 2),
            EnemyType.tank => (rank * 2, rank == 3 ? 2 : 1),
            EnemyType.brute => (rank == 1 ? 3 : 4, rank == 3 ? 2 : 1),
            EnemyType.killer => (rank == 1 ? 1 : 2, rank == 3 ? 3 : 2),
            EnemyType.archer or EnemyType.mag => (rank, 1),
            _ => throw new System.ArgumentOutOfRangeException(nameof(type))
        };
    }
}
