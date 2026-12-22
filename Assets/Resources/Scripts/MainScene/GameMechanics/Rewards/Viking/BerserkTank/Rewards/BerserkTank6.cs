
using UnityEngine;

[CreateAssetMenu(fileName = "BerserkTank6", menuName = "MyAssets/Rewards/Berserk/Tank/BerserkTan6")]
public class BerserkTank6 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.PlusMaxXP(1);
        ReloadThisReward();
    }
}
