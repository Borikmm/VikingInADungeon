
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [SerializeField] PlayerClassSelectManager _classManager;


    internal static bool ReturnToHub;

    private void Start()
    {
        _classManager.Init();
        _classManager.gameObject.SetActive(false);
        SagaMenu.Apply(_classManager, ShowHub);
        if (ReturnToHub)
        {
            ReturnToHub = false;
            ShowHub();
        }
    }

    public void ShowHub()
    {
        Transform canvas = _classManager.transform.parent;
        if (!canvas.Find("Hub"))
        {
            HubView.Show(canvas, Depart, () => { });
        }
    }

    private bool CheckClasses()
    {
        if (_classManager.MoreOneClass())
            return true;
        return false;
    }

    public void RunGame()
    {

        if (CheckClasses() && !_classManager.gameObject.activeSelf)
        {
            _classManager.gameObject.SetActive(true);
            return;
        }

        Depart();
    }

    private static void Depart()
    {
        if ((bool)BootStrap.GameInfoManager.GetProperty("newGame") == true)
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
        _classManager.Init();
        _classManager.gameObject.SetActive(false);
    }


    public void OnnAchivement()
    {
        BootStrap.Achivements.transform.SetAsLastSibling();
        AchievementsManager.Instance.UpdateUI();
        BootStrap.Achivements.transform.GetChild(0).gameObject.SetActive(true);
    }
}
