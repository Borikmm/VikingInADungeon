using UnityEngine;

[CreateAssetMenu(fileName = "RageBar2", menuName = "MyAssets/Rewards/Berserk/Killer/BerserkKillerRageBar2")]
public class BerserkKillerRageBar2 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.AddRagePerKill();
        ReloadThisReward();
    }
}
