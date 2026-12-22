
using UnityEngine;

[CreateAssetMenu(fileName = "BerserkTank4", menuName = "MyAssets/Rewards/Berserk/Tank/BerserkTank4")]
public class BerserkTank4 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.SkillsManager.UpSkill(SkillsMap.VikingDefense, "1");
        Unsuccessable();
    }
}
