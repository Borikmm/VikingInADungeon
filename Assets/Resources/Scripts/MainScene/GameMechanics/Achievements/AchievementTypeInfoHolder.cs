
using UnityEngine;

public class AchievementTypeInfoHolder : MonoBehaviour
{
    [SerializeField] private Sprite _backGround;
    [SerializeField] private GameObject _achivementPrefub;
    [SerializeField] private GameObject _achivementWithBarPrefub;

    public Sprite BackGround => _backGround;
    public GameObject AchivementPrefub => _achivementPrefub;
    public GameObject AchivementWithBarPrefub => _achivementWithBarPrefub;
}

