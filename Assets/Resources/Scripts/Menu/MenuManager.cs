
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [SerializeField] PlayerClassSelectManager _classManager;
    private ArcherSeal _archerSeal;

    internal static bool ReturnToHub;
    internal static bool ChooseStart;

    private void Start()
    {
        DeveloperMode.EndVisit();
        BindProfile();
        SagaMenu.Apply(_classManager);
        if (!Campaign.BossReward && AchievementsManager.Instance.CheckAchievement("Finall"))
        {
            Campaign.LegacyVictory();
        }
        if (ReturnToHub)
        {
            ShowHub();
        }
        else if (BootStrap.GameInfoManager.Pack.Journey.LastBoss != 0)
        {
            HallWelcome.Victory(_classManager.transform.parent, Depart, RunGame);
        }
        else if (ChooseStart)
        {
            RunGame();
        }
        ChooseStart = false;
    }

    internal void BindProfile()
    {
        AchievementsManager.Instance.SyncArcher();
        _classManager.Init();
        _classManager.gameObject.SetActive(false);
        Campaign.PrepareHero();
        var buttons = _classManager.transform.parent.Find("Buttons");
        if (!_archerSeal)
        {
            _archerSeal = ArcherSeal.Create(buttons);
        }
        _archerSeal.Refresh();
        var marker = buttons.Find("TestProfile");
        if (!marker && DeveloperMode.Enabled)
        {
            marker = SagaMenu.Place(SagaMenu.Create(buttons, "TestProfile"), .36f, .916f, .64f, .991f);
            SagaMenu.Art((RectTransform)marker, SagaArt.Plate(4));
            var text = SagaMenu.Place(SagaMenu.Create(marker, "Label"), .08f, .04f, .92f, .96f);
            var label = SagaMenu.Label(text, DataBook.Text("MenuManager.Dev", "Тестовый профиль"), 36, SagaMenu.Gold);
            label.font = SagaHud.Readable;
            label.fontStyle = TMPro.FontStyles.Bold;
        }
        if (marker)
        {
            marker.gameObject.SetActive(DeveloperMode.Enabled);
        }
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
        }
    }

    public void RunGame()
    {
        if (BootStrap.GameInfoManager.Pack.Journey.HighestBoss >= 20)
        {
            HallWelcome.Choose(_classManager.transform.parent, Begin, Depart);
            return;
        }
        if (!Campaign.InProgress && Campaign.NextFloor == 1)
        {
            Begin(1, HeroPath.None);
            return;
        }
        Depart();
    }

    private void Begin(int floor, HeroPath path)
    {
        if (floor == 1 && _classManager.MoreOneClass())
        {
            _classManager.gameObject.SetActive(true);
            return;
        }
        CommitStart(floor, path);
    }

    private static void CommitStart(int floor, HeroPath path = HeroPath.None)
    {
        var journey = BootStrap.GameInfoManager.Pack.Journey;
        bool replacing = journey.Passage != null;
        int runes = journey.RunesGathered;
        if (!(floor == 1 ? journey.Start(1) : journey.StartArena(floor, path)))
        {
            return;
        }
        // Only a confirmed new run ends a paused expedition. Previewing a path is free.
        if (replacing)
        {
            BootStrap.GameInfoManager.Pack.WearEquipped();
        }
        BootStrap.GameInfoManager.Pack.SettleRunes(runes);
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
        CommitStart(1);
    }

    public void GoToTavern()
    {
        BootStrap.LoadScene(3);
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
