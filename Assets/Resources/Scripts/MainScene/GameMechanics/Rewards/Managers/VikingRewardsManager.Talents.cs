using DG.Tweening;
using UnityEngine;

public partial class VikingRewardsManager
{
    private void AddTalents(TalentOffers deck, RunBuild build)
    {
        if (Floor >= 5 && _player.Model.Speed < SpeedManager.MaxRank)
        {
            int rank = _player.Model.Speed + 1;
            var info = SpeedInfo(rank);
            deck.Add(info.Id, Tier(info.Id).Value, true, () => Offer(info, () => _player.AddSpeed(1), HeroPath.None));
        }
        foreach (var talent in new[] { PathTalent.Attack, PathTalent.Support })
        {
            if (build.CanUpgrade(talent))
            {
                int rank = talent == PathTalent.Attack ? build.AttackRank : build.SupportRank;
                var info = TalentInfo(build.Path, talent, rank + 1);
                deck.Add(info.Id, Tier(info.Id).Value, true, () => Offer(info, () => build.Upgrade(talent), build.Path));
            }
        }
        AddFeats(HeroPath.None);
        if (build.Path != HeroPath.None)
        {
            AddFeats(build.Path);
        }

        void AddFeats(HeroPath path)
        {
            foreach (var feat in TalentOffers.Available(Floor, build.Skills, path, FieldEvents.BarrelUnlocked, build.Path))
            {
                int rank = build.Skills.Rank(feat) + 1;
                var rarity = Feats.RarityOf(feat, rank);
                deck.Add(Feats.Id(feat), rarity, true, () => OfferFeat(build, feat, rank, rarity));
            }
        }
    }

    private void OfferFeat(RunBuild build, Feat feat, int rank, Rarity rarity)
    {
        var info = Feats.Info(feat, rank);
        string duration = Feats.Max(feat) > 1
            ? DataBook.Format("TalentOffers.11", $"Ур. {rank}/{Feats.Max(feat)} · {info.Duration}")
            : info.Duration;
        var card = RunReward.Create(info.Name, info.Category, info.Icon(), info.Effect,
            info.Description, duration, () => Learn(build, feat), info.Warning, rarity, info.Id);
        card.TalentOwner = Feats.Path(feat);
        if (Feats.Unbounded(feat)) card.LegacyRank = rank;
        _options.Add(card);
    }

    private void Learn(RunBuild build, Feat feat)
    {
        int health = build.Skills.GiantHealth;
        if (!build.Skills.Learn(feat))
        {
            return;
        }
        if (build.Skills.GiantHealth > health)
        {
            _player.PlusMaxXP(build.Skills.GiantHealth - health);
        }
        if (Feats.Path(feat) != HeroPath.None)
        {
            AchievementsManager.Instance.RecordSkill(build.Path + "Talent");
        }
        var history = BootStrap.GameInfoManager.Pack.Journey;
        Expedition.Save(history.Remember(Feats.Id(feat)));
        int rank = build.Skills.Rank(feat);
        if (rank == 1 && Feats.Unbounded(feat)) build.Skills.PendingLesson = feat;
        var banner = HubUi.Plate(transform.parent, "LearnedTalent", 0, 0, 0, 670, 98);
        SagaHud.Place(banner, .5f, .5f, 670, 98, 0, 330);
        HubUi.Art(banner, "Icon", Feats.Icon(feat), 89, 49, 74, 74);
        string text = rank > 1 ? DataBook.Format("TalentOffers.12", $"{Feats.Name(feat)} · Ур. {rank}")
            : DataBook.Format("TalentOffers.13", $"Новое умение · {Feats.Name(feat)}");
        HubUi.Text(banner, "Name", text, 34, 371, 49, 463, 67, HubUi.Pale);
        var group = banner.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.alpha = 0;
        DOTween.Sequence().SetLink(banner.gameObject).AppendInterval(.34f)
            .Append(group.DOFade(1, .2f)).Join(banner.DOAnchorPosY(357, .2f))
            .AppendInterval(1.12f).Append(group.DOFade(0, .28f))
            .OnComplete(() => Destroy(banner.gameObject));
    }
}
