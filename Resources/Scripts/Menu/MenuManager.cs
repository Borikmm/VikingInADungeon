
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    
    public void RunGame()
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


    public void ResetProgress()
    {
        AchievementsManager.Instance.ResetProgress();
    }


    public void OnnAchivement()
    {
        BootStrap.Achivements.transform.GetChild(0).gameObject.SetActive(true);
    }
}
