using UnityEngine;

[CreateAssetMenu(fileName = "BaseArcheReward", menuName = "MyAssets/ArcheReward")]
public class AchivementReward : ScriptableObject
{
    public string id;
    public string description;
    public string reward_name;
    public Sprite icon;
    public bool hidden;
}

