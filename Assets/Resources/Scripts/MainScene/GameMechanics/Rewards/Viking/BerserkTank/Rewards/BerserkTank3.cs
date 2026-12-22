
using UnityEngine;

[CreateAssetMenu(fileName = "BerserkTank3", menuName = "MyAssets/Rewards/Berserk/Tank/BerserkTank3")]
public class BerserkTank3 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.SkillsManager.OnnSkill(SkillsMap.VikingDefense);
        Unsuccessable();
    }
}
