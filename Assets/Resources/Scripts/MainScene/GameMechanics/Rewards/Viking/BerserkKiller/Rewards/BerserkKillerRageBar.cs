using UnityEngine;

[CreateAssetMenu(fileName = "RageBar", menuName = "MyAssets/Rewards/Berserk/Killer/BerserkKillerRageBar")]
public class BerserkKillerRageBar : BaseBerserkReward
{
    private PlayerViking _player;

    public void InitPlayer(Player player)
    {
        _player = (PlayerViking)player;
    }


    public override void Action()
    {
        _player.SpawnRageBar();
        Unsuccessable();
    }
}

