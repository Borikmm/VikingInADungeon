
using TMPro;
using UnityEngine;

public class PlayerClassCard : MonoBehaviour
{
    [SerializeField] private string _name;

    public string Name => _name;

    public bool IsAccess = true;


    public bool CanSelect()
    {
        return IsAccess && (_name == "Viking" ||
            (_name == "Archer" && AchievementsManager.Instance.CheckReward("PlayerArcher")));
    }
}
