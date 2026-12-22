
using UnityEngine;

[CreateAssetMenu(fileName = "BerserkTank1", menuName = "MyAssets/Rewards/Berserk/Tank/BerserkTank1")]
public class BerserkTank1 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.PlusMaxXP(2);
        //_player.AddSpeed(-1);
        Unsuccessable();
    }
}
