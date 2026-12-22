using UnityEngine;

[CreateAssetMenu(fileName = "FirstBerserkKillerReward", menuName = "MyAssets/Rewards/Berserk/Killer/BerserkKillerReward4")]
public class BerserkKiller4 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.KillerService.KillTimerDamage.SetActive();
        Unsuccessable();
    }
}