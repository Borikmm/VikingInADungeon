
using UnityEngine;

[CreateAssetMenu(fileName = "BerserkTank2", menuName = "MyAssets/Rewards/Berserk/Tank/BerserkTank2")]
public class BerserkTank2 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.PlusMaxXP(1);
        Unsuccessable();
    }
}
