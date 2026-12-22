
using TMPro;
using UnityEngine;

public class PlayerClassCard : MonoBehaviour
{
    [SerializeField] private string _name;

    public string Name => _name;

    public bool IsAccess = true;


    private void Start()
    {
        switch (_name)
        {
            case "Archer":
                if (!AchievementsManager.Instance.CheckReward("PlayerArcher"))
                {
                    IsAccess = false;
                }
                break;
        }
    }
}

