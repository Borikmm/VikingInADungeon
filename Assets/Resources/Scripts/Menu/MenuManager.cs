
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [SerializeField] PlayerClassSelectManager _classManager;


    private void Start()
    {
        _classManager.Init();
        _classManager.gameObject.SetActive(false);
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
                BootStrap.GameInfoManager.PlayerClassNow = PlayerClasses.archer;
                break;
            default:
                Debug.Log("Опасность! Что то не так с выбором!");
                break;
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
    }


    public void OnnAchivement()
    {
        BootStrap.Achivements.transform.GetChild(0).gameObject.SetActive(true);
    }
}
