using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal static class RewardArt
{
    private static readonly Dictionary<string, Sprite> Pieces = new();

    internal static Sprite Get(string id)
    {
        if (!Pieces.TryGetValue(id, out var sprite) || !sprite)
        {
            foreach (string atlas in new[] { "Saga/RewardStyles", "Saga/RewardMarks" })
            {
                foreach (var piece in Resources.LoadAll<Sprite>(atlas))
                {
                    Pieces[piece.name.Replace('_', '/')] = piece;
                }
            }
        }
        return Pieces[id];
    }

    internal static Image Part(Transform parent, string id, string key, float x = 0, float y = 0,
        float width = 0, float height = 0) => HubUi.Art(parent, id, key == null ? null : Get(key),
        x, y, width, height, false);

    internal static string Material(RunReward card)
    {
        if (!card.IsPath)
        {
            return card.Rarity switch
            {
                Rarity.Unusual => "green",
                Rarity.Rare => "blue",
                Rarity.Epic => "violet",
                Rarity.Legendary => "red",
                _ => "grey"
            };
        }
        return card.Id switch
        {
            "berserker" => "red",
            "guardian" => "blue",
            "thrower" => "green",
            "sniper" => "violet",
            _ => "jade"
        };
    }

    internal static (string Name, string Hue, string Symbol) Category(RunReward card)
    {
        if (card.TalentOwner is HeroPath owner)
        {
            return owner switch
            {
                HeroPath.Berserker => (DataBook.Text("RewardCard.Berserker", "Путь Берсерка"), "red", null),
                HeroPath.Guardian => (DataBook.Text("RewardCard.Guardian", "Путь Стража"), "blue", null),
                HeroPath.Thrower => (DataBook.Text("RewardCard.Thrower", "Путь Метателя"), "green", null),
                HeroPath.Sniper => (DataBook.Text("RewardCard.Sniper", "Путь Снайпера"), "violet", null),
                HeroPath.Scout => (DataBook.Text("RewardCard.Scout", "Путь Следопыта"), "jade", null),
                _ => (DataBook.Text("TreeView.20", "Общие"), "common", null)
            };
        }

        return card.Category switch
        {
            RewardCategory.Treasure => (DataBook.Text("Temple.Coins", "Сокровища"), "common", null),
            RewardCategory.Protection => (DataBook.Text("RewardCard.02", "ЗАЩИТА"), "blue", "category/shield"),
            RewardCategory.Damage => (DataBook.Text("RewardCard.03", "УРОН"), "orange", "category/axes"),
            RewardCategory.Health => (DataBook.Text("RewardCard.04", "ЗДОРОВЬЕ"), "red", "category/heart"),
            RewardCategory.Range => (DataBook.Text("RewardCard.05", "ДАЛЬНОСТЬ"), "green", "category/range"),
            RewardCategory.Ally => (DataBook.Text("RewardCard.08", "ПОМОЩНИК"), "violet", null),
            RewardCategory.Arrows => (DataBook.Text("RewardCard.06", "СТРЕЛЫ"), "jade", "category/arrows"),
            _ => (DataBook.Text("RewardCard.07", "ЛОВКОСТЬ"), "green", "category/wing")
        };
    }

    internal static (string Type, string Caption) Kind(RunReward card)
    {
        if (card.IsPath)
        {
            return ("path", DataBook.Text("RewardCard.Path", "Путь"));
        }
        if (card.TalentOwner.HasValue)
        {
            return ("talent", DataBook.Text("RewardCard.Talent", "Талант"));
        }
        return card.Id is "heart" or "edge" or "armor" or "roger"
            ? ("boost", DataBook.Text("RewardCard.Boost", "Усиление"))
            : ("once", DataBook.Text("RewardCard.Once", "Разовая"));
    }

    public static Sprite Armor => Get("Armor");
    public static Sprite Spark => Get("Spark");
    public static Sprite Halo => Get("Halo");

    public static string Tier(Rarity rarity) => rarity switch
    {
        Rarity.Unusual => DataBook.Text("RewardArt.01", "Необычная"),
        Rarity.Rare => DataBook.Text("RewardArt.02", "Редкая"),
        Rarity.Epic => DataBook.Text("RewardArt.03", "Эпическая"),
        Rarity.Legendary => DataBook.Text("RewardArt.04", "Легендарная"),
        _ => DataBook.Text("RewardArt.05", "Обычная")
    };
}
