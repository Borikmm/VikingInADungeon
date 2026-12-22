
using UnityEngine;

[CreateAssetMenu(fileName = "HealReward", menuName = "MyAssets/Rewards/BaseHealReward")]
public class HealReward : BaseReward
{

    private Player _player;


    public void InitPlayer(Player player)
    {
        _player = player;
    }

    public override void Action()
    {
        _player.FullHeal();
    }
}

