



using UnityEngine;

[CreateAssetMenu(fileName = "FirstBerserkKillerReward", menuName = "MyAssets/Rewards/Berserk/Killer/FirstBerserkKillerReward")]
public class BerserkKillerFirst : BaseBerserkReward
{

    private Player _player;

    public void InitPlayer(Player player)
    {
        _player = player;
    }


    public override void Action()
    {
        _player.AddAttackRange(1);
        _player.ChangeArmor(-1);
        Unsuccessable();
    }
}

