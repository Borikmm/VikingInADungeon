
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [SerializeField] PlayerClassSelectManager _classManager;
    private ArcherSeal _archerSeal;

    internal static bool ReturnToHub;

    private void Start()
    {
        DeveloperMode.EndVisit();
        BindProfile();
        SagaMenu.Apply(_classManager, ShowHub);
        if (!Campaign.Unlocked && AchievementsManager.Instance.CheckAchievement("Finall"))
        {
            Campaign.Unlock();
        }
        RefreshHub();
        if (ReturnToHub || BootStrap.GameInfoManager.Pack.Journey.LastBoss != 0)
        {
            ReturnToHub = false;
            ShowHub();
            HallWelcome.Show(_classManager.transform.parent.Find("Hub"));
        }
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

    private void Update()
    {
        if (_hubUnlocked != Campaign.Unlocked)
        {
            RefreshHub();
        }
    }

    private bool _hubUnlocked;
    private void RefreshHub()
    {
        _hubUnlocked = Campaign.Unlocked;
        var hub = _classManager.transform.parent.Find("Buttons/OpenHub");
        hub.GetComponent<UnityEngine.UI.Button>().interactable = _hubUnlocked;
        var caption = hub.GetComponentInChildren<TMPro.TMP_Text>(true);
        var icon = hub.Find("Closed");
        if (!icon)
        {
            icon = SagaHud.Image(hub, "Closed", SagaArt.Insignia(2)).transform;
            SagaMenu.Place(icon, .144f, .22f, .268f, .78f);
            icon.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
        }
        icon.gameObject.SetActive(!_hubUnlocked);
        if (_hubUnlocked)
        {
            SagaMenu.Label(SagaMenu.Place(caption.transform, .14f, .083f, .86f, .917f),
                DataBook.Text("SagaMenu.05", "Хаб"), 62, SagaMenu.Cream);
            return;
        }
        SagaMenu.Place(caption.transform, .262f, .08f, .875f, .92f);
        caption.text = DataBook.Text("MenuManager.01", "Хаб\n<size=70%>Победи босса на 20-м этаже</size>");
        caption.font = SagaHud.Readable;
        caption.fontStyle = TMPro.FontStyles.Bold;
        caption.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        caption.fontSizeMin = 20;
        caption.fontSizeMax = 36;
        caption.color = SagaMenu.Gold;
    }

    public void ShowHub()
    {
        Transform canvas = _classManager.transform.parent;
        if (Campaign.Unlocked && !canvas.Find("Hub"))
        {
            HubView.Show(canvas, DepartFromHub, () => { });
        }
    }

    private void DepartFromHub()
    {
        if (Campaign.NextFloor == 1 && CheckClasses() && BootStrap.GameInfoManager.PlayerClassNow != PlayerClasses.archer)
        {
            _classManager.gameObject.SetActive(true);
            return;
        }
        Depart();
    }

    private bool CheckClasses()
    {
        if (_classManager.MoreOneClass())
            return true;
        return false;
    }

    public void RunGame()
    {

        if (Campaign.NextFloor == 1 && CheckClasses() && !_classManager.gameObject.activeSelf)
        {
            _classManager.gameObject.SetActive(true);
            return;
        }

        Depart();
    }

    private static void Depart()
    {
        Campaign.PrepareHero();
        if (Campaign.NextFloor == 1 && (bool)BootStrap.GameInfoManager.GetProperty("newGame") == true)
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
        RunGame();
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
