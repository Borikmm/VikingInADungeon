
using UnityEngine;

[CreateAssetMenu(fileName = "BerserkTank7", menuName = "MyAssets/Rewards/Berserk/Tank/BerserkTan7")]
public class BerserkTank7 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.SkillsManager.GetSkill<BerserkDefenseSkill>(SkillsMap.VikingDefense).Duration += 1;
        ReloadThisReward();
    }
}
