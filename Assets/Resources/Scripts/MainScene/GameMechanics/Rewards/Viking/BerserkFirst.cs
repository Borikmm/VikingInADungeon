using UnityEngine;

[CreateAssetMenu(fileName = "BerserkFirst", menuName = "MyAssets/Rewards/Berserk/BerserkFirst")]
public class BerserkFirst : BaseBerserkReward
{
    private Player _player;

    public void InitPlayer(Player player)
    {
        _player = player;
    }

    public override void Action()
    {
        _player.PlusMaxXP(1);
        Unsuccessable();
    }
}
