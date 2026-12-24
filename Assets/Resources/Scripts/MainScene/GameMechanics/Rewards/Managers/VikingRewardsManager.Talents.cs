using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class VikingRewardsManager
{
    private readonly List<BaseReward> _pageCards = new();
    private List<Feat[]> _trio;
    private List<Feat[]> _common;
    private List<Feat[]> _path;
    private List<Feat[]> _pages;
    private int _page;
    private RunReward _trioCard;
    private Button _openPath;
    private Button _openCommon;
    private Button _backToOffers;
    private Button _moreTalents;
    private string _title;
    private string _detail;

    private static string PathTitle => DataBook.Text("TalentOffers.01", "Таланты пути");
    private static string CommonTitle => DataBook.Text("TalentOffers.02", "Общие умения");

    private void CreateTalentButtons()
    {
        _openPath = HubUi.Action(ChoiceActions, "OpenPathTalents", 0, PathTitle, 325, 60, 516, 108,
            () => ShowPage(_path, 0));
        _openCommon = HubUi.Action(ChoiceActions, "OpenCommonTalents", 0, CommonTitle, 1595, 60, 516, 108,
            () => ShowPage(_common, 0));
        _backToOffers = HubUi.Action(ChoiceActions, "BackToOffers", 4,
            DataBook.Text("TalentOffers.03", "К наградам"), 325, 60, 516, 108, BackToOffers);
        _moreTalents = HubUi.Action(ChoiceActions, "MoreTalents", 0,
            DataBook.Text("TalentOffers.04", "Ещё таланты"), 1595, 60, 516, 108,
            () => ShowPage(_pages, (_page + 1) % _pages.Count));
        foreach (var label in ChoiceActions.GetComponentsInChildren<TMP_Text>(true))
        {
            label.fontSize = 38;
            label.fontSizeMax = 38;
        }
    }

    private void PrepareTalentPages(RunBuild build)
    {
        if (Floor < 5)
        {
            return;
        }

        _title = Heading.text;
        _detail = Subtitle;
        _common = TalentOffers.Pages(build.Skills, HeroPath.None, FieldEvents.BarrelUnlocked);
        if (build.Path != HeroPath.None)
        {
            _path = TalentOffers.Pages(build.Skills, build.Path, false);
        }
        var trio = TalentOffers.Trio(Floor, build.Skills);
        if (trio != null)
        {
            _trio = new List<Feat[]> { trio };
            _trioCard = RunReward.Create(DataBook.Text("TalentOffers.05", "Общее умение"), RewardCategory.Talent,
                TreeArt.Icon, DataBook.Text("TalentOffers.06", "Одно из трёх"),
                DataBook.Text("TalentOffers.07", "Посмотри три умения и выбери одно. Можно вернуться к наградам."),
                FullRun, () => ShowPage(_trio, 0), rarity: Rarity.Epic, id: "trio");
            int temporary = _options.FindLastIndex(reward => reward is RunReward card && card.Id is "ward" or "dash" or "strike");
            if (temporary >= 0)
            {
                Destroy(_options[temporary]);
                _options.RemoveAt(temporary);
            }
            _options.Add(_trioCard);
        }
        UpdateActions();
    }

    private void UpdateActions()
    {
        bool browsing = _pages != null;
        _openPath.gameObject.SetActive(!browsing && _path?.Count > 0);
        _openCommon.gameObject.SetActive(!browsing && _common?.Count > 0);
        _backToOffers.gameObject.SetActive(browsing);
        _moreTalents.gameObject.SetActive(browsing && _pages.Count > 1);
    }

    private void BackToOffers()
    {
        ClearPage();
        SetHeading(_title, _detail);
        UpdateActions();
        Display(_options);
    }

    private void ShowPage(List<Feat[]> pages, int page)
    {
        ClearPage();
        _pages = pages;
        _page = page;
        var choices = pages[page];
        bool technique = Feats.Group(choices[0]) == 3;
        string title = technique ? DataBook.Text("TalentOffers.08", "Возврат топора")
            : pages == _path ? PathTitle : CommonTitle;
        string detail = pages == _trio || technique
            ? DataBook.Text("TalentOffers.09", "Выбери одно до конца вылазки")
            : DataBook.Text("TalentOffers.10", "Выбери вместо обычной награды");
        if (pages.Count > 1)
        {
            title += $"  {page + 1}/{pages.Count}";
        }
        SetHeading(title, detail);

        var build = _player.Build;
        foreach (var feat in choices)
        {
            int rank = build.Skills.Rank(feat) + 1;
            var info = Feats.Info(feat, rank);
            string duration = Feats.Max(feat) > 1
                ? DataBook.Format("TalentOffers.11", $"Ур. {rank}/{Feats.Max(feat)} · {info.Duration}")
                : info.Duration;
            _pageCards.Add(RunReward.Create(info.Name, info.Category, info.Icon(), info.Effect,
                info.Description, duration, () => Learn(build, feat), info.Warning, Feats.RarityOf(feat, rank), info.Id));
        }
        if (_options[_options.Count - 1] is RunReward ally && ally.Id == "roger")
        {
            _pageCards.Add(ally);
        }
        UpdateActions();
        Display(_pageCards);
    }

    private void Learn(RunBuild build, Feat feat)
    {
        if (!build.Skills.Learn(feat))
        {
            return;
        }
        if (Feats.Path(feat) != HeroPath.None)
        {
            AchievementsManager.Instance.RecordSkill(build.Path + "Talent");
        }
        var history = BootStrap.GameInfoManager.Pack.Journey;
        Expedition.Save(history.Remember(Feats.Id(feat)));
        int rank = build.Skills.Rank(feat);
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

    private void ClearPage()
    {
        foreach (var card in _pageCards)
        {
            if (!_options.Contains(card))
            {
                Destroy(card);
            }
        }
        _pageCards.Clear();
        _pages = null;
    }

    private void ClearTalentPages()
    {
        ClearPage();
        _common = _path = _trio = null;
        _trioCard = null;
        if (_openPath)
        {
            UpdateActions();
        }
    }
}
