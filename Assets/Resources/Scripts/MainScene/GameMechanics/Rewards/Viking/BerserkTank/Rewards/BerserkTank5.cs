
using UnityEngine;

[CreateAssetMenu(fileName = "BerserkTank5", menuName = "MyAssets/Rewards/Berserk/Tank/BerserkTank5")]
public class BerserkTank5 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.SkillsManager.UpSkill(SkillsMap.VikingDefense, "2");
        Unsuccessable();
    }
}
