using UnityEngine;

internal static class RewardArt
{
    private static Sprite Slice(int id, int x, int y, int width, int height)
    {
        return SagaArt.Slice("RewardStyles", id, new Rect(x, 1320 - y - height, width, height));
    }

    public static Sprite Banner(Rarity rarity)
    {
        int i = (int)rarity;
        return Slice(i, i % 3 * 488, i / 3 * 660, 488, 660);
    }

    public static Sprite Eye => Slice(5, 976, 660, 252, 248);
    public static Sprite Armor => Slice(6, 1232, 665, 222, 222);
    public static Sprite Spark => Slice(7, 978, 904, 165, 165);
    public static Sprite Ribbon => Slice(8, 1146, 937, 306, 58);
    public static Sprite Halo => Slice(9, 1128, 1019, 292, 292);

    public static string Tier(Rarity rarity) => rarity switch
    {
        Rarity.Unusual => DataBook.Text("RewardArt.01", "Необычная"),
        Rarity.Rare => DataBook.Text("RewardArt.02", "Редкая"),
        Rarity.Epic => DataBook.Text("RewardArt.03", "Эпическая"),
        Rarity.Legendary => DataBook.Text("RewardArt.04", "Легендарная"),
        _ => DataBook.Text("RewardArt.05", "Обычная")
    };
}
