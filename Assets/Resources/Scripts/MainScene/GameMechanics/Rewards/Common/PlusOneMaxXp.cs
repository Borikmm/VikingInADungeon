using UnityEngine;

[CreateAssetMenu(fileName = "PlusOneMaxXp", menuName = "MyAssets/Rewards/PlusOneMaxXp")]
public class PlusOneMaxXp : BaseReward
{
    private Player _player;

    public void InitPlayer(Player player)
    {
        _player = player;
    }

    public override void Action()
    {
        _player.PlusMaxXP(1);
    }
}

