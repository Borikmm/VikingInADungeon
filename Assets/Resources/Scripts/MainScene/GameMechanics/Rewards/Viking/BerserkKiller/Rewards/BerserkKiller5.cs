using UnityEngine;

[CreateAssetMenu(fileName = "FirstBerserkKillerReward", menuName = "MyAssets/Rewards/Berserk/Killer/BerserkKillerReward5")]
public class BerserkKiller5 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }

    public override void Action()
    {
        _player.AddDamage(5);
        ReloadThisReward();
    }
}