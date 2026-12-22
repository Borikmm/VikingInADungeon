
using UnityEngine;

[CreateAssetMenu(fileName = "FirstBerserkKillerReward", menuName = "MyAssets/Rewards/Berserk/Killer/BerserkKillerReward2")]
public class BerserkKiller2 : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.KillerService.KillTimerXP.SetActive();
        Unsuccessable();
    }
}

