
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [SerializeField] PlayerClassSelectManager _classManager;
#if UNITY_EDITOR
    private ArcherSeal _archerSeal;
#endif

    internal static bool ReturnToHub;
    internal static bool ChooseHeroAfterDefeat;

    private void Start()
    {
#if UNITY_EDITOR
        DeveloperMode.EndVisit();
#endif
        BindProfile();
        SagaMenu.Apply(_classManager);
        YandexGameBridge.PublishRecord(true);
        if (!Campaign.BossReward && AchievementsManager.Instance.CheckAchievement("Finall"))
        {
            Campaign.LegacyVictory();
        }
        if (BootStrap.GameInfoManager.Pack.Journey.HubIntroduction)
        {
            // Recover a first visit interrupted by closing the page during the tally or tutorial.
            Campaign.Unlock();
            ReturnToHub = true;
        }
        if (ReturnToHub)
        {
            ShowHub();
        }
        else if (BootStrap.GameInfoManager.Pack.Journey.LastBoss != 0)
        {
            HallWelcome.Victory(_classManager.transform.parent, Depart, Begin);
        }
        else if (ChooseHeroAfterDefeat && _classManager.MoreOneClass())
        {
            _classManager.gameObject.SetActive(true);
        }
        ChooseHeroAfterDefeat = false;
    }

    internal void BindProfile()
    {
#if UNITY_EDITOR
        AchievementsManager.Instance.SyncArcher();
#endif
        _classManager.Init();
        _classManager.gameObject.SetActive(false);
        Campaign.PrepareHero();
#if UNITY_EDITOR
        var buttons = _classManager.transform.parent.Find("Buttons");
        if (HeroRoster.Archer)
        {
            if (!_archerSeal) _archerSeal = ArcherSeal.Create(buttons);
            _archerSeal.Refresh();
        }
        var marker = buttons.Find("TestProfile");
        if (!marker && DeveloperMode.Enabled)
        {
            marker = SagaMenu.Place(SagaMenu.Create(buttons, "TestProfile"), .36f, .916f, .64f, .991f);
            SagaMenu.Art((RectTransform)marker, SagaArt.Plate(4));
            var text = SagaMenu.Place(SagaMenu.Create(marker, "Label"), .08f, .04f, .92f, .96f);
            var label = SagaMenu.Label(text, "Тестовый профиль", 36, SagaMenu.Gold);
            label.font = SagaHud.Readable;
            label.fontStyle = TMPro.FontStyles.Bold;
        }
        if (marker)
        {
            marker.gameObject.SetActive(DeveloperMode.Enabled);
        }
#endif
    }

    public void ShowHub()
    {
        if (!ReturnToHub)
        {
            return;
        }
        ReturnToHub = false;
        Transform canvas = _classManager.transform.parent;
        if (Campaign.Unlocked && !canvas.Find("Hub"))
        {
            HubView.Show(canvas, RunGame, () => { });
            var journey = BootStrap.GameInfoManager.Pack.Journey;
            if (journey.HubIntroduction)
            {
                journey.HubIntroduction = false;
                Expedition.Save();
            }
        }
    }

    public void RunGame()
    {
        if (BootStrap.GameInfoManager.Pack.Journey.Passage == null)
        {
            Begin();
        }
        else if (Campaign.BossReward)
        {
            HallWelcome.Resume(_classManager.transform.parent, Begin, Depart);
        }
        else
        {
            Depart();
        }
    }

    private void Begin()
    {
        if (_classManager.MoreOneClass())
        {
            _classManager.gameObject.SetActive(true);
            return;
        }
        BootStrap.GameInfoManager.PlayerClassNow = PlayerClasses.viking;
        CommitStart();
    }

    private void CommitStart()
    {
        var journey = BootStrap.GameInfoManager.Pack.Journey;
        if (journey.Passage != null)
        {
            Transform canvas = _classManager.transform.parent;
            var selected = BootStrap.GameInfoManager.PlayerClassNow;
            Campaign.PrepareHero();
            ExpeditionBar.ConfirmRestart(canvas, () =>
            {
                if (journey.Passage == null) return;
                int floor = journey.Passage.Floor;
                // The post-boss passage points ahead. Its next floor has not been entered yet.
                if (!journey.InProgress && Campaign.IsBoss(floor - 1)) floor--;
                string outcome = ExpeditionBar.LossSummary();
                var income = Campaign.End(defeated: true, restart: true);
                _classManager.gameObject.SetActive(false);
                HallWelcome.RestartResult(canvas, floor, income, outcome, () =>
                {
                    BootStrap.GameInfoManager.PlayerClassNow = selected;
                    Depart();
                });
            });
            return;
        }
        journey.Start(1);
        Expedition.Save();
        Depart();
    }

    private static void Depart()
    {
        Campaign.PrepareHero();
        if (!Campaign.InProgress && Campaign.NextFloor == 1 && (bool)BootStrap.GameInfoManager.GetProperty("newGame") == true)
        {
            BootStrap.LoadScene(2);
        }
        else
        {
            BootStrap.LoadScene(1);
        }
    }

    public void ChangeClassNow(string name)
    {
        switch (name)
        {
            case "Viking":
                BootStrap.GameInfoManager.PlayerClassNow = PlayerClasses.viking;
                break;
            case "Archer":
                if (!AchievementsManager.Instance.CheckReward("PlayerArcher"))
                {
                    return;
                }
                BootStrap.GameInfoManager.PlayerClassNow = PlayerClasses.archer;
                break;
            default:
                return;
        }
        CommitStart();
    }

    public void ResetProgress()
    {
        AchievementsManager.Instance.ResetProgress();
        BindProfile();
    }


    public void OnnAchivement()
    {
        BootStrap.Achivements.transform.SetAsLastSibling();
        AchievementsManager.Instance.UpdateUI();
        BootStrap.Achivements.transform.GetChild(0).gameObject.SetActive(true);
    }
}
