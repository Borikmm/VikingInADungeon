using UnityEngine;

[CreateAssetMenu(fileName = "FirstBerserkKillerReward", menuName = "MyAssets/Rewards/Berserk/Killer/BerserkKillerReward3")]
public class BerserkKiller3 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.KillerService.KillTimerSpeed.SetActive();
        Unsuccessable();
    }
}