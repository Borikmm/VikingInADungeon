using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Roll only the displayed choices. No ScriptableObjects or sprites are created for the rejected cards.
internal sealed class TalentOffers
{
    private readonly List<(string id, int weight, bool talent, bool epic, Action offer)> _pool = new();
    internal bool GuaranteeEpic { get; set; }
    internal RunSkills Skills { get; set; }
    internal string[] Rejected { get; set; }

    internal bool HasRemaining => _pool.Count > 0;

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
            if (feat == Feat.Thor || feat == Feat.CheatDeath && Temple.Level < 3 ||
                Feats.Unbounded(feat) && floor <= Campaign.Last ||
                Feats.Path(feat) != pool || Feats.ExcludedFor(feat, path) || !skills.CanLearn(feat))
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
        _pool.Add((id, Weight(rarity, id), talent, rarity == Rarity.Epic, offer));
    }

    internal void Deal(int floor, int count)
    {
        int chance = DataBook.Int("draw.talent", 40);
        int talentsDue = floor % 5 == 0 ? 3 : 0;
        bool needEpic = GuaranteeEpic;
        var skills = Skills;
        if (count > 0 && skills != null && DeepRules.Guaranteed(floor))
        {
            DeepRules.Prepare(skills, floor);
            string id = Feats.Id(skills.LegacyOrder[skills.LegacyIndex]);
            int index = _pool.FindIndex(card => card.id == id);
            if (index >= 0)
            {
                var legacy = _pool[index];
                _pool.RemoveAt(index);
                legacy.offer();
                needEpic &= !legacy.epic;
                count--;
                talentsDue--;
            }
        }
        // Mandatory endless cards are outside the pool. Repeats are allowed only after
        // exhausting fresh cards within each guarantee, including a sole eligible epic.
        for (int i = 0; i < count && _pool.Count > 0; i++)
        {
            bool epic = needEpic && i == 0 && _pool.Exists(card => card.epic);
            bool guaranteed = !epic && talentsDue > 0 && _pool.Exists(card => card.talent);
            var choices = _pool.FindAll(card => epic ? card.epic : !guaranteed || card.talent);
            if (Rejected != null && choices.Exists(card => Array.IndexOf(Rejected, card.id) < 0))
            {
                choices.RemoveAll(card => Array.IndexOf(Rejected, card.id) >= 0);
            }
            if (!guaranteed && !epic && choices.Exists(card => card.talent) && choices.Exists(card => !card.talent))
            {
                bool talent = Random.Range(0, 100) < chance;
                choices.RemoveAll(card => card.talent != talent);
            }
            int total = 0;
            foreach (var card in choices)
            {
                total += card.weight;
            }
            int roll = Random.Range(0, total);
            foreach (var card in choices)
            {
                roll -= card.weight;
                if (roll < 0)
                {
                    if (card.talent) talentsDue--;
                    card.offer();
                    _pool.Remove(card);
                    break;
                }
            }
        }
    }
}
