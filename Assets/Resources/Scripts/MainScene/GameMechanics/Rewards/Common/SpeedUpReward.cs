

using UnityEngine;

[CreateAssetMenu(fileName = "SpeedUp", menuName = "MyAssets/Rewards/SpeedUpReward")]

public class SpeedUpReward : BaseReward
{

    private Player _player;


    public void InitPlayer(Player player)
    {
        _player = player;
    }


    public override void Action()
    {
        _player.AddSpeed(1);
    }
}

