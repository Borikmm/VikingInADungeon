using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Roll only the displayed choices. No ScriptableObjects or sprites are created for the rejected cards.
internal sealed class TalentOffers
{
    private readonly List<(string id, int weight, Action offer)> _talents = new();
    private readonly List<(string id, int weight, Action offer)> _regular = new();

    internal bool HasRemaining => _talents.Count + _regular.Count > 0;

    internal static int Count(bool boss, int temple) => 3 + (boss ? 1 : 0) + (temple > 0 ? 1 : 0);

    internal static int Weight(Rarity rarity, string id)
    {
        int weight = rarity switch
        {
            Rarity.Common => DataBook.Int("draw.common", 100),
            Rarity.Unusual => DataBook.Int("draw.unusual", 60),
            Rarity.Rare => DataBook.Int("draw.rare", 32),
            Rarity.Epic => DataBook.Int("draw.epic", 7),
            _ => DataBook.Int("draw.legendary", 1)
        };
        // Temporary shields and permanent armour both used to be guaranteed.
        return id switch
        {
            "ward" => Mathf.Max(1, weight * DataBook.Int("draw.ward", 15) / 100),
            "armor" => Mathf.Max(1, weight * DataBook.Int("draw.armor", 50) / 100),
            _ => Mathf.Max(1, weight)
        };
    }

    internal static IEnumerable<Feat> Available(int floor, RunSkills skills, HeroPath pool, bool barrel, HeroPath path)
    {
        foreach (var feat in Feats.All)
        {
            if (Feats.Path(feat) != pool || Feats.ExcludedFor(feat, path) || !skills.CanLearn(feat))
            {
                continue;
            }
            if (skills.Rank(feat) == 0)
            {
                int group = Feats.Group(feat);
                if (group == 1 && floor < 9 || group == 2 && floor < 17 || feat == Feat.Barrel && !barrel)
                {
                    continue;
                }
            }
            yield return feat;
        }
    }

    internal void Add(string id, Rarity rarity, bool talent, Action offer)
    {
        var pool = talent ? _talents : _regular;
        pool.Add((id, Weight(rarity, id), offer));
    }

    // Prefer entirely new options. Near the level caps keep only enough old cards to fill the row.
    internal void Replace(string[] rejected, int count)
    {
        if (rejected == null) return;
        foreach (string id in rejected)
        {
            if (_talents.Count + _regular.Count <= count) break;
            _talents.RemoveAll(card => card.id == id);
            _regular.RemoveAll(card => card.id == id);
        }
    }

    internal void Deal(int floor, int count)
    {
        int chance = DataBook.Int("draw.talent", 40);
        for (int i = 0; i < count; i++)
        {
            bool guaranteed = floor % 5 == 0 && i < 3;
            bool talent = _talents.Count > 0 && (_regular.Count == 0 || guaranteed || Random.Range(0, 100) < chance);
            var pool = talent ? _talents : _regular;
            if (pool.Count == 0)
            {
                break;
            }
            int total = 0;
            foreach (var card in pool)
            {
                total += card.weight;
            }
            int roll = Random.Range(0, total);
            for (int k = 0; k < pool.Count; k++)
            {
                roll -= pool[k].weight;
                if (roll < 0)
                {
                    pool[k].offer();
                    pool.RemoveAt(k);
                    break;
                }
            }
        }
    }
}
